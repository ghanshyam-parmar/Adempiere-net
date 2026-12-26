using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.wf;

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
        public void load(int adWorkflowId) => AD_Workflow_ID = adWorkflowId;

        /// <summary>Java <c>getWorkflow()</c>.</summary>
        public object? getWorkflow() => Workflow;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    
    /// <summary>Java <c>dispose()</c>: releases the workflow panel resources.</summary>
    public void dispose()
    {
        Workflow = null;
    }

    /// <summary>Java <c>toString()</c>: the panel description (the AD_Workflow_ID by default).</summary>
    public override string ToString() => "WFPanel[" + AD_Workflow_ID + "]";
}
