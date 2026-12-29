using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.ITabOnCloseHandler</c> (25 J): a tab panel close handler.</summary>
public interface ITabOnCloseHandler
{
    /// <summary>Java <c>onClose(Tabpanel)</c>.</summary>
    void onClose(Component.Tabpanel tabPanel);
}
