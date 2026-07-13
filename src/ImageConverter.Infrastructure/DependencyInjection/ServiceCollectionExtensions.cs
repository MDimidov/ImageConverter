using ImageConverter.Core.Interfaces;
using ImageConverter.Infrastructure.Configuration;
using ImageConverter.Infrastructure.FileSystem;
using ImageConverter.Infrastructure.Imaging;
using ImageConverter.Infrastructure.Queue;
using Microsoft.Extensions.DependencyInjection;

namespace ImageConverter.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddImageConverterInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IFileFormatDetector, FileSignatureFormatDetector>();
        services.AddSingleton<IImageInspector, NetVipsImageInspector>();
        services.AddSingleton<IThumbnailService, PlaceholderThumbnailService>();
        services.AddSingleton<ISettingsService, JsonSettingsService>();
        services.AddSingleton<IProcessingQueueManager, InMemoryProcessingQueueManager>();
        services.AddSingleton<IImageConversionService, PlaceholderImageConversionService>();
        services.AddSingleton<IFileImportService, FileImportService>();

        return services;
    }
}
