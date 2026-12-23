namespace Compiere.Model;

/// <summary>
/// Listener for <see cref="StateChangeEvent"/> (state changes of a persistent object).
/// Port of <c>org.compiere.model.StateChangeListener</c> (31 Java lines).
/// </summary>
/// <remarks>
/// Java declares <c>interface StateChangeListener extends java.util.EventListener</c>. The marker interface has no
/// C# counterpart, so the port keeps only the method contract. The ported grid classes already declare an equivalent
/// nested contract inside <see cref="GridTab"/>; this top-level declaration restores the Java API surface for callers
/// that refer to the type by name.
/// </remarks>
public interface StateChangeListener
{
    /// <summary>Notifies the listener that the state of the source changed.</summary>
    /// <param name="e">State change event.</param>
    void StateChange(StateChangeEvent e);
}
