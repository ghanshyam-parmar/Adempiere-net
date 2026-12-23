using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util.Docs;

/// <summary>
/// Documentation generator for the Form entity (reStructuredText functional guide).
/// Line-for-line port of <c>org.spin.util.docs.FunctionalDocsForForm</c> (96 Java lines); Java package
/// <c>org.spin.util.docs</c> → C# namespace <see cref="Adempiere.Spin.Util.Docs"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from the now ported <see cref="AbstractDocumentationSource"/> (Java
/// <c>extends AbstractDocumentationSource</c>), so <see cref="AbstractDocumentationSource.GetFeature"/> and
/// <see cref="AbstractDocumentationSource.GetValidValue"/> are inherited (see the base class rebase note).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.io.File.separator</c> → <see cref="Path.DirectorySeparatorChar"/>.</description></item>
/// <item><description><c>form.isBetaFunctionality()</c> → <see cref="MForm.IsBetaFunctionality"/> compared with
/// <c>"Y"</c> (the Y/N column of the ported generated row, house rule); the feature text is read from the
/// <c>AD_Window</c> element constant, as in Java.</description></item>
/// <item><description><c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>; <c>PO.getCtx()</c>/
/// <c>PO.get_TrxName()</c> → <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>.</description></item>
/// <item><description><c>getDocumentName()</c> returns the empty string in Java while no form is set; the port keeps
/// that (<see cref="GetDocumentName"/> returns <c>""</c>, never <see langword="null"/>).</description></item>
/// </list>
/// </remarks>
public class FunctionalDocsForForm : AbstractDocumentationSource
{
    /// <summary>
    /// Creates the documentation generator.
    /// </summary>
    public FunctionalDocsForForm()
    {
        //	 Constructor
    }

    /// <summary>Document.</summary>
    private MForm? form;

    /// <summary>Sub-Folder Name.</summary>
    public const string SUB_FOLDER_NAME = "form";

    /// <summary>Folder Name.</summary>
    public static readonly string FOLDER_NAME = "functional-guide" + Path.DirectorySeparatorChar + SUB_FOLDER_NAME;

    /// <inheritdoc />
    public override bool CreateDocumentation(AbstractTextConverter textConverter, PO source)
    {
        form = (MForm)source;
        //	Add link from internal reference
        textConverter.AddHeaderIndexName((GetFolderName() + "/" + GetDocumentName()).ToLower());
        //	Add Name
        textConverter.AddSection(form.Name);
        textConverter.NewLine();
        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(form.Description))
        {
            textConverter.AddText(form.Description);
            textConverter.NewLine();
        }
        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(form.Help))
        {
            textConverter.AddSubSection("Help");
            textConverter.AddText(form.Help);
            textConverter.NewLine();
        }
        //	Beta Functionality
        if (form.IsBetaFunctionality == "Y")
        {
            textConverter.AddNote(GetFeature(MWindow.COLUMNNAME_IsBetaFunctionality));
        }
        return true;
    }

    /// <inheritdoc />
    public override bool AddIndex(AbstractTextConverter indexConverter, PO source)
    {
        form = (MForm)source;
        ((IIndex)indexConverter).AddIndex(form.Name, GetDocumentName()!.ToLower(), GetFolderName(), 0);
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
        if (form is not null)
        {
            return GetValidValue(SUB_FOLDER_NAME + "-" + form.Name);
        }

        //	
        return "";
    }
}
