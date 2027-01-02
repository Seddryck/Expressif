using System.Reflection;
using System.Text.Json.Serialization;

namespace Expressif.Functions;

/// <summary>Describes how an implementation consumes a collection during evaluation.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ArrayEvaluationBehavior>))]
public enum ArrayEvaluationBehavior
{
    /// <summary>Produces items on demand without retaining a window of input elements.</summary>
    Streaming,

    /// <summary>Retains a window, membership set or lookup to produce results without collecting the entire output.</summary>
    Buffering,

    /// <summary>Consumes elements to produce a terminal result.</summary>
    Reducing,

    /// <summary>Builds the full input or result before making output elements available.</summary>
    Materializing,
}

/// <summary>Declares the collection consumption strategy of a function implementation.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public sealed class ArrayEvaluationAttribute(ArrayEvaluationBehavior behavior) : Attribute
{
    public ArrayEvaluationBehavior Behavior { get; } = Enum.IsDefined(behavior)
        ? behavior
        : throw new ArgumentOutOfRangeException(nameof(behavior));

    internal static ArrayEvaluationBehavior? For(Type implementation)
        => implementation.GetCustomAttribute<ArrayEvaluationAttribute>()?.Behavior;
}
