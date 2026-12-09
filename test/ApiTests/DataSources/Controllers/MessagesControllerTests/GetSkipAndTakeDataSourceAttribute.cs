using System.Reflection;

namespace ApiTests.DataSources.Controllers.MessagesControllerTests;

[AttributeUsage(AttributeTargets.Method)]
public sealed class GetSkipAndTakeDataSourceAttribute : Attribute, ITestDataSource
{
    public IEnumerable<object?[]> GetData(MethodInfo methodInfo)
    {
        yield return [0, 2, new[] { 5, 4 }];
        yield return [2, 2, new[] { 3, 2 }];
        yield return [4, 2, new[] { 1 }];
        yield return [5, 2, Array.Empty<int>()];
    }

    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data)
    {
        return data is null ? null : $"{methodInfo.Name} (skip: {data[0]}, take: {data[1]})";
    }
}
