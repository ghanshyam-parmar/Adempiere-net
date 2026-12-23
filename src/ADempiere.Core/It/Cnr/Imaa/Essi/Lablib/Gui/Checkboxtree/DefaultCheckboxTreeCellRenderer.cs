namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The default renderer of a <see cref="CheckboxTree"/>: a quadristate checkbox followed by a label.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution (state-only).</b> Port of
/// <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.DefaultCheckboxTreeCellRenderer</c>. Java extends <c>javax.swing.JPanel</c>
/// with a <c>FlowLayout</c> and paints a <see cref="QuadristateCheckbox"/> plus a <c>DefaultTreeCellRenderer</c> label.
/// The port keeps both sub-components as state objects and keeps the real logic —
/// <see cref="GetTreeCellRendererComponent"/> translates (checked, greyed) into one of the four checkbox states — and
/// drops the layout/painting, which is the documented drawing gap. The UI layer may set the checkbox bounds so that
/// <see cref="IsOnHotspot"/> works.
/// </para>
/// <para>
/// <b>Omitted members and why.</b> <c>doLayout</c> is commented out in the Java source already; <c>loadIcon</c> is a
/// protected static classpath-resource helper with no icon/image subsystem behind it in the port (and no caller in this
/// library); the <c>JPanel</c> background is kept as a plain state flag.
/// </para>
/// </remarks>
public class DefaultCheckboxTreeCellRenderer : CheckboxTreeCellRenderer
{
    /// <summary>The checkbox part (Java protected field <c>checkBox</c>).</summary>
    protected QuadristateCheckbox m_checkBox = new();

    /// <summary>The label part (Java protected field <c>label</c>).</summary>
    protected DefaultTreeCellRenderer m_label = new();

    private TreeColor? m_background;

    /// <summary>Creates the renderer.</summary>
    public DefaultCheckboxTreeCellRenderer()
    {
        // Java: setLayout(new FlowLayout(FlowLayout.LEFT, 0, 0)); add(checkBox); add(label); — layout and child
        // insertion are drawing concerns and are not ported (documented drawing gap).
        // Java: UIManager.getColor("Tree.textBackground"). The port has no Look-and-Feel, so the theme colour is null
        // (inherit) instead of a concrete colour.
        TreeColor? textBackground = null;
        m_checkBox.SetBackground(textBackground);
        SetBackground(textBackground);
    }

    /// <summary>
    /// The preferred size of the whole cell: the checkbox width plus the label width, and the taller of the two heights,
    /// exactly Java's arithmetic. Both children report a zero size in the port (no font/icon metrics), so the result is
    /// empty — the documented drawing gap.
    /// </summary>
    public TreeSize GetPreferredSize()
    {
        TreeSize d_check = m_checkBox.GetPreferredSize();
        TreeSize d_label = m_label.GetPreferredSize();
        return new TreeSize(d_check.Width + d_label.Width, d_check.Height < d_label.Height ? d_label.Height : d_check.Height);
    }

    /// <summary>
    /// Decorates the renderer for one node, i.e. maps the checking model state to one of the four checkbox states.
    /// </summary>
    /// <param name="tree">The tree being rendered; Java checks <c>tree instanceof CheckboxTree</c>, which the port's
    /// parameter type makes structural.</param>
    /// <param name="value">The node to render.</param>
    /// <param name="selected">Whether the row is selected.</param>
    /// <param name="expanded">Whether the node is expanded.</param>
    /// <param name="leaf">Whether the node is a leaf.</param>
    /// <param name="row">The visible row of the node.</param>
    /// <param name="hasFocus">Whether the tree has the focus.</param>
    public object? GetTreeCellRendererComponent(CheckboxTree tree, object? value, bool selected, bool expanded, bool leaf, int row, bool hasFocus)
    {
        // Most of the rendering is delegated to the wrapped DefaultTreeCellRenderer; the rest depends on the
        // TreeCheckingModel.
        m_label.GetTreeCellRendererComponent(tree, value, selected, expanded, leaf, row, hasFocus);
        TreeCheckingModel checkingModel = tree.GetCheckingModel()!;
        TreePath path = tree.GetPathForRow(row)!;
        m_checkBox.SetEnabled(checkingModel.IsPathEnabled(path));
        bool checkBoxChecked = checkingModel.IsPathChecked(path);
        bool greyed = checkingModel.IsPathGreyed(path);
        if (checkBoxChecked && !greyed)
        {
            m_checkBox.SetState(QuadristateButtonModel.State.Checked);
        }

        if (!checkBoxChecked && greyed)
        {
            m_checkBox.SetState(QuadristateButtonModel.State.GreyUnchecked);
        }

        if (checkBoxChecked && greyed)
        {
            m_checkBox.SetState(QuadristateButtonModel.State.GreyChecked);
        }

        if (!checkBoxChecked && !greyed)
        {
            m_checkBox.SetState(QuadristateButtonModel.State.Unchecked);
        }

        return this;
    }

    /// <summary>
    /// Whether the (x, y) coordinates are on the checkbox (Java <c>isOnHotspot</c>). Java's
    /// <c>checkBox.getBounds().contains(x, y)</c> is preserved; the bounds are assigned by the layout, which the UI layer
    /// must provide through <see cref="QuadristateCheckbox.SetBounds"/>.
    /// </summary>
    /// <param name="x">The x coordinate relative to the cell.</param>
    /// <param name="y">The y coordinate relative to the cell.</param>
    public bool IsOnHotspot(int x, int y) => m_checkBox.GetBounds().Contains(x, y);

    /// <summary>
    /// Sets the background; a Look-and-Feel colour resource is treated as "unset", exactly as Java's override does
    /// (<c>if (color instanceof ColorUIResource) color = null</c>).
    /// </summary>
    /// <param name="color">The colour, or <c>null</c> to inherit.</param>
    public void SetBackground(TreeColor? color)
    {
        if (color is TreeColor uiColor && uiColor.IsUiResource)
        {
            color = null;
        }

        m_background = color;
    }

    /// <summary>The background colour of the renderer panel (Java <c>Component.getBackground</c>).</summary>
    public TreeColor? GetBackground() => m_background;

    /// <summary>Sets the icon used to represent expanded non-leaf nodes (Java <c>setOpenIcon</c>).</summary>
    /// <param name="newIcon">The icon, or <c>null</c>.</param>
    public void SetOpenIcon(object? newIcon) => m_label.SetOpenIcon(newIcon);

    /// <summary>Sets the icon used to represent collapsed non-leaf nodes (Java <c>setClosedIcon</c>).</summary>
    /// <param name="newIcon">The icon, or <c>null</c>.</param>
    public void SetClosedIcon(object? newIcon) => m_label.SetClosedIcon(newIcon);

    /// <summary>Sets the icon used to represent leaf nodes (Java <c>setLeafIcon</c>).</summary>
    /// <param name="newIcon">The icon, or <c>null</c>.</param>
    public void SetLeafIcon(object? newIcon) => m_label.SetLeafIcon(newIcon);
}
