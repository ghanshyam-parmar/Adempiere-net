using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Window;

/// <summary>Port of <c>org.adempiere.webui.window.WLocationDialog</c> (748 J, partial): the location dialog.</summary>
public class WLocationDialog : Component.Window
{
    /// <summary>The location (Java getValue).</summary>
    public MLocation? Value { get; private set; }

    /// <summary>Changed (Java isChanged).</summary>
    public bool Changed { get; private set; }

    /// <summary>Java ctor.</summary>
    public WLocationDialog(string? title, MLocation? location)
    {
        Title = title;
        Value = location;
    }

    /// <summary>Java <c>isChanged()</c>.</summary>
    public bool IsChanged() => Changed;

    /// <summary>Java <c>getValue()</c>.</summary>
    public MLocation? GetValue() => Value;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WPAttributeDialog</c> (889 J, partial): the product-attribute dialog.</summary>
public class WPAttributeDialog : Component.Window
{
    /// <summary>M_AttributeSetInstance_ID (Java getM_AttributeSetInstance_ID).</summary>
    public int M_AttributeSetInstance_ID { get; private set; }

    /// <summary>The attribute set instance name.</summary>
    public string? M_AttributeSetInstanceName { get; private set; }

    /// <summary>M_Locator_ID (Java getM_Locator_ID).</summary>
    public int M_Locator_ID { get; private set; }

    /// <summary>Changed (Java isChanged).</summary>
    public bool Changed { get; private set; }

    /// <summary>Java ctor.</summary>
    public WPAttributeDialog(int mAttributeSetInstanceId)
    {
        M_AttributeSetInstance_ID = mAttributeSetInstanceId;
    }

    /// <summary>Java <c>getM_AttributeSetInstance_ID()</c>.</summary>
    public int GetM_AttributeSetInstance_ID() => M_AttributeSetInstance_ID;

    /// <summary>Java <c>getM_AttributeSetInstanceName()</c>.</summary>
    public string? GetM_AttributeSetInstanceName() => M_AttributeSetInstanceName;

    /// <summary>Java <c>getM_Locator_ID()</c>.</summary>
    public int GetM_Locator_ID() => M_Locator_ID;

    /// <summary>Java <c>isChanged()</c>.</summary>
    public bool IsChanged() => Changed;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WAccountDialog</c> (1186 J, partial): the account dialog.</summary>
public class WAccountDialog : Component.Window
{
    /// <summary>The value (Java getValue).</summary>
    public int? Value { get; private set; }

    /// <summary>Changed (Java m_changed).</summary>
    protected bool m_changed;

    /// <summary>Java ctor.</summary>
    public WAccountDialog(string? title)
    {
        Title = title;
    }

    /// <summary>Java <c>getValue()</c>.</summary>
    public int? GetValue() => Value;

    /// <summary>Java <c>dataStatusChanged(DataStatusEvent)</c>.</summary>
    public void DataStatusChanged(object? e)
    {
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent)</c>.</summary>
    public void ValueChange(object? evt)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.ZkReportViewer</c> (1319 J, partial): the report viewer window.</summary>
public class ZkReportViewer : Component.Window
{
    /// <summary>The report engine (Java ReportEngine).</summary>
    public object? Report { get; }

    /// <summary>Java ctor.</summary>
    public ZkReportViewer(object? re, string? title)
    {
        Report = re;
        Title = title;
    }

    /// <summary>Java <c>onClose()</c>.</summary>
    public void OnClose()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <summary>Java <c>actionPerformed(Event)</c>.</summary>
    public void ActionPerformed(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.FindWindow</c> (2234 J, partial): the Find dialog constants + ctor state.</summary>
public class FindWindow : Component.Window
{
    /// <summary>TABNO.</summary>
    public const int TABNO = 99;

    /// <summary>FIELDLENGTH.</summary>
    public const int FIELDLENGTH = 20;

    /// <summary>AD_REFERENCE_ID_YESNO.</summary>
    public const int AD_REFERENCE_ID_YESNO = 319;

    /// <summary>INDEX_COLUMNNAME.</summary>
    public const int INDEX_COLUMNNAME = 0;

    /// <summary>INDEX_OPERATOR.</summary>
    public const int INDEX_OPERATOR = 1;

    /// <summary>INDEX_VALUE.</summary>
    public const int INDEX_VALUE = 2;

    /// <summary>INDEX_VALUE2.</summary>
    public const int INDEX_VALUE2 = 3;

    /// <summary>INDEX_ANDOR.</summary>
    public const int INDEX_ANDOR = 4;

    /// <summary>INDEX_LEFTBRACKET.</summary>
    public const int INDEX_LEFTBRACKET = 5;

    /// <summary>INDEX_RIGHTBRACKET.</summary>
    public const int INDEX_RIGHTBRACKET = 6;

    /// <summary>The target window number.</summary>
    public int TargetWindowNo { get; }

    /// <summary>Java ctor.</summary>
    public FindWindow(int targetWindowNo, string? title)
    {
        TargetWindowNo = targetWindowNo;
        Title = title;
    }

    /// <summary>Java <c>onClose()</c>.</summary>
    public void OnClose()
    {
    }

    /// <summary>Java <c>addSelectionColumn(GridField)</c>.</summary>
    public void AddSelectionColumn(GridField? mField)
    {
    }
}
