using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.ProcessPanel</c> (744 J, partial): the process-parameter panel.</summary>
    public class ProcessPanel
    {
        /// <summary>The window number.</summary>
        public int windowNo { get; }

        /// <summary>The process info.</summary>
        public object? processInfo { get; }

        /// <summary>Java ctor.</summary>
        public ProcessPanel(int windowNo, object? pi)
        {
            this.windowNo = windowNo;
            processInfo = pi;
        }

        /// <summary>Java <c>initComponents()</c>.</summary>
        public void initComponents()
        {
        }

        /// <summary>Java <c>getPanel()</c>.</summary>
        public object? getPanel() => this;

        /// <summary>Java <c>setComponentVisibility(int, Boolean, Boolean)</c>.</summary>
        public void setComponentVisibility(int index, bool visible, bool isRange)
        {
        }
    }
