using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

#if !NET9_0_OR_GREATER
namespace System.Text.Json.Serialization
{
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    internal sealed class JsonStringEnumMemberNameAttribute(string name) : Attribute
    {
        public string Name { get; } = name;
    }
}
#endif
