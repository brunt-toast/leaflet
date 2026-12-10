using System.Net;
using System.Web;

namespace LibClientTests.Fakes;

internal sealed class FakeBlobServerHandler : HttpMessageHandler
{
    public Dictionary<string, byte[]> Blobs { get; } = [];
    public HttpStatusCode? ForcedStatusCode { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (ForcedStatusCode is HttpStatusCode forced)
        {
            return new HttpResponseMessage(forced);
        }

        string hash = HttpUtility.ParseQueryString(request.RequestUri!.Query)["hash"]!;

        if (request.Method == HttpMethod.Post)
        {
            if (Blobs.ContainsKey(hash))
            {
                return new HttpResponseMessage(HttpStatusCode.OK);
            }

            Blobs[hash] = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Created);
        }

        return Blobs.TryGetValue(hash, out byte[]? blob)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(blob) }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
    }
}
