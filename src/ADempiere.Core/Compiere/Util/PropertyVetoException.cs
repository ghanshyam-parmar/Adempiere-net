namespace Compiere.Util;

/// <summary>
/// Thrown by a listener to reject a proposed property change.
/// Port of <c>java.beans.PropertyVetoException</c>.
/// </summary>
public class PropertyVetoException : Exception
{
    /// <summary>Creates the exception for <paramref name="evt"/>.</summary>
    public PropertyVetoException(string message, PropertyChangeEvent evt)
        : base(message)
        => Event = evt;

    /// <summary>The rejected event.</summary>
    public PropertyChangeEvent Event { get; }
}
