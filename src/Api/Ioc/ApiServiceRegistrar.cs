using Api.Database;
using Microsoft.EntityFrameworkCore;

namespace Api.Ioc;

internal static class ApiServiceRegistrar
{
    public static void RegisterServices(IHostApplicationBuilder builder)
    {
        builder.Services.AddControllers();
        builder.Services.AddOpenApi();

        builder.Services.AddDbContext<ApiContext>(options =>
        {
            options.UseSqlite(builder.Configuration.GetConnectionString(nameof(ApiContext)));
        });
    }
}
