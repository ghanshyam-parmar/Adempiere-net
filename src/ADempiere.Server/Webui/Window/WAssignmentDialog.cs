using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WAssignmentDialog</c> (430 J, partial): the resource-assignment dialog.</summary>
public class WAssignmentDialog : Component.Window
{
    /// <summary>The resource assignment (Java getMResourceAssignment).</summary>
    public MResourceAssignment? MResourceAssignment { get; private set; }

    /// <summary>Cancel flag (Java isCancelled).</summary>
    public bool Cancelled { get; private set; }

    /// <summary>Java ctor.</summary>
    public WAssignmentDialog(MResourceAssignment? assignment)
    {
        MResourceAssignment = assignment;
    }

    /// <summary>Java <c>getMResourceAssignment()</c>.</summary>
    public MResourceAssignment? getMResourceAssignment() => MResourceAssignment;

    /// <summary>Java <c>isCancelled()</c>.</summary>
    public bool isCancelled() => Cancelled;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
