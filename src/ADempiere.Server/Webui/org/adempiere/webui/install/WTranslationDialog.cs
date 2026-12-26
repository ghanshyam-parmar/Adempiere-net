using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.install;

    /// <summary>Port of <c>org.adempiere.webui.install.WTranslationDialog</c> (251 J, partial): the translation dialog.</summary>
    public class WTranslationDialog
    {
        /// <summary>Java <c>getForm()</c>.</summary>
        public object? getForm() => this;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    
    /// <summary>Java <c>dispose()</c>: closes the active desktop window.</summary>
    public void dispose()
    {
        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }
}
