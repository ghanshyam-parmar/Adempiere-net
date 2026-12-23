namespace Compiere.Swing.Layout;

/// <summary>
/// Swing's <c>java.awt.LayoutManager</c> as a value: it computes the preferred size of a container and places its children.
/// </summary>
/// <remarks>
/// <para><b>Why this exists.</b> Java's dialogs are built with layout managers plus <c>pack()</c> — the geometry comes from the manager, not
/// from the code that adds the children. The port's dialogs were written with WinForms docking instead, so every dialog re-expressed Swing's
/// rules by hand (dock order, fixed heights, preferred sizes), which is where the UI defects came from. This interface and the managers next to
/// it make the Java construction code portable literally:</para>
/// <code>
/// var border = new BorderLayout(0, 5);
/// panel.SetLayout(border);
/// border.Add(panel, centre, BorderLayout.CENTER);
/// dialog.Pack();                      // == ClientSize = PreferredSize
/// </code>
/// <para><b>Mapping.</b> <c>LayoutManager.layoutContainer(Container)</c> → <see cref="LayoutContainer"/>,
/// <c>LayoutManager.preferredLayoutSize(Container)</c> → <see cref="PreferredSize"/>, <c>java.awt.Insets</c> → <see cref="Padding"/>, and
/// <c>Container.add(Component, Object)</c> → the manager's own <c>Add</c> overload (WinForms has no constraint parameter).</para>
/// </remarks>
public interface ILayoutManager
{
    /// <summary>Lays out the children of <paramref name="parent"/> (Java <c>layoutContainer</c>).</summary>
    /// <param name="parent">the container.</param>
    void LayoutContainer(Control parent);

    /// <summary>Returns the preferred size of <paramref name="parent"/> (Java <c>preferredLayoutSize</c>).</summary>
    /// <param name="parent">the container.</param>
    /// <param name="proposed">the proposed size (WinForms passes the constraint; Swing ignores it).</param>
    /// <returns>the preferred size.</returns>
    Size PreferredSize(Control parent, Size proposed);
}
