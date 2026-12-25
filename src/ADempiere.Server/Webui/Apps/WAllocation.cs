namespace org.adempiere.webui.apps.form;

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
