using ImageConverter.Core.Interfaces;
using ImageConverter.Infrastructure.Configuration;
using ImageConverter.Infrastructure.FileSystem;
using ImageConverter.Infrastructure.Imaging;
using ImageConverter.Infrastructure.History;
using ImageConverter.Infrastructure.Queue;
using Microsoft.Extensions.DependencyInjection;

namespace ImageConverter.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddImageConverterInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IApplicationPaths, ApplicationPaths>();
        services.AddSingleton<IFileFormatDetector, FileSignatureFormatDetector>();
        services.AddSingleton<IImageCodecCapabilityService, NetVipsImageCodecCapabilityService>();
        services.AddSingleton<LibRawBackend>();
        services.AddSingleton<IRawCapabilityService>(p => p.GetRequiredService<LibRawBackend>());
        services.AddSingleton<IRawImageInspector>(p => p.GetRequiredService<LibRawBackend>());
        services.AddSingleton<IRawImageProcessor>(p => p.GetRequiredService<LibRawBackend>());
        services.AddSingleton<IImageInspector, NetVipsImageInspector>();
        services.AddSingleton<IThumbnailService, PlaceholderThumbnailService>();
        services.AddSingleton<ISettingsService, JsonSettingsService>();
        services.AddSingleton<IPresetStore, JsonPresetStore>();
        services.AddSingleton<IConversionHistoryStore, SqliteConversionHistoryStore>();
        services.AddSingleton<IComparisonPreviewService, NetVipsComparisonPreviewService>();
        services.AddSingleton<IProcessingQueueManager, InMemoryProcessingQueueManager>();
        services.AddSingleton<ISafeFileReplacementService, SafeFileReplacementService>();
        services.AddSingleton<IImageConversionService, NetVipsImageConversionService>();
        services.AddSingleton<IFileImportService, FileImportService>();

        return services;
    }
}
