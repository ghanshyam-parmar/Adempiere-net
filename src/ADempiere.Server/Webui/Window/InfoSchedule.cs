using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.InfoSchedule</c> (579 J, partial): the resource schedule window.</summary>
public class InfoSchedule : Component.Window
{
    /// <summary>The resource assignment (Java getMResourceAssignment).</summary>
    public MResourceAssignment? MResourceAssignment { get; private set; }

    /// <summary>Create new (Java isCreateNew).</summary>
    public bool CreateNew { get; }

    /// <summary>Java ctor (assignment, createNew).</summary>
    public InfoSchedule(MResourceAssignment? assignment, bool createNew)
    {
        MResourceAssignment = assignment;
        CreateNew = createNew;
    }

    /// <summary>Java ctor.</summary>
    public InfoSchedule()
    {
    }

    /// <summary>Java <c>getMResourceAssignment()</c>.</summary>
    public MResourceAssignment? GetMResourceAssignment() => MResourceAssignment;

    /// <summary>Java <c>isCreateNew()</c>.</summary>
    public bool IsCreateNew() => CreateNew;

    /// <summary>Java <c>mAssignmentCallback(MResourceAssignment)</c>.</summary>
    public void MAssignmentCallback(MResourceAssignment? assignment) => MResourceAssignment = assignment;

    /// <summary>Java <c>dateCallback(Date)</c>.</summary>
    public void DateCallback(object? date)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
