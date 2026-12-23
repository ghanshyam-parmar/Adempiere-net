using System.Windows.Forms.Layout;
using Compiere.Util;

namespace Compiere.Apps.Wf;

/// <summary>
/// Workflow layout manager: places the <see cref="WFNode"/> boxes of a workflow on a two-column grid (5/230 points, 100
/// points per row), keeps the bounds of nodes that already have a layout, creates the <see cref="WFLine"/> bounds and
/// computes the canvas' size. Port of <c>org.compiere.apps.wf.WFLayoutManager</c>.
/// </summary>
/// <remarks>
/// <para><b>Layout-manager substitution (documented mapping):</b> <c>java.awt.LayoutManager</c> → <see cref="LayoutEngine"/>,
/// the WinForms type a <see cref="Control"/> asks for its children's bounds (<see cref="Control.LayoutEngine"/> is virtual
/// and the ported <see cref="Compiere.Swing.CPanel"/> returns the engine given to its constructor — the same substitution
/// <c>ALayout</c> documents). The two interfaces carry the same members:</para>
/// <list type="table">
/// <item><term>Java</term><description>C#</description></item>
/// <item><term><c>addLayoutComponent(String, Component)</c></term><description><see cref="AddLayoutComponent(string,Control)"/></description></item>
/// <item><term><c>removeLayoutComponent(Component)</c></term><description><see cref="RemoveLayoutComponent"/></description></item>
/// <item><term><c>preferredLayoutSize(Container)</c>/<c>minimumLayoutSize(Container)</c></term><description><see cref="PreferredLayoutSize"/>/<see cref="MinimumLayoutSize"/></description></item>
/// <item><term><c>layoutContainer(Container)</c></term><description><see cref="LayoutContainer"/>; also reached automatically through <see cref="Layout"/></description></item>
/// </list>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Component</c> → <see cref="Control"/>; <c>java.awt.Container</c> → <see cref="Control"/> (the port has
/// one container type); <c>Dimension</c> → <see cref="Size"/>; <c>Insets</c> → <see cref="Control.Padding"/> (the port's
/// border insets, see <c>BorderSupport</c>); <c>Point</c> → the WinForms struct.</item>
/// <item><c>parent.getComponentCount()</c>/<c>parent.getComponent(i)</c> → <see cref="Control.Controls"/> (indexable, so the
/// Java index loops are kept).</item>
/// <item><c>comp.getPreferredSize()</c> → <see cref="Control.GetPreferredSize(Size)"/> with an empty proposal (the ported
/// <see cref="WFNode"/> returns its fixed 120×50 size and ignores the proposal, exactly as Java's override does).</item>
/// <item><c>((WFContentPanel)parent).createLines()</c>: Java casts unconditionally (a <c>ClassCastException</c> for any
/// other container). The port tests the runtime type instead, because a WinForms layout engine is also asked for sizes by
/// controls that are not the workflow canvas (documented deviation, no behaviour change for the Java caller).</item>
/// <item><c>m_size</c> is a cached <see cref="Size?"/>: <see cref="PreferredLayoutSize"/> returns the size of the last
/// <see cref="LayoutContainer"/> run and lays the container out itself when nothing is cached — Java's exact behaviour.</item>
/// <item><b>Re-entrancy guard</b> (port-only): assigning child bounds raises WinForms layout notifications, which would call
/// back into <see cref="Layout"/>. The private <c>m_layouting</c> flag makes that inner call a no-op, which is what Swing's
/// single-threaded layout pass guaranteed (the same guard <c>ALayout</c> carries).</item>
/// </list>
/// </remarks>
public class WFLayoutManager : LayoutEngine
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WFLayoutManager));

    /// <summary>Cached size of the last layout pass, or <see langword="null"/> (Java <c>m_size</c>).</summary>
    private Size? m_size;

    /// <summary>Port-only guard against the WinForms layout re-entrancy described in the class remarks.</summary>
    private bool m_layouting;

    /// <summary>Creates the layout manager (Java <c>WFLayoutManager()</c>).</summary>
    public WFLayoutManager()
    {
    }

    /// <summary>
    /// Lays a container out; the WinForms entry point for <c>LayoutManager.layoutContainer</c>
    /// (Java <c>layoutContainer</c> is reached through <see cref="LayoutContainer"/>).
    /// </summary>
    /// <param name="container">the container being laid out.</param>
    /// <param name="layoutEventArgs">the layout event arguments (unused, as in Java).</param>
    /// <returns><see langword="true"/> when the container was a <see cref="Control"/> and was laid out;
    /// <see langword="false"/> otherwise.</returns>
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
    /// Initialises the layout of one child; <c>LayoutManager</c> has no such step, so this is a no-op and only exists so a
    /// caller can install the engine on a container.
    /// </summary>
    /// <param name="child">the child being added.</param>
    /// <param name="specified">which bounds were specified.</param>
    public override void InitLayout(object child, BoundsSpecified specified)
    {
        //	Java's LayoutManager interface has no counterpart to LayoutEngine.InitLayout.
        _ = child;
        _ = specified;
    }

    /// <summary>
    /// Adds a component to the layout (Java <c>addLayoutComponent(String, Component)</c>); this layout ignores per-component
    /// names and only invalidates its cached size.
    /// </summary>
    /// <param name="name">the name associated with the component — ignored.</param>
    /// <param name="comp">the component to add.</param>
    public void AddLayoutComponent(string? name, Control comp)
    {
        _ = name;
        _ = comp;
        InvalidateLayout();
    }

    /// <summary>
    /// Removes a component from the layout (Java <c>removeLayoutComponent</c>).
    /// </summary>
    /// <param name="comp">the component to remove; <see langword="null"/> is ignored, as in Java.</param>
    public void RemoveLayoutComponent(Control? comp)
    {
        if (comp is null)
        {
            return;
        }

        InvalidateLayout();
    }

    /// <summary>
    /// The preferred size of the layout for a container (Java <c>preferredLayoutSize</c>): the cached size of the last
    /// layout pass, computed first when there is none.
    /// </summary>
    /// <param name="parent">the container to be laid out.</param>
    /// <returns>the preferred size.</returns>
    public Size PreferredLayoutSize(Control parent)
    {
        if (m_size is null)
        {
            LayoutContainer(parent);
        }

        return m_size ?? Size.Empty;
    }

    /// <summary>
    /// The minimum size of the layout for a container (Java <c>minimumLayoutSize</c>): the preferred size, as in Java.
    /// </summary>
    /// <param name="parent">the container to be laid out.</param>
    /// <returns>the minimum size.</returns>
    public Size MinimumLayoutSize(Control parent) => PreferredLayoutSize(parent);

    /// <summary>
    /// Lays out the container: places the nodes (grid when a node still sits at the origin, the stored positions otherwise),
    /// creates the lines and caches the resulting size (Java <c>layoutContainer</c>).
    /// </summary>
    /// <param name="parent">the container to be laid out.</param>
    public void LayoutContainer(Control parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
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
        var insets = parent.Padding;
        //
        var width = insets.Left;
        var height = insets.Top;

        //	We need to layout.
        if (NeedLayout(parent))
        {
            var x = 5;
            var y = 5;
            //	Go through all components.
            for (var i = 0; i < parent.Controls.Count; i++)
            {
                var comp = parent.Controls[i];
                if (comp.Visible && comp is WFNode node)
                {
                    var ps = node.GetPreferredSize(Size.Empty);
                    node.SetLocation(x, y);
                    node.SetBounds(x, y, ps.Width, ps.Height);
                    //
                    width = x + ps.Width;
                    height = y + ps.Height;
                    //	Next position.
                    if (x == 5)
                    {
                        x = 230;
                    }
                    else
                    {
                        x = 5;
                        y += 100;
                    }
                }
            }
        }
        else	//	We have a layout.
        {
            //	Go through all components.
            for (var i = 0; i < parent.Controls.Count; i++)
            {
                var comp = parent.Controls[i];
                if (comp.Visible && comp is WFNode node)
                {
                    var ps = node.GetPreferredSize(Size.Empty);
                    var loc = node.Location;
                    var maxWidth = node.Left + ps.Width;
                    var maxHeight = node.Top + ps.Height;
                    if (width < maxWidth)
                    {
                        width = maxWidth;
                    }

                    if (height < maxHeight)
                    {
                        height = maxHeight;
                    }

                    node.SetBounds(loc.X, loc.Y, ps.Width, ps.Height);
                }
            }	//	for all components
        }	//	have layout

        //	Create lines.
        if (parent is WFContentPanel panel)
        {
            panel.CreateLines();
        }

        //	Calculate size.
        width += insets.Right;
        height += insets.Bottom;

        //	Return size.
        m_size = new Size(width, height);
        log.Finer("Size=" + m_size);
    }

    /// <summary>
    /// Whether the container has to be laid out from scratch: at least one node still sits at the origin
    /// (Java <c>needLayout</c>).
    /// </summary>
    /// <param name="parent">the container.</param>
    /// <returns><see langword="true"/> when a layout pass is needed.</returns>
    private bool NeedLayout(Control parent)
    {
        var p00 = new Point(0, 0);
        //	Go through all components.
        for (var i = 0; i < parent.Controls.Count; i++)
        {
            var comp = parent.Controls[i];
            if (comp is WFNode && comp.Location.Equals(p00))
            {
                log.Fine(comp.ToString() ?? string.Empty);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Discards the cached size (Java <c>invalidateLayout</c>).
    /// </summary>
    private void InvalidateLayout() => m_size = null;
}
