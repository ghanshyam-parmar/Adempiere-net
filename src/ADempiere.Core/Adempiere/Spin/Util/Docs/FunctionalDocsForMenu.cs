using Adempiere.Model;
using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Spin.Util.Docs;

/// <summary>
/// Documentation generator for the Menu entity (reStructuredText functional guide).
/// Line-for-line port of <c>org.spin.util.docs.FunctionalDocsForMenu</c> (154 Java lines); Java package
/// <c>org.spin.util.docs</c> → C# namespace <see cref="Adempiere.Spin.Util.Docs"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from the now ported <see cref="AbstractDocumentationSource"/> (Java
/// <c>extends AbstractDocumentationSource</c>), so <see cref="AbstractDocumentationSource.GetFeature"/> and
/// <see cref="AbstractDocumentationSource.GetValidValue"/> are inherited (see the base class rebase note).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Missing generated constant</b>: the domain generator does not emit reference-list constants,
/// so <c>MMenu.ACTION_AD_Reference_ID</c> is declared here with the Java value <c>104</c>
/// (<c>X_AD_Menu.ACTION_AD_Reference_ID</c>).</description></item>
/// <item><description><b>Menu parent path</b>: Java passes the literal <c>"AD_Menu_ID"</c> as the table name to
/// <c>MTree.getDefaultTreeIdFromTableName</c> (an upstream typo for <c>"AD_Menu"</c>: it matches no
/// <c>AD_Table.TableName</c>, so the tree id stays <c>0</c> and the parent loop exits after the current menu). The port
/// keeps the literal and therefore the behaviour.</description></item>
/// <item><description><c>menu.getAD_Window()</c>/<c>menu.getAD_Browse()</c>/<c>menu.getAD_Form()</c>: the generated
/// foreign-key navigation getters are not emitted by the C# generator (only the <c>*_ID</c> columns). The Java getters
/// load the referenced PO for that id; the port uses <see cref="MWindow.Get(IDictionary{string,object?},int)"/>,
/// <c>MBrowse.get(ctx, id)</c> and <see cref="MForm"/> by id (the substitution the ported <c>ASPGenerateLevel</c> uses for
/// the same menu actions).</description></item>
/// <item><description><c>java.io.File.separator</c> → <see cref="Path.DirectorySeparatorChar"/>; <c>java.util.List</c> →
/// <see cref="List{T}"/> of <see cref="MMenu"/>; <c>MMenu.getFromId(ctx, id)</c> →
/// <see cref="MMenu.GetFromId(IDictionary{string,object?},int)"/>; <c>Util.isEmpty</c> →
/// <c>global::Compiere.Util.Util.IsEmpty</c>.</description></item>
/// <item><description>The Java <c>action.equals(...)</c> tests are kept as <c>menu.Action!.Equals(...)</c>, so a null
/// action still throws as in Java; the last <c>internalReference</c> is dereferenced with <c>!</c> after Java's
/// <c>Util.isEmpty</c> guard, exactly where Java dereferences it.</description></item>
/// <item><description><c>getDocumentName()</c> returns <see langword="null"/> in Java while no menu is set; the port
/// keeps that (<see cref="GetDocumentName"/> is nullable).</description></item>
/// </list>
/// </remarks>
public class FunctionalDocsForMenu : AbstractDocumentationSource
{
    /// <summary>
    /// Creates the documentation generator.
    /// </summary>
    public FunctionalDocsForMenu()
    {
        //	 Constructor
    }

    /// <summary>Document.</summary>
    private MMenu? menu;

    /// <summary>Sub-Folder Name.</summary>
    public const string SUB_FOLDER_NAME = "menu";

    /// <summary>Folder Name.</summary>
    public static readonly string FOLDER_NAME = "functional-guide" + Path.DirectorySeparatorChar + SUB_FOLDER_NAME;

    /// <summary>
    /// Java's <c>X_AD_Menu.ACTION_AD_Reference_ID</c> (generated reference-list constant, absent from the port's
    /// generated rows).
    /// </summary>
    private const int ACTION_AD_Reference_ID = 104;

    /// <inheritdoc />
    public override bool CreateDocumentation(AbstractTextConverter textConverter, PO source)
    {
        menu = (MMenu)source;
        //	Add link from internal reference
        textConverter.AddHeaderIndexName((GetFolderName() + "/" + GetDocumentName()).ToLower());
        //	Add Name
        textConverter.AddSection(menu.Name);
        textConverter.NewLine();
        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(menu.Description))
        {
            textConverter.AddText(menu.Description);
            textConverter.NewLine();
        }
        var menuList = new List<MMenu>();
        var currentMenuId = menu.AD_Menu_ID;
        var parentId = 0;
        var treeId = MTree.GetDefaultTreeIdFromTableName(menu.AD_Client_ID, "AD_Menu_ID");
        //	Add current
        menuList.Add(menu);
        do
        {
            parentId = DB.GetSQLValue(menu.Get_TrxName(), "SELECT Parent_ID "
                + "FROM AD_TreeNodeMM "
                + "WHERE AD_Tree_ID = ? AND Node_ID = ?", treeId, currentMenuId);
            if (parentId > 0)
            {
                currentMenuId = parentId;
                menuList.Add(MMenu.GetFromId(menu.GetCtx(), currentMenuId)!);
            }
        }
        while (parentId > 0);
        //	Write Path
        textConverter.AddSubSection("Menu Path");
        for (int index = menuList.Count - 1, level = 0; index >= 0; index--, level++)
        {
            var menuItem = menuList[index];
            textConverter.AddQuote(menuItem.Name, level);
        }
        //	
        textConverter.NewLine();
        //	Window Type
        textConverter.AddSubSubSection("Menu Type");
        textConverter.AddBold(MRefList.GetListName(source.GetCtx(), ACTION_AD_Reference_ID, menu.Action));
        textConverter.NewLine();
        //	Sales Transaction
        if (menu.IsSOTrx == "Y")
        {
            textConverter.AddNote(GetFeature(MWindow.COLUMNNAME_IsSOTrx));
        }
        textConverter.NewLine();
        string? internalReference = null;
        string? validName = null;
        string? showName = null;
        if (menu.Action!.Equals(MMenu.ACTION_Process))
        {
            var process = MProcess.Get(menu.GetCtx(), menu.AD_Process_ID);
            validName = GetValidValue(process.Value!);
            showName = process.Name;
            internalReference = ".." + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar
                + FunctionalDocsForProcess.FOLDER_NAME + Path.DirectorySeparatorChar
                + FunctionalDocsForProcess.SUB_FOLDER_NAME + "-" + validName;
        }
        else if (menu.Action!.Equals(MMenu.ACTION_Window))
        {
            var window = MWindow.Get(menu.GetCtx(), menu.AD_Window_ID);
            validName = GetValidValue(window.Name!);
            showName = window.Name;
            internalReference = ".." + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar
                + FunctionalDocsForWindow.FOLDER_NAME + Path.DirectorySeparatorChar
                + FunctionalDocsForWindow.SUB_FOLDER_NAME + "-" + validName;
        }
        else if (menu.Action!.Equals(MMenu.ACTION_SmartBrowse))
        {
            var browse = MBrowse.get(menu.GetCtx(), menu.AD_Browse_ID);
            validName = GetValidValue(browse.Name!);
            showName = browse.Name;
            internalReference = ".." + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar
                + FunctionalDocsForSmartBrowse.FOLDER_NAME + Path.DirectorySeparatorChar
                + FunctionalDocsForSmartBrowse.SUB_FOLDER_NAME + "-" + validName;
        }
        else if (menu.Action!.Equals(MMenu.ACTION_Form))
        {
            var form = new MForm(menu.GetCtx(), menu.AD_Form_ID, menu.Get_TrxName());
            validName = GetValidValue(form.Name!);
            showName = form.Name;
            internalReference = ".." + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar
                + FunctionalDocsForForm.FOLDER_NAME + Path.DirectorySeparatorChar
                + FunctionalDocsForForm.SUB_FOLDER_NAME + "-" + validName;
        }
        //	Validate null
        if (!global::Compiere.Util.Util.IsEmpty(internalReference))
        {
            textConverter.AddSeeAlso(showName, internalReference!.ToLower());
        }
        return true;
    }

    /// <inheritdoc />
    public override bool AddIndex(AbstractTextConverter indexConverter, PO source)
    {
        menu = (MMenu)source;
        ((IIndex)indexConverter).AddIndex(menu.Name, GetDocumentName()!.ToLower(), GetFolderName(), 0);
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
        if (menu is not null)
        {
            return GetValidValue(SUB_FOLDER_NAME + "-" + menu.Name);
        }

        //	
        return null;
    }
}
