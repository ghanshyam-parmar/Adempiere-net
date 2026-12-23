namespace Adempiere.Exceptions;

/// <summary>
/// Listener notified when a property value changes.
/// Port of <c>org.adempiere.exceptions.ValueChangeListener</c>.
/// </summary>
public interface ValueChangeListener
{
    /// <summary>Called after <paramref name="evt"/> occurred.</summary>
    void ValueChange(ValueChangeEvent evt);
}
