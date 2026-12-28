namespace SilverMoon.Application.Tools;

/// <summary>Marks a public method the assistant may call, under this name. Its [Description] tells the model what it does.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AgentToolAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
