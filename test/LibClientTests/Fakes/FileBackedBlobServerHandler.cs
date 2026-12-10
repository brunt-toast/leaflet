using System.Net;
using System.Web;

namespace LibClientTests.Fakes;

internal sealed class FileBackedBlobServerHandler : HttpMessageHandler
{
    private readonly string _root;

    public FileBackedBlobServerHandler(string root)
    {
        _root = root;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string hash = HttpUtility.ParseQueryString(request.RequestUri!.Query)["hash"]!;
        string path = Path.Combine(_root, Convert.ToHexStringLower(Convert.FromBase64String(hash)));

        if (request.Method == HttpMethod.Post)
        {
            await using FileStream file = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await request.Content!.CopyToAsync(file, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Created);
        }

        if (!File.Exists(path))
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        FileStream download = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(download) };
    }
}
