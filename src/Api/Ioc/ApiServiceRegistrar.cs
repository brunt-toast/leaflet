using Api.Configuration;
using Api.Database;
using Api.Services;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Api.Ioc;

internal static class ApiServiceRegistrar
{
    public static void RegisterServices(IHostApplicationBuilder builder)
    {
        builder.Services.AddControllers();
        builder.Services.AddSingleton<IMessenger, StrongReferenceMessenger>();
        builder.Services.AddOpenApi();

        builder.Services.AddDbContext<ApiContext>(options =>
        {
            options.UseSqlite(builder.Configuration.GetConnectionString(nameof(ApiContext)));
        });

        builder.Services.Configure<FileBlobStorageOptions>(builder.Configuration.GetSection(FileBlobStorageOptions.ConfigurationSectionName));
        builder.Services.AddSingleton<IBlobStorageService, FileBlobStorageService>();
    }
}
