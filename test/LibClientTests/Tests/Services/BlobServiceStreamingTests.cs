using LibClient.Algorithms.Hashing;
using LibClient.Algorithms.StreamEncryption;
using LibClient.Configuration;
using LibClient.Services;
using LibClientTests.DataSources.Services;
using LibClientTests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LibClientTests.Tests.Services;

[TestClass]
public sealed class BlobServiceStreamingTests
{
    private const long ContentLength = 256L * 1024 * 1024;
    private const long MaxManagedMemory = 64L * 1024 * 1024;
    private const int BufferSize = 81920;

    private string _root = null!;
    private ServiceProvider _provider = null!;

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), $"{nameof(BlobServiceStreamingTests)}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_root);

        AppConfiguration configuration = new()
        {
            Servers = [new Server { Uri = "http://localhost/" }]
        };

        ServiceCollection services = new();
        services.AddSingleton<HttpMessageHandler>(new FileBackedBlobServerHandler(_root));
        services.AddSingleton(x => new HttpClient(x.GetRequiredService<HttpMessageHandler>(), disposeHandler: false));
        services.AddSingleton<IOptionsMonitor<AppConfiguration>>(new StaticOptionsMonitor<AppConfiguration>(configuration));
        services.AddSingleton<BouncyCastleShake256Hasher>();
        services.AddSingleton<IStreamEncryptor, Aes256SivStreamEncryptor>();
        _provider = services.BuildServiceProvider();
    }

    [TestCleanup]
    public void Cleanup()
    {
        _provider.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    [TestMethod]
    [Timeout(600_000, CooperativeCancellation = true)]
    [BlobServiceImplementationsDataSource]
    public async Task UploadAndDownload_ShouldNotMaterialiseStream(Type implementation)
    {
        IBlobService service = (IBlobService)ActivatorUtilities.CreateInstance(_provider, implementation);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        using ManagedMemoryPeakTracker tracker = new();

        await using GeneratedStream upload = new(ContentLength);
        byte[] token = await service.UploadAsync(upload);
        await using Stream? download = await service.DownloadAsync(token);
        Assert.IsNotNull(download);
        long read = await AssertMatchesGeneratedContentAsync(download);

        Assert.AreEqual(ContentLength, read);
        Assert.IsLessThan(MaxManagedMemory, tracker.Peak);
    }

    private static async Task<long> AssertMatchesGeneratedContentAsync(Stream actual)
    {
        await using GeneratedStream expected = new(ContentLength);
        byte[] actualBuffer = new byte[BufferSize];
        byte[] expectedBuffer = new byte[BufferSize];
        long total = 0;
        int count;

        while ((count = await actual.ReadAtLeastAsync(actualBuffer, BufferSize, throwOnEndOfStream: false)) > 0)
        {
            await expected.ReadExactlyAsync(expectedBuffer.AsMemory(0, count));
            Assert.IsTrue(actualBuffer.AsSpan(0, count).SequenceEqual(expectedBuffer.AsSpan(0, count)), $"Content differs near offset {total}.");
            total += count;
        }

        return total;
    }
}
