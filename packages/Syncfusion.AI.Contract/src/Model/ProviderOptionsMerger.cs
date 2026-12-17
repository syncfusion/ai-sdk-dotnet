using System.Text.Json.Nodes;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Deep-merges per-provider options into a request body. Objects merge; arrays and scalars
    /// replace.
    /// </summary>
    /// <seealso cref="ReasoningStreamScope"/>
    public static class ProviderOptionsMerger
    {
        private static readonly string[] ForbiddenKeys = { "__proto__", "constructor", "prototype" };

        private static readonly Dictionary<string, string> Replacements = new()
        {
            ["tools"] = "tools registered on the runner",
            ["tool_choice"] = "ToolChoice",
            ["toolConfig"] = "ToolChoice",
            ["stream"] = "the streaming API",
            ["stream_options"] = "the streaming API",
            ["model"] = "the provider descriptor's model",
            ["messages"] = "the run input",
            ["contents"] = "the run input",
            ["system"] = "instructions",
            ["systemInstruction"] = "instructions",
        };

        /// <summary>
        /// Merges the options for one provider kind into a copy of <paramref name="body"/>.
        /// </summary>
        /// <param name="kind">
        /// The provider kind, such as <c>openai</c>.
        /// </param>
        /// <param name="body">
        /// The request body the SDK built. It is not changed.
        /// </param>
        /// <param name="options">
        /// Options keyed by provider kind, or <c>null</c>.
        /// </param>
        /// <param name="reservedKeys">
        /// Top-level keys the SDK owns.
        /// </param>
        /// <param name="aliases">
        /// Other kinds read first, so the provider's own key wins. Defaults to <c>null</c>.
        /// </param>
        /// <returns>
        /// A new merged body.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// A reserved or prototype key is present.
        /// </exception>
        /// <seealso cref="ProviderOptionsMerger"/>
        public static JsonObject Merge(string kind, JsonObject body, IReadOnlyDictionary<string, JsonObject>? options,
            IReadOnlyCollection<string> reservedKeys, IReadOnlyCollection<string>? aliases = null)
        {
            ArgumentNullException.ThrowIfNull(body);
            var result = (JsonObject)body.DeepClone();
            if (options is null) return result;
            var sources = new List<string>(aliases ?? Array.Empty<string>()) { kind };
            foreach (var source in sources)
            {
                if (!options.TryGetValue(source, out var fragment) || fragment is null) continue;
                AssertSafe(fragment, source);
                foreach (var pair in fragment)
                {
                    if (reservedKeys.Contains(pair.Key))
                    {
                        var use = Replacements.TryGetValue(pair.Key, out var r) ? $"; use {r} instead." : ".";
                        throw new ArgumentException($"providerOptions.{source}.{pair.Key} is reserved by the SDK{use}");
                    }
                }
                DeepMerge(result, fragment);
            }
            return result;
        }

        /// <summary>
        /// Deepest nesting <c>ProviderOptions</c> for one kind may have. The merge recurses, so
        /// this bounds the stack.
        /// </summary>
        /// <seealso cref="ProviderOptionsMerger"/>
        public const int MaxDepth = 32;

        private static void AssertSafe(JsonNode? node, string kind, int depth = 0)
        {
            if (depth > MaxDepth)
                throw new ArgumentException($"providerOptions.{kind} is nested deeper than {MaxDepth} levels.");
            if (node is JsonArray array)
            {
                foreach (var item in array) AssertSafe(item, kind, depth + 1);
            }
            else if (node is JsonObject obj)
            {
                foreach (var pair in obj)
                {
                    if (Array.IndexOf(ForbiddenKeys, pair.Key) >= 0)
                        throw new ArgumentException($"providerOptions.{kind} must not contain the key \"{pair.Key}\".");
                    AssertSafe(pair.Value, kind, depth + 1);
                }
            }
        }

        private static void DeepMerge(JsonObject target, JsonObject source)
        {
            foreach (var pair in source)
            {
                if (pair.Value is JsonObject incoming && target[pair.Key] is JsonObject existing)
                    DeepMerge(existing, incoming);
                else
                    target[pair.Key] = pair.Value?.DeepClone();
            }
        }
    }
}
