namespace Compiere.Util;

/// <summary>
/// Describes a change of a bean property, the carrier for <see cref="IVetoableChangeListener"/>.
/// Port of the subset of <c>java.beans.PropertyChangeEvent</c> used by ADempiere.
/// </summary>
public sealed class PropertyChangeEvent
{
    /// <summary>Creates the event.</summary>
    public PropertyChangeEvent(object source, string propertyName, object? oldValue, object? newValue)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        PropertyName = propertyName;
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>The bean that fired the event.</summary>
    public object Source { get; }

    /// <summary>Name of the changed property.</summary>
    public string PropertyName { get; }

    /// <summary>The previous value.</summary>
    public object? OldValue { get; }

    /// <summary>The new value.</summary>
    public object? NewValue { get; }

    /// <inheritdoc />
    public override string ToString()
        => $"PropertyChangeEvent[{PropertyName}: {OldValue} -> {NewValue}]";
}
