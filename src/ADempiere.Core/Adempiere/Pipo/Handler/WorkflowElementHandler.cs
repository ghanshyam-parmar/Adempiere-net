using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Wf;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_Workflow</c> record with its nodes (and the application elements they reference), the node
/// transitions and their conditions.
/// Port of <c>org.adempiere.pipo.handler.WorkflowElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>ArrayList</c> →
/// <see cref="List{T}"/>; <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>MWorkflow.get</c> → <see cref="MWorkflow.Get"/> (a missing id yields <see langword="null"/> where Java
/// would throw a <c>NullPointerException</c> on the following call, hence the null-forgiving operator);
/// <c>getNodes</c>, <c>MWFNode</c>, <c>MWFNodeNext</c> and <c>MWFNextCondition</c> are ported with the same names, and
/// their getters map to the generated <c>X_AD_WF_*</c> properties.</item>
/// <item><c>beforeSave</c> is an override of the staged <see cref="GenericPOHandler.BeforeSave"/>, which maps the Java
/// <c>entity.set_ValueOfColumn("AD_WF_Node_ID", null)</c> to <see cref="PO.Set_ValueOfColumn"/>.</item>
/// </list>
/// </remarks>
public class WorkflowElementHandler : GenericPOHandler
{
    /// <summary>Create the workflow element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var workflowId = Env.GetContextAsInt(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_Workflow_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        var tableList = new List<string> { I_AD_WF_Node.Table_Name };
        //	Get
        var workflow = MWorkflow.Get(ctx, workflowId)!;
        //	Workflow
        packOut.CreateGenericPO(document, workflow, true, tableList);
        //
        var nodes = workflow.GetNodes(true, Env.GetAD_Client_ID(ctx));
        foreach (var node in nodes)
        {
            //	Create Process
            if (node.AD_Process_ID > 0)
            {
                packOut.CreateProcess(node.AD_Process_ID, document);
            }

            //	Create Window
            if (node.AD_Window_ID > 0)
            {
                packOut.CreateWindow(node.AD_Window_ID, document);
            }

            //	Create Browser
            if (node.AD_Browse_ID > 0)
            {
                packOut.CreateBrowse(node.AD_Browse_ID, document);
            }

            //	Create From
            if (node.AD_Form_ID > 0)
            {
                packOut.CreateForm(node.AD_Form_ID, document);
            }

            //	Task
            if (node.AD_Task_ID > 0)
            {
                packOut.CreateTask(node.AD_Task_ID, document);
            }

            //	Create View
            if (node.AD_View_ID > 0)
            {
                packOut.CreateView(node.AD_View_ID, document);
            }

            packOut.CreateGenericPO(document, node);
        }

        //	Export conditions
        foreach (var node in nodes)
        {
            //	for next nodes
            var nextNodeList = new Query(ctx, I_AD_WF_NodeNext.Table_Name,
                    I_AD_WF_NodeNext.COLUMNNAME_AD_WF_Node_ID + " = ?", null)
                .SetParameters(node.AD_WF_Node_ID)
                .SetClient_ID()
                .List<MWFNodeNext>();
            //
            foreach (var nextNode in nextNodeList)
            {
                packOut.CreateGenericPO(document, nextNode);
                //	for conditions
                var nextConditionList = new Query(ctx, I_AD_WF_NextCondition.Table_Name,
                        I_AD_WF_NextCondition.COLUMNNAME_AD_WF_NodeNext_ID + " = ?", null)
                    .SetParameters(nextNode.AD_WF_NodeNext_ID)
                    .SetClient_ID()
                    .List<MWFNextCondition>();
                //
                foreach (var nextCondition in nextConditionList)
                {
                    packOut.CreateGenericPO(document, nextCondition);
                }
            }
        }
    }

    /// <summary>Clear the parent node before a node is saved (the port of Java's <c>beforeSave</c>).</summary>
    /// <param name="entity">Entity being saved.</param>
    protected override void BeforeSave(PO entity) => entity.Set_ValueOfColumn("AD_WF_Node_ID", null);
}
