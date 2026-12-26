using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.wf;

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
        public int getAD_WF_Node_ID() => AD_WF_Node_ID;

        /// <summary>Java <c>getNode()</c>.</summary>
        public object? getNode() => Node;

        /// <summary>Java <c>setBounds(int, int, int, int)</c>.</summary>
        public void setBounds(int x, int y, int width, int height) => Bounds = (x, y, width, height);
    
    /// <summary>Java <c>getBounds()</c>: the node rectangle.</summary>
    public (int X, int Y, int Width, int Height) getBounds() => Bounds;

    /// <summary>Java <c>paint(Graphics)</c>: draws the node (the Java2D paint is not ported).</summary>
    public void paint(object? g)
    {
    }
}
