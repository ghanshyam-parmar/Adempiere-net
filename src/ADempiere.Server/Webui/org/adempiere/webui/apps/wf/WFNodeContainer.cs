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
        public void setWorkflow(object? wf) => Workflow = wf;

        /// <summary>Java <c>removeAll()</c>.</summary>
        public void removeAll()
        {
            nodes.Clear();
            lines.Clear();
        }

        /// <summary>Java <c>add(WFNode)</c>.</summary>
        public void add(WFNode node) => nodes.Add(node);

        /// <summary>Java <c>add(WFLine)</c>.</summary>
        public void add(object? line) => lines.Add(line);

        /// <summary>Java <c>getNodes()</c>.</summary>
        public List<WFNode> getNodes() => nodes;
    }

