using LibClient.Configuration;
using LibClient.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LibClient.Ioc;

internal static class LibClientServiceRegistrar
{
    public static void RegisterServices(IHostApplicationBuilder builder)
    {
        builder.Services.Configure<AppConfiguration>(builder.Configuration.GetSection(nameof(AppConfiguration)));

        builder.Services.AddHttpClient<IMessageService, MessageService>();
    }
}
