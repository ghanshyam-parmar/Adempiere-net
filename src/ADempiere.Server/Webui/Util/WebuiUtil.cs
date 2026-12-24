using Compiere.Model;

namespace Adempiere.Server.Webui.Util;

/// <summary>
/// Port of <c>org.adempiere.webui.util.ADClassNameMap</c> (31 J): maps Swing window class names to the webui class names.
/// </summary>
public static class ADClassNameMap
{
    private static readonly Dictionary<string, string> Map = new()
    {
        ["org.compiere.apps.wf.WFPanel"] = "org.adempiere.webui.apps.wf.WFEditor",
    };

    /// <summary>Looks up the webui class of a source class (Java <c>get</c>).</summary>
    public static string? Get(string src) => Map.TryGetValue(src, out var target) ? target : null;

    /// <summary>Adds a mapping (Java <c>add</c>).</summary>
    public static void Add(string src, string target) => Map[src] = target;
}

/// <summary>Port of <c>org.adempiere.webui.util.IServerPushCallback</c> (29 J): the server-push callback.</summary>
public interface IServerPushCallback
{
    /// <summary>Updates the UI (Java <c>updateUI</c>).</summary>
    void UpdateUI();
}

/// <summary>
/// Port of <c>org.adempiere.webui.util.TreeItemAction</c> (30 J). The Java <c>org.zkoss.zul.Treeitem</c> parameter has no .NET
/// counterpart - the port takes the tree item as <see cref="object"/>.
/// </summary>
public interface TreeItemAction
{
    /// <summary>Runs the action on a tree item (Java <c>run(Treeitem)</c>).</summary>
    void Run(object? treeItem);
}

/// <summary>
/// Port of <c>org.adempiere.webui.util.TreeNodeAction</c> (30 J). The Java <c>org.zkoss.zul.SimpleTreeNode</c> parameter has no .NET
/// counterpart - the port takes the tree node as <see cref="object"/>.
/// </summary>
public interface TreeNodeAction
{
    /// <summary>Runs the action on a tree node (Java <c>run(SimpleTreeNode)</c>).</summary>
    void Run(object? treeNode);
}

/// <summary>Port of <c>org.adempiere.webui.util.MUserPreference</c> (33 J): a preference row with client/org forced to 0/0.</summary>
public class MUserPreference : MPreference
{
    /// <summary>Creates the preference (Java ctor: setClientOrg(0, 0)).</summary>
    public MUserPreference(IDictionary<string, object?> ctx, int adPreferenceId, string? trxName)
        : base(ctx, adPreferenceId, trxName)
    {
        SetClientOrg(0, 0);
    }
}
