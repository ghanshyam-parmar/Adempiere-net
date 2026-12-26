using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoPAttributeInstancePanel</c> (418 J, partial): the attribute-instance info window.</summary>
public class InfoPAttributeInstancePanel : Component.Window
{
    /// <summary>M_AttributeSetInstance_ID.</summary>
    public int M_AttributeSetInstance_ID { get; private set; }

    /// <summary>The attribute set instance name.</summary>
    public string? m_AttributeSetInstanceName { get; private set; }

    /// <summary>M_Locator_ID.</summary>
    public int M_Locator_ID { get; private set; }

    /// <summary>Cancelled (Java wasCancelled).</summary>
    public bool Cancelled { get; private set; }

    /// <summary>Java ctor.</summary>
    public InfoPAttributeInstancePanel(object? parent, string? title)
    {
        Title = title;
    }

    /// <summary>Java <c>getM_AttributeSetInstance_ID()</c>.</summary>
    public int getM_AttributeSetInstance_ID() => M_AttributeSetInstance_ID;

    /// <summary>Java <c>getM_AttributeSetInstanceName()</c>.</summary>
    public string? getM_AttributeSetInstanceName() => m_AttributeSetInstanceName;

    /// <summary>Java <c>getM_Locator_ID()</c>.</summary>
    public int getM_Locator_ID() => M_Locator_ID;

    /// <summary>Java <c>wasCancelled()</c>.</summary>
    public bool wasCancelled() => Cancelled;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent e)</c>: refreshes the attribute instance selection (the ZK table is not
    /// ported).</summary>
    public void tableChanged(object? evt)
    {
    }
}
