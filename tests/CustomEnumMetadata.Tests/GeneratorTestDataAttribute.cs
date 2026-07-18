using System.Reflection;

namespace Dahonoss.CustomEnumMetadata.Tests;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public class GeneratorTestDataAttribute(string dataId) : Attribute, ITestDataSource
{
    public string DataId { get; set; } = dataId;

    public IEnumerable<object?[]> GetData(MethodInfo methodInfo)
    {
        var (input, output) = GetData(DataId);

        yield return [DataId, input, output];
    }

    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data)
    {
        return $"Emits Correct Code for Scenario '{DataId}'";
    }

    public static (string Input, string? Output) GetData(string dataId)
    {
        var basePath = Path.Combine(".", "Data", dataId);

        var input = File.ReadAllText(Path.Combine(basePath, "Input.cs"));
        var outputFilename = Path.Combine(basePath, "Output.cs");
        string? output = null;
        if (File.Exists(outputFilename))
        {
            output = File
                .ReadAllText(Path.Combine(basePath, "Output.cs"))
                .Replace("{{GeneratorName}}", CustomEnumMetadataGenerator.GeneratorName)
                .Replace("{{GeneratorVersion}}", CustomEnumMetadataGenerator.GeneratorVersion);
        }
        return (input, output);
    }
}
