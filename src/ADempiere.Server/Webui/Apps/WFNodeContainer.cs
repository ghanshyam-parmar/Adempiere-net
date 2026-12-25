using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.wf;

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
