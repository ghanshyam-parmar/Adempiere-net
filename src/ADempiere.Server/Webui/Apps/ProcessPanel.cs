using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.ProcessPanel</c> (744 J, partial): the process-parameter panel.</summary>
    public class ProcessPanel
    {
        /// <summary>The window number.</summary>
        public int WindowNo { get; }

        /// <summary>The process info.</summary>
        public object? ProcessInfo { get; }

        /// <summary>Java ctor.</summary>
        public ProcessPanel(int windowNo, object? pi)
        {
            WindowNo = windowNo;
            ProcessInfo = pi;
        }

        /// <summary>Java <c>initComponents()</c>.</summary>
        public void InitComponents()
        {
        }

        /// <summary>Java <c>getPanel()</c>.</summary>
        public object? GetPanel() => this;

        /// <summary>Java <c>setComponentVisibility(int, Boolean, Boolean)</c>.</summary>
        public void SetComponentVisibility(int index, bool visible, bool isRange)
        {
        }
    }
