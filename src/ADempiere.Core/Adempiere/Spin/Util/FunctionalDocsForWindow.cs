using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

using Adempiere.Spin.Util.Docs;

namespace Adempiere.Spin.Util;

/// <summary>
/// Documentation generator for the window entity (reStructuredText/Markdown functional guide).
/// Port of <c>org.spin.util.docs.FunctionalDocsForWindow</c>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from the ported <see cref="Adempiere.Spin.Util.Docs.AbstractDocumentationSource"/>,
/// which supplies <c>CreateDocumentation</c> (both overloads), <c>AddIndex</c>, <c>GetFolderName</c>,
/// <c>GetDocumentName</c> and the <c>GetFeature</c>/<c>GetValidValue</c> helpers.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>window.getTabs(false, trxName)</c>: the ported <c>MWindow.GetTabs</c> returns the generated
/// <see cref="X_AD_Tab"/> rows instead of <c>MTab</c> instances, so each tab is materialised with
/// <c>MTab.Get(ctx, id)</c> before its <c>Name</c>/flag members and <c>GetFields(false, trxName)</c> are used. Java's
/// array checks are preserved.</item>
/// <item><b>Missing generated constant</b>: the domain generator does not emit reference-list constants, so
/// <c>MWindow.WINDOWTYPE_AD_Reference_ID</c> is declared here with the Java value <c>108</c>
/// (<c>X_AD_Window.WINDOWTYPE_AD_Reference_ID</c>).</item>
/// <item><c>java.io.File.separator</c> → <see cref="Path.DirectorySeparatorChar"/> (same as the
/// <c>GenerateDocsFromMenu</c> port); <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>ArrayList&lt;String&gt;</c> → <see cref="List{T}"/> of <see cref="string"/>.
/// <c>PO.get_TrxName()</c> → <see cref="PO.Get_TrxName()"/>; <c>source.getCtx()</c> → <see cref="PO.GetCtx()"/>.</item>
/// <item>Java's tab-table block (<c>new TableTextConverter()</c> plus a header row) is kept although upstream never
/// passes the table to the converter — it is dead in the Java source as well; removing it would change the port's
/// line-for-line correspondence, so it is preserved with a comment.</item>
/// </list>
/// </remarks>
public class FunctionalDocsForWindow : AbstractDocumentationSource
{
    /// <summary>Document.</summary>
    private MWindow? window;

    /// <summary>Sub-folder name.</summary>
    public const string SUB_FOLDER_NAME = "window";

    /// <summary>Folder name.</summary>
    public static readonly string FOLDER_NAME = "functional-guide" + Path.DirectorySeparatorChar + SUB_FOLDER_NAME;

    /// <summary>
    /// Java's <c>MWindow.WINDOWTYPE_AD_Reference_ID</c> (generated reference-list constant, absent from the port's
    /// generated rows).
    /// </summary>
    private const int WINDOWTYPE_AD_Reference_ID = 108;

    /// <summary>
    /// Creates the documentation generator.
    /// </summary>
    public FunctionalDocsForWindow()
    {
        //	 Constructor
    }

    /// <summary>
    /// Creates the documentation for a window.
    /// </summary>
    /// <param name="textConverter">Text converter.</param>
    /// <param name="source">Source window.</param>
    /// <returns><see langword="true"/> when the document was written.</returns>
    public override bool CreateDocumentation(AbstractTextConverter textConverter, PO source)
    {
        window = (MWindow)source;
        //	Add link from internal reference
        textConverter.AddHeaderIndexName((GetFolderName() + "/" + GetDocumentName()).ToLower());
        //	Add Name
        textConverter.AddSection(window.Name);
        textConverter.NewLine();
        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(window.Description))
        {
            textConverter.AddText(window.Description);
            textConverter.NewLine();
        }

        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(window.Help))
        {
            textConverter.AddSubSection("Help");
            textConverter.AddText(window.Help);
            textConverter.NewLine();
        }

        //	Beta Functionality
        if (window.IsBetaFunctionality == "Y")
        {
            textConverter.AddNote(GetFeature(MWindow.COLUMNNAME_IsBetaFunctionality));
        }

        //	Window Type
        textConverter.AddSubSubSection("Window Type");
        textConverter.AddBold(MRefList.GetListName(source.GetCtx(), WINDOWTYPE_AD_Reference_ID, window.WindowType));
        textConverter.NewLine();
        //	Sales Transaction
        if (window.IsSOTrx == "Y")
        {
            textConverter.AddNote(GetFeature(MWindow.COLUMNNAME_IsSOTrx));
        }

        textConverter.NewLine();
        //	
        var tabs = window.GetTabs(false, source.Get_TrxName());
        //	Get Parameters
        if (tabs is not null
            && tabs.Length > 0)
        {
            textConverter.AddSubSection("Tabs");
            //	
            foreach (var tabRow in tabs)
            {
                //	Java's tab is an MTab; the ported GetTabs yields the generated rows, so the model is loaded by id.
                var tab = MTab.Get(source.GetCtx(), tabRow.AD_Tab_ID)!;
                var table = new TableTextConverter();
                var row = new List<string?> { "Attribute", "Value", "Description" };
                table.AddRow(row);
                //	Name
                textConverter.AddSubSubSection(tab.Name);
                //	Description
                if (!global::Compiere.Util.Util.IsEmpty(tab.Description))
                {
                    textConverter.AddBold("Description");
                    textConverter.NewLine();
                    textConverter.AddText(" ");
                    textConverter.AddItalic(tab.Description);
                    textConverter.NewLine();
                }

                //	Help
                if (!global::Compiere.Util.Util.IsEmpty(tab.Help))
                {
                    textConverter.AddBold("Help");
                    textConverter.NewLine();
                    textConverter.AddText(" ");
                    textConverter.AddItalic(tab.Help);
                    textConverter.NewLine();
                }

                var note = new System.Text.StringBuilder();
                //	Single Row
                if (tab.IsSingleRow == "Y")
                {
                    note.Append(GetFeature(MTab.COLUMNNAME_IsSingleRow));
                }

                //	Advanced Tab
                if (tab.IsAdvancedTab == "Y")
                {
                    if (note.Length > 0)
                    {
                        note.Append(Env.NL);
                    }

                    //	
                    note.Append(GetFeature(MTab.COLUMNNAME_IsAdvancedTab));
                }

                //	Tree
                if (tab.HasTree == "Y")
                {
                    if (note.Length > 0)
                    {
                        note.Append(Env.NL);
                    }

                    //	
                    note.Append(GetFeature("IsHasTree"));
                }

                //	Info
                if (tab.IsInfoTab == "Y")
                {
                    if (note.Length > 0)
                    {
                        note.Append(Env.NL);
                    }

                    //	
                    note.Append(GetFeature(MTab.COLUMNNAME_IsInfoTab));
                }

                //	Sort Tab
                if (tab.IsSortTab == "Y")
                {
                    if (note.Length > 0)
                    {
                        note.Append(Env.NL);
                    }

                    //	
                    note.Append(GetFeature(MTab.COLUMNNAME_IsSortTab));
                }

                //	Translation Tab
                if (tab.IsTranslationTab == "Y")
                {
                    if (note.Length > 0)
                    {
                        note.Append(Env.NL);
                    }

                    //	
                    note.Append(GetFeature(MTab.COLUMNNAME_IsTranslationTab));
                }

                //	Read Only Tab
                if (tab.IsReadOnly == "Y")
                {
                    if (note.Length > 0)
                    {
                        note.Append(Env.NL);
                    }

                    //	
                    note.Append(GetFeature(MTab.COLUMNNAME_IsReadOnly));
                }

                //	Insert Record Tab
                if (tab.IsInsertRecord == "Y")
                {
                    if (note.Length > 0)
                    {
                        note.Append(Env.NL);
                    }

                    //	
                    note.Append(GetFeature(MTab.COLUMNNAME_IsInsertRecord));
                }

                //	Add as note
                if (note.Length > 0)
                {
                    textConverter.AddNote(note.ToString());
                }

                //	For Fields
                var fields = tab.GetFields(false, source.Get_TrxName());
                if (fields is not null
                    && fields.Length > 0)
                {
                    textConverter.AddSubSection("Fields");
                    //	
                    foreach (var field in fields)
                    {
                        if (field.IsDisplayed != "Y")
                        {
                            continue;
                        }

                        //	Name
                        textConverter.AddSubSubSection(field.Name);
                        //	Description
                        if (!global::Compiere.Util.Util.IsEmpty(field.Description))
                        {
                            textConverter.AddBold("Description");
                            textConverter.NewLine();
                            textConverter.AddText(" ");
                            textConverter.AddItalic(field.Description);
                            textConverter.NewLine();
                        }

                        //	Help
                        if (!global::Compiere.Util.Util.IsEmpty(field.Help))
                        {
                            textConverter.AddBold("Help");
                            textConverter.NewLine();
                            textConverter.AddText(" ");
                            textConverter.AddItalic(field.Help);
                            textConverter.NewLine();
                        }

                        note = new System.Text.StringBuilder();
                        //	Read Only
                        if (field.IsDisplayedGrid == "Y")
                        {
                            note.Append(GetFeature(MField.COLUMNNAME_IsDisplayedGrid));
                        }

                        //	Read Only
                        if (field.IsReadOnly == "Y")
                        {
                            if (note.Length > 0)
                            {
                                note.Append(Env.NL);
                            }

                            //	
                            note.Append(GetFeature(MField.COLUMNNAME_IsReadOnly));
                        }

                        //	Allows Copy
                        if (field.IsAllowCopy == "Y")
                        {
                            if (note.Length > 0)
                            {
                                note.Append(Env.NL);
                            }

                            //	
                            note.Append(GetFeature(MField.COLUMNNAME_IsAllowCopy));
                        }

                        //	Encrypted
                        if (field.IsEncrypted == "Y")
                        {
                            if (note.Length > 0)
                            {
                                note.Append(Env.NL);
                            }

                            //	
                            note.Append(GetFeature(MField.COLUMNNAME_IsEncrypted));
                        }
                    }
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Adds the window to the index.
    /// </summary>
    /// <param name="indexConverter">Index converter, which also implements <see cref="IIndex"/>.</param>
    /// <param name="source">Source window.</param>
    /// <returns><see langword="true"/> when the entry was added.</returns>
    public override bool AddIndex(AbstractTextConverter indexConverter, PO source)
    {
        window = (MWindow)source;
        ((IIndex)indexConverter).AddIndex(window.Name, (GetDocumentName() ?? string.Empty).ToLower(), GetFolderName(), 0);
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
    public override string GetFolderName() => FOLDER_NAME;

    /// <summary>
    /// Document name.
    /// </summary>
    /// <returns>The document name, or the empty string when no window is set.</returns>
    public override string? GetDocumentName()
    {
        if (window is not null)
        {
            return GetValidValue(SUB_FOLDER_NAME + "-" + window.Name);
        }

        //	
        return "";
    }

}
