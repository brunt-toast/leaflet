using System.Reflection;

namespace ApiTests.DataSources.Controllers.BlobsControllerTests;

[AttributeUsage(AttributeTargets.Method)]
public sealed class InvalidHashDataSourceAttribute : Attribute, ITestDataSource
{
    public IEnumerable<object?[]> GetData(MethodInfo methodInfo)
    {
        yield return ["not base64!"];
        yield return [string.Empty];
        yield return [Convert.ToBase64String(new byte[63])];
        yield return [Convert.ToBase64String(new byte[65])];
    }

    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data)
    {
        return data is null ? null : $"{methodInfo.Name} ({data[0]})";
    }
}
