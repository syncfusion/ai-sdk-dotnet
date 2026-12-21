using System.Text;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Core;

internal sealed record TolerantSnapshot(JsonNode? Value, List<string> CompletePaths);
