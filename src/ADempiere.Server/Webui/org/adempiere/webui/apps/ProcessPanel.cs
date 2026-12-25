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
    
        /// <summary>Locked flag (Java isLocked; lockUI/unlockUI).</summary>
        public bool isLocked { get; private set; }

        /// <summary>Java <c>lockUI(ProcessInfo)</c>.</summary>
        public void lockUI(object? pi) => isLocked = true;

        /// <summary>Java <c>unlockUI(ProcessInfo)</c>.</summary>
        public void unlockUI(object? pi) => isLocked = false;

        /// <summary>Java <c>isUILocked()</c>.</summary>
        public bool isUILocked() => isLocked;

        /// <summary>Java <c>init()</c>: row initialisation + initComponents().</summary>
        public void init()
        {
            initComponents();
        }

        /// <summary>Java <c>runProcess()</c>: executes the process (the ZK AuEcho response is substituted by process()).</summary>
        public void runProcess() => process();

        /// <summary>Java <c>process()</c>: runs the process with the current parameters.</summary>
        public void process() => process(null);

        /// <summary>Java <c>process(String saveName)</c>: runs the process (the parameter save/execute details are not ported).</summary>
        public void process(string? saveName)
        {
            //	Java builds the parameter map, saves the parameters and runs the process through ProcessCtl.
        }

        /// <summary>Java <c>afterInit()</c>: auto-start handling after the dialog is shown.</summary>
        public void afterInit()
        {
            validateAutoStart();
        }

        /// <summary>Java <c>validateAutoStart()</c>.</summary>
        private void validateAutoStart()
        {
        }

        /// <summary>Java <c>getName()</c>: the process title.</summary>
        public string? getName() => processInfo?.ToString();
}
