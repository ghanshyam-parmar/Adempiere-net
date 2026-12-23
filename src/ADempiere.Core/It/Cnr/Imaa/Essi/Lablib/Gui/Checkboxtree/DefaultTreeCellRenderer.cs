namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The label part of the default checkbox renderer.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution (state-only).</b> Companion type that replaces <c>javax.swing.tree.DefaultTreeCellRenderer</c>,
/// which in Swing is a painted <c>JLabel</c>. The port keeps the parts that carry state — the node text and the three
/// icons — plus <see cref="GetTreeCellRendererComponent"/> so that
/// <see cref="DefaultCheckboxTreeCellRenderer"/> can keep calling it, and drops the painting. This is the documented
/// drawing gap; a UI layer draws the label from <see cref="GetText"/> and the icon properties.
/// </para>
/// <para>Omitted Java members: fonts, borders and the selected/unselected colour table (pure drawing).</para>
/// </remarks>
public class DefaultTreeCellRenderer : TreeCellRenderer
{
    private object? m_openIcon;
    private object? m_closedIcon;
    private object? m_leafIcon;
    private string? m_text;

    /// <summary>Sets the icon for expanded non-leaf nodes (Java <c>setOpenIcon</c>; a Swing icon is an opaque object here).</summary>
    /// <param name="newIcon">The icon, or <c>null</c>.</param>
    public void SetOpenIcon(object? newIcon) => m_openIcon = newIcon;

    /// <summary>Sets the icon for collapsed non-leaf nodes (Java <c>setClosedIcon</c>).</summary>
    /// <param name="newIcon">The icon, or <c>null</c>.</param>
    public void SetClosedIcon(object? newIcon) => m_closedIcon = newIcon;

    /// <summary>Sets the icon for leaf nodes (Java <c>setLeafIcon</c>).</summary>
    /// <param name="newIcon">The icon, or <c>null</c>.</param>
    public void SetLeafIcon(object? newIcon) => m_leafIcon = newIcon;

    /// <summary>The icon for expanded non-leaf nodes (Java <c>getOpenIcon</c>).</summary>
    public object? GetOpenIcon() => m_openIcon;

    /// <summary>The icon for collapsed non-leaf nodes (Java <c>getClosedIcon</c>).</summary>
    public object? GetClosedIcon() => m_closedIcon;

    /// <summary>The icon for leaf nodes (Java <c>getLeafIcon</c>).</summary>
    public object? GetLeafIcon() => m_leafIcon;

    /// <summary>The text to draw, i.e. <c>value.ToString()</c> of the last rendered node (Java label text).</summary>
    public string? GetText() => m_text;

    /// <summary>
    /// Configures the label for one node (Java <c>getTreeCellRendererComponent</c>). The port remembers the text; the
    /// selection/expansion colours are a drawing concern and are not ported.
    /// </summary>
    /// <param name="tree">The tree being rendered.</param>
    /// <param name="value">The node to render.</param>
    /// <param name="selected">Whether the row is selected.</param>
    /// <param name="expanded">Whether the node is expanded.</param>
    /// <param name="leaf">Whether the node is a leaf.</param>
    /// <param name="row">The visible row of the node.</param>
    /// <param name="hasFocus">Whether the tree has the focus.</param>
    public object? GetTreeCellRendererComponent(CheckboxTree tree, object? value, bool selected, bool expanded, bool leaf, int row, bool hasFocus)
    {
        m_text = value?.ToString();
        return this;
    }

    /// <summary>
    /// The size the label would like to have. Java measures the current font; the port has no font metrics, so it
    /// reports an empty size (documented drawing gap).
    /// </summary>
    public TreeSize GetPreferredSize() => new(0, 0);
}
