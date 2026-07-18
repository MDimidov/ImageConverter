using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using Microsoft.Extensions.Logging;
using NetVips;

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
        var heicDecode = ProbeLoad(CreateTinyHeicProbe, diagnostics, "HEIC decode");
        var heicEncode = ProbeSave(ImageFormat.Heic, diagnostics, "HEIC encode");
        var svgRaster = ProbeLoad(CreateTinySvgProbe, diagnostics, "SVG rasterization");

        var capabilities = new ImageCodecCapabilities
        {
            CanDecodeHeic = heicDecode,
            CanEncodeHeic = heicEncode,
            CanRasterizeSvg = svgRaster,
            LibVipsVersion = version,
            Diagnostics = diagnostics
        };

        _logger.LogInformation(
            "libvips {LibVipsVersion}. Codec capabilities: HEIC decode {HeicDecode}, HEIC encode {HeicEncode}, SVG {SvgRaster}. Diagnostics: {Diagnostics}",
            version,
            heicDecode,
            heicEncode,
            svgRaster,
            string.Join("; ", diagnostics));

        return capabilities;
    }

    private bool ProbeSave(ImageFormat format, List<string> diagnostics, string name)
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

    private string CreateTinyHeicProbe()
    {
        var path = Path.Combine(Path.GetTempPath(), "ImageConverter", "CodecProbe", Guid.NewGuid().ToString("N") + ".heic");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var image = Image.Black(1, 1).NewFromImage([255.0, 255.0, 255.0]).Copy(interpretation: Enums.Interpretation.Srgb);
        image.Heifsave(path, q: 80);
        return path;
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
