using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// R9.2: the description a provider that has no field for tool examples gets.
/// </summary>
internal static class ToolDescriptions
{
    /// <summary>
    /// The description with the tool's examples appended: a blank line, <c>Input examples:</c> and
    /// one compact JSON line per example.
    /// </summary>
    internal static string Describe(ToolDeclaration tool)
    {
        if (tool.InputExamples is not { Count: > 0 } examples) return tool.Description;
        var text = new StringBuilder(tool.Description).Append("\n\nInput examples:");
        foreach (var example in examples) text.Append('\n').Append(JsonSerializer.Serialize(example));
        return text.ToString();
    }
}
