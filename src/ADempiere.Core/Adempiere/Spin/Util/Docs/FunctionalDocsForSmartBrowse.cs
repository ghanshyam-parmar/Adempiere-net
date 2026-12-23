using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Spin.Util.Docs;

/// <summary>
/// Documentation generator for the Smart Browse entity (reStructuredText functional guide).
/// Port of <c>org.spin.util.docs.FunctionalDocsForSmartBrowse</c> (198 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.util.docs</c> → C# namespace <see cref="Adempiere.Spin.Util.Docs"/> (the same
/// sub-package mapping used by <c>Adempiere.Spin.Queue.Util</c> and <c>Adempiere.Spin.Util.Support.Mq</c>). The ported
/// sibling <see cref="FunctionalDocsForWindow"/> currently lives in <see cref="Adempiere.Spin.Util"/> without the
/// <c>.Docs</c> segment; its folder/document constants are referenced from there.</para>
/// <para><b>Base class</b>: derives from the ported <see cref="AbstractDocumentationSource"/>, which supplies
/// <c>CreateDocumentation</c> (both overloads), <c>AddIndex</c>, <c>GetFolderName</c>, <c>GetDocumentName</c> and the
/// <c>GetFeature</c>/<c>GetValidValue</c> helpers (reading <c>M_Element</c>, which is ported).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Process docs source</b>: the ported <see cref="FunctionalDocsForProcess"/> supplies the folder constants;
/// <see cref="FunctionalDocsForProcess.FOLDER_NAME"/>/<see cref="FunctionalDocsForProcess.SUB_FOLDER_NAME"/> mirror them so the process cross-reference
/// keeps the exact Java target.</item>
/// <item><c>java.io.File.separator</c> → <see cref="Path.DirectorySeparatorChar"/> (same as the
/// <see cref="FunctionalDocsForWindow"/> port); <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>ArrayList&lt;String&gt;</c> → <see cref="List{T}"/> of <see cref="string"/>.</item>
/// <item><c>smartBrowse.getAD_Window()</c>/<c>getAD_Process()</c> are not declared by the ported models and the generated
/// browse row has no <c>Get_ValueAsPO</c> helper for them; the same windows/processes are loaded through the ported
/// cached getters <see cref="MWindow.Get(IDictionary{string,object?},int)"/> and
/// <see cref="MProcess.Get(IDictionary{string,object?},int)"/> from <c>AD_Window_ID</c>/<c>AD_Process_ID</c>.</item>
/// <item><c>MBrowse.getFields()</c>: the ported <see cref="MBrowse.GetFields"/> returns the generated
/// <see cref="X_AD_Browse_Field"/> rows (the Java model returns <c>MBrowseField</c> instances). Each row is therefore
/// materialised with <c>new MBrowseField(ctx, AD_Browse_Field_ID, trxName)</c> before its members are used, which keeps
/// the translated <see cref="MBrowseField.GetName"/>/<see cref="MBrowseField.GetDescription"/> that Java's
/// <c>getName()</c>/<c>getDescription()</c> perform through <c>get_Translation</c>.</item>
/// <item>The Java boolean flag getters (<c>isBetaFunctionality</c>, <c>isUpdateable</c>, <c>isDeleteable</c>,
/// <c>isSelectedByDefault</c>, <c>isCollapsibleByDefault</c>, <c>isExecutedQueryByDefault</c>, <c>isShowTotal</c>,
/// <c>isDisplayed</c>, <c>isQueryCriteria</c>, <c>isOrderBy</c>, <c>isReadOnly</c>, <c>isMandatory</c>) are the Y/N
/// columns of the ported generated rows and are compared with <c>"Y"</c> (house rule).</item>
/// <item><c>getDocumentName()</c> returns <see langword="null"/> in Java when no browse is set; the port keeps that
/// (<see cref="GetDocumentName"/> is nullable). Java's <c>toLowerCase()</c> → <see cref="string.ToLower()"/> as in the
/// sibling port (the Java locale sensitivity is not reproduced).</item>
/// <item><c>getCtx()</c>/<c>get_TrxName()</c> of the base class are the <see cref="PO.GetCtx"/>/
/// <see cref="PO.Get_TrxName"/> of the browse, passed explicitly as in the sibling port.</item>
/// </list>
/// <para>No other omissions: every member this class reads is ported.</para>
/// </remarks>
public class FunctionalDocsForSmartBrowse : AbstractDocumentationSource
{
    /// <summary>Document.</summary>
    private MBrowse? smartBrowse;

    /// <summary>Sub-folder name.</summary>
    public const string SUB_FOLDER_NAME = "smart-browse";

    /// <summary>Folder name.</summary>
    public static readonly string FOLDER_NAME = "functional-guide" + Path.DirectorySeparatorChar + SUB_FOLDER_NAME;

    /// <summary>
    /// Creates the documentation generator.
    /// </summary>
    public FunctionalDocsForSmartBrowse()
    {
        //	 Constructor
    }

    /// <summary>
    /// Creates the documentation for a smart browse.
    /// </summary>
    /// <param name="textConverter">Text converter.</param>
    /// <param name="source">Source smart browse.</param>
    /// <returns><see langword="true"/> when the document was written.</returns>
    public override bool CreateDocumentation(AbstractTextConverter textConverter, PO source)
    {
        smartBrowse = (MBrowse)source;
        //	Add link from internal reference
        textConverter.AddHeaderIndexName((GetFolderName() + "/" + GetDocumentName()).ToLower());
        //	Add Name
        textConverter.AddSection(smartBrowse.Name);
        textConverter.NewLine();
        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(smartBrowse.Description))
        {
            textConverter.AddText(smartBrowse.Description);
            textConverter.NewLine();
        }

        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(smartBrowse.Help))
        {
            textConverter.AddSubSection("Help");
            textConverter.AddText(smartBrowse.Help);
            textConverter.NewLine();
        }

        //	Beta Functionality
        if (smartBrowse.IsBetaFunctionality == "Y")
        {
            textConverter.AddNote(GetFeature(MProcess.COLUMNNAME_IsBetaFunctionality));
        }

        //	window
        if (smartBrowse.AD_Window_ID != 0)
        {
            var window = MWindow.Get(source.GetCtx(), smartBrowse.AD_Window_ID);
            var name = window.Name;
            var internalReference = ".." + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar
                + FunctionalDocsForWindow.FOLDER_NAME + Path.DirectorySeparatorChar
                + FunctionalDocsForWindow.SUB_FOLDER_NAME + "-" + GetValidValue(name!);
            textConverter.AddSeeAlso(name, internalReference.ToLower());
            textConverter.NewLine();
        }

        //	Process
        if (smartBrowse.AD_Process_ID != 0)
        {
            var process = MProcess.Get(source.GetCtx(), smartBrowse.AD_Process_ID);
            var internalReference = ".." + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar
                + FunctionalDocsForProcess.FOLDER_NAME + Path.DirectorySeparatorChar + FunctionalDocsForProcess.SUB_FOLDER_NAME + "-"
                + GetValidValue(process.Value!);
            textConverter.AddSeeAlso(process.Name, internalReference.ToLower());
            textConverter.NewLine();
        }

        var note = new StringBuilder();
        //	Updateable
        if (smartBrowse.IsUpdateable == "Y")
        {
            note.Append(GetFeature(MBrowse.COLUMNNAME_IsUpdateable));
        }

        //	Deleteable
        if (smartBrowse.IsDeleteable == "Y")
        {
            if (note.Length > 0)
            {
                note.Append(Env.NL);
            }

            //	
            note.Append(GetFeature(MBrowse.COLUMNNAME_IsDeleteable));
        }

        //	Is Selected by default
        if (smartBrowse.IsSelectedByDefault == "Y")
        {
            if (note.Length > 0)
            {
                note.Append(Env.NL);
            }

            //	
            note.Append(GetFeature(MBrowse.COLUMNNAME_IsSelectedByDefault));
        }

        //	Collapsible
        if (smartBrowse.IsCollapsibleByDefault == "Y")
        {
            if (note.Length > 0)
            {
                note.Append(Env.NL);
            }

            //	
            note.Append(GetFeature(MBrowse.COLUMNNAME_IsCollapsibleByDefault));
        }

        //	Execute Query by default
        if (smartBrowse.IsExecutedQueryByDefault == "Y")
        {
            if (note.Length > 0)
            {
                note.Append(Env.NL);
            }

            //	
            note.Append(GetFeature(MBrowse.COLUMNNAME_IsExecutedQueryByDefault));
        }

        //	Execute Query by default
        if (smartBrowse.IsShowTotal == "Y")
        {
            if (note.Length > 0)
            {
                note.Append(Env.NL);
            }

            //	
            note.Append(GetFeature(MBrowse.COLUMNNAME_IsShowTotal));
        }

        //	Add as note
        if (note.Length > 0)
        {
            textConverter.AddNote(note.ToString());
        }

        //	Get Parameters
        var browseField = smartBrowse.getFields();
        if (browseField is not null
            && browseField.Count > 0)
        {
            textConverter.AddSubSection("Fields");
            //	
            var fieldTable = new TableTextConverter();
            var row = new List<string?> { "Name", "Description", "Displayed", "Query Criteria", "Order By", "Read Only",
                "Mandatory" };
            fieldTable.AddRow(row);
            foreach (var fieldRow in browseField)
            {
                //	Java's list holds MBrowseField instances; the ported getFields yields the generated rows (see remarks).
                var field = new MBrowseField(source.GetCtx(), fieldRow.AD_Browse_Field_ID, source.Get_TrxName());
                if (field.IsDisplayed != "Y"
                    && field.IsQueryCriteria != "Y")
                {
                    continue;
                }

                row = new List<string?>
                {
                    field.GetName(),
                    field.GetDescription(),
                    field.IsDisplayed == "Y" ? "Yes" : "No",
                    field.IsQueryCriteria == "Y" ? "Yes" : "No",
                    field.IsOrderBy == "Y" ? "Yes" : "No",
                    field.IsReadOnly == "Y" ? "Yes" : "No",
                    field.IsMandatory == "Y" ? "Yes" : "No",
                };
                fieldTable.AddRow(row);
            }

            //	Add table
            textConverter.AddTable(fieldTable);
        }

        return true;
    }

    /// <summary>
    /// Adds the smart browse to the index.
    /// </summary>
    /// <param name="indexConverter">Index converter, which also implements <see cref="IIndex"/>.</param>
    /// <param name="source">Source smart browse.</param>
    /// <returns><see langword="true"/> when the entry was added.</returns>
    public override bool AddIndex(AbstractTextConverter indexConverter, PO source)
    {
        smartBrowse = (MBrowse)source;
        ((IIndex)indexConverter).AddIndex(smartBrowse.Name, GetDocumentName()!.ToLower(), GetFolderName(), 0);
        return true;
    }

    /// <summary>
    /// Java's context-less overload; always <see langword="false"/>.
    /// </summary>
    /// <param name="textConverter">Text converter.</param>
    /// <returns><see langword="false"/>.</returns>
    public override bool CreateDocumentation(AbstractTextConverter textConverter)
    {
        return false;
    }

    /// <summary>
    /// Folder name for the entity.
    /// </summary>
    /// <returns>The folder name.</returns>
    public override string GetFolderName()
    {
        return FOLDER_NAME;
    }

    /// <summary>
    /// Document name.
    /// </summary>
    /// <returns>The document name, or <see langword="null"/> when no smart browse is set (Java's behaviour).</returns>
    public override string? GetDocumentName()
    {
        if (smartBrowse is not null)
        {
            return GetValidValue(SUB_FOLDER_NAME + "-" + smartBrowse.Value);
        }

        //	
        return null;
    }

}
