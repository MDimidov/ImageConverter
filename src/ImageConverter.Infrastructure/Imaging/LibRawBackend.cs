using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using Microsoft.Extensions.Logging;
using NetVips;

namespace ImageConverter.Infrastructure.Imaging;

public sealed partial class LibRawBackend : IRawCapabilityService, IRawImageInspector, IRawImageProcessor
{
    private const string Version = "0.22.2";
    private readonly ILogger<LibRawBackend> _logger;
    private readonly Lazy<RawCapabilities> _capabilities;
    private readonly string _backendDirectory;
    private static readonly SemaphoreSlim FullDevelopmentGate = new(1, 1);
    private static readonly SemaphoreSlim RawProcessingGate = new(1, 1);

    public LibRawBackend(ILogger<LibRawBackend> logger)
    {
        _logger = logger;
        NetVips.Cache.Max = 0;
        NetVips.Cache.MaxFiles = 0;
        _backendDirectory = Path.Combine(AppContext.BaseDirectory, "runtimes", "win-x64", "native", "libraw");
        _capabilities = new Lazy<RawCapabilities>(Probe, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public RawCapabilities GetCapabilities() => _capabilities.Value;
    public bool CanInspect(ImageFormat format) => GetCapabilities().For(format).Inspection == RawCapabilityState.Available;
    public bool CanExtractPreview(ImageFormat format) => GetCapabilities().For(format).PreviewExtraction == RawCapabilityState.Available;
    public bool CanDevelop(ImageFormat format) => GetCapabilities().For(format).FullDevelopment == RawCapabilityState.Available;

    public async Task<RawImageInfo> InspectAsync(string sourcePath, CancellationToken cancellationToken)
    {
        await RawProcessingGate.WaitAsync(cancellationToken);
        try { return await InspectCoreAsync(sourcePath, cancellationToken); }
        finally { RawProcessingGate.Release(); }
    }

    private async Task<RawImageInfo> InspectCoreAsync(string sourcePath, CancellationToken cancellationToken)
    {
        var format = await DetectRawFormatAsync(sourcePath, cancellationToken);
        if (!CanInspect(format)) throw new RawBackendException(RawFailureCode.BackendUnavailable, GetCapabilities().FailureReason ?? "RAW backend is unavailable.");

        var limits = new RawLimits();
        if (new FileInfo(sourcePath).Length > limits.MaximumInputBytes) throw new RawBackendException(RawFailureCode.FileSizeExceedsLimit, "RAW input exceeds the configured size limit.");
        var result = await RunAsync(Executable("raw-identify.exe"), ["-v", "-s", sourcePath], limits, cancellationToken);
        if (result.ExitCode != 0) throw Corrupt(format, "RAW metadata inspection failed.");

        var text = result.StdOut + Environment.NewLine + result.StdErr;
        var size = SizeRegex().Matches(text).Select(m => (W: Parse(m.Groups[1].Value), H: Parse(m.Groups[2].Value))).Where(x => x.W > 0 && x.H > 0).OrderByDescending(x => (long)x.W * x.H).FirstOrDefault();
        var makeModel = FindLineValue(text, "Camera:") ?? FindLineValue(text, "Camera model:");
        var make = format == ImageFormat.Nef ? "Nikon" : "Canon";
        var model = makeModel?.Replace(make, "", StringComparison.OrdinalIgnoreCase).Trim();
        var preview = await ProbePreviewDimensionsAsync(sourcePath, limits, cancellationToken);
        var validation = limits.Validate(new FileInfo(sourcePath).Length, size.W, size.H);
        if (validation != RawFailureCode.None) throw new RawBackendException(validation, "RAW dimensions exceed the configured safety limit.");

        return new RawImageInfo
        {
            IsRaw = true, RawFormat = format, CameraMake = make, CameraModel = model,
            FullWidth = size.W == 0 ? null : size.W, FullHeight = size.H == 0 ? null : size.H,
            PreviewWidth = preview.Width, PreviewHeight = preview.Height, HasEmbeddedPreview = preview.Width > 0,
            SupportsFullDevelopment = CanDevelop(format), BitDepth = ParseOptional(FindLineValue(text, "Raw colors:")),
            ColorFilterArray = FindLineValue(text, "Filter pattern:")
        };
    }

    public async Task<RawProcessingResult> ProcessAsync(string sourcePath, string destinationPath, RawDevelopmentSettings settings, RawLimits limits, IProgress<ConversionProgress>? progress, CancellationToken cancellationToken)
    {
        await RawProcessingGate.WaitAsync(cancellationToken);
        try { return await ProcessCoreAsync(sourcePath, destinationPath, settings, limits, progress, cancellationToken); }
        finally
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            RawProcessingGate.Release();
        }
    }

    private async Task<RawProcessingResult> ProcessCoreAsync(string sourcePath, string destinationPath, RawDevelopmentSettings settings, RawLimits limits, IProgress<ConversionProgress>? progress, CancellationToken cancellationToken)
    {
        settings = settings.Sanitize(); limits = limits.Sanitize();
        var format = await DetectRawFormatAsync(sourcePath, cancellationToken);
        var requested = settings.Mode;
        try
        {
            return requested == RawProcessingMode.EmbeddedPreview
                ? await ExtractPreviewAsync(sourcePath, destinationPath, format, requested, false, limits, progress, cancellationToken)
                : await DevelopAsync(sourcePath, destinationPath, format, settings, limits, progress, cancellationToken);
        }
        catch (RawBackendException exception) when (requested == RawProcessingMode.FullDevelopment && settings.AllowPreviewFallback && exception.Code is RawFailureCode.FullDevelopmentUnavailable or RawFailureCode.FullDevelopmentFailed)
        {
            var fallback = await ExtractPreviewAsync(sourcePath, destinationPath, format, requested, true, limits, progress, cancellationToken);
            return new RawProcessingResult
            {
                Success = fallback.Success, RequestedMode = requested, ActualMode = RawProcessingMode.EmbeddedPreview,
                FallbackOccurred = true, Width = fallback.Width, Height = fallback.Height, FailureCode = fallback.FailureCode,
                ErrorMessage = fallback.ErrorMessage, BackendName = fallback.BackendName, BackendVersion = fallback.BackendVersion,
                Warnings = fallback.Warnings.Concat(["Full RAW development failed or was unavailable; explicit embedded-preview fallback was used."]).ToArray()
            };
        }
        catch (RawBackendException exception)
        {
            return Failure(requested, exception.Code, exception.Message);
        }
        catch (OperationCanceledException)
        {
            return Failure(requested, RawFailureCode.Cancelled, "RAW processing was cancelled.");
        }
    }

    private async Task<RawProcessingResult> ExtractPreviewAsync(string source, string destination, ImageFormat format, RawProcessingMode requested, bool fallback, RawLimits limits, IProgress<ConversionProgress>? progress, CancellationToken token)
    {
        if (!CanExtractPreview(format)) throw new RawBackendException(RawFailureCode.BackendUnavailable, "Embedded-preview extraction is unavailable.");
        progress?.Report(new ConversionProgress { Status = ConversionStatus.ExtractingPreview, Message = "Extracting the best embedded camera JPEG preview.", RawMode = RawProcessingMode.EmbeddedPreview });
        var staging = CreateStagingDirectory();
        try
        {
            var copy = Path.Combine(staging, "source" + (format == ImageFormat.Nef ? ".nef" : ".cr2"));
            File.Copy(source, copy);
            var run = await RunAsync(Executable("simple_dcraw.exe"), ["-e", copy], limits, token);
            if (run.ExitCode != 0) throw new RawBackendException(RawFailureCode.PreviewUnavailable, "No usable embedded JPEG preview was found.");
            var candidate = Directory.EnumerateFiles(staging).Where(p => !p.Equals(copy, StringComparison.OrdinalIgnoreCase)).OrderByDescending(p => new FileInfo(p).Length).FirstOrDefault();
            if (candidate is null) throw new RawBackendException(RawFailureCode.PreviewUnavailable, "No embedded preview was extracted.");
            using var image = Image.NewFromFile(candidate, access: Enums.Access.Sequential);
            if (image.Width <= 0 || image.Height <= 0) throw new RawBackendException(RawFailureCode.PreviewCorrupt, "The embedded preview is corrupt.");
            File.Copy(candidate, destination, true);
            return Success(requested, RawProcessingMode.EmbeddedPreview, fallback, image.Width, image.Height,
                ["Camera-rendered embedded preview processing was used; full sensor data was not developed."]);
        }
        finally { TryDeleteDirectory(staging); }
    }

    private async Task<RawProcessingResult> DevelopAsync(string source, string destination, ImageFormat format, RawDevelopmentSettings settings, RawLimits limits, IProgress<ConversionProgress>? progress, CancellationToken token)
    {
        if (!CanDevelop(format)) throw new RawBackendException(RawFailureCode.FullDevelopmentUnavailable, "Full RAW development is unavailable.");
        await FullDevelopmentGate.WaitAsync(token);
        try
        {
        progress?.Report(new ConversionProgress { Status = ConversionStatus.DevelopingRaw, Message = "Developing full RAW sensor data.", RawMode = RawProcessingMode.FullDevelopment });
        var args = new List<string>();
        args.Add(settings.WhiteBalanceMode == RawWhiteBalanceMode.Camera ? "-w" : "-a");
        if (!settings.AutoBright) args.Add("-W");
        if (settings.HighlightRecovery) { args.Add("-H"); args.Add("2"); }
        if (settings.NoiseReduction) { args.Add("-n"); args.Add("100"); }
        args.Add("-q"); args.Add(settings.DemosaicQuality == RawDemosaicQuality.HighQuality ? "4" : "3");
        args.Add("-o"); args.Add("1");
        if (!settings.ApplyCameraOrientation) { args.Add("-t"); args.Add("0"); }
        if (Math.Abs(settings.ExposureCompensationEv) > 0.001) { args.Add("-b"); args.Add(Math.Pow(2, settings.ExposureCompensationEv).ToString("0.######", CultureInfo.InvariantCulture)); }
        args.Add("-T"); args.Add("-Z"); args.Add(destination); args.Add(source);
        progress?.Report(new ConversionProgress { Status = ConversionStatus.Demosaicing, Message = "Demosaicing RAW sensor data.", RawMode = RawProcessingMode.FullDevelopment });
        var run = await RunAsync(Executable("dcraw_emu.exe"), args, limits, token);
        if (run.ExitCode != 0 || !File.Exists(destination)) throw new RawBackendException(RawFailureCode.FullDevelopmentFailed, "LibRaw could not develop this RAW file.");
        using var developed = Image.NewFromFile(destination, access: Enums.Access.Sequential);
        var validation = limits.Validate(new FileInfo(source).Length, developed.Width, developed.Height);
        if (validation != RawFailureCode.None) { File.Delete(destination); throw new RawBackendException(validation, "Developed RAW dimensions exceed the configured safety limit."); }
        return Success(RawProcessingMode.FullDevelopment, RawProcessingMode.FullDevelopment, false, developed.Width, developed.Height, []);
        }
        finally { FullDevelopmentGate.Release(); }
    }

    private RawCapabilities Probe()
    {
        var required = new[] { "raw-identify.exe", "simple_dcraw.exe", "dcraw_emu.exe", "libraw.dll" };
        var missing = required.Where(x => !File.Exists(Executable(x))).ToArray();
        var available = missing.Length == 0;
        if (available)
        {
            try
            {
                var versionMatches = FileVersionInfo.GetVersionInfo(Executable("libraw.dll")).FileVersion?.StartsWith("0.22.2", StringComparison.Ordinal) != false;
                available = versionMatches && ProbeExecutable(Executable("simple_dcraw.exe"), "LibRaw 0.22.2") && ProbeExecutable(Executable("raw-identify.exe"), "Usage:");
            }
            catch { available = false; }
        }
        var state = available ? RawCapabilityState.Available : RawCapabilityState.Unavailable;
        var caps = new RawCapabilities
        {
            BackendName = available ? "LibRaw CLI" : "Unavailable", BackendVersion = available ? Version : "Unknown",
            BackendPath = available ? _backendDirectory : null,
            FailureReason = available ? null : $"Application-local LibRaw files are missing or invalid: {string.Join(", ", missing)}",
            Formats = [Capability(ImageFormat.Nef, state), Capability(ImageFormat.Cr2, state)]
        };
        _logger.LogInformation("RAW backend {Backend} {Version}; path {Path}; NEF/CR2 state {State}; failure {Failure}.", caps.BackendName, caps.BackendVersion, caps.BackendPath, state, caps.FailureReason);
        return caps;
    }

    private async Task<(int Width, int Height)> ProbePreviewDimensionsAsync(string source, RawLimits limits, CancellationToken token)
    {
        var staging = CreateStagingDirectory();
        try
        {
            var copy = Path.Combine(staging, "source" + Path.GetExtension(source)); File.Copy(source, copy);
            var run = await RunAsync(Executable("simple_dcraw.exe"), ["-e", copy], limits, token);
            if (run.ExitCode != 0) return default;
            var candidate = Directory.EnumerateFiles(staging).FirstOrDefault(x => !x.Equals(copy, StringComparison.OrdinalIgnoreCase));
            if (candidate is null) return default;
            using var image = Image.NewFromFile(candidate, access: Enums.Access.Sequential);
            return (image.Width, image.Height);
        }
        catch { return default; }
        finally { TryDeleteDirectory(staging); }
    }

    private async Task<ImageFormat> DetectRawFormatAsync(string path, CancellationToken token)
    {
        var buffer = new byte[8192]; await using var stream = File.OpenRead(path); var read = await stream.ReadAsync(buffer, token);
        var span = buffer.AsSpan(0, read);
        var tiff = read >= 4 && ((span[0] == 0x49 && span[1] == 0x49 && span[2] == 0x2A && span[3] == 0) || (span[0] == 0x4D && span[1] == 0x4D && span[2] == 0 && span[3] == 0x2A));
        if (!tiff) throw new RawBackendException(RawFailureCode.UnsupportedRawFormat, "The file is not a TIFF-based NEF or CR2 image.");
        if (read >= 12 && span[8] == 'C' && span[9] == 'R' && span[10] == 2 && span[11] == 0) return ImageFormat.Cr2;
        var ascii = Encoding.ASCII.GetString(buffer, 0, read);
        if (ascii.Contains("NIKON", StringComparison.OrdinalIgnoreCase)) return ImageFormat.Nef;
        throw new RawBackendException(RawFailureCode.UnsupportedRawFormat, "The TIFF structure is not recognized as Nikon NEF or Canon CR2.");
    }

    private async Task<ProcessResult> RunAsync(string executable, IEnumerable<string> arguments, RawLimits limits, CancellationToken token)
    {
        if (!Path.GetFullPath(executable).StartsWith(Path.GetFullPath(_backendDirectory), StringComparison.OrdinalIgnoreCase) || !File.Exists(executable))
            throw new RawBackendException(RawFailureCode.BackendLaunchFailed, "The application-local RAW executable is missing or unsafe.");
        var psi = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, WorkingDirectory = _backendDirectory };
        foreach (var argument in arguments) psi.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = psi };
        try { if (!process.Start()) throw new InvalidOperationException(); }
        catch (Exception ex) { throw new RawBackendException(RawFailureCode.BackendLaunchFailed, "The RAW backend could not be started.", ex); }
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(limits.ExternalProcessTimeoutSeconds));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, timeout.Token);
        var stdout = ReadBoundedAsync(process.StandardOutput, limits.MaximumCapturedOutputBytes);
        var stderr = ReadBoundedAsync(process.StandardError, limits.MaximumCapturedOutputBytes);
        try { await process.WaitForExitAsync(linked.Token); }
        catch (OperationCanceledException)
        {
            try { process.Kill(true); } catch { }
            if (token.IsCancellationRequested) throw;
            throw new RawBackendException(RawFailureCode.ProcessTimeout, "The RAW backend exceeded its time limit.");
        }
        return new ProcessResult(process.ExitCode, await stdout, await stderr);
    }

    private static async Task<string> ReadBoundedAsync(StreamReader reader, int maximumBytes)
    {
        var buffer = new char[2048]; var result = new StringBuilder();
        while (result.Length < maximumBytes) { var read = await reader.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, maximumBytes - result.Length))); if (read == 0) break; result.Append(buffer, 0, read); }
        return result.ToString();
    }

    private string Executable(string name) => Path.Combine(_backendDirectory, name);
    private static bool ProbeExecutable(string executable, string expected)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo(executable)
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
                CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(executable)!
            }
        };
        process.Start();
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        if (!process.WaitForExit(5000)) { process.Kill(true); return false; }
        return (stdout + stderr).Contains(expected, StringComparison.OrdinalIgnoreCase);
    }
    private static string CreateStagingDirectory() { var path = Path.Combine(Path.GetTempPath(), "ImageConverter", "Raw", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(path); return path; }
    private static void TryDeleteDirectory(string path) { try { if (Directory.Exists(path)) Directory.Delete(path, true); } catch { } }
    private static RawFormatCapability Capability(ImageFormat format, RawCapabilityState state) => new() { Format = format, Inspection = state, PreviewExtraction = state, FullDevelopment = state };
    private RawProcessingResult Success(RawProcessingMode requested, RawProcessingMode actual, bool fallback, int width, int height, IReadOnlyList<string> warnings) => new() { Success = true, RequestedMode = requested, ActualMode = actual, FallbackOccurred = fallback, Width = width, Height = height, BackendName = "LibRaw CLI", BackendVersion = Version, Warnings = warnings };
    private RawProcessingResult Failure(RawProcessingMode requested, RawFailureCode code, string message) => new() { RequestedMode = requested, ActualMode = requested, FailureCode = code, ErrorMessage = message, BackendName = GetCapabilities().BackendName, BackendVersion = GetCapabilities().BackendVersion };
    private static RawBackendException Corrupt(ImageFormat format, string message) => new(format == ImageFormat.Nef ? RawFailureCode.CorruptNef : RawFailureCode.CorruptCr2, message);
    private static string? FindLineValue(string text, string prefix) => text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(x => x.TrimStart().StartsWith(prefix, StringComparison.OrdinalIgnoreCase))?.Split(':', 2).Last().Trim();
    private static int Parse(string value) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
    private static int? ParseOptional(string? value) => int.TryParse(value, out var result) ? result : null;
    [GeneratedRegex(@"(\d{2,6})\s*[xX]\s*(\d{2,6})")]
    private static partial Regex SizeRegex();
    private sealed record ProcessResult(int ExitCode, string StdOut, string StdErr);
}

public sealed class RawBackendException : Exception
{
    public RawBackendException(RawFailureCode code, string message, Exception? inner = null) : base(message, inner) => Code = code;
    public RawFailureCode Code { get; }
}
