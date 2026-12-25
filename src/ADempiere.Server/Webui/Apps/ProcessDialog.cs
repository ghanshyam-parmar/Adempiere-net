using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.ProcessDialog</c> (164 J, partial): the process-parameter dialog.</summary>
    public class ProcessDialog : Component.Window, IZKProcessDialog
    {
        /// <summary>The process id.</summary>
        public int processId { get; }

        /// <summary>SoTrx flag.</summary>
        public bool isSOTrx { get; }

        /// <summary>Java ctor.</summary>
        public ProcessDialog(int processId, bool isSoTrx)
        {
            this.processId = processId;
            isSOTrx = isSoTrx;
        }

        /// <summary>Java <c>init()</c>.</summary>
        public bool init() => true;

        /// <summary>Java <c>isValid()</c>.</summary>
        public bool isValid() => true;

        /// <summary>Java <c>isUILocked()</c>.</summary>
        public bool isUILocked() => false;

        /// <summary>Java <c>isEmbedded()</c>.</summary>
        public bool isEmbedded() => false;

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
        public void runProcess()
        {
        }
    }
