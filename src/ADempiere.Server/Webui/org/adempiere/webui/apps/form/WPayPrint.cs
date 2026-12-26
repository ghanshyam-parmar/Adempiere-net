namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WPayPrint</c> (583 J, partial): the payment-print form.</summary>
    public class WPayPrint
    {
        /// <summary>The payment selection id.</summary>
        public int C_PaySelection_ID { get; private set; }

        /// <summary>Java <c>setPaySelection(int)</c>.</summary>
        public void setPaySelection(int cPaySelectionId) => C_PaySelection_ID = cPaySelectionId;

        /// <summary>Java <c>getForm()</c>.</summary>
        public object? getForm() => this;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }

        /// <summary>Java <c>valueChange(ValueChangeEvent)</c>.</summary>
        public void valueChange(object? e)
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
