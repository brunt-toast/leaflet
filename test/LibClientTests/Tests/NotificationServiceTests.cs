using LibClient.Ioc;
using LibClient.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LibClientTests.Tests;

[TestClass]
public sealed class NotificationServiceTests
{
    [TestMethod]
    public void RegisterServices_SharesNotificationServiceAcrossScopes()
    {
        var builder = Host.CreateApplicationBuilder();
        LibClientServiceRegistrar.RegisterServices(builder);
        using var host = builder.Build();
        using var scope = host.Services.CreateScope();

        Assert.AreSame(host.Services.GetRequiredService<INotificationService>(),
            scope.ServiceProvider.GetRequiredService<INotificationService>());
    }
}
