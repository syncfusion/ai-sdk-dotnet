using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
#if !NET9_0_OR_GREATER
    internal sealed class ContractEnumConverterFactory : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
            (JsonConverter)Activator.CreateInstance(typeof(EnumConverter<>).MakeGenericType(typeToConvert))!;

        private sealed class EnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
        {
            private static readonly Dictionary<TEnum, string> ToName = BuildToName();
            private static readonly Dictionary<string, TEnum> FromName = BuildFromName();

            private static Dictionary<TEnum, string> BuildToName()
            {
                var map = new Dictionary<TEnum, string>();
                foreach (var field in typeof(TEnum).GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    var val = (TEnum)field.GetValue(null)!;
                    var attr = field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>();
                    map[val] = attr?.Name ?? ToKebabCaseLower(field.Name);
                }
                return map;
            }

            private static Dictionary<string, TEnum> BuildFromName()
            {
                var map = new Dictionary<string, TEnum>(StringComparer.OrdinalIgnoreCase);
                foreach (var field in typeof(TEnum).GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    var val = (TEnum)field.GetValue(null)!;
                    var attr = field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>();
                    if (attr is not null)
                        map[attr.Name] = val;
                    map[ToKebabCaseLower(field.Name)] = val;
                    map[field.Name] = val;
                }
                return map;
            }

            private static string ToKebabCaseLower(string name)
            {
                var sb = new System.Text.StringBuilder(name.Length + 4);
                for (var i = 0; i < name.Length; i++)
                {
                    var c = name[i];
                    if (char.IsUpper(c))
                    {
                        if (i > 0 && (!char.IsUpper(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]))))
                            sb.Append('-');
                        sb.Append(char.ToLowerInvariant(c));
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                return sb.ToString();
            }

            public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                var str = reader.GetString() ?? "";
                if (FromName.TryGetValue(str, out var parsed))
                    return parsed;
                throw new JsonException($"Unable to convert '{str}' to enum '{typeof(TEnum).Name}'.");
            }

            public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
                writer.WriteStringValue(ToName.TryGetValue(value, out var str) ? str : value.ToString());
        }
    }
#endif
}
