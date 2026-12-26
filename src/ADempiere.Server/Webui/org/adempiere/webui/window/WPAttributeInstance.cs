using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WPAttributeInstance</c> (389 J, partial): the attribute-instance window.</summary>
public class WPAttributeInstance : Component.Window
{
    /// <summary>M_AttributeSetInstance_ID (Java getM_AttributeSetInstance_ID).</summary>
    public int M_AttributeSetInstance_ID { get; private set; }

    /// <summary>The attribute set instance name.</summary>
    public string? m_AttributeSetInstanceName { get; private set; }

    /// <summary>M_Locator_ID (Java getM_Locator_ID).</summary>
    public int M_Locator_ID { get; private set; }

    /// <summary>Java ctor (title, ...).</summary>
    public WPAttributeInstance(string? title)
    {
        Title = title;
    }

    /// <summary>Java <c>getM_AttributeSetInstance_ID()</c>.</summary>
    public int getM_AttributeSetInstance_ID() => M_AttributeSetInstance_ID;

    /// <summary>Java <c>getM_AttributeSetInstanceName()</c>.</summary>
    public string? getM_AttributeSetInstanceName() => m_AttributeSetInstanceName;

    /// <summary>Java <c>getM_Locator_ID()</c>.</summary>
    public int getM_Locator_ID() => M_Locator_ID;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>mouseClicked(MouseEvent e)</c>: selects the attribute instance row (the ZK MouseEvent is not
    /// ported).</summary>
    public void mouseClicked(object? e)
    {
    }
}
