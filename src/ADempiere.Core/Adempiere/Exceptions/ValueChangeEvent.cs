namespace Adempiere.Exceptions;

/// <summary>
/// Describes a value change of a property.
/// Port of <c>org.adempiere.exceptions.ValueChangeEvent</c>.
/// </summary>
/// <remarks>
/// The Java class exposes fields plus <c>getXxx()</c> methods; the port uses read-only properties instead.
/// </remarks>
public class ValueChangeEvent
{
    /// <summary>Creates the event.</summary>
    public ValueChangeEvent(object? source, string? propertyName, object? oldValue, object? newValue)
    {
        Source = source;
        PropertyName = propertyName;
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>The object on which the event initially occurred.</summary>
    public object? Source { get; }

    /// <summary>Name of the changed property; may be <see langword="null"/> when unknown.</summary>
    public string? PropertyName { get; }

    /// <summary>The new property value; may be <see langword="null"/>.</summary>
    public object? NewValue { get; }

    /// <summary>The previous property value; may be <see langword="null"/>.</summary>
    public object? OldValue { get; }
}
