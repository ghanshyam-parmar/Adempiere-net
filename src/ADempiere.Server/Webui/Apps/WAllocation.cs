namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WAllocation</c> (671 J, partial): the allocation form.</summary>
    public class WAllocation
    {
        /// <summary>The process info.</summary>
        public object? processInfo { get; private set; }

        /// <summary>Java <c>setProcessInfo(processInfo)</c>.</summary>
        public void setProcessInfo(object? pi) => processInfo = pi;

        /// <summary>Java <c>dynInit()</c>.</summary>
        public void dynInit()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    }
