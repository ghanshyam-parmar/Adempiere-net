using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Apps.Graph
{
    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WPAPanel</c> (93 J, partial): the performance-analysis panel.</summary>
    public class WPAPanel
    {
        /// <summary>Java static <c>get()</c> - the singleton panel.</summary>
        public static WPAPanel Get() => new();

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WDocumentStatusPanel</c> (120 J, partial): the document-status panel.</summary>
    public class WDocumentStatusPanel
    {
        /// <summary>Java static <c>get()</c>.</summary>
        public static WDocumentStatusPanel Get() => new();

        /// <summary>Java <c>refresh()</c>.</summary>
        public void Refresh()
        {
        }

        /// <summary>Java <c>updateUI()</c>.</summary>
        public void UpdateUI()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WDocumentStatusIndicator</c> (124 J, partial): the document-status indicator.</summary>
    public class WDocumentStatusIndicator
    {
        /// <summary>The document status (Java getDocumentStatus).</summary>
        public object? DocumentStatus { get; }

        /// <summary>Java ctor.</summary>
        public WDocumentStatusIndicator(object? documentStatus) => DocumentStatus = documentStatus;

        /// <summary>Java <c>getDocumentStatus()</c>.</summary>
        public object? GetDocumentStatus() => DocumentStatus;

        /// <summary>Java <c>refresh()</c>.</summary>
        public void Refresh()
        {
        }

        /// <summary>Java <c>updateUI()</c>.</summary>
        public void UpdateUI()
        {
        }
    }
}

namespace Adempiere.Server.Webui.Apps.Wf
{
    /// <summary>Port of <c>org.adempiere.webui.apps.wf.WFNode</c> (108 J, partial): the workflow diagram node.</summary>
    public class WFNode
    {
        /// <summary>The M WF node.</summary>
        public object? Node { get; }

        /// <summary>AD_WF_Node_ID (Java getAD_WF_Node_ID).</summary>
        public int AD_WF_Node_ID { get; private set; }

        /// <summary>The bounds (Java getBounds/setBounds).</summary>
        public (int X, int Y, int Width, int Height) Bounds { get; private set; }

        /// <summary>Java ctor.</summary>
        public WFNode(object? node) => Node = node;

        /// <summary>Java <c>getAD_WF_Node_ID()</c>.</summary>
        public int GetAD_WF_Node_ID() => AD_WF_Node_ID;

        /// <summary>Java <c>getNode()</c>.</summary>
        public object? GetNode() => Node;

        /// <summary>Java <c>setBounds(int, int, int, int)</c>.</summary>
        public void SetBounds(int x, int y, int width, int height) => Bounds = (x, y, width, height);
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.wf.WWFIcon</c> (112 J, partial): the workflow action icon.</summary>
    public class WWFIcon
    {
        /// <summary>The action name.</summary>
        public string? Action { get; }

        /// <summary>Java ctor.</summary>
        public WWFIcon(string? action) => Action = action;

        /// <summary>Java <c>getIconWidth()</c>.</summary>
        public int GetIconWidth() => 16;

        /// <summary>Java <c>getIconHeight()</c>.</summary>
        public int GetIconHeight() => 16;
    }
}

namespace Adempiere.Server.Webui.Apps
{
    /// <summary>Port of <c>org.adempiere.webui.apps.WProcessCtl</c> (133 J, partial): the process-control helpers.</summary>
    public static class WProcessCtl
    {
        /// <summary>Java <c>process(ASyncProcess, int, ProcessInfo, Trx)</c>.</summary>
        public static void Process(object? asyncProcess, int windowNo, object? pi, object? trx)
        {
        }

        /// <summary>Java <c>process(ASyncProcess, int, ProcessController, ProcessInfo, Trx)</c>.</summary>
        public static void Process(object? asyncProcess, int windowNo, object? controller, object? pi, object? trx)
        {
        }
    }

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
}
