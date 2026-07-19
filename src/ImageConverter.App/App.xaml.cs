using System.IO;
using System.Windows;
using ImageConverter.App.Services;
using ImageConverter.App.ViewModels;
using ImageConverter.Core.Interfaces;
using ImageConverter.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace ImageConverter.App;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = Host.CreateDefaultBuilder()
            .UseContentRoot(AppContext.BaseDirectory)
            .ConfigureAppConfiguration(static (context, configuration) =>
            {
                configuration.Sources.Clear();
                configuration.SetBasePath(context.HostingEnvironment.ContentRootPath);
                configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            })
            .UseSerilog(static (context, _, loggerConfiguration) =>
            {
                var portable = File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.mode"));
                var logsDirectory = portable
                    ? Path.Combine(AppContext.BaseDirectory, "Data", "Logs")
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ImageConverter", "Logs");

                Directory.CreateDirectory(logsDirectory);

                loggerConfiguration
                    .MinimumLevel.Information()
                    .WriteTo.File(
                        Path.Combine(logsDirectory, "app-.log"),
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 7);
            })
            .ConfigureServices(static services =>
            {
                services.AddImageConverterInfrastructure();
                services.AddSingleton<IFileDialogService, FileDialogService>();
                services.AddSingleton<MainWindowViewModel>();
                services.AddSingleton<MainWindow>(static provider =>
                {
                    var window = new MainWindow
                    {
                        DataContext = provider.GetRequiredService<MainWindowViewModel>()
                    };

                    return window;
                });
            })
            .Build();

        await _host.StartAsync();

        var logger = _host.Services.GetRequiredService<ILogger<App>>();
        logger.LogInformation("Application starting.");

        var settingsService = _host.Services.GetRequiredService<ISettingsService>();
        var mainWindowViewModel = _host.Services.GetRequiredService<MainWindowViewModel>();
        await mainWindowViewModel.InitializeAsync(await settingsService.LoadAsync(CancellationToken.None), CancellationToken.None);

        var window = _host.Services.GetRequiredService<MainWindow>();
        window.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
