using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.ProcessDialog</c> (164 J): the process-parameter dialog.</summary>
    public class ProcessDialog : Component.Window, IZKProcessDialog
    {
        /// <summary>The process id.</summary>
        public int processId { get; }

        /// <summary>SoTrx flag.</summary>
        public bool isSOTrx { get; }

        /// <summary>The window number (Java windowNo: SessionManager.getAppDesktop().registerWindow(this)).</summary>
        public int windowNo { get; private set; }

        /// <summary>Java valid.</summary>
        private bool valid = true;

        /// <summary>The process info (Java WProcessInfo).</summary>
        public org.adempiere.webui.process.WProcessInfo? processInfo { get; private set; }

        /// <summary>The process panel (Java ProcessPanel).</summary>
        public ProcessPanel? processPanel { get; private set; }

        /// <summary>Java aSyncProcess (ASyncProcess).</summary>
        public object? aSyncProcess { get; private set; }

        /// <summary>Java ctor: register the window, build the WProcessInfo, set the IsSOTrx context, init().</summary>
        public ProcessDialog(int processId, bool isSoTrx)
        {
            this.processId = processId;
            isSOTrx = isSoTrx;
            windowNo = (org.adempiere.webui.session.SessionManager.getAppDesktop() as org.adempiere.webui.desktop.IDesktop)?.registerWindow(this) ?? 0;
            processInfo = new org.adempiere.webui.process.WProcessInfo(null, processId);
            Compiere.Util.Env.SetContext(Compiere.Util.Env.GetCtx(), windowNo, "IsSOTrx", isSoTrx ? "Y" : "N");
            try
            {
                _ = init();
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("[ProcessDialog] " + exception.Message);
            }
        }

        /// <summary>Java <c>dispose()</c>: close the window and mark the dialog invalid.</summary>
        public new void dispose()
        {
            (org.adempiere.webui.session.SessionManager.getAppDesktop() as org.adempiere.webui.desktop.IDesktop)?.closeWindow(windowNo);
            valid = false;
        }

        /// <summary>Java <c>init()</c>: set the process info user/client/interface type, build + init the ProcessPanel.</summary>
        public bool init()
        {
            if (processInfo is not null)
            {
                processInfo.SetAD_User_ID(Compiere.Util.Env.GetAD_User_ID(Compiere.Util.Env.GetCtx()));
                processInfo.SetAD_Client_ID(Compiere.Util.Env.GetAD_Client_ID(Compiere.Util.Env.GetCtx()));
                processInfo.SetInterfaceType(Compiere.Process.ProcessInfo.INTERFACE_TYPE_ZK);
            }

            processPanel = new ProcessPanel(this, windowNo, processInfo!, "70%");
            processPanel.init();
            appendChild(processPanel.getPanel());
            Title = processPanel.GetName();
            valid = true;
            return valid;
        }

        /// <summary>Java <c>isValid()</c>.</summary>
        public bool isValid() => valid;

        /// <summary>Java <c>isUILocked()</c>: processPanel.isUILocked().</summary>
        public bool isUILocked() => processPanel?.isUILocked() ?? false;

        /// <summary>Java <c>isEmbedded()</c>.</summary>
        public bool isEmbedded() => false;

        /// <summary>Java <c>showCenterScreen()</c>.</summary>
        public void showCenterScreen()
        {
        }

        /// <summary>Java <c>validateScreen()</c>: super.invalidate() (ZK re-layout - nothing to do in the port).</summary>
        public void validateScreen()
        {
        }

        /// <summary>Java <c>printScreen()</c>.</summary>
        public void printScreen()
        {
        }

        /// <inheritdoc />
        public void runProcess() => processPanel?.runProcess();

        /// <summary>Java <c>getParentContainer()</c> - this dialog.</summary>
        public object? getParentContainer() => this;

        /// <summary>Java <c>getParentProcess()</c>.</summary>
        public object? getParentProcess() => aSyncProcess as Compiere.Util.ASyncProcess;

        /// <summary>Java <c>afterInit()</c>: processPanel.afterInit().</summary>
        public void afterInit() => processPanel?.afterInit();
    }
