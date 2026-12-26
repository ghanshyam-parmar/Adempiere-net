namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WFileImport</c> (463 J, partial): the file-import form.</summary>
    public class WFileImport
    {
        /// <summary>Busy flag (Java setBusy).</summary>
        public bool Busy { get; private set; }

        /// <summary>Java <c>setBusy(boolean)</c>.</summary>
        public void setBusy(bool busy) => Busy = busy;

        /// <summary>Java <c>clearView()</c>.</summary>
        public void clearView()
        {
        }

        /// <summary>Java <c>clearPreview()</c>.</summary>
        public void clearPreview()
        {
        }

        /// <summary>Java <c>fillView()</c>.</summary>
        public void fillView()
        {
        }

        /// <summary>Java <c>fillInfoView()</c>.</summary>
        public void fillInfoView()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    
    /// <summary>Java <c>getForm()</c> - this controller acts as the ADForm.</summary>
    public object getForm() => this;
}
