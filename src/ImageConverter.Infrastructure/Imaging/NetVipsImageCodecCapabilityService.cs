using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using Microsoft.Extensions.Logging;
using NetVips;
using System.Diagnostics;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class NetVipsImageCodecCapabilityService : IImageCodecCapabilityService
{
    private readonly ILogger<NetVipsImageCodecCapabilityService> _logger;
    private readonly Lazy<ImageCodecCapabilities> _capabilities;

    public NetVipsImageCodecCapabilityService(ILogger<NetVipsImageCodecCapabilityService> logger)
    {
        _logger = logger;
        _capabilities = new Lazy<ImageCodecCapabilities>(Probe, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public ImageCodecCapabilities GetCapabilities() => _capabilities.Value;

    public bool CanDecode(ImageFormat format) => GetCapabilities().CanDecode(format);

    public bool CanEncode(ImageFormat format) => GetCapabilities().CanEncode(format);

    private ImageCodecCapabilities Probe()
    {
        var diagnostics = new List<string>();
        var version = GetLibVipsVersion();
        var heicDecoder = new MagickHeicDecoder();
        var heicDecode = heicDecoder.ProbeDecode(out var heicDecodeFailure);
        if (!heicDecode && heicDecodeFailure is not null)
        {
            diagnostics.Add($"HEIC decode unavailable: {heicDecodeFailure}");
        }

        var heicEncode = ProbeHeicSave(diagnostics, "HEIC encode");
        var svgRaster = ProbeLoad(CreateTinySvgProbe, diagnostics, "SVG rasterization");
        var gifDecode = OperationAvailable("gifload");
        var gifEncode = ProbeAnimatedSave(ImageFormat.Gif, diagnostics);
        var webpDecode = OperationAvailable("webpload");
        var webpEncode = ProbeAnimatedSave(ImageFormat.WebP, diagnostics);
        var loaderAvailable = OperationAvailable("heifload");
        var saverAvailable = OperationAvailable("heifsave");
        var nativePath = FindLoadedNativePath("libvips-42.dll");
        var heicNativePath = FindLoadedNativePath("Magick.Native-Q8-x64.dll");

        diagnostics.Add($"HEIC decoder: {heicDecoder.Description}.");
        diagnostics.Add(heicEncode
            ? "HEIC encoder: libvips heifsave."
            : "HEIC encoder: unavailable; packaged runtimes do not include a redistributable HEVC encoder.");
        diagnostics.Add($"libvips HEIF operations: loader={loaderAvailable}, saver={saverAvailable}.");
        if (nativePath is not null)
        {
            diagnostics.Add($"Resolved libvips: {nativePath}");
        }
        if (heicNativePath is not null)
        {
            diagnostics.Add($"Resolved HEIC native decoder: {heicNativePath}");
        }

        var capabilities = new ImageCodecCapabilities
        {
            CanDecodeHeic = heicDecode,
            CanEncodeHeic = heicEncode,
            CanRasterizeSvg = svgRaster,
            CanDecodeAnimatedGif = gifDecode,
            CanEncodeAnimatedGif = gifEncode,
            CanDecodeAnimatedWebP = webpDecode,
            CanEncodeAnimatedWebP = webpEncode,
            LibVipsVersion = version,
            NativeLibraryPath = nativePath,
            HeifLoaderOperationAvailable = loaderAvailable,
            HeifSaverOperationAvailable = saverAvailable,
            HeicDecoder = heicDecode ? heicDecoder.Description : "Unavailable",
            HeicEncoder = heicEncode ? "libvips heifsave" : "Unavailable",
            Diagnostics = diagnostics
        };

        _logger.LogInformation(
            "libvips {LibVipsVersion}. Codec capabilities: HEIC decode {HeicDecode}, HEIC encode {HeicEncode}, SVG {SvgRaster}, animated GIF decode {GifDecode}, animated GIF encode {GifEncode}, animated WebP decode {WebPDecode}, animated WebP encode {WebPEncode}. Diagnostics: {Diagnostics}",
            version,
            heicDecode,
            heicEncode,
            svgRaster,
            gifDecode,
            gifEncode,
            webpDecode,
            webpEncode,
            string.Join("; ", diagnostics));

        return capabilities;
    }

    private bool ProbeAnimatedSave(ImageFormat format, List<string> diagnostics)
    {
        var extension = format == ImageFormat.Gif ? ".gif" : ".webp";
        var path = Path.Combine(Path.GetTempPath(), "ImageConverter", "CodecProbe", Guid.NewGuid().ToString("N") + extension);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var first = Image.Black(2, 2).NewFromImage([255.0, 0.0, 0.0, 255.0]);
            using var second = Image.Black(2, 2).NewFromImage([0.0, 0.0, 255.0, 255.0]);
            using var joined = Image.Arrayjoin([first, second], across: 1);
            if (format == ImageFormat.Gif) joined.Gifsave(path, pageHeight: 2);
            else joined.Webpsave(path, q: 80, pageHeight: 2);
            using var reopened = Image.NewFromFile(path, access: Enums.Access.Sequential, kwargs: new VOption { ["n"] = -1 });
            return Convert.ToInt32(reopened.Get("n-pages")) == 2;
        }
        catch (Exception exception)
        {
            diagnostics.Add($"Animated {format} encode unavailable: {exception.GetType().Name}");
            return false;
        }
        finally { TryDelete(path); }
    }

    private bool ProbeHeicSave(List<string> diagnostics, string name)
    {
        var path = Path.Combine(Path.GetTempPath(), "ImageConverter", "CodecProbe", Guid.NewGuid().ToString("N") + ".heic");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var image = Image.Black(1, 1).NewFromImage([255.0, 255.0, 255.0]).Copy(interpretation: Enums.Interpretation.Srgb);
            image.Heifsave(path, q: 80);
            using var reopened = Image.NewFromFile(path, access: Enums.Access.Sequential);
            return reopened.Width == 1 && reopened.Height == 1;
        }
        catch (Exception exception)
        {
            diagnostics.Add($"{name} unavailable: {exception.GetType().Name}");
            _logger.LogWarning(exception, "{CodecProbe} probing failed.", name);
            return false;
        }
        finally
        {
            TryDelete(path);
        }
    }

    private bool ProbeLoad(Func<string> createProbe, List<string> diagnostics, string name)
    {
        string? path = null;
        try
        {
            path = createProbe();
            using var image = Image.NewFromFile(path, access: Enums.Access.Sequential);
            return image.Width > 0 && image.Height > 0;
        }
        catch (Exception exception)
        {
            diagnostics.Add($"{name} unavailable: {exception.GetType().Name}");
            _logger.LogWarning(exception, "{CodecProbe} probing failed.", name);
            return false;
        }
        finally
        {
            if (path is not null)
            {
                TryDelete(path);
            }
        }
    }

    private static string CreateTinySvgProbe()
    {
        var path = Path.Combine(Path.GetTempPath(), "ImageConverter", "CodecProbe", Guid.NewGuid().ToString("N") + ".svg");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"1\" height=\"1\"><rect width=\"1\" height=\"1\" fill=\"white\"/></svg>");
        return path;
    }

    private static string GetLibVipsVersion()
    {
        try
        {
            return $"{NetVips.NetVips.Version(0)}.{NetVips.NetVips.Version(1)}.{NetVips.NetVips.Version(2)}";
        }
        catch
        {
            return "Unknown";
        }
    }

    private static bool OperationAvailable(string nickname)
    {
        try
        {
            return NetVips.NetVips.TypeFind("VipsOperation", nickname) != IntPtr.Zero;
        }
        catch
        {
            return false;
        }
    }

    private static string? FindLoadedNativePath(string moduleName)
    {
        try
        {
            return Process.GetCurrentProcess().Modules
                .Cast<ProcessModule>()
                .FirstOrDefault(module => string.Equals(module.ModuleName, moduleName, StringComparison.OrdinalIgnoreCase))
                ?.FileName;
        }
        catch
        {
            return null;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }
}
