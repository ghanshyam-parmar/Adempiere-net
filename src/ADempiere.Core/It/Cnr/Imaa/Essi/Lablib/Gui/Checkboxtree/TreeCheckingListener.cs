namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The listener that is notified when the checking of a <see cref="TreeCheckingModel"/> changes.
/// </summary>
/// <remarks>
/// <b>Swing substitution.</b> Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.TreeCheckingListener</c>. Java extends
/// the marker interface <c>java.util.EventListener</c>, which has no .NET equivalent and no behaviour; the port keeps the
/// single callback and the typed <see cref="TreeCheckingEvent"/> payload.
/// </remarks>
public interface TreeCheckingListener
{
    /// <summary>Called whenever the value of the checking changes (Java <c>valueChanged</c>).</summary>
    /// <param name="e">The event that characterizes the change.</param>
    void ValueChanged(TreeCheckingEvent e);
}
