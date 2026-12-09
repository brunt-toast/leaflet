using LibClient.Ioc;
using Microsoft.Extensions.Hosting;

namespace LibClient;

internal class Program
{
    public static void Main(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        LibClientServiceRegistrar.RegisterServices(builder);

        using IHost host = builder.Build();

        Console.WriteLine("Hello, World!");
    }
}
