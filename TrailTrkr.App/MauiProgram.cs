using Microsoft.Extensions.Logging;
using TrailTrkr.App.Controllers;
using TrailTrkr.App.Services;
using TrailTrkr.Shared.Api;

namespace TrailTrkr.App
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();

            builder.Services.AddSingleton(_ =>
            {
                var http = new HttpClient
                {
                    Timeout = TimeSpan.FromSeconds(15)
                };
                var client = new TrailApiClient(http);
                var settings = new ApiServerSettings(client);
                settings.ApplySavedUrl();
                return client;
            });

            builder.Services.AddSingleton<ApiServerSettings>();
            builder.Services.AddSingleton<IAuthService, ApiAuthService>();
            builder.Services.AddSingleton<ITrailService, ApiTrailService>();
            builder.Services.AddSingleton<ILocationService, MauiLocationService>();
            builder.Services.AddSingleton<IMediaBlobStore, ApiMediaBlobStore>();
            builder.Services.AddSingleton<IReportRepository, ApiReportRepository>();
            builder.Services.AddSingleton<ICustomTrailStore, ApiCustomTrailStore>();
            builder.Services.AddSingleton<CustomTrailsController>();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
