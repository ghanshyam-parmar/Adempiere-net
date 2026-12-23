using System.Text;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Model.Wf;
using Compiere.Util;

namespace Adempiere.Spin.Util.Docs;

/// <summary>
/// Documentation generator for the Process entity (reStructuredText functional guide).
/// Line-for-line port of <c>org.spin.util.docs.FunctionalDocsForProcess</c> (182 Java lines); Java package
/// <c>org.spin.util.docs</c> → C# namespace <see cref="Adempiere.Spin.Util.Docs"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from the now ported <see cref="AbstractDocumentationSource"/> (Java
/// <c>extends AbstractDocumentationSource</c>), so <see cref="AbstractDocumentationSource.GetFeature"/> and
/// <see cref="AbstractDocumentationSource.GetValidValue"/> are inherited instead of being repeated (the older sibling
/// ports <c>FunctionalDocsForWindow</c>/<c>FunctionalDocsForSmartBrowse</c> still carry private copies - see the base
/// class rebase note).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.io.File.separator</c> → <see cref="Path.DirectorySeparatorChar"/>.</description></item>
/// <item><description>The Java boolean flag getters (<c>isBetaFunctionality</c>, <c>isMandatory</c>, <c>isRange</c>,
/// <c>isInfoOnly</c>) are the Y/N columns of the ported generated rows and are compared with <c>"Y"</c> (house
/// rule).</description></item>
/// <item><description><c>process.getAD_Form()</c>: the generated foreign-key navigation getter is not emitted by the C#
/// generator (only <c>AD_Form_ID</c>); the Java getter loads the referenced PO for that id, so the port loads the ported
/// <see cref="MForm"/> model by id - the same substitution the ported <c>ASPGenerateLevel</c> uses for
/// <c>menu.AD_Form_ID</c>. The smart browse is loaded with the Java-model entry point
/// <c>MBrowse.get(ctx, id)</c>, and the workflow with <see cref="MWorkflow.Get(IDictionary{string,object?},int)"/>.</description></item>
/// <item><description><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>Env.NL</c> → <see cref="Env.NL"/>;
/// <c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>; <c>PO.getCtx()</c>/<c>PO.get_TrxName()</c> →
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>.</description></item>
/// <item><description><c>getDocumentName()</c> returns <see langword="null"/> in Java while no process is set; the port
/// keeps that (<see cref="GetDocumentName"/> is nullable).</description></item>
/// </list>
/// </remarks>
public class FunctionalDocsForProcess : AbstractDocumentationSource
{
    /// <summary>
    /// Creates the documentation generator.
    /// </summary>
    public FunctionalDocsForProcess()
    {
        //	 Constructor
    }

    /// <summary>Document.</summary>
    private MProcess? process;

    /// <summary>Sub-Folder Name.</summary>
    public const string SUB_FOLDER_NAME = "process";

    /// <summary>Folder Name.</summary>
    public static readonly string FOLDER_NAME = "functional-guide" + Path.DirectorySeparatorChar + SUB_FOLDER_NAME;

    /// <inheritdoc />
    public override bool CreateDocumentation(AbstractTextConverter textConverter, PO source)
    {
        process = (MProcess)source;
        //	Add link from internal reference
        textConverter.AddHeaderIndexName((GetFolderName() + "/" + GetDocumentName()).ToLower());
        //	Add Name
        textConverter.AddSection(process.Name);
        textConverter.NewLine();
        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(process.Description))
        {
            textConverter.AddText(process.Description);
            textConverter.NewLine();
        }
        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(process.Help))
        {
            textConverter.AddSubSection("Help");
            textConverter.AddText(process.Help);
            textConverter.NewLine();
        }
        //	Beta Functionality
        if (process.IsBetaFunctionality == "Y")
        {
            textConverter.AddNote(GetFeature(MProcess.COLUMNNAME_IsBetaFunctionality));
        }
        //	Workflow
        if (process.AD_Workflow_ID != 0)
        {
            var workflow = MWorkflow.Get(source.GetCtx(), process.AD_Workflow_ID)!;
            textConverter.AddSubSubSection("Workflow");
            textConverter.AddBold(workflow.Name);
            textConverter.NewLine();
            textConverter.AddText(" ");
            textConverter.AddItalic(workflow.Description);
            textConverter.NewLine();
        }
        //	Special Form
        if (process.AD_Form_ID != 0)
        {
            //	Java's process.getAD_Form() navigation getter (see the type remarks).
            var form = new MForm(source.GetCtx(), process.AD_Form_ID, source.Get_TrxName());
            textConverter.AddSubSubSection("Special Form");
            textConverter.AddBold(form.Name);
            textConverter.NewLine();
            textConverter.AddText(" ");
            textConverter.AddItalic(form.Description);
            textConverter.NewLine();
        }
        //	Smart Browse
        if (process.AD_Browse_ID != 0)
        {
            var smartBrowse = MBrowse.get(source.GetCtx(), process.AD_Browse_ID);
            textConverter.AddSubSubSection("Smart Browse");
            textConverter.AddBold(smartBrowse.Name);
            textConverter.NewLine();
            textConverter.AddText(" ");
            textConverter.AddItalic(smartBrowse.Description);
            textConverter.NewLine();
        }
        //	Get Parameters
        var parameters = process.GetParameters();
        if (parameters is not null
            && parameters.Length > 0)
        {
            textConverter.AddSubSection("Parameters");
            //	
            foreach (var parameter in parameters)
            {
                //	Name
                textConverter.AddSubSubSection(parameter.Name);
                //	Description
                if (!global::Compiere.Util.Util.IsEmpty(parameter.Description))
                {
                    textConverter.AddBold("Description");
                    textConverter.NewLine();
                    textConverter.AddText(" ");
                    textConverter.AddItalic(parameter.Description);
                    textConverter.NewLine();
                }
                //	Help
                if (!global::Compiere.Util.Util.IsEmpty(parameter.Help))
                {
                    textConverter.AddBold("Help");
                    textConverter.NewLine();
                    textConverter.AddText(" ");
                    textConverter.AddItalic(parameter.Help);
                    textConverter.NewLine();
                }
                var note = new StringBuilder();
                //	Mandatory
                if (parameter.IsMandatory == "Y")
                {
                    note.Append(GetFeature(MProcessPara.COLUMNNAME_IsMandatory));
                }
                //	Range
                if (parameter.IsRange == "Y")
                {
                    if (note.Length > 0)
                    {
                        note.Append(Env.NL);
                    }
                    //	
                    note.Append(GetFeature(MProcessPara.COLUMNNAME_IsRange));
                }
                //	Is Info Only
                if (parameter.IsInfoOnly == "Y")
                {
                    if (note.Length > 0)
                    {
                        note.Append(Env.NL);
                    }
                    //	
                    note.Append(GetFeature(MProcessPara.COLUMNNAME_IsInfoOnly));
                }
                //	Add as note
                if (note.Length > 0)
                {
                    textConverter.AddNote(note.ToString());
                }
            }
        }
        return true;
    }

    /// <inheritdoc />
    public override bool AddIndex(AbstractTextConverter indexConverter, PO source)
    {
        process = (MProcess)source;
        ((IIndex)indexConverter).AddIndex(process.Name, GetDocumentName()!.ToLower(), GetFolderName(), 0);
        return true;
    }

    /// <inheritdoc />
    public override bool CreateDocumentation(AbstractTextConverter textConverter)
    {
        return false;
    }

    /// <inheritdoc />
    public override string GetFolderName()
    {
        return FOLDER_NAME;
    }

    /// <inheritdoc />
    public override string? GetDocumentName()
    {
        if (process is not null)
        {
            return GetValidValue(SUB_FOLDER_NAME + "-" + process.Value);
        }

        //	
        return null;
    }
}
