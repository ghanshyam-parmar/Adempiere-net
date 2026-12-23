using System.Windows.Forms.Layout;

namespace Compiere.Apps;

/// <summary>
/// Application layout manager: places fields on a row/column grid, and sizes and stretches the columns to the container
/// width. Port of <c>org.compiere.apps.ALayout</c>.
/// </summary>
/// <remarks>
/// <para>Java's layout manager is used by the client panels as <c>panel.setLayout(new ALayout())</c> followed by
/// <c>panel.add(field, new ALayoutConstraint(row, col))</c>, where a <c>null</c> constraint appends the field to the end of
/// the last row. Both halves are reproduced: <see cref="AddLayoutComponent(Control, object)"/> takes the constraint and
/// <see cref="LayoutContainer"/> computes every child's bounds from it.</para>
/// <para><b>Layout-manager substitution (documented mapping):</b> <c>java.awt.LayoutManager2</c> is mapped to
/// <see cref="LayoutEngine"/> — the WinForms type a <see cref="Control"/> asks for its children's bounds
/// (<see cref="Control.LayoutEngine"/> is virtual, and the ported <see cref="Compiere.Swing.CPanel"/> returns the engine
/// given to its constructor). The two interfaces carry the same information:</para>
/// <list type="table">
/// <item><term>Java</term><description>C#</description></item>
/// <item><term><c>addLayoutComponent(String, Component)</c></term><description><see cref="AddLayoutComponent(string, Control)"/></description></item>
/// <item><term><c>addLayoutComponent(Component, Object)</c></term><description><see cref="AddLayoutComponent(Control, object)"/></description></item>
/// <item><term><c>removeLayoutComponent(Component)</c></term><description><see cref="RemoveLayoutComponent(Control)"/></description></item>
/// <item><term><c>preferredLayoutSize/minimumLayoutSize/maximumLayoutSize(Container)</c></term><description><see cref="PreferredLayoutSize"/>/<see cref="MinimumLayoutSize"/>/<see cref="MaximumLayoutSize"/></description></item>
/// <item><term><c>layoutContainer(Container)</c></term><description><see cref="LayoutContainer"/>; also reached automatically through <see cref="Layout"/></description></item>
/// <item><term><c>getLayoutAlignmentX/Y</c>, <c>invalidateLayout</c></term><description><see cref="GetLayoutAlignmentX"/>/<see cref="GetLayoutAlignmentY"/>/<see cref="InvalidateLayout"/></description></item>
/// </list>
/// <para>Usage: <c>var layout = new ALayout(); var panel = new CPanel(layout); panel.Controls.Add(field1);
/// layout.AddLayoutComponent(field1, new ALayoutConstraint(0, 0)); layout.AddLayoutComponent(field2, null);</c> —
/// WinForms' <c>Controls.Add</c> has no constraint argument, so the constraint is registered on the layout itself; the
/// container still has to hold the children (which <see cref="CheckComponents"/> also does implicitly for children that
/// were added without a constraint, exactly as Java did).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Component</c> → <see cref="Control"/>; <c>java.awt.Container</c> → <see cref="Control"/> (the port has
/// one container type); <c>Dimension</c> → <see cref="Size"/>; <c>Insets</c> → <see cref="Control.Padding"/>
/// (the port's border insets, see <c>BorderSupport</c>).</item>
/// <item><c>Component.getPreferredSize()</c> → <see cref="Control.PreferredSize"/>; <c>getMinimumSize()</c> →
/// <see cref="Control.MinimumSize"/> when one is set, else the preferred size (Java's default); <c>getMaximumSize()</c> →
/// <see cref="Control.MaximumSize"/> when one is set, else <c>short.MaxValue</c> in both axes — the value Java's
/// <c>Component.getMaximumSize</c> returns when no maximum is set. WinForms has no layout maximum, so this is the closest
/// equivalent and only feeds <see cref="MaximumLayoutSize"/>.</item>
/// <item><c>parent.getSize()</c> → <see cref="Control.ClientSize"/> (the Java size the layout fits into is the client
/// area); <c>component.setBounds(...)</c> → <see cref="Control.SetBounds(int, int, int, int)"/>.</item>
/// <item><c>m_data.keySet().toArray()</c> + <c>Arrays.sort</c> → <see cref="Dictionary{TKey,TValue}.Keys"/> copied to an
/// <see cref="Array"/> and sorted; <see cref="ALayoutConstraint"/> implements <see cref="IComparable"/>, so the order is
/// row-then-column as in Java.</item>
/// <item><c>ALayoutCollection</c> is package-private in Java and <see langword="internal"/> in the port; the field keeps the
/// Java name <c>m_data</c>.</item>
/// <item><c>serialVersionUID</c>: Java's source declares none, so no constant is ported.</item>
/// <item><b>Re-entrancy guard</b> (port-only): assigning child bounds raises WinForms layout notifications, which would
/// call back into <see cref="Layout"/>. The private <c>m_layouting</c> flag makes the inner call a no-op, which is what
/// Swing's single-threaded layout pass guaranteed. Java's layout arithmetic itself is unchanged.</item>
/// </list>
/// <para><b>Faithfully kept Java defect:</b> in <see cref="CalculateLayoutSize"/> the Java source accumulates
/// <c>maxWidth += Math.Max(maxWidth, width)</c> (it never assigns <c>maxWidth = Math.Max(...)</c>), so the preferred width
/// grows by one running maximum per row. The port keeps the identical expression rather than silently changing the layout
/// result; the Java comment shows no intent to fix it.</para>
/// </remarks>
public class ALayout : LayoutEngine
{
    /// <summary>Data storage (Java <c>m_data</c>).</summary>
    private readonly ALayoutCollection m_data = new();

    /// <summary>Horizontal space: top, between rows, bottom (Java <c>m_spaceH</c>).</summary>
    private int m_spaceH;

    /// <summary>Vertical space: left, between columns, right (Java <c>m_spaceV</c>).</summary>
    private int m_spaceV;

    /// <summary>Whether fields are fully filled instead of keeping their preferred width (Java <c>m_colFill</c>).</summary>
    private bool m_colFill;

    /// <summary>Port-only guard against the WinForms layout re-entrancy described in the class remarks.</summary>
    private bool m_layouting;

    /// <summary>
    /// Creates the layout with a spacing of 2 and filled columns (Java <c>ALayout()</c>).
    /// </summary>
    public ALayout()
        : this(2, 4, true)
    {
    }

    /// <summary>
    /// Creates the layout (Java <c>ALayout(int, int, boolean)</c>).
    /// </summary>
    /// <param name="spaceH">horizontal space (top, between rows, bottom).</param>
    /// <param name="spaceV">vertical space (left, between columns, right).</param>
    /// <param name="colFill">whether fields are fully filled rather than kept at their preferred size.</param>
    public ALayout(int spaceH, int spaceV, bool colFill)
    {
        SetSpaceH(spaceH);
        SetSpaceV(spaceV);
        m_colFill = colFill;
    }

    /// <summary>
    /// Lays out a container (the WinForms entry point for <c>LayoutManager.layoutContainer</c>): the container's children
    /// get the bounds computed from their <see cref="ALayoutConstraint"/>.
    /// </summary>
    /// <param name="container">the container being laid out.</param>
    /// <param name="layoutEventArgs">the layout event arguments (unused, as in Java).</param>
    /// <returns><see langword="true"/> when the container was a <see cref="Control"/> and its children were laid out;
    /// <see langword="false"/> otherwise (the Java layout manager was only ever installed on an AWT container).</returns>
    public override bool Layout(object container, LayoutEventArgs layoutEventArgs)
    {
        _ = layoutEventArgs;
        if (container is not Control parent)
        {
            return false;
        }

        LayoutContainer(parent);
        return true;
    }

    /// <summary>
    /// Initialises the layout of one child; <c>LayoutManager2</c> has no such step, so this is a no-op and only exists so a
    /// caller can install the engine on a container.
    /// </summary>
    /// <param name="child">the child being added.</param>
    /// <param name="specified">which bounds were specified.</param>
    public override void InitLayout(object child, BoundsSpecified specified)
    {
        //	Java's LayoutManager2 interface has no counterpart to LayoutEngine.InitLayout.
        _ = child;
        _ = specified;
    }

    /// <summary>
    /// Adds a component to the layout with a <see langword="null"/> constraint (Java
    /// <c>addLayoutComponent(String, Component)</c>); the name is ignored, as in Java.
    /// </summary>
    /// <param name="name">the name associated with the component — ignored.</param>
    /// <param name="comp">the component to add.</param>
    public void AddLayoutComponent(string? name, Control comp)
    {
        _ = name;
        AddLayoutComponent(comp, null);
    }

    /// <summary>
    /// Adds the component to the layout with the given constraint. A constraint that is not an
    /// <see cref="ALayoutConstraint"/> is treated as <see langword="null"/>, and a <see langword="null"/> constraint appends
    /// the component to the next column of the last row (Java <c>addLayoutComponent(Component, Object)</c>).
    /// </summary>
    /// <param name="component">the component to add.</param>
    /// <param name="constraint">where and how the component is added; the <see cref="ALayoutConstraint"/> or
    /// <see langword="null"/>.</param>
    public void AddLayoutComponent(Control component, object? constraint)
    {
        ArgumentNullException.ThrowIfNull(component);
        var con = constraint as ALayoutConstraint;
        //
        m_data.Put(con, component);
    }

    /// <summary>
    /// Removes a component from the layout (Java <c>removeLayoutComponent(Component)</c>).
    /// </summary>
    /// <param name="comp">the component to remove, or <see langword="null"/>.</param>
    public void RemoveLayoutComponent(Control? comp)
    {
        if (comp is null || !m_data.ContainsValue(comp))
        {
            return;
        }

        foreach (var key in m_data.Keys.ToArray())
        {
            if (Equals(m_data[key], comp))
            {
                m_data.Remove(key);
                return;
            }
        }
    }

    /// <summary>
    /// The preferred size of the layout for a container (Java <c>preferredLayoutSize</c>).
    /// </summary>
    /// <param name="parent">the container to be laid out.</param>
    /// <returns>the preferred size.</returns>
    public Size PreferredLayoutSize(Control parent) => CalculateLayoutSize(parent, 'P');

    /// <summary>
    /// The minimum size of the layout for a container (Java <c>minimumLayoutSize</c>).
    /// </summary>
    /// <param name="parent">the container to be laid out.</param>
    /// <returns>the minimum size.</returns>
    public Size MinimumLayoutSize(Control parent) => CalculateLayoutSize(parent, 'm');

    /// <summary>
    /// The maximum size of the layout for a container (Java <c>maximumLayoutSize</c>).
    /// </summary>
    /// <param name="parent">the container to be laid out.</param>
    /// <returns>the maximum size.</returns>
    public Size MaximumLayoutSize(Control parent) => CalculateLayoutSize(parent, 'M');

    /// <summary>
    /// Calculates a layout size (Java <c>calculateLayoutSize</c>).
    /// </summary>
    /// <param name="parent">the parent container.</param>
    /// <param name="how"><c>P</c> = preferred, <c>M</c> = maximum, otherwise minimum.</param>
    /// <returns>the size.</returns>
    private Size CalculateLayoutSize(Control parent, char how)
    {
        CheckComponents(parent);
        //	--	Create 2D Dimension Array.
        var rows = GetRowCount();
        var cols = GetColCount();
        var dim = new Size?[rows, cols];
        //
        var keys = SortedKeys();
        foreach (var key in keys)
        {
            var constraint = (ALayoutConstraint)key;
            var component = m_data[key] as Control;
            if (component is null)
            {
                continue;
            }

            var d = GetSize(component, how);
            if (component.Visible)
            {
                dim[constraint.GetRow(), constraint.GetCol()] = d;
            }
            else
            {
                dim[constraint.GetRow(), constraint.GetCol()] = null;
            }
        }

        //	--	Calculate 2D Dimension Size.
        var insets = parent.Padding;
        var retValue = new Size(insets.Left + insets.Right, insets.Top + insets.Bottom);
        retValue.Height += m_spaceH;
        retValue.Width += m_spaceV;
        var maxWidth = 0;
        for (var r = 0; r < rows; r++)
        {
            var height = 0;
            var width = 0;
            for (var c = 0; c < cols; c++)
            {
                if (dim[r, c] is { } d)
                {
                    width += d.Width;
                    height = Math.Max(height, d.Height);
                }

                width += m_spaceV;
            }	//	for all columns

            retValue.Height += height + m_spaceH;
            //	Java: maxWidth += Math.Max(maxWidth, width); — kept verbatim (see the class remarks).
            maxWidth += Math.Max(maxWidth, width);
        }	//	for all rows

        retValue.Width += maxWidth;
        return retValue;
    }

    /// <summary>
    /// Lays out the specified container: column widths and row heights are computed from the preferred sizes, the columns
    /// are stretched or squeezed to the container width (squeezing is limited to 50 %) and every child is placed at its
    /// constraint's position (Java <c>layoutContainer</c>).
    /// </summary>
    /// <param name="parent">the container to be laid out.</param>
    /// <remarks>
    /// Children are positioned with <see cref="Control.SetBounds(int, int, int, int)"/>, so a child must not be docked or
    /// anchored by WinForms at the same time — the same rule Java had (the layout manager owned the bounds).
    /// </remarks>
    public void LayoutContainer(Control parent)
    {
        if (m_layouting)
        {
            //	Port-only guard (see the class remarks).
            return;
        }

        m_layouting = true;
        try
        {
            LayoutContainerCore(parent);
        }
        finally
        {
            m_layouting = false;
        }
    }

    /// <summary>Body of <see cref="LayoutContainer"/> (Java <c>layoutContainer</c>).</summary>
    /// <param name="parent">the container to be laid out.</param>
    private void LayoutContainerCore(Control parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        CheckComponents(parent);
        //	--	Create 2D Component Array.
        var rows = GetRowCount();
        var cols = GetColCount();
        var com = new Control?[rows, cols];
        //
        var keys = SortedKeys();
        foreach (var key in keys)
        {
            var constraint = (ALayoutConstraint)key;
            var component = m_data[key] as Control;
            if (component is not null && component.Visible)
            {
                com[constraint.GetRow(), constraint.GetCol()] = component;
            }
            else
            {
                com[constraint.GetRow(), constraint.GetCol()] = null;
            }
        }

        //	--	Calculate Column Size.
        var colWidth = new int[cols];
        var rowHeight = new int[rows];
        var columnWidth = m_spaceV;
        for (var c = 0; c < cols; c++)
        {
            var width = 0;
            for (var r = 0; r < rows; r++)
            {
                var component = com[r, c];
                if (component is not null)
                {
                    width = Math.Max(width, component.PreferredSize.Width);
                    rowHeight[r] = Math.Max(rowHeight[r], component.PreferredSize.Height);
                }
            }

            colWidth[c] = width;
            columnWidth += width + m_spaceV;
        }

        //	--	Stretch/Squeeze Columns to fit target width.
        var parentWidth = parent.ClientSize.Width;
        var multiplier = (double)parentWidth / (double)columnWidth;
        if (multiplier < .5)	//	limit squeezing
        {
            multiplier = .5;
        }

        for (var c = 0; c < cols; c++)
        {
            colWidth[c] = (int)(colWidth[c] * multiplier);
        }

        var spaceV = (int)(m_spaceV * multiplier);

        //	--	Lay out components.
        var insets = parent.Padding;
        var posH = insets.Top + m_spaceH;
        for (var r = 0; r < rows; r++)
        {
            var posV = insets.Left + spaceV;
            var height = 0;
            for (var c = 0; c < cols; c++)
            {
                var component = com[r, c];
                if (component is not null)
                {
                    var ps = component.PreferredSize;
                    var w = ps.Width;
                    if (m_colFill || w > colWidth[c])	//	limit or stretch
                    {
                        w = colWidth[c];
                    }

                    var h = ps.Height;
                    var topSpace = 0;
                    if (h < rowHeight[r])	//	push a little bit lower
                    {
                        topSpace = (rowHeight[r] - h) / 3;
                    }

                    height = Math.Max(height, h);
                    component.SetBounds(posV, posH + topSpace, w, h);
                }

                posV += colWidth[c] + spaceV;
            }	//	for all columns

            posH += height + m_spaceH;
        }	//	for all rows
    }

    /// <summary>
    /// The alignment of the layout along the x axis (Java <c>getLayoutAlignmentX</c>).
    /// </summary>
    /// <param name="target">the target container (unused, as in Java).</param>
    /// <returns><c>0f</c>.</returns>
    public float GetLayoutAlignmentX(Control target)
    {
        _ = target;
        return 0f;
    }

    /// <summary>
    /// The alignment of the layout along the y axis (Java <c>getLayoutAlignmentY</c>).
    /// </summary>
    /// <param name="target">the target container (unused, as in Java).</param>
    /// <returns><c>0f</c>.</returns>
    public float GetLayoutAlignmentY(Control target)
    {
        _ = target;
        return 0f;
    }

    /// <summary>
    /// Invalidates the layout (Java <c>invalidateLayout</c>); the port caches nothing, so this is empty like Java's body.
    /// </summary>
    /// <param name="target">the target container (unused, as in Java).</param>
    public void InvalidateLayout(Control target)
    {
        _ = target;
    }

    /*************************************************************************/

    /// <summary>
    /// Checks the container's components and registers the ones that have no constraint yet (Java
    /// <c>checkComponents</c>).
    /// </summary>
    /// <param name="target">the target container.</param>
    private void CheckComponents(Control target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var size = target.Controls.Count;
        for (var i = 0; i < size; i++)
        {
            var comp = target.Controls[i];
            if (!m_data.ContainsValue(comp))
            {
                m_data.Put(null, comp);
            }
        }
    }

    /// <summary>
    /// The constraint keys in Java's sorted order (row, then column).
    /// </summary>
    /// <returns>the sorted keys.</returns>
    private object[] SortedKeys()
    {
        var keys = m_data.Keys.ToArray();
        Array.Sort(keys);
        return keys;
    }

    /// <summary>
    /// The size of a component for a size mode (Java's <c>getPreferredSize</c>/<c>getMaximumSize</c>/<c>getMinimumSize</c>
    /// calls).
    /// </summary>
    /// <param name="component">the component.</param>
    /// <param name="how"><c>P</c> = preferred, <c>M</c> = maximum, otherwise minimum.</param>
    /// <returns>the size.</returns>
    private static Size GetSize(Control component, char how)
    {
        if (how == 'P')
        {
            return component.PreferredSize;
        }

        if (how == 'M')
        {
            //	Java's Component.getMaximumSize returns Short.MAX_VALUE per axis when no maximum is set.
            var maximum = component.MaximumSize;
            return maximum.IsEmpty ? new Size(short.MaxValue, short.MaxValue) : maximum;
        }

        //	Java's Component.getMinimumSize returns the set minimum, else the preferred size.
        var minimum = component.MinimumSize;
        return minimum.IsEmpty ? component.PreferredSize : minimum;
    }

    /// <summary>
    /// The number of rows (Java <c>getRowCount</c>).
    /// </summary>
    /// <returns>the number of rows.</returns>
    public int GetRowCount() => m_data.GetMaxRow() + 1;

    /// <summary>
    /// The number of columns (Java <c>getColCount</c>).
    /// </summary>
    /// <returns>the number of columns.</returns>
    public int GetColCount() => m_data.GetMaxCol() + 1;

    /// <summary>
    /// Sets the horizontal space (top, between rows, bottom) (Java <c>setSpaceH</c>).
    /// </summary>
    /// <param name="spaceH">the space.</param>
    public void SetSpaceH(int spaceH) => m_spaceH = spaceH;

    /// <summary>
    /// The horizontal space (top, between rows, bottom) (Java <c>getSpaceH</c>).
    /// </summary>
    /// <returns>the space.</returns>
    public int GetSpaceH() => m_spaceH;

    /// <summary>
    /// Sets the vertical space (left, between columns, right) (Java <c>setSpaceV</c>).
    /// </summary>
    /// <param name="spaceV">the space.</param>
    public void SetSpaceV(int spaceV) => m_spaceV = spaceV;

    /// <summary>
    /// The vertical space (left, between columns, right) (Java <c>getSpaceV</c>).
    /// </summary>
    /// <returns>the space.</returns>
    public int GetSpaceV() => m_spaceV;
}
