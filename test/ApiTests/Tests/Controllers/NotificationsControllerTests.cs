using System.IO.Pipelines;
using System.Text.Json;
using Api.Controllers;
using Api.Database;
using Api.Ioc;
using Core.Dto;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ApiTests.Tests.Controllers;

[TestClass]
public sealed class NotificationsControllerTests
{
    [TestMethod]
    public async Task Post_DeliversOncePerMatchingSubscriber_AcrossDisconnectAndReconnect()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration["ConnectionStrings:ApiContext"] = "DataSource=:memory:";
        ApiServiceRegistrar.RegisterServices(builder);
        using var host = builder.Build();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        var sender = ActivatorUtilities.CreateInstance<MessagesController>(scope.ServiceProvider);

        await using var first = new Subscription(host.Services, [1]);
        await using var second = new Subscription(host.Services, [1]);
        await using var other = new Subscription(host.Services, [2]);
        var a = new MessageDto { Id = Guid.NewGuid(), Channel = [1] };
        var b = new MessageDto { Id = Guid.NewGuid(), Channel = [2] };
        var c = new MessageDto { Id = Guid.NewGuid(), Channel = [1] };

        await sender.Post(a);
        await sender.Post(b);
        Assert.AreEqual(a.Id, await first.ReadIdAsync());
        Assert.AreEqual(a.Id, await second.ReadIdAsync());
        Assert.AreEqual(b.Id, await other.ReadIdAsync());

        await first.DisconnectAsync();
        await using var replacement = new Subscription(host.Services, [1]);
        await sender.Post(c);
        Assert.AreEqual(c.Id, await second.ReadIdAsync());
        Assert.AreEqual(c.Id, await replacement.ReadIdAsync());
    }

    private sealed class Subscription : IAsyncDisposable
    {
        private readonly CancellationTokenSource _abort = new();
        private readonly Pipe _pipe = new();
        private readonly StreamReader _reader;
        private readonly Task _running;

        public Subscription(IServiceProvider services, byte[] channel)
        {
            var controller = ActivatorUtilities.CreateInstance<NotificationsController>(services);
            var context = new DefaultHttpContext { RequestAborted = _abort.Token };
            context.Response.Body = _pipe.Writer.AsStream();
            controller.ControllerContext.HttpContext = context;
            _reader = new StreamReader(_pipe.Reader.AsStream());
            _running = controller.Subscribe(Convert.ToBase64String(channel));
        }

        public async Task<Guid> ReadIdAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            while (await _reader.ReadLineAsync(timeout.Token) is { } line)
            {
                if (line.StartsWith("data: ", StringComparison.Ordinal))
                {
                    Assert.AreEqual(string.Empty, await _reader.ReadLineAsync(timeout.Token));
                    return JsonSerializer.Deserialize<MessageDto>(line[6..])!.Id;
                }
            }

            throw new EndOfStreamException();
        }

        public async Task DisconnectAsync()
        {
            await _abort.CancelAsync();
            await _running.WaitAsync(TimeSpan.FromSeconds(5));
        }

        public async ValueTask DisposeAsync()
        {
            await DisconnectAsync();
            await _pipe.Writer.CompleteAsync();
            _reader.Dispose();
            _abort.Dispose();
        }
    }
}
