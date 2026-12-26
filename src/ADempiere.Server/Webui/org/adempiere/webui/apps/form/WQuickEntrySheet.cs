using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WQuickEntrySheet</c> (420 J, partial): the quick-entry sheet window.</summary>
    public class WQuickEntrySheet : Component.Window
    {
        /// <summary>^q^#enter.</summary>
        public const string CNTRL_KEYS = "^q^#enter";

        /// <summary>The transaction (Java Trx trx).</summary>
        public object? Trx { get; set; }

        /// <summary>Java ctor.</summary>
        public WQuickEntrySheet(object? grid, object? gTab, object? tPanel, object? abstractWindowPanel)
        {
        }

        /// <summary>Java <c>initForm()</c>.</summary>
        public void initForm()
        {
        }

        /// <summary>Java <c>dataStatusChanged(DataStatusEvent)</c>.</summary>
        public void dataStatusChanged(object? e)
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    
    /// <summary>Java <c>dispose()</c>: closes the quick-entry sheet form.</summary>
    public new void dispose()
    {
        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }

    /// <summary>Java <c>updateToolbar(boolean enabled)</c>: enables/disables the delete button.</summary>
    public void updateToolbar(bool enabled)
    {
    }
}
