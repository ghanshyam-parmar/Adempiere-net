using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.WAppsAction</c> (155 J, partial): a toolbar action (name, accelerator, button).</summary>
public class WAppsAction
{
    /// <summary>The action name (Java getName).</summary>
    public string Name { get; }

    /// <summary>The accelerator (Java getCtrlKeys).</summary>
    public string? Accelerator { get; }

    /// <summary>The tooltip.</summary>
    public string? toolTipText { get; }

    /// <summary>The button (Java getButton).</summary>
    public Button? Button { get; private set; }

    /// <summary>Java <c>WAppsAction(String action, String accelerator)</c>.</summary>
    public WAppsAction(string action, string? accelerator) : this(action, accelerator, null)
    {
    }

    /// <summary>Java <c>WAppsAction(String action, String accelerator, String toolTipText)</c>.</summary>
    public WAppsAction(string action, string? accelerator, string? toolTipText)
    {
        Name = action;
        Accelerator = accelerator;
        this.toolTipText = toolTipText;
        Button = new Button();
    }

    /// <summary>Java <c>getName</c>.</summary>
    public string getName() => Name;

    /// <summary>Java <c>getButton</c>.</summary>
    public Button? getButton() => Button;

    /// <summary>Java <c>getCtrlKeys</c>.</summary>
    public string? getCtrlKeys() => Accelerator;
}
