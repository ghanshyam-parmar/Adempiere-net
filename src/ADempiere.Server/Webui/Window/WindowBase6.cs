using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Window;

/// <summary>Port of <c>org.adempiere.webui.window.WPAttributeInstance</c> (389 J, partial): the attribute-instance window.</summary>
public class WPAttributeInstance : Component.Window
{
    /// <summary>M_AttributeSetInstance_ID (Java getM_AttributeSetInstance_ID).</summary>
    public int M_AttributeSetInstance_ID { get; private set; }

    /// <summary>The attribute set instance name.</summary>
    public string? M_AttributeSetInstanceName { get; private set; }

    /// <summary>M_Locator_ID (Java getM_Locator_ID).</summary>
    public int M_Locator_ID { get; private set; }

    /// <summary>Java ctor (title, ...).</summary>
    public WPAttributeInstance(string? title)
    {
        Title = title;
    }

    /// <summary>Java <c>getM_AttributeSetInstance_ID()</c>.</summary>
    public int GetM_AttributeSetInstance_ID() => M_AttributeSetInstance_ID;

    /// <summary>Java <c>getM_AttributeSetInstanceName()</c>.</summary>
    public string? GetM_AttributeSetInstanceName() => M_AttributeSetInstanceName;

    /// <summary>Java <c>getM_Locator_ID()</c>.</summary>
    public int GetM_Locator_ID() => M_Locator_ID;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WRecordAccessDialog</c> (394 J, partial): the record-access dialog.</summary>
public class WRecordAccessDialog : Component.Window
{
    /// <summary>AD_Table_ID.</summary>
    public int AD_Table_ID { get; }

    /// <summary>Record_ID.</summary>
    public int Record_ID { get; }

    /// <summary>Java ctor.</summary>
    public WRecordAccessDialog(object? parent, int adTableId, int recordId)
    {
        AD_Table_ID = adTableId;
        Record_ID = recordId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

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
    public MResourceAssignment? GetMResourceAssignment() => MResourceAssignment;

    /// <summary>Java <c>isCancelled()</c>.</summary>
    public bool IsCancelled() => Cancelled;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
