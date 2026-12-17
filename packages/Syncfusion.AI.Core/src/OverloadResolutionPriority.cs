#if !NET9_0_OR_GREATER
namespace System.Runtime.CompilerServices;

// net8.0 does not define this attribute; the C# 13 compiler honors a copy declared in the project.
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
internal sealed class OverloadResolutionPriorityAttribute(int priority) : Attribute
{
    public int Priority { get; } = priority;
}
#endif
