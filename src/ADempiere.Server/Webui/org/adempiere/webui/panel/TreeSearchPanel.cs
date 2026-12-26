using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.TreeSearchPanel</c> (289 J, partial): the tree search panel.</summary>
public class TreeSearchPanel : Component.Panel
{
    /// <summary>The tree (ZK Tree).</summary>
    public object? Tree { get; }

    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public TreeSearchPanel(object? tree, string? @event = null, int windowNo = 0)
    {
        Tree = tree;
        this.windowNo = windowNo;
    }

    /// <summary>Java <c>initialise()</c>.</summary>
    public void initialise()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>onPostSelect()</c>.</summary>
    public void onPostSelect()
    {
    }

    /// <summary>Java <c>onChange(Event)</c>: re-runs the tree search.</summary>
    public void onChange(object? eventArg)
    {
    }

    /// <summary>Java <c>run()</c>: executes the tree search filter.</summary>
    public void run()
    {
    }
}
