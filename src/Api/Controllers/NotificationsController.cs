using System.Text.Json;
using System.Threading.Channels;
using Api.Messages;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class NotificationsController : ControllerBase
{
    private readonly IMessenger _messenger;

    public NotificationsController(IMessenger messenger)
    {
        _messenger = messenger;
    }

    [HttpGet("subscribe")]
    public async Task Subscribe([FromQuery] string channelId)
    {
        CancellationToken aborted = HttpContext.RequestAborted;
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";

        var queue = Channel.CreateBounded<MessagePostedMessage>(new BoundedChannelOptions(128)
        {
            SingleReader = true
        });
        _messenger.Register<MessagePostedMessage, string>(queue, channelId, static (recipient, message) =>
        {
            var subscription = (Channel<MessagePostedMessage>)recipient;
            if (!subscription.Writer.TryWrite(message))
            {
                // Let a slow subscriber drain and reconnect without blocking posts.
                subscription.Writer.TryComplete();
            }
        });

        try
        {
            await WriteEventAsync(": heartbeat", aborted);
            while (!aborted.IsCancellationRequested)
            {
                using var idle = CancellationTokenSource.CreateLinkedTokenSource(aborted);
                idle.CancelAfter(TimeSpan.FromSeconds(15));
                try
                {
                    if (!await queue.Reader.WaitToReadAsync(idle.Token))
                    {
                        break;
                    }
                }
                catch (OperationCanceledException) when (!aborted.IsCancellationRequested)
                {
                    await WriteEventAsync(": heartbeat", aborted);
                    continue;
                }

                if (queue.Reader.TryRead(out var message))
                {
                    await WriteEventAsync($"data: {JsonSerializer.Serialize(message.Dto)}", aborted);
                }
            }
        }
        catch (OperationCanceledException) when (aborted.IsCancellationRequested)
        {
            // Client disconnected.
        }
        finally
        {
            _messenger.UnregisterAll(queue);
        }
    }

    private async Task WriteEventAsync(string line, CancellationToken cancellationToken)
    {
        await Response.WriteAsync(line + "\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
