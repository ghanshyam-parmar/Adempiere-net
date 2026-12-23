using Compiere.Apps.Search;
using Compiere.Grid;
using Compiere.Grid.Ed;

namespace Compiere.Apps;

/// <summary>
/// Helper that installs "switch to the next tab when the current field is left" behaviour on the editors of a window panel.
/// Port of <c>org.compiere.apps.TabSwitcher</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FocusAdapter</c>, <c>ActionListener</c> and <c>ListSelectionListener</c> → plain handler methods
/// (<see cref="FocusGained"/>, <see cref="ActionPerformed"/>, <see cref="ValueChanged"/>) wired to the WinForms
/// <see cref="Control.GotFocus"/>, <see cref="Control.Click"/> and <see cref="DataGridView.SelectionChanged"/> events; WinForms
/// has no listener interfaces for these.</item>
/// <item><c>ListSelectionEvent.getValueIsAdjusting()</c> has no counterpart — every WinForms selection change is a settled
/// change — so <see cref="ValueChanged"/> always performs the switch.</item>
/// <item><c>addTabSwitchingSupport(JComponent)</c> → <see cref="AddTabSwitchingSupport"/><c>(Control)</c>; the Java
/// <c>instanceof</c> tests become pattern matches on <see cref="DataGridView"/> (the <c>JTable</c> case),
/// <see cref="TextBoxBase"/> (the <c>JTextComponent</c> case), <see cref="VCheckBox"/> and <see cref="ButtonBase"/> (the
/// <c>AbstractButton</c> case), <see cref="VDate"/> and <see cref="VLookup"/>.</item>
/// <item><c>JTextComponent</c> → <see cref="TextBoxBase"/>: a WinForms masked/text field derives from it, and
/// <see cref="CEditor"/>-only controls are covered by the <see cref="VDate"/>/<see cref="VLookup"/> branches.</item>
/// <item><c>gc.getMTab().getRecord_ID()</c> → <see cref="GridController.GetMTab"/> + <see cref="GridTab.GetRecord_ID"/>.</item>
/// <item><c>MovementAdapter</c> (<c>KeyAdapter</c>, transfers the focus on TAB/ENTER) → the private sealed
/// <see cref="MovementAdapter"/> with a <see cref="Control.KeyDown"/> handler; <c>transferFocus</c> →
/// <see cref="Control.SelectNextControl"/> over the form's controls.</item>
/// <item><see cref="PerformSwitch"/> is empty in Java (both statements are commented out) and stays empty here, so the
/// class installs the listeners with the same effect as Java <b>— no tab switch happens</b> — and is kept for API
/// compatibility with <c>APanel</c>.</item>
/// </list>
/// <para>All Java members are ported: the constructor, <c>panel</c>, <c>gc</c>, <c>valueChanged</c>,
/// <c>actionPerformed</c>, <c>focusGained</c>, <c>performSwitch</c>, <c>addTabSwitchingSupport</c> and the nested
/// <c>MovementAdapter</c>.</para>
/// </remarks>
public class TabSwitcher
{
    /// <summary>The window panel (Java <c>panel</c>).</summary>
    private readonly APanel m_panel;

    /// <summary>The grid controller of the panel (Java <c>gc</c>).</summary>
    private readonly GridController m_gc;

    /// <summary>Creates the helper (Java <c>TabSwitcher(GridController, APanel)</c>).</summary>
    /// <param name="g">the grid controller.</param>
    /// <param name="p">the window panel.</param>
    public TabSwitcher(GridController g, APanel p)
    {
        m_panel = p;
        m_gc = g;
    }

    /// <summary>Handles a selection change (Java <c>valueChanged</c>).</summary>
    public void ValueChanged()
    {
        //	Java: if (!e.getValueIsAdjusting()) performSwitch();
        PerformSwitch();
    }

    /// <summary>Handles an editor action (Java <c>actionPerformed</c>).</summary>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(object? source)
    {
        if (source is not TextBoxBase)
        {
            if (m_gc.GetMTab()?.GetRecord_ID() != -1)
            {
                PerformSwitch();
            }
        }
    }

    /// <summary>Handles the focus gained event (Java <c>focusGained</c>).</summary>
    public void FocusGained() => PerformSwitch();

    /// <summary>Performs the switch (Java <c>performSwitch</c>; the Java body is entirely commented out).</summary>
    private void PerformSwitch()
    {
        _ = m_panel;
        //	gc.transferFocus();
        //	panel.dispatchTabSwitch(gc);
    }

    /// <summary>Adds tab-switching support to a control (Java <c>addTabSwitchingSupport</c>).</summary>
    /// <param name="c">the control.</param>
    public void AddTabSwitchingSupport(Control c)
    {
        if (c is DataGridView table)
        {
            table.SelectionChanged += (_, _) => ValueChanged();
            return;
        }

        if (c is TextBoxBase or VCheckBox or ButtonBase)
        {
            c.GotFocus += (_, _) => FocusGained();
            return;
        }

        if (c is VDate date)
        {
            date.AddActionListener((_, _) => ActionPerformed(date));
            return;
        }

        if (c is VLookup lookup)
        {
            lookup.AddActionListener((_, _) => ActionPerformed(lookup));
        }
    }

    /// <summary>
    /// Key adapter that moves the focus on TAB/ENTER (Java <c>TabSwitcher.MovementAdapter</c>).
    /// </summary>
    private sealed class MovementAdapter
    {
        /// <summary>Moves the focus on TAB or ENTER (Java <c>keyPressed</c>).</summary>
        /// <param name="sender">the control.</param>
        /// <param name="e">the key event.</param>
        public void KeyPressed(object? sender, KeyEventArgs e)
        {
            //	Look for the tab keys.
            if (e.KeyCode is Keys.Tab or Keys.Enter && sender is Control source)
            {
                source.SelectNextControl(source, true, true, true, true);
            }
        }
    }
}
