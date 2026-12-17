using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// Maps a <see cref="ToolChoice"/> to the body fragment of each provider kind.
/// </summary>
internal static class ToolChoiceMapper
{
    internal static ToolChoiceMapping Map(string kind, ToolChoice choice)
    {
        var name = choice.ToolName;
        switch (kind)
        {
            case "openai" or "azure" or "foundry-local":
                return new(choice.Kind switch
                {
                    ToolChoiceKind.None => new JsonObject { ["tool_choice"] = "none" },
                    ToolChoiceKind.Required => new JsonObject { ["tool_choice"] = "required" },
                    ToolChoiceKind.Tool => new JsonObject { ["tool_choice"] = new JsonObject { ["type"] = "function", ["function"] = new JsonObject { ["name"] = name } } },
                    _ => new JsonObject { ["tool_choice"] = "auto" },
                });
            case "anthropic":
                return new(new JsonObject
                {
                    ["tool_choice"] = choice.Kind switch
                    {
                        ToolChoiceKind.None => new JsonObject { ["type"] = "none" },
                        ToolChoiceKind.Required => new JsonObject { ["type"] = "any" },
                        ToolChoiceKind.Tool => new JsonObject { ["type"] = "tool", ["name"] = name },
                        _ => new JsonObject { ["type"] = "auto" },
                    },
                });
            case "gemini":
                {
                    var config = new JsonObject
                    {
                        ["mode"] = choice.Kind switch { ToolChoiceKind.None => "NONE", ToolChoiceKind.Auto => "AUTO", _ => "ANY" },
                    };
                    if (choice.Kind == ToolChoiceKind.Tool) config["allowedFunctionNames"] = new JsonArray(name);
                    return new(new JsonObject { ["toolConfig"] = new JsonObject { ["functionCallingConfig"] = config } });
                }
            case "bedrock":
                if (choice.Kind == ToolChoiceKind.None) return new(OmitTools: true);
                return new(new JsonObject
                {
                    ["toolConfig"] = new JsonObject
                    {
                        ["toolChoice"] = choice.Kind switch
                        {
                            ToolChoiceKind.Required => new JsonObject { ["any"] = new JsonObject() },
                            ToolChoiceKind.Tool => new JsonObject { ["tool"] = new JsonObject { ["name"] = name } },
                            _ => new JsonObject { ["auto"] = new JsonObject() },
                        },
                    },
                });
            case "ollama":
                return choice.Kind switch
                {
                    ToolChoiceKind.None => new(OmitTools: true),
                    ToolChoiceKind.Required or ToolChoiceKind.Tool => new(Unsupported: true),
                    _ => new(),
                };
            default:
                return new(Unsupported: true);
        }
    }
}
