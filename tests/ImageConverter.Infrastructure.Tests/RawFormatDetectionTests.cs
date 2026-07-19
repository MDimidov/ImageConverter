using System.Text;
using ImageConverter.Core.Enums;
using ImageConverter.Infrastructure.Imaging;

namespace ImageConverter.Infrastructure.Tests;

public sealed class RawFormatDetectionTests
{
    [Fact]
    public async Task Detects_cr2_marker()
    {
        var path = Temp(".cr2", [0x49,0x49,0x2A,0x00,0x10,0,0,0,0x43,0x52,0x02,0]);
        try { Assert.Equal(ImageFormat.Cr2, (await new FileSignatureFormatDetector().DetectAsync(path, default)).Format); }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Detects_nikon_nef_without_classifying_ordinary_tiff()
    {
        var header = new byte[128]; header[0]=0x49; header[1]=0x49; header[2]=0x2A;
        Encoding.ASCII.GetBytes("NIKON CORPORATION NIKON D850").CopyTo(header, 24);
        var nef = Temp(".nef", header); var tiff = Temp(".tif", [0x49,0x49,0x2A,0,8,0,0,0]);
        try
        {
            Assert.Equal(ImageFormat.Nef, (await new FileSignatureFormatDetector().DetectAsync(nef, default)).Format);
            Assert.Equal(ImageFormat.Tiff, (await new FileSignatureFormatDetector().DetectAsync(tiff, default)).Format);
        }
        finally { File.Delete(nef); File.Delete(tiff); }
    }

    [Fact]
    public async Task Renamed_jpeg_is_not_treated_as_nef()
    {
        var path = Temp(".nef", [0xFF,0xD8,0xFF,0xE0]);
        try
        {
            var result = await new FileSignatureFormatDetector().DetectAsync(path, default);
            Assert.Equal(ImageFormat.Jpeg, result.Format);
            Assert.True(result.HasExtensionMismatch);
        }
        finally { File.Delete(path); }
    }

    private static string Temp(string extension, byte[] bytes)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + extension);
        File.WriteAllBytes(path, bytes); return path;
    }
}
