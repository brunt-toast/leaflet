using System.Reflection;
using System.Text;

namespace LibClientTests.DataSources.Algorithms;

[AttributeUsage(AttributeTargets.Method)]
public sealed class Shake256VectorsDataSourceAttribute : Attribute, ITestDataSource
{
    private const string EmptyDigest = "46b9dd2b0ba88d13233b3feb743eeb243fcd52ea62b81b82b50c27646ed5762fd75dc4ddd8c0f200cb05019d67b592f6fc821c49479ab48640292eacb3b7c4be";
    private const string AbcDigest = "483366601360a8771c6863080cc4114d8db44530f8f1e1ee4f94ea37e78b5739d5a15bef186a5386c75744c0527e1faa9f8726e462a12a4feb06bd8801e751e4";

    public IEnumerable<object?[]> GetData(MethodInfo methodInfo)
    {
        yield return [Array.Empty<byte>(), EmptyDigest];
        yield return [Encoding.ASCII.GetBytes("abc"), AbcDigest];
    }

    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data)
    {
        return data is null ? null : $"{methodInfo.Name} ({((byte[])data[0]!).Length} bytes)";
    }
}
