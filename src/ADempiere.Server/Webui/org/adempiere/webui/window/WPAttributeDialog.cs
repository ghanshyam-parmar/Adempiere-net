using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WPAttributeDialog</c> (889 J, partial): the product-attribute dialog.</summary>
public class WPAttributeDialog : Component.Window
{
    /// <summary>M_AttributeSetInstance_ID (Java getM_AttributeSetInstance_ID).</summary>
    public int M_AttributeSetInstance_ID { get; private set; }

    /// <summary>The attribute set instance name.</summary>
    public string? m_AttributeSetInstanceName { get; private set; }

    /// <summary>M_Locator_ID (Java getM_Locator_ID).</summary>
    public int M_Locator_ID { get; private set; }

    /// <summary>changed (Java isChanged).</summary>
    public bool changed { get; private set; }

    /// <summary>Java ctor.</summary>
    public WPAttributeDialog(int mAttributeSetInstanceId)
    {
        M_AttributeSetInstance_ID = mAttributeSetInstanceId;
    }

    /// <summary>Java <c>getM_AttributeSetInstance_ID()</c>.</summary>
    public int getM_AttributeSetInstance_ID() => M_AttributeSetInstance_ID;

    /// <summary>Java <c>getM_AttributeSetInstanceName()</c>.</summary>
    public string? getM_AttributeSetInstanceName() => m_AttributeSetInstanceName;

    /// <summary>Java <c>getM_Locator_ID()</c>.</summary>
    public int getM_Locator_ID() => M_Locator_ID;

    /// <summary>Java <c>isChanged()</c>.</summary>
    public bool isChanged() => changed;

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
