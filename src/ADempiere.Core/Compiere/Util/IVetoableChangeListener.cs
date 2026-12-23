namespace Compiere.Util;

/// <summary>
/// Listener that can reject a proposed property change by throwing <see cref="PropertyVetoException"/>.
/// Port of <c>java.beans.VetoableChangeListener</c>.
/// </summary>
public interface IVetoableChangeListener
{
    /// <summary>Called before the change is applied; throw to veto it.</summary>
    void VetoableChange(PropertyChangeEvent evt);
}
