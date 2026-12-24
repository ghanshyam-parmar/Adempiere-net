namespace Adempiere.Server.Webui.Apps.Form
{
    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromInvoiceUI</c> (430 J, partial): the create-from-invoice form.</summary>
    public class WCreateFromInvoiceUI
    {
        /// <summary>The process info.</summary>
        public object? ProcessInfo { get; private set; }

        /// <summary>Java <c>setProcessInfo(ProcessInfo)</c>.</summary>
        public void SetProcessInfo(object? pi) => ProcessInfo = pi;

        /// <summary>Java <c>dynInit()</c>.</summary>
        public bool DynInit() => true;
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WGenForm</c> (438 J, partial): the generate form.</summary>
    public class WGenForm
    {
        /// <summary>Java ctor (GenForm).</summary>
        public WGenForm(object? genForm)
        {
        }

        /// <summary>Java <c>dynInit()</c>.</summary>
        public void DynInit()
        {
        }

        /// <summary>Java <c>postQueryEvent()</c>.</summary>
        public void PostQueryEvent()
        {
        }

        /// <summary>Java <c>onExecuteQuery()</c>.</summary>
        public void OnExecuteQuery()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WFileImport</c> (463 J, partial): the file-import form.</summary>
    public class WFileImport
    {
        /// <summary>Busy flag (Java setBusy).</summary>
        public bool Busy { get; private set; }

        /// <summary>Java <c>setBusy(boolean)</c>.</summary>
        public void SetBusy(bool busy) => Busy = busy;

        /// <summary>Java <c>clearView()</c>.</summary>
        public void ClearView()
        {
        }

        /// <summary>Java <c>clearPreview()</c>.</summary>
        public void ClearPreview()
        {
        }

        /// <summary>Java <c>fillView()</c>.</summary>
        public void FillView()
        {
        }

        /// <summary>Java <c>fillInfoView()</c>.</summary>
        public void FillInfoView()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCharge</c> (464 J, partial): the charge form.</summary>
    public class WCharge
    {
        /// <summary>Java <c>index()</c>.</summary>
        public int Index() => 0;

        /// <summary>Java <c>title()</c>.</summary>
        public string? Title() => null;

        /// <summary>Java static <c>count()</c>.</summary>
        public static int Count() => 0;

        /// <summary>Java <c>createConfirmPanel()</c>.</summary>
        public void CreateConfirmPanel()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
}
