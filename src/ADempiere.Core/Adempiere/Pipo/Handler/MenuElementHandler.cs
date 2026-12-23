using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export a menu subtree: every parent application of the menu, then the application and its children.
/// Port of <c>org.adempiere.pipo.handler.MenuElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the Java <c>@Override create</c>
/// hides the non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>(PackOut) ctx.get("PackOutProcess")</c> is read through the dictionary indexer; a missing entry casts to
/// <see langword="null"/> and fails on first use, as the Java cast does.</item>
/// <item><c>MMenu.getFromId</c> → <see cref="MMenu.GetFromId"/> (a missing id yields <see langword="null"/> where Java
/// would throw a <c>NullPointerException</c> on the next getter, hence the null-forgiving operator);
/// <c>menu.isSummary()</c> is the generated <c>AD_Menu.IsSummary</c> flag (<c>"Y"</c>);
/// <c>MTree.getDefaultTreeIdFromTableId(clientId, tableId)</c> is ported with the same two-argument signature;
/// <c>DB.getSQLValueEx</c>/<c>getIDsEx</c> → <see cref="DB.GetSQLValueEx"/>/<see cref="DB.GetIDsEx"/> with a
/// <see langword="null"/> transaction name, as Java passes none.</item>
/// </list>
/// </remarks>
public class MenuElementHandler : GenericPOHandler
{
    /// <summary>Create the menu element (parents first, then the application and its children).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var menuId = Env.GetContextAsInt(ctx, "AD_Menu_ID");
        //	All parents
        CreateParentApplication(ctx, document, menuId);
        //	All childs
        CreateApplicationAndChild(ctx, document, menuId);
    }

    /// <summary>Create the parent applications of a menu.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    /// <param name="menuId">AD_Menu_ID.</param>
    private void CreateParentApplication(IDictionary<string, object?> ctx, XmlWriter document, int menuId)
    {
        var packOut = (PackOut)ctx["PackOutProcess"]!;
        var menu = MMenu.GetFromId(ctx, menuId)!;
        //	Create reference if exists
        CreateReference(menu, packOut, document);
        //	Get default tree
        var defaultTreeId = MTree.GetDefaultTreeIdFromTableId(menu.AD_Client_ID, I_AD_Menu.Table_ID);
        //	Create Parent
        packOut.CreateGenericPO(document, menu);
        var childSql = "SELECT m.AD_Menu_ID "
                       + "FROM AD_Menu m "
                       + "WHERE EXISTS(SELECT 1 FROM AD_TreeNodeMM tnm "
                       + "			WHERE tnm.Parent_ID = m.AD_Menu_ID "
                       + "			AND tnm.AD_Tree_ID = " + defaultTreeId + " "
                       + "			AND tnm.Node_ID = ?)";
        var parentId = DB.GetSQLValueEx(null, childSql, menu.AD_Menu_ID);
        if (parentId > 0)
        {
            CreateParentApplication(ctx, document, parentId);
        }
    }

    /// <summary>Create the application of a menu and, when it is a summary, its children recursively.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    /// <param name="menuId">AD_Menu_ID.</param>
    private void CreateApplicationAndChild(IDictionary<string, object?> ctx, XmlWriter document, int menuId)
    {
        var packOut = (PackOut)ctx["PackOutProcess"]!;
        var menu = MMenu.GetFromId(ctx, menuId)!;
        var defaultTreeId = MTree.GetDefaultTreeIdFromTableId(menu.AD_Client_ID, I_AD_Menu.Table_ID);
        if (menu.IsSummary == "Y")
        {
            //	Create Menu
            packOut.CreateGenericPO(document, menu);
            var childSql = "SELECT m.AD_Menu_ID "
                           + "FROM AD_Menu m "
                           + "WHERE EXISTS(SELECT 1 FROM AD_TreeNodeMM tnm "
                           + "			WHERE tnm.Node_ID = m.AD_Menu_ID "
                           + "			AND tnm.AD_Tree_ID = " + defaultTreeId + " "
                           + "			AND tnm.Parent_ID = ?)";
            var ids = DB.GetIDsEx(null, childSql, menu.AD_Menu_ID);
            foreach (var id in ids)
            {
                //	Recursive call
                CreateApplicationAndChild(ctx, document, id);
            }
        }
        else
        {
            CreateReference(menu, packOut, document);
        }
    }

    /// <summary>Create the application element a menu points to, followed by the menu itself.</summary>
    /// <param name="menu">Menu row.</param>
    /// <param name="packOut">Pack-out process.</param>
    /// <param name="document">Output writer.</param>
    private void CreateReference(MMenu menu, PackOut packOut, XmlWriter document)
    {
        if (menu.AD_Window_ID == 0
            && menu.AD_Workflow_ID == 0
            && menu.AD_Task_ID == 0
            && menu.AD_Process_ID == 0
            && menu.AD_Form_ID == 0
            && menu.AD_Browse_ID == 0
            && menu.AD_Workbench_ID == 0)
        {
            return;
        }

        //	Default
        // Call CreateWindow.
        if (menu.AD_Window_ID > 0)
        {
            packOut.CreateWindow(menu.AD_Window_ID, document);
        }
        // Call CreateProcess.
        else if (menu.AD_Process_ID > 0)
        {
            packOut.CreateProcess(menu.AD_Process_ID, document);
        }
        // Call CreateTask.
        else if (menu.AD_Task_ID > 0)
        {
            packOut.CreateTask(menu.AD_Task_ID, document);
        }
        // Call CreateForm.
        else if (menu.AD_Form_ID > 0)
        {
            packOut.CreateForm(menu.AD_Form_ID, document);
        }
        // Call CreateBrowse.
        else if (menu.AD_Browse_ID > 0)
        {
            packOut.CreateBrowse(menu.AD_Browse_ID, document);
        }
        // Call CreateWorkflow
        else if (menu.AD_Workflow_ID > 0)
        {
            packOut.CreateWorkflow(menu.AD_Workflow_ID, document);
        }

        //	Create Menu
        packOut.CreateGenericPO(document, menu);
    }
}
