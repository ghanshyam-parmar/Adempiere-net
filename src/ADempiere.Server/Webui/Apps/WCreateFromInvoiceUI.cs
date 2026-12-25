namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromInvoiceUI</c> (430 J, partial): the create-from-invoice form.</summary>
    public class WCreateFromInvoiceUI
    {
        /// <summary>The process info.</summary>
        public object? processInfo { get; private set; }

        /// <summary>Java <c>setProcessInfo(processInfo)</c>.</summary>
        public void setProcessInfo(object? pi) => processInfo = pi;

        /// <summary>Java <c>dynInit()</c>.</summary>
        public bool dynInit() => true;
    }
