using ImageConverter.Core.Enums;
using ImageConverter.Infrastructure.Imaging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImageConverter.Infrastructure.Tests;

public sealed class RawCapabilityTests
{
    [Fact]
    public void Packaged_backend_probe_is_structured_and_consistent()
    {
        var service = new LibRawBackend(NullLogger<LibRawBackend>.Instance);
        var capabilities = service.GetCapabilities();
        Assert.False(string.IsNullOrWhiteSpace(capabilities.BackendName));
        Assert.Equal(capabilities.For(ImageFormat.Nef).Inspection == RawCapabilityState.Available, service.CanInspect(ImageFormat.Nef));
        Assert.Equal(capabilities.For(ImageFormat.Cr2).FullDevelopment == RawCapabilityState.Available, service.CanDevelop(ImageFormat.Cr2));
        if (service.CanInspect(ImageFormat.Nef)) Assert.StartsWith(AppContext.BaseDirectory, capabilities.BackendPath!, StringComparison.OrdinalIgnoreCase);
    }
}
