using System.Reflection;
using LibClient.Services;

namespace LibClientTests.DataSources.Services;

[AttributeUsage(AttributeTargets.Method)]
public sealed class BlobServiceImplementationsDataSourceAttribute : Attribute, ITestDataSource
{
    public IEnumerable<object?[]> GetData(MethodInfo methodInfo)
    {
        return typeof(IBlobService).Assembly
            .GetTypes()
            .Where(x => x is { IsClass: true, IsAbstract: false } && typeof(IBlobService).IsAssignableFrom(x))
            .Select(x => new object?[] { x });
    }

    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data)
    {
        return data is null ? null : $"{methodInfo.Name} ({((Type)data[0]!).Name})";
    }
}
