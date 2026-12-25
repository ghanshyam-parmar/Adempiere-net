namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromShipmentUI</c> (598 J, partial): the create-from-shipment form.</summary>
    public class WCreateFromShipmentUI
    {
        /// <summary>The process info.</summary>
        public object? processInfo { get; private set; }

        /// <summary>Java <c>setProcessInfo(processInfo)</c>.</summary>
        public void setProcessInfo(object? pi) => processInfo = pi;

        /// <summary>Java <c>dynInit()</c>.</summary>
        public bool dynInit() => true;
    }
