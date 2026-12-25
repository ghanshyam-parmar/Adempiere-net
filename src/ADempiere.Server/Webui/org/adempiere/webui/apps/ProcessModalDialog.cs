using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.ProcessModalDialog</c> (267 J, partial): the modal process dialog.</summary>
    public class ProcessModalDialog : Component.Window, IZKProcessDialog
    {
        /// <summary>The window number.</summary>
        public int windowNo { get; }

        /// <summary>The process info (Java processInfo).</summary>
        public object? processInfo { get; }

        /// <summary>Auto start.</summary>
        public bool autoStart { get; }

        /// <summary>Java aSyncProcess (the ASyncProcess passed to the ctor).</summary>
        private Compiere.Util.ASyncProcess? aSyncProcess;

        /// <summary>Java ProcessPanel processPanel.</summary>
        private ProcessPanel? processPanel;

        /// <summary>Java boolean isValid.</summary>
        private bool isValid = true;

        /// <summary>Java ctor.</summary>
        public ProcessModalDialog(object? asyncProcess, int windowNo, object? pi, bool autoStart)
        {
            this.windowNo = windowNo;
            processInfo = pi;
            this.autoStart = autoStart;
            aSyncProcess = asyncProcess as Compiere.Util.ASyncProcess;
            processPanel = new ProcessPanel(windowNo, processInfo);
        }

        /// <summary>Java <c>isValidDialog()</c>.</summary>
        public bool isValidDialog()
        {
            if (autoStart)
            {
                processPanel?.process();
            }

            return isValid;
        }

        /// <summary>Java <c>isOK()</c>.</summary>
        public bool isOK() => true;

        /// <summary>Java <c>setVisible(boolean)</c>.</summary>
        public bool setVisible(bool visible) => visible;

        /// <summary>Java <c>showCenterScreen()</c>.</summary>
        public void showCenterScreen()
        {
        }

        /// <summary>Java <c>validateScreen()</c>.</summary>
        public void validateScreen()
        {
        }

        /// <summary>Java <c>printScreen()</c>.</summary>
        public void printScreen()
        {
        }

        /// <inheritdoc />
        public void runProcess() => processPanel?.runProcess();
    
        /// <summary>Java <c>dispose()</c>: restores the context and detaches the dialog.</summary>
        public new void dispose()
        {
            isValid = false;
        }

        /// <summary>Java <c>getParentContainer()</c> - this dialog.</summary>
        public object? getParentContainer() => this;

        /// <summary>Java <c>getParentProcess()</c> - this dialog acts as the async process.</summary>
        public object? getParentProcess() => this;

        /// <summary>Java <c>isEmbedded()</c> - true.</summary>
        public bool isEmbedded() => true;

        /// <summary>Java <c>lockUI(ProcessInfo pi)</c>: forwards to the ASyncProcess.</summary>
        public void lockUI(object? pi)
        {
            if (aSyncProcess is not null && pi is Compiere.Process.ProcessInfo info)
            {
                aSyncProcess.LockUI(info);
            }
        }

        /// <summary>Java <c>unlockUI(ProcessInfo pi)</c>: forwards to the ASyncProcess and opens the result.</summary>
        public void unlockUI(object? pi)
        {
            if (aSyncProcess is not null && pi is Compiere.Process.ProcessInfo info)
            {
                aSyncProcess.UnlockUI(info);
            }

            //	Java: processPanel.openResult() - the result window is not ported yet
        }

        /// <summary>Java <c>isUILocked()</c>: the ASyncProcess lock state.</summary>
        public bool isUILocked() => aSyncProcess?.IsUILocked() ?? false;

        /// <summary>Java <c>executeASync(ProcessInfo pi)</c>: forwards to the ASyncProcess.</summary>
        public void executeASync(object? pi)
        {
            if (aSyncProcess is not null && pi is Compiere.Process.ProcessInfo info)
            {
                aSyncProcess.ExecuteASync(info);
            }
        }
}
