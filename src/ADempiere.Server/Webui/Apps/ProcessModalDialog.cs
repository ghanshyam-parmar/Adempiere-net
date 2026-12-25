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

        /// <summary>Java ctor.</summary>
        public ProcessModalDialog(object? asyncProcess, int windowNo, object? pi, bool autoStart)
        {
            this.windowNo = windowNo;
            processInfo = pi;
            this.autoStart = autoStart;
        }

        /// <summary>Java <c>isValidDialog()</c>.</summary>
        public bool isValidDialog() => true;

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
        public void runProcess()
        {
        }
    }
