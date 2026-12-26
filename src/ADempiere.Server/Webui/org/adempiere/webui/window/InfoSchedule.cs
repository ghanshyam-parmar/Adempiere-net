using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.InfoSchedule</c> (579 J, partial): the resource schedule window.</summary>
public class InfoSchedule : Component.Window
{
    /// <summary>The resource assignment (Java getMResourceAssignment).</summary>
    public MResourceAssignment? mResourceAssignment { get; private set; }

    /// <summary>Create new (Java isCreateNew).</summary>
    public bool createNew { get; }

    /// <summary>Java ctor (assignment, createNew).</summary>
    public InfoSchedule(MResourceAssignment? assignment, bool createNew)
    {
        mResourceAssignment = assignment;
        this.createNew = createNew;
    }

    /// <summary>Java ctor.</summary>
    public InfoSchedule()
    {
    }

    /// <summary>Java <c>getMResourceAssignment()</c>.</summary>
    public MResourceAssignment? getMResourceAssignment() => mResourceAssignment;

    /// <summary>Java <c>isCreateNew()</c>.</summary>
    public bool isCreateNew() => createNew;

    /// <summary>Java <c>mAssignmentCallback(MResourceAssignment)</c>.</summary>
    public void mAssignmentCallback(MResourceAssignment? assignment) => mResourceAssignment = assignment;

    /// <summary>Java <c>dateCallback(Date)</c>.</summary>
    public void dateCallback(object? date)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>dispose()</c>: closes the dialog window.</summary>
    public new void dispose()
    {
        base.dispose();
        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }
}
