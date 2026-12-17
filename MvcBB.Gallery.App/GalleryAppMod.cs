using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MvcBB.ModKit;
using MvcBB.Shared.Services;

namespace MvcBB.Gallery.App
{
    public class GalleryAppMod : IAppMod
    {
        public string Id => "gallery";
        public string Name => "Gallery";

        public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
        {
            var apiBaseUrl = configuration["Api:BaseUrl"]
                ?? throw new InvalidOperationException("Api:BaseUrl is not configured");

            var apiUri = new Uri(apiBaseUrl);

            var httpClient = services.AddHttpClient("GalleryApi", client =>
            {
                client.BaseAddress = apiUri;
                client.DefaultRequestHeaders.Add("Accept", "application/json");
            });

            // Opt-in (the Api:UseLoopback / Api:LoopbackAddress settings the forum
            // itself uses): reach a same-server API over loopback.
            if (configuration.GetValue<bool>("Api:UseLoopback"))
            {
                httpClient.ConfigurePrimaryHttpMessageHandler(sp =>
                {
                    var handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) };
                    LoopbackConnector.Apply(handler, apiUri, configuration["Api:LoopbackAddress"],
                        sp.GetRequiredService<ILoggerFactory>().CreateLogger("MvcBB.Gallery.ApiLoopback"));
                    return handler;
                });
            }

            services.AddScoped<IGalleryService, GalleryService>();
            services.AddScoped<IGalleryImageStorage, GalleryImageStorageService>();
            services.AddSingleton<GalleryUploadRateLimiter>();
            services.AddHostedService<GalleryLegacyFileMover>();
        }

        public IEnumerable<ModNavItem> GetNavItems()
        {
            yield return new ModNavItem("Gallery", "Gallery", "Index", "bi-images");
        }
    }
}
