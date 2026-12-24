namespace Adempiere.Server.Webui.Apps.Form
{
    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromShipmentUI</c> (598 J, partial): the create-from-shipment form.</summary>
    public class WCreateFromShipmentUI
    {
        /// <summary>The process info.</summary>
        public object? ProcessInfo { get; private set; }

        /// <summary>Java <c>setProcessInfo(ProcessInfo)</c>.</summary>
        public void SetProcessInfo(object? pi) => ProcessInfo = pi;

        /// <summary>Java <c>dynInit()</c>.</summary>
        public bool DynInit() => true;
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WAttributeGrid</c> (620 J, partial): the attribute grid form.</summary>
    public class WAttributeGrid
    {
        /// <summary>Java <c>initForm()</c>.</summary>
        public void InitForm()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WPaySelect</c> (636 J, partial): the payment-select form.</summary>
    public class WPaySelect
    {
        /// <summary>Java <c>calculateSelection()</c>.</summary>
        public void CalculateSelection()
        {
        }

        /// <summary>Java <c>lockUI(ProcessInfo)</c>.</summary>
        public void LockUI(object? pi)
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WAllocation</c> (671 J, partial): the allocation form.</summary>
    public class WAllocation
    {
        /// <summary>The process info.</summary>
        public object? ProcessInfo { get; private set; }

        /// <summary>Java <c>setProcessInfo(ProcessInfo)</c>.</summary>
        public void SetProcessInfo(object? pi) => ProcessInfo = pi;

        /// <summary>Java <c>dynInit()</c>.</summary>
        public void DynInit()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WArchiveViewer</c> (682 J, partial): the archive viewer form.</summary>
    public class WArchiveViewer
    {
        /// <summary>Java <c>query(boolean, int, int)</c>.</summary>
        public void Query(bool isReport, int adTableId, int recordId)
        {
        }

        /// <summary>Java <c>getForm()</c>.</summary>
        public object? GetForm() => this;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
}
