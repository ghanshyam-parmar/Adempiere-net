using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.ProcessModalDialog</c> (267 J, partial): the modal process dialog.</summary>
    public class ProcessModalDialog : Component.Window, IZKProcessDialog
    {
        /// <summary>The window number.</summary>
        public int WindowNo { get; }

        /// <summary>The process info (Java ProcessInfo).</summary>
        public object? ProcessInfo { get; }

        /// <summary>Auto start.</summary>
        public bool AutoStart { get; }

        /// <summary>Java ctor.</summary>
        public ProcessModalDialog(object? asyncProcess, int windowNo, object? pi, bool autoStart)
        {
            WindowNo = windowNo;
            ProcessInfo = pi;
            AutoStart = autoStart;
        }

        /// <summary>Java <c>isValidDialog()</c>.</summary>
        public bool IsValidDialog() => true;

        /// <summary>Java <c>isOK()</c>.</summary>
        public bool IsOK() => true;

        /// <summary>Java <c>setVisible(boolean)</c>.</summary>
        public bool SetVisible(bool visible) => visible;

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
