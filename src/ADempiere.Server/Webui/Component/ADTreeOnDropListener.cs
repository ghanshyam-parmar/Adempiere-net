using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Server.Webui.Component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ADTreeOnDropListener</c> (269 J, partial): the tree drop listener (tree, SimpleTreeModel,
/// MTree, windowNo). The ZK drop event handling (DropEvent data, TreeNode move + MTree update) is not ported - OnEvent logs the event.
/// </summary>
public class ADTreeOnDropListener
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ADTreeOnDropListener));

    /// <summary>The tree (ZK Tree).</summary>
    public object? Tree { get; }

    /// <summary>The tree model.</summary>
    public SimpleTreeModel? Model { get; }

    /// <summary>The MTree (Core).</summary>
    public MTree? MTree { get; }

    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public ADTreeOnDropListener(object? tree, SimpleTreeModel model, MTree mTree, int windowNo)
    {
        Tree = tree;
        Model = model;
        MTree = mTree;
        WindowNo = windowNo;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
        Log.Fine("onEvent " + e);
    }
}

