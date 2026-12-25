using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.ProcessDialog</c> (164 J, partial): the process-parameter dialog.</summary>
    public class ProcessDialog : Component.Window, IZKProcessDialog
    {
        /// <summary>The process id.</summary>
        public int ProcessId { get; }

        /// <summary>SoTrx flag.</summary>
        public bool IsSOTrx { get; }

        /// <summary>Java ctor.</summary>
        public ProcessDialog(int processId, bool isSoTrx)
        {
            ProcessId = processId;
            IsSOTrx = isSoTrx;
        }

        /// <summary>Java <c>init()</c>.</summary>
        public bool Init() => true;

        /// <summary>Java <c>isValid()</c>.</summary>
        public bool IsValid() => true;

        /// <summary>Java <c>isUILocked()</c>.</summary>
        public bool IsUILocked() => false;

        /// <summary>Java <c>isEmbedded()</c>.</summary>
        public bool IsEmbedded() => false;

        /// <summary>Java <c>showCenterScreen()</c>.</summary>
        public void ShowCenterScreen()
        {
        }

        /// <summary>Java <c>validateScreen()</c>.</summary>
        public void ValidateScreen()
        {
        }

        /// <summary>Java <c>printScreen()</c>.</summary>
        public void PrintScreen()
        {
        }

        /// <inheritdoc />
        public void RunProcess()
        {
        }
    }
