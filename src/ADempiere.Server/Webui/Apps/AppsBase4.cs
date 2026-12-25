using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Apps
{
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

    /// <summary>Port of <c>org.adempiere.webui.apps.WReport</c> (273 J, partial): the report starter.</summary>
    public class WReport
    {
        /// <summary>AD_Table_ID.</summary>
        public int AD_Table_ID { get; }

        /// <summary>The query.</summary>
        public MQuery? Query { get; }

        /// <summary>The window number.</summary>
        public int WindowNo { get; }

        /// <summary>Java ctor.</summary>
        public WReport(int adTableId, MQuery? query)
        {
            AD_Table_ID = adTableId;
            Query = query;
        }

        /// <summary>Java ctor with window number.</summary>
        public WReport(int adTableId, MQuery? query, object? parent, int windowNo, string? whereExtended)
            : this(adTableId, query)
        {
            WindowNo = windowNo;
        }

        /// <summary>Java static <c>getAD_Table_ID(String tableName)</c>.</summary>
        public static int GetAD_Table_ID(string? tableName) => 0;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
}

namespace Adempiere.Server.Webui.Apps.Wf
{
    /// <summary>Port of <c>org.adempiere.webui.apps.wf.WFEditor</c> (152 J, partial): the workflow editor form.</summary>
    public class WFEditor
    {
        /// <summary>Java <c>initForm()</c>.</summary>
        public void InitForm()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.wf.WFNodeContainer</c> (215 J, partial): the workflow node container.</summary>
    public class WFNodeContainer
    {
        private readonly List<WFNode> nodes = [];
        private readonly List<object?> lines = [];

        /// <summary>The workflow (Java setWorkflow/getWorkflow).</summary>
        public object? Workflow { get; private set; }

        /// <summary>Java <c>setWorkflow(MWorkflow)</c>.</summary>
        public void SetWorkflow(object? wf) => Workflow = wf;

        /// <summary>Java <c>removeAll()</c>.</summary>
        public void RemoveAll()
        {
            nodes.Clear();
            lines.Clear();
        }

        /// <summary>Java <c>add(WFNode)</c>.</summary>
        public void Add(WFNode node) => nodes.Add(node);

        /// <summary>Java <c>add(WFLine)</c>.</summary>
        public void Add(object? line) => lines.Add(line);

        /// <summary>Java <c>getNodes()</c>.</summary>
        public List<WFNode> GetNodes() => nodes;
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.wf.WFPanel</c> (264 J, partial): the workflow panel.</summary>
    public class WFPanel : Component.Borderlayout
    {
        /// <summary>The workflow (Java getWorkflow).</summary>
        public object? Workflow { get; private set; }

        /// <summary>The workflow id loaded.</summary>
        public int AD_Workflow_ID { get; private set; }

        /// <summary>Java <c>WFPanel()</c>.</summary>
        public WFPanel()
        {
        }

        /// <summary>Java <c>load(int AD_Workflow_ID)</c>.</summary>
        public void Load(int adWorkflowId) => AD_Workflow_ID = adWorkflowId;

        /// <summary>Java <c>getWorkflow()</c>.</summary>
        public object? GetWorkflow() => Workflow;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
}
