using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromStatementUI</c> (332 J, partial): the create-from-statement form.</summary>
    public class WCreateFromStatementUI
    {
        /// <summary>The process info.</summary>
        public object? processInfo { get; private set; }

        /// <summary>The window number.</summary>
        public int windowNo { get; private set; }

        /// <summary>Java <c>setProcessInfo(processInfo)</c>.</summary>
        public void setProcessInfo(object? pi) => processInfo = pi;

        /// <summary>Java <c>dynInit()</c>.</summary>
        public bool dynInit() => true;

        /// <summary>Java <c>info()</c>.</summary>
        public bool info() => true;

        /// <summary>Java <c>getWindowNo()</c>.</summary>
        public int getWindowNo() => windowNo;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    }
