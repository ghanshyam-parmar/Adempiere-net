namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// An event that characterizes a change in the current checking, the payload of <see cref="TreeCheckingListener"/>.
/// </summary>
/// <remarks>
/// <b>Swing substitution.</b> Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.TreeCheckingEvent</c>. Java extends
/// <c>java.util.EventObject</c>; the port does not need that base class because <see cref="Source"/> exposes the same
/// information (Java's event source is the leading path).
/// </remarks>
public sealed class TreeCheckingEvent
{
    /// <summary>Creates the event.</summary>
    /// <param name="leadingPath">The leading path of the change; Java rejects <c>null</c>.</param>
    public TreeCheckingEvent(TreePath leadingPath)
    {
        LeadingPath = leadingPath ?? throw new ArgumentNullException(nameof(leadingPath));
    }

    /// <summary>The paths that have been added or removed from the checking (Java <c>getLeadingPath</c>).</summary>
    public TreePath LeadingPath { get; }

    /// <summary>The event source, i.e. the leading path (Java <c>EventObject.getSource</c>).</summary>
    public object Source => LeadingPath;
}
