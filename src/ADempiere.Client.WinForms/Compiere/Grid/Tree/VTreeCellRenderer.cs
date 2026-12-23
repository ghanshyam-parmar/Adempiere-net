using Compiere.Apps;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Tree;

/// <summary>
/// Tree cell renderer that displays a context-sensitive icon, name, description and colour for the leaves of the tree.
/// Port of <c>org.compiere.grid.tree.VTreeCellRenderer</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.tree.DefaultTreeCellRenderer</c>, i.e. the renderer <i>is</i> the label component
/// Swing paints for a tree cell; <c>getTreeCellRendererComponent</c> configures that component and returns it. The port
/// keeps the same contract: one reusable <see cref="CLabel"/> (the port's <c>JLabel</c>) is configured and returned, and
/// the Java <c>Component</c> result becomes the returned <see cref="Control"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>DefaultTreeCellRenderer</c>/<c>JLabel</c> → <see cref="CLabel"/>; <c>getTreeCellRendererComponent</c> keeps
/// its name, argument order and meaning.</item>
/// <item><c>JTree</c> → <see cref="TreeView"/>; <c>JTree.getSelectionPath().getLastPathComponent()</c> → the node passed in
/// the <c>value</c> argument. Java passed the tree <i>node</i> (an <c>MTreeNode</c>); the port accepts either that payload,
/// the <see cref="TreeNode"/> whose <see cref="TreeNode.Tag"/> carries it, or a plain value (its
/// <see cref="object.ToString"/> is the text, as Java's <c>convertValueToText</c> did).</item>
/// <item><c>Icon</c> → <see cref="Image"/>; Java's <c>MTreeNode.getIcon()</c> returns an <c>Icon</c> built from the node's
/// image name, while the ported <see cref="MTreeNode.GetIcon()"/> returns that image <i>file name</i>. The renderer
/// resolves the name through the tree's <see cref="TreeView.ImageList"/> (a WinForms image list is keyed by name), and
/// keeps the default leaf icon when the image list has no such entry — the same outcome as Java leaving the
/// <c>DefaultTreeCellRenderer</c> leaf icon in place for a null icon.</item>
/// <item>Java's inherited default icons (<c>TreeLeaf.gif</c>, <c>TreeOpen.gif</c>, <c>TreeClosed.gif</c> from the look and
/// feel) → <see cref="AIcon.TreeLeaf"/>, <see cref="AIcon.TreeOpen"/> and <see cref="AIcon.TreeClosed"/>, the client's
/// Font Awesome substitutes for the same three GIFs.</item>
/// <item><c>Color</c> → <see cref="Color"/>: <c>MTreeNode.getColor()</c> returns the port's <see cref="Rgb"/> value type
/// (the port substitute for <c>java.awt.Color</c>), converted here.</item>
/// <item><c>setText</c>/<c>setIcon</c>/<c>setToolTipText</c>/<c>setForeground</c> → <see cref="Control.Text"/>,
/// <see cref="Label.Image"/>, <see cref="CLabel.ToolTipText"/>, <see cref="Control.ForeColor"/>. Java's
/// <c>setToolTipText</c> needs a <see cref="ToolTip"/> provider to display in WinForms; the <see cref="CLabel"/> carries the
/// text as it does elsewhere in the port.</item>
/// <item><c>TableCellRenderer</c> → the port's renderer marker <see cref="IDataGridViewCellRenderer"/>, which is the only
/// renderer contract the port declares. A <see cref="TreeView"/> has no pluggable cell renderer: it paints nodes itself
/// (owner draw through <see cref="TreeView.DrawNode"/>) or from the node's own text/image/colour, so the returned label is
/// not installed automatically — the caller uses it from the draw handler or copies its state onto the
/// <see cref="TreeNode"/>. That wiring belongs to the (not yet ported) <c>VTreePanel</c>.</item>
/// </list>
/// </remarks>
public sealed class VTreeCellRenderer : IDataGridViewCellRenderer
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -7611138520740658446L;

    /// <summary>The reusable renderer component (Java's renderer is itself the <c>JLabel</c>).</summary>
    private readonly CLabel m_label = new() { AutoSize = false };

    /// <summary>Creates the renderer (Java <c>VTreeCellRenderer()</c>).</summary>
    public VTreeCellRenderer()
    {
    }

    /// <summary>
    /// Returns the component that renders a tree cell. For a leaf it sets the node's icon, name, description and colour;
    /// for a summary node it returns the default appearance (Java <c>getTreeCellRendererComponent</c>).
    /// </summary>
    /// <param name="tree">the tree.</param>
    /// <param name="value">the value: the <see cref="MTreeNode"/> payload, its <see cref="TreeNode"/>, or a plain value.</param>
    /// <param name="selected">whether the cell is selected (Java <c>Selected</c>).</param>
    /// <param name="expanded">whether the node is expanded.</param>
    /// <param name="leaf">whether the node is a leaf.</param>
    /// <param name="row">the row (unused, as in the Java renderer).</param>
    /// <param name="hasFocus">whether the cell has focus (unused, as in the Java renderer).</param>
    /// <returns>the rendering component.</returns>
    public Control GetTreeCellRendererComponent(TreeView tree, object? value, bool selected, bool expanded, bool leaf,
        int row, bool hasFocus)
    {
        ArgumentNullException.ThrowIfNull(tree);
        _ = row;
        _ = hasFocus;

        //	Java: c = (VTreeCellRenderer) super.getTreeCellRendererComponent(...) — the default renderer configured
        //	itself from the tree: text from the value, default colors, open/closed/leaf icon.
        var c = m_label;
        c.Text = GetNodeText(value);
        c.ToolTipText = c.Text;
        c.ForeColor = selected ? SystemColors.HighlightText : tree.ForeColor;
        c.BackColor = selected ? SystemColors.Highlight : Color.Transparent;
        c.Image = GetDefaultIcon(expanded, leaf);

        if (!leaf)
        {
            return c;
        }

        //	We have a leaf
        var nd = GetNode(value);
        if (nd is null)
        {
            //	Java casts the value to MTreeNode and would throw a ClassCastException here.
            return c;
        }

        var icon = GetNodeIcon(tree, nd);
        if (icon is not null)
        {
            c.Image = icon;
        }

        c.Text = nd.Name;
        c.ToolTipText = nd.GetDescription();
        if (!selected)
        {
            c.ForeColor = ToColor(nd.GetColor());
        }

        return c;
    }

    /// <summary>
    /// The default icon of a node: the leaf, open or closed tree icon Java's look and feel supplied (see the class
    /// remarks).
    /// </summary>
    /// <param name="expanded">whether the node is expanded.</param>
    /// <param name="leaf">whether the node is a leaf.</param>
    /// <returns>the image, or <see langword="null"/> when the icon font is unavailable.</returns>
    private static Image? GetDefaultIcon(bool expanded, bool leaf)
        => leaf
            ? AIcon.GetIcon(AIcon.TreeLeaf)
            : expanded
                ? AIcon.GetIcon(AIcon.TreeOpen)
                : AIcon.GetIcon(AIcon.TreeClosed);

    /// <summary>
    /// Resolves the icon Java read from <c>MTreeNode.getIcon()</c>: the ported node returns the image file name, which is
    /// looked up in the tree's image list.
    /// </summary>
    /// <param name="tree">the tree.</param>
    /// <param name="node">the node.</param>
    /// <returns>the image, or <see langword="null"/>.</returns>
    private static Image? GetNodeIcon(TreeView tree, MTreeNode node)
    {
        var name = node.GetIcon();
        var images = tree.ImageList?.Images;
        if (name is null || images is null || !images.ContainsKey(name))
        {
            return null;
        }

        return images[name];
    }

    /// <summary>The text of a tree value (Java's <c>convertValueToText</c> on the default renderer).</summary>
    /// <param name="value">the value.</param>
    /// <returns>the text.</returns>
    private static string GetNodeText(object? value) => value switch
    {
        TreeNode viewNode => viewNode.Text,
        MTreeNode node => node.Name,
        null => string.Empty,
        _ => value?.ToString() ?? string.Empty,
    };

    /// <summary>The dictionary node of a tree value.</summary>
    /// <param name="value">the value.</param>
    /// <returns>the node, or <see langword="null"/> when the value carries none.</returns>
    private static MTreeNode? GetNode(object? value) => value switch
    {
        MTreeNode node => node,
        TreeNode viewNode => viewNode.Tag as MTreeNode,
        _ => null,
    };

    /// <summary>Converts the node colour (<c>java.awt.Color</c> → <see cref="Rgb"/>) to a WinForms colour.</summary>
    /// <param name="rgb">the colour.</param>
    /// <returns>the colour.</returns>
    private static Color ToColor(Rgb rgb) => Color.FromArgb(rgb.Red, rgb.Green, rgb.Blue);
}
