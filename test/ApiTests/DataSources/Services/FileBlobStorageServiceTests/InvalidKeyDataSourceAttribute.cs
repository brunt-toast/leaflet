using System.Reflection;

namespace ApiTests.DataSources.Services.FileBlobStorageServiceTests;

[AttributeUsage(AttributeTargets.Method)]
public sealed class InvalidKeyDataSourceAttribute : Attribute, ITestDataSource
{
    public IEnumerable<object?[]> GetData(MethodInfo methodInfo)
    {
        yield return [string.Empty];
        yield return ["../escape"];
        yield return ["a/b"];
        yield return ["a\0b"];
    }

    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data)
    {
        return data is null ? null : $"{methodInfo.Name} ({Uri.EscapeDataString((string)data[0]!)})";
    }
}
