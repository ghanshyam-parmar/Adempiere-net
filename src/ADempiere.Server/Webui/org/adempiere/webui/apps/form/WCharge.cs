namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCharge</c> (464 J, partial): the charge form.</summary>
    public class WCharge
    {
        /// <summary>Java <c>index()</c>.</summary>
        public int index() => 0;

        /// <summary>Java <c>title()</c>.</summary>
        public string? title() => null;

        /// <summary>Java static <c>count()</c>.</summary>
        public static int count() => 0;

        /// <summary>Java <c>createConfirmPanel()</c>.</summary>
        public void createConfirmPanel()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    
    /// <summary>Java <c>close()</c>: closes the active desktop window.</summary>
    public void close()
    {
        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }

    /// <summary>Java <c>getForm()</c> - this controller acts as the ADForm.</summary>
    public object getForm() => this;

    /// <summary>Java <c>initForm()</c>: builds the form UI (no ZK widgets in the port).</summary>
    protected void initForm()
    {
    }
}
