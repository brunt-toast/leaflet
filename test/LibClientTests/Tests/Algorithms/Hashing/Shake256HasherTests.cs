using LibClient.Algorithms.Hashing;
using LibClientTests.DataSources.Algorithms;

namespace LibClientTests.Tests.Algorithms.Hashing;

[TestClass]
public sealed class Shake256HasherTests
{
    [TestMethod]
    [Shake256VectorsDataSource]
    public async Task HashAsync_ShouldMatchKnownVector(byte[] input, string expectedHex)
    {
        BouncyCastleShake256Hasher hasher = new();
        using MemoryStream stream = new(input);

        byte[] result = await hasher.HashAsync(stream);

        Assert.AreEqual(expectedHex, Convert.ToHexStringLower(result));
    }
}
