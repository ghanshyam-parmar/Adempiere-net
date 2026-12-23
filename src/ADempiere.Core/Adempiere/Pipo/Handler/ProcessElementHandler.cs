using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_Process</c> record with its form/workflow/browse/report-view/print-format parents, its parameters
/// and their elements.
/// Port of <c>org.adempiere.pipo.handler.ProcessElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>MProcess.get</c> → <see cref="MProcess.Get"/>; <c>MProcess.getParameters</c> →
/// <see cref="MProcess.GetParameters()"/>; the <c>MProcessPara</c> getters map to the generated
/// <c>X_AD_Process_Para</c> properties of the same name.</item>
/// </list>
/// </remarks>
public class ProcessElementHandler : GenericPOHandler
{
    /// <summary>Create the process element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var processId = Env.GetContextAsInt(ctx, "AD_Process_ID");
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        var process = MProcess.Get(ctx, processId);
        //	Form
        if (process.AD_Form_ID > 0)
        {
            packOut.CreateForm(process.AD_Form_ID, document);
        }

        //	Workflow
        if (process.AD_Workflow_ID > 0)
        {
            packOut.CreateWorkflow(process.AD_Workflow_ID, document);
        }

        //	Smart Browse
        if (process.AD_Browse_ID > 0)
        {
            packOut.CreateBrowse(process.AD_Browse_ID, document);
        }

        //	Report View
        if (process.AD_ReportView_ID > 0)
        {
            packOut.CreateReportview(process.AD_ReportView_ID, document);
        }

        //	Print format
        if (process.AD_PrintFormat_ID > 0)
        {
            packOut.CreatePrintFormat(process.AD_PrintFormat_ID, document);
        }

        //	Process
        packOut.CreateGenericPO(document, process, true, null);
        foreach (var parameter in MProcess.Get(ctx, processId).GetParameters())
        {
            if (parameter.AD_Element_ID > 0)
            {
                packOut.CreateAdElement(parameter.AD_Element_ID, document);
            }

            packOut.CreateGenericPO(document, parameter, true, null);
        }
    }
}
