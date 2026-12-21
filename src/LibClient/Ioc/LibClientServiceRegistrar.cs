using LibClient.Algorithms.Hashing;
using LibClient.Algorithms.StreamEncryption;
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

        builder.Services.AddSingleton<IStreamEncryptor, Aes256SivStreamEncryptor>();
        builder.Services.AddSingleton<BouncyCastleShake256Hasher>();
        builder.Services.AddSingleton<INotificationService, NotificationService>();

        builder.Services.AddHttpClient<IMessageService, MessageService>();
        builder.Services.AddHttpClient<IBlobService, BlobService>();
    }
}
