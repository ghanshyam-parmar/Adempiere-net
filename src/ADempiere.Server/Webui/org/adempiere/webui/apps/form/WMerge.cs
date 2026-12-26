using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.form;

    /// <summary>Stub for the Javadoc-deprecated <c>WMerge</c> methods called by WMergeUI (the full class is a later increment).</summary>
    public class WMerge
    {
        /// <summary>Java <c>runProcess()</c>.</summary>
        public void runProcess()
        {
        }

        /// <summary>Java <c>onAfterProcess()</c>.</summary>
        public void onAfterProcess()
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

    /// <summary>Java <c>getForm()</c> - this controller acts as the ADForm.</summary>
    public object getForm() => this;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>run()</c>: merges the selected documents (the merge engine is not ported).</summary>
    public void run()
    {
    }
}
