using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Server.Components;

/// <summary>A menu node of the web client: the Java <c>ADMenuItem</c> (name, description, AD_Menu_ID, type, children) plus the AD_Menu target ids.</summary>
public sealed class WebMenuItem
{
    /// <summary>Name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description.</summary>
    public string? Description { get; set; }

    /// <summary>AD_Menu_ID.</summary>
    public int AdMenuId { get; set; }

    /// <summary>Window, Form, Report, Process, Summary, Task, Workbench (Java <c>printNode</c>).</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>AD_Window_ID.</summary>
    public int WindowId { get; set; }

    /// <summary>AD_Process_ID.</summary>
    public int ProcessId { get; set; }

    /// <summary>Child items.</summary>
    public List<WebMenuItem> Items { get; set; } = [];
}

/// <summary>
/// Loads the menu tree of the logged-in role for the web client - the same ported code as the JSON <c>/api/v1/menu</c>
/// (Java <c>ADService.getADMenu</c>): the role's menu tree id, MTree, prune task/workbench/workflow and node 383, trim, nested items.
/// </summary>
public static class WebMenu
{
    /// <summary>Loads the menu of the context's role.</summary>
    /// <param name="ctx">the logged-in context.</param>
    /// <returns>the top-level menu items.</returns>
    public static List<WebMenuItem> Load(IDictionary<string, object?> ctx)
    {
        var roleId = Env.GetContextAsInt(ctx, "#AD_Role_ID");
        var treeId = DB.GetSQLValue(null,
            "SELECT COALESCE(r.AD_Tree_Menu_ID, ci.AD_Tree_Menu_ID)"
            + " FROM AD_ClientInfo ci INNER JOIN AD_Role r ON (ci.AD_Client_ID=r.AD_Client_ID)"
            + " WHERE AD_Role_ID=?", roleId);
        if (treeId <= 0)
        {
            treeId = 10;
        }

        var tree = new MTree(ctx, treeId, false, null);
        var root = tree.GetRoot();
        if (root is null)
        {
            return [];
        }

        foreach (var node in root.PreorderEnumeration().ToList())
        {
            if (ReferenceEquals(node, root))
            {
                continue;
            }

            //	Java: tasks/workbenches/workflows and the Reset Cache node are not part of the web menu.
            if (node.IsTask() || node.IsWorkbench() || node.IsWorkFlow() || node.GetNode_ID() == 383)
            {
                node.RemoveFromParent();
            }
        }

        tree.TrimTree();
        return Build(root);
    }

    private static List<WebMenuItem> Build(MTreeNode parent)
    {
        var items = new List<WebMenuItem>();
        foreach (var child in parent.GetChildren())
        {
            var type = child.IsWindow() ? "Window"
                : child.IsForm() ? "Form"
                : child.IsReport() ? "Report"
                : child.IsProcess() ? "Process"
                : child.IsSummary() ? "Summary"
                : child.IsTask() ? "Task"
                : child.IsWorkbench() ? "Workbench"
                : child.IsWorkFlow() ? "Workbench"
                : string.Empty;
            var menu = MMenu.GetFromId(Env.GetCtx(), child.GetNode_ID());
            items.Add(new WebMenuItem
            {
                Name = child.Name,
                Description = child.GetDescription(),
                AdMenuId = child.GetNode_ID(),
                Type = type,
                WindowId = menu?.AD_Window_ID ?? 0,
                ProcessId = menu?.AD_Process_ID ?? 0,
                Items = Build(child),
            });
        }

        return items;
    }
}
