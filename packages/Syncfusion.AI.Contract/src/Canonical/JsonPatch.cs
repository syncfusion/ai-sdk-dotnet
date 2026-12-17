using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Applies RFC 6902 JSON Patch operations to a JSON document.
    /// </summary>
    /// <remarks>
    /// Paths that contain <c>__proto__</c>, <c>constructor</c> or <c>prototype</c> are rejected.
    /// </remarks>
    /// <seealso cref="JsonPatchOperation"/>
    public static class JsonPatch
    {
        private static readonly HashSet<string> ForbiddenSegments = new(StringComparer.Ordinal)
        {
            "__proto__",
            "constructor",
            "prototype",
        };

        /// <summary>
        /// Applies a list of patch operations to a JSON document and returns the result.
        /// </summary>
        /// <param name="document">
        /// The document to patch. It is not modified. <c>null</c> starts from an empty object.
        /// </param>
        /// <param name="operations">
        /// The operations to apply, in order.
        /// </param>
        /// <returns>
        /// A new document with all operations applied.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="operations"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="FormatException">
        /// A pointer or operation is malformed, or <c>move</c> has no <c>from</c>.
        /// </exception>
        /// <exception cref="KeyNotFoundException">
        /// A <c>remove</c> or <c>replace</c> targets a path that does not exist.
        /// </exception>
        /// <example>
        /// <code>
        /// var doc = JsonNode.Parse("{\"name\":\"a\"}");
        /// var patched = JsonPatch.Apply(doc,
        ///     [new JsonPatchOperation("replace", "/name", Value: JsonValue.Create("b"))]);
        /// </code>
        /// </example>
        /// <seealso cref="JsonPatch"/>
        /// <seealso cref="JsonPatchOperation"/>
        public static JsonNode? Apply(JsonNode? document, IEnumerable<JsonPatchOperation> operations)
        {
            ArgumentNullException.ThrowIfNull(operations);
            var root = document?.DeepClone() ?? new JsonObject();
            foreach (var op in operations)
            {
                var verb = (op.Op ?? "").Trim().ToLowerInvariant();
                var segments = ParsePointer(op.Path);
                switch (verb)
                {
                    case "add":
                        root = SetAtPointer(root, segments, op.Value?.DeepClone(), insertArray: true);
                        break;
                    case "replace":
                        _ = GetAtPointer(root, segments);
                        root = SetAtPointer(root, segments, op.Value?.DeepClone(), insertArray: false);
                        break;
                    case "remove":
                        root = RemoveAtPointer(root, segments);
                        break;
                    case "move":
                        root = ApplyMove(root, segments, op);
                        break;
                    case "copy":
                        root = ApplyCopy(root, segments, op);
                        break;
                    case "test":
                        ApplyTest(root, segments, op);
                        break;
                    default:
                        throw new FormatException($"Unsupported RFC 6902 operation '{op.Op}'.");
                }
            }
            return root;
        }

        private static JsonNode? ApplyMove(JsonNode? root, string[] segments, JsonPatchOperation op)
        {
            var fromSegs = ParsePointer(op.From ?? throw new FormatException("RFC 6902 'move' requires 'from'."));
            var val = GetAtPointer(root, fromSegs)?.DeepClone();
            root = RemoveAtPointer(root, fromSegs);
            return SetAtPointer(root, segments, val, insertArray: true);
        }

        private static JsonNode? ApplyCopy(JsonNode? root, string[] segments, JsonPatchOperation op)
        {
            var fromSegs = ParsePointer(op.From ?? throw new FormatException("RFC 6902 'copy' requires 'from'."));
            var val = GetAtPointer(root, fromSegs)?.DeepClone();
            return SetAtPointer(root, segments, val, insertArray: true);
        }

        private static void ApplyTest(JsonNode? root, string[] segments, JsonPatchOperation op)
        {
            var actual = GetAtPointer(root, segments);
            var actualCanon = JsonCanonicalizer.Canonicalize(actual is null ? null : JsonSerializer.Deserialize<JsonElement>(actual.ToJsonString()));
            var expectedCanon = JsonCanonicalizer.Canonicalize(op.Value is null ? null : JsonSerializer.Deserialize<JsonElement>(op.Value.ToJsonString()));
            if (!string.Equals(actualCanon, expectedCanon, StringComparison.Ordinal))
                throw new InvalidOperationException($"RFC 6902 'test' failed at '{op.Path}': expected {expectedCanon}, got {actualCanon}.");
        }

        private static string[] ParsePointer(string pointer)
        {
            if (string.IsNullOrEmpty(pointer)) return [];
            if (!pointer.StartsWith('/'))
                throw new FormatException($"Invalid JSON Pointer '{pointer}': must start with '/'.");
            var parts = pointer[1..].Split('/')
                .Select(s => s.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal))
                .ToArray();
            if (parts.Any(ForbiddenSegments.Contains))
                throw new InvalidOperationException($"Forbidden JSON Pointer segment in '{pointer}'.");
            return parts;
        }

        private static JsonNode? GetAtPointer(JsonNode? root, string[] segments)
        {
            var cur = root;
            foreach (var seg in segments)
            {
                if (cur is JsonObject obj)
                {
                    if (!obj.TryGetPropertyValue(seg, out cur))
                        throw new KeyNotFoundException($"JSON Pointer segment '{seg}' not found.");
                }
                else if (cur is JsonArray arr)
                {
                    if (!int.TryParse(seg, out var idx) || idx < 0 || idx >= arr.Count)
                        throw new IndexOutOfRangeException($"JSON Pointer array index '{seg}' out of bounds.");
                    cur = arr[idx];
                }
                else
                {
                    throw new InvalidOperationException($"Cannot traverse segment '{seg}' on scalar node.");
                }
            }
            return cur;
        }

        private static JsonNode? SetAtPointer(JsonNode? root, string[] segments, JsonNode? value, bool insertArray)
        {
            if (segments.Length == 0) return value;
            var parent = GetAtPointer(root, segments[..^1]);
            var last = segments[^1];
            if (parent is JsonObject obj)
            {
                obj[last] = value;
            }
            else if (parent is JsonArray arr)
            {
                if (last == "-")
                {
                    arr.Add(value);
                }
                else if (int.TryParse(last, out var idx) && idx >= 0 && idx <= (insertArray ? arr.Count : arr.Count - 1))
                {
                    if (insertArray) arr.Insert(idx, value);
                    else arr[idx] = value;
                }
                else
                {
                    throw new IndexOutOfRangeException($"Invalid array index '{last}' in JSON Patch.");
                }
            }
            else
            {
                throw new InvalidOperationException($"Target parent for '{last}' is not an object or array.");
            }
            return root;
        }

        private static JsonNode? RemoveAtPointer(JsonNode? root, string[] segments)
        {
            if (segments.Length == 0)
                throw new InvalidOperationException("Cannot remove root document.");
            var parent = GetAtPointer(root, segments[..^1]);
            var last = segments[^1];
            if (parent is JsonObject obj)
            {
                if (!obj.Remove(last))
                    throw new KeyNotFoundException($"JSON Pointer property '{last}' does not exist.");
            }
            else if (parent is JsonArray arr && int.TryParse(last, out var idx) && idx >= 0 && idx < arr.Count)
            {
                arr.RemoveAt(idx);
            }
            else
            {
                throw new KeyNotFoundException($"Cannot remove '{last}'.");
            }
            return root;
        }
    }
}
