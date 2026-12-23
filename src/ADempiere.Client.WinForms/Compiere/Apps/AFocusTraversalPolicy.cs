using Compiere.Swing;

namespace Compiere.Apps;

/// <summary>
/// Application focus traversal policy: decides which control receives the focus next, excluding read-only editors, tab
/// panes and toolbar buttons. Port of <c>org.compiere.apps.AFocusTraversalPolicy</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.LayoutFocusTraversalPolicy</c> and overrides only <c>accept(Component)</c> (plus the
/// default-component hook that flips the <c>m_default</c> flag). WinForms has no <c>FocusTraversalPolicy</c>; the port
/// reproduces the policy as a documented helper over the WinForms focus machinery:</para>
/// <list type="bullet">
/// <item>The tab-order walk is a depth-first enumeration of the container's controls ordered by
/// <see cref="Control.TabIndex"/> — the WinForms definition of tab order, the counterpart of the Swing layout policy's
/// component order. <see cref="Control.SelectNextControl"/> is the WinForms primitive that moves the focus along that
/// order; it cannot apply the extra exclusions below, so <see cref="SelectNext"/> resolves the policy's target first and
/// then selects it. No <c>FocusTraversalPolicy</c> is installed on any form here — the policy object is used by the
/// caller, exactly as Java's <c>AFocusTraversalPolicy.get()</c> is passed to a container.</item>
/// <item><c>getDefaultComponent(Container)</c> → <see cref="GetDefaultComponent"/>; Java's <c>super.getDefaultComponent</c>
/// is the first acceptable component, which is what the tab-order walk returns. Java sets <c>m_default</c> around that
/// call; the port does the same, and <see cref="Accept"/> uses it to skip the <c>AD_Client_ID</c>/<c>AD_Org_ID</c>
/// system fields while looking for the default component.</item>
/// <item><c>accept(Component)</c> (protected) → <see cref="Accept"/> (protected virtual, so the class stays
/// extensible): <c>JTabbedPane</c> → <see cref="CTabbedPane"/>/<see cref="TabControl"/>; <c>CEditor.isReadWrite</c> →
/// <see cref="CEditor.IsReadWrite"/>; <c>getParent() instanceof JToolBar</c> → parent is a <see cref="ToolStrip"/>.
/// Java's first check (<c>DefaultFocusTraversalPolicy.accept</c>: visible, displayable, enabled, focusable) → the
/// <see cref="Control.CanSelect"/> test plus <see cref="Control.TabStop"/> (WinForms' "focusable" flag).</item>
/// <item><c>java.awt.Component</c>/<c>Container</c> → <see cref="Control"/>; <c>getClass().getName()</c> →
/// <see cref="object.GetType"/> in the ported <c>info</c> diagnostic.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/>.</item>
/// </list>
/// </remarks>
public class AFocusTraversalPolicy
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 5082175252327849893L;

    /// <summary>The singleton policy (Java <c>s_policy</c>).</summary>
    private static AFocusTraversalPolicy? s_policy;

    /// <summary>
    /// Whether the walk is looking for the default component (Java <c>m_default</c>): while set, the client and
    /// organization system fields are not acceptable.
    /// </summary>
    private bool m_default;

    /// <summary>Constructor (Java <c>AFocusTraversalPolicy()</c>).</summary>
    public AFocusTraversalPolicy()
    {
    }

    /// <summary>Gets the singleton policy (Java <c>get</c>).</summary>
    /// <returns>the policy.</returns>
    public static AFocusTraversalPolicy Get()
    {
        s_policy ??= new AFocusTraversalPolicy();
        return s_policy;
    }

    /// <summary>
    /// Gets the component that should receive the default focus (Java <c>getDefaultComponent</c>).
    /// </summary>
    /// <param name="container">the container to search.</param>
    /// <returns>the first acceptable component in tab order, or <see langword="null"/>.</returns>
    public Control? GetDefaultComponent(Control container)
    {
        ArgumentNullException.ThrowIfNull(container);

        m_default = true;
        try
        {
            return FindNext(container, null);
        }
        finally
        {
            m_default = false;
        }
    }

    /// <summary>
    /// Gets the component after <paramref name="current"/> in tab order (the port of the Swing traversal policy's
    /// component-after lookup, expressed as <see cref="Accept"/> over the tab-order walk).
    /// </summary>
    /// <param name="container">the container the traversal is confined to.</param>
    /// <param name="current">the current component, or <see langword="null"/> to start at the beginning.</param>
    /// <returns>the next acceptable component, or <see langword="null"/> when the walk reaches the end (the policy does
    /// not wrap, matching Java's default focus traversal which moves to the next window).</returns>
    public Control? GetNextComponent(Control container, Control? current)
    {
        ArgumentNullException.ThrowIfNull(container);

        if (current is null)
        {
            return FindNext(container, null);
        }

        var controls = GetTabOrderControls(container).ToList();
        var index = controls.IndexOf(current);
        if (index < 0)
        {
            return FindNext(container, null);
        }

        for (var i = index + 1; i < controls.Count; i++)
        {
            if (Accept(controls[i]))
            {
                return controls[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Moves the focus to the next acceptable component (the WinForms use of the policy; Java's Swing focus manager did
    /// this internally through the policy).
    /// </summary>
    /// <param name="container">the container whose tab order is traversed.</param>
    /// <param name="current">the current component, or <see langword="null"/> to start at the beginning.</param>
    /// <returns><see langword="true"/> when a component was selected.</returns>
    public bool SelectNext(Control container, Control? current = null)
    {
        var next = GetNextComponent(container, current);
        if (next is null)
        {
            return false;
        }

        next.Select();
        return true;
    }

    /// <summary>
    /// Whether the component may receive the focus (Java <c>accept</c>): it must be selectable, not a tab pane, not a
    /// read-only editor and not a toolbar control; while the default component is sought, the client/organization system
    /// fields are skipped.
    /// </summary>
    /// <param name="component">the component to test.</param>
    /// <returns><see langword="true"/> when the component is a valid focus owner.</returns>
    protected virtual bool Accept(Control component)
    {
        ArgumentNullException.ThrowIfNull(component);

        //	Java: super.accept() — visible, displayable, enabled and focusable.
        if (!component.Visible || !component.Enabled || !component.TabStop || !component.CanSelect)
        {
            return false;
        }

        //	TabbedPane (CTabbedPane is the client's TabControl subclass, so this covers Java's JTabbedPane test).
        if (component is TabControl)
        {
            return false;
        }

        //	R/O Editors.
        if (component is CEditor editor)
        {
            if (!editor.IsReadWrite())
            {
                return false;
            }

            //	Get Default Focus.
            if (m_default
                && (string.Equals(component.Name, "AD_Client_ID", StringComparison.Ordinal)
                    || string.Equals(component.Name, "AD_Org_ID", StringComparison.Ordinal)))
            {
                return false;
            }
        }

        //	Toolbar Buttons.
        if (component.Parent is ToolStrip)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Enumerates the container's controls in tab order (depth first, by <see cref="Control.TabIndex"/>).
    /// </summary>
    /// <param name="container">the container.</param>
    /// <returns>the controls in focus order.</returns>
    private static IEnumerable<Control> GetTabOrderControls(Control container)
    {
        foreach (var child in container.Controls.Cast<Control>().OrderBy(control => control.TabIndex))
        {
            yield return child;

            foreach (var grandChild in GetTabOrderControls(child))
            {
                yield return grandChild;
            }
        }
    }

    /// <summary>
    /// Finds the first acceptable component after <paramref name="current"/> in tab order.
    /// </summary>
    /// <param name="container">the container.</param>
    /// <param name="current">the current component, or <see langword="null"/> to start at the beginning.</param>
    /// <returns>the component, or <see langword="null"/>.</returns>
    private Control? FindNext(Control container, Control? current)
    {
        var controls = GetTabOrderControls(container).ToList();
        var start = current is null ? 0 : controls.IndexOf(current) + 1;
        for (var i = start; i < controls.Count; i++)
        {
            if (Accept(controls[i]))
            {
                return controls[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Dumps focus information to the console (Java <c>info</c>). Kept for parity; the Java method was only called from
    /// commented-out diagnostics.
    /// </summary>
    /// <param name="title">the prefix.</param>
    /// <param name="c">the component, or <see langword="null"/>.</param>
    private static void Info(string title, Control? c)
    {
        Console.Write(title);
        if (c is null)
        {
            Console.WriteLine(" - null");
            return;
        }

        Console.Write(c.GetType().FullName);
        Console.WriteLine(" - " + c.Name);
    }
}
