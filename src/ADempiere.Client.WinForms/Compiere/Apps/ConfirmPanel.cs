using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Application confirm panel: the OK/Cancel bar plus optional refresh/reset/customize/history/zoom buttons used by nearly
/// every dialog and form. Port of <c>org.compiere.apps.ConfirmPanel</c>.
/// </summary>
/// <remarks>
/// <para>The action-command constants and the button factory methods are kept verbatim, because callers compare
/// <c>e.getActionCommand()</c> against <see cref="A_OK"/>/<see cref="A_CANCEL"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> + <c>FlowLayout(RIGHT/LEFT)</c> → a <see cref="Panel"/> with a right-docked and a left-docked
/// <see cref="FlowLayoutPanel"/> (<see cref="FlowDirection.RightToLeft"/> / <see cref="FlowDirection.LeftToRight"/>), which
/// reproduces the Java arrangement of the OK/Cancel pair on the right and the extra buttons on the left.</item>
/// <item><c>ActionListener</c> → <see cref="ActionListenerHandler"/> (the same delegate <see cref="AppsAction"/> uses);
/// <see cref="AddActionListener"/> wires every button and raises the handler with the Java action command.</item>
/// <item>Java casts the listener to <c>JDialog</c>/<c>JFrame</c> to set the root pane's default button; the port does the
/// same for a <see cref="Form"/> (<see cref="Form.AcceptButton"/>/<see cref="Form.CancelButton"/>).</item>
/// <item><c>KeyStroke</c> accelerators (F4/ESC/F5/F1/F2/F3/F9/F12) are carried on the buttons as
/// <see cref="Control.Tag"/>-free state through <see cref="AppsAction.Accelerator"/>; WinForms assigns accelerators through
/// <see cref="Form.AcceptButton"/>/menu shortcuts, so <see cref="AddActionListener"/> installs the OK/Cancel ones.</item>
/// <item><c>setMargin(Insets)</c> → <see cref="Control.Padding"/>; <c>setDefaultCapable</c> has no counterpart (the default
/// button is a form property).</item>
/// </list>
/// </remarks>
public sealed class ConfirmPanel : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6041019802043360966L;

    /// <summary>Action command OK (Java <c>A_OK</c>).</summary>
    public const string A_OK = "Ok";

    /// <summary>Action command Cancel (Java <c>A_CANCEL</c>).</summary>
    public const string A_CANCEL = "Cancel";

    /// <summary>Action command Refresh (Java <c>A_REFRESH</c>).</summary>
    public const string A_REFRESH = "Refresh";

    /// <summary>Action command Reset (Java <c>A_RESET</c>).</summary>
    public const string A_RESET = "Reset";

    /// <summary>Action command Customize (Java <c>A_CUSTOMIZE</c>).</summary>
    public const string A_CUSTOMIZE = "Customize";

    /// <summary>Action command History (Java <c>A_HISTORY</c>).</summary>
    public const string A_HISTORY = "History";

    /// <summary>Action command Zoom (Java <c>A_ZOOM</c>).</summary>
    public const string A_ZOOM = "Zoom";

    /// <summary>Action command Process (Java <c>A_PROCESS</c>).</summary>
    public const string A_PROCESS = "Process";

    /// <summary>Action command Print (Java <c>A_PRINT</c>).</summary>
    public const string A_PRINT = "Print";

    /// <summary>Action command Export (Java <c>A_EXPORT</c>).</summary>
    public const string A_EXPORT = "Export";

    /// <summary>Action command Help (Java <c>A_HELP</c>).</summary>
    public const string A_HELP = "Help";

    /// <summary>Action command Delete (Java <c>A_DELETE</c>).</summary>
    public const string A_DELETE = "Delete";

    /// <summary>Action command Product Attribute (Java <c>A_PATTRIBUTE</c>).</summary>
    public const string A_PATTRIBUTE = "PAttribute";

    /// <summary>Action command New (Java <c>A_NEW</c>).</summary>
    public const string A_NEW = "New";

    /// <summary>Standard button insets (Java <c>s_insets</c>, an <c>Insets</c> → <see cref="Padding"/>).</summary>
    public static Padding s_insets = new(10, 0, 10, 0);

    private readonly Compiere.Swing.CPanel m_addlButtons = null!;

    private readonly CButton m_ok;
    private readonly CButton m_cancel;
    private readonly CButton? m_refresh;
    private readonly CButton? m_reset;
    private readonly CButton? m_customize;
    private readonly CButton? m_history;
    private readonly CButton? m_zoom;

    private readonly List<AppsAction.ActionListenerHandler> m_listeners = new();
    /// <summary>Whether the OK/Cancel/Refresh/Reset/Customize/History/Zoom clicks have been wired (port-only; Java used one delegate per action).</summary>
    private bool m_wired;

    /// <summary>The (button, action command) pairs already wired (port-only guard so a click raises once).</summary>
    private readonly HashSet<(CButton Button, string ActionCommand)> m_wiredButtons = new();

    /// <summary>Creates a panel with an OK button only (Java <c>ConfirmPanel()</c>).</summary>
    public ConfirmPanel()
        : this(false, false, false, false, false, false, true)
    {
    }

    /// <summary>Creates a panel with OK and Cancel (Java <c>ConfirmPanel(boolean)</c>).</summary>
    /// <param name="withCancelButton">whether Cancel is shown.</param>
    public ConfirmPanel(bool withCancelButton)
        : this(withCancelButton, false, false, false, false, false, true)
    {
    }

    /// <summary>Creates a panel with the requested buttons (Java <c>ConfirmPanel(boolean×7)</c>).</summary>
    /// <param name="withCancelButton">show Cancel.</param>
    /// <param name="withRefreshButton">show Refresh.</param>
    /// <param name="withResetButton">show Reset.</param>
    /// <param name="withCustomizeButton">show Customize.</param>
    /// <param name="withHistoryButton">show History.</param>
    /// <param name="withZoomButton">show Zoom.</param>
    /// <param name="withText">whether the buttons carry text.</param>
    public ConfirmPanel(bool withCancelButton, bool withRefreshButton, bool withResetButton,
        bool withCustomizeButton, bool withHistoryButton, bool withZoomButton, bool withText)
    {
        Name = "confirmPanel";

        //	Java (ConfirmPanel.java:483-530): BorderLayout with a CPanel(FlowLayout.RIGHT) holding Cancel then OK in the EAST cell and a
        //	CPanel(FlowLayout.LEFT) with the extra buttons in the WEST cell. The port now uses the ported layout managers, so the bar's
        //	preferred height comes from FlowLayout (button height + 5 + 5) exactly as pack() uses it, instead of a hand-computed height.
        var border = new Compiere.Swing.Layout.BorderLayout();
        SetLayout(border);

        //	Right side: Cancel then OK (Java adds them in that order to a RIGHT flow layout).
        var okCancel = new Compiere.Swing.CPanel();
        var okCancelFlow = new Compiere.Swing.Layout.FlowLayout(Compiere.Swing.Layout.FlowLayout.RIGHT);
        okCancel.SetLayout(okCancelFlow);
        m_cancel = CreateCancelButton(withText);
        okCancelFlow.Add(okCancel, m_cancel);
        m_ok = CreateOKButton(withText);
        okCancelFlow.Add(okCancel, m_ok);
        SetCancelVisible(withCancelButton);
        border.Add(this, okCancel, Compiere.Swing.Layout.BorderLayout.EAST);

        //	Left side: the optional buttons.
        m_addlButtons = new Compiere.Swing.CPanel();
        var addlFlow = new Compiere.Swing.Layout.FlowLayout(Compiere.Swing.Layout.FlowLayout.LEFT);
        m_addlButtons.SetLayout(addlFlow);
        border.Add(this, m_addlButtons, Compiere.Swing.Layout.BorderLayout.WEST);

        if (withRefreshButton)
        {
            m_refresh = CreateRefreshButton(withText);
            AddComponent(m_refresh);
        }

        if (withResetButton)
        {
            m_reset = CreateResetButton(withText);
            AddComponent(m_reset);
        }

        if (withCustomizeButton)
        {
            m_customize = CreateCustomizeButton(withText);
            AddComponent(m_customize);
        }

        if (withHistoryButton)
        {
            m_history = CreateHistoryButton(withText);
            AddComponent(m_history);
        }

        if (withZoomButton)
        {
            m_zoom = CreateZoomButton(withText);
            AddComponent(m_zoom);
        }

        //	Java's callers pack()ed the dialog; the bar takes its preferred height from the layout managers so the buttons are never clipped.
        var preferredHeight = GetPreferredSize(Size.Empty).Height;
        if (preferredHeight > 0)
        {
            Height = preferredHeight;
            MinimumSize = new Size(0, preferredHeight);
        }
    }

    /// <summary>Creates the OK button with text and the F4 shortcut (Java <c>createOKButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateOKButton(string? text)
    {
        var action = new AppsAction(A_OK, Keys.F4, text);
        var button = (CButton)action.GetButton()!;
        button.Padding = s_insets;
        return button;
    }

    /// <summary>Creates the OK button with the standard text (Java <c>createOKButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateOKButton(bool withText)
        => withText ? CreateOKButton(Msg.GetMsg(Env.GetCtx(), A_OK)) : CreateOKButton(string.Empty);

    /// <summary>Creates the Cancel button with text and the ESC shortcut (Java <c>createCancelButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateCancelButton(string? text)
    {
        var action = new AppsAction(A_CANCEL, Keys.Escape, text);
        var button = (CButton)action.GetButton()!;
        button.Padding = s_insets;
        return button;
    }

    /// <summary>Creates the Cancel button with the standard text (Java <c>createCancelButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateCancelButton(bool withText)
        => withText ? CreateCancelButton(Msg.GetMsg(Env.GetCtx(), A_CANCEL)) : CreateCancelButton(string.Empty);

    /// <summary>Creates the Refresh button (F5) (Java <c>createRefreshButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateRefreshButton(string? text) => CreateButton(A_REFRESH, Keys.F5, text);

    /// <summary>Creates the Refresh button with the standard text (Java <c>createRefreshButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateRefreshButton(bool withText)
        => withText ? CreateRefreshButton(Msg.GetMsg(Env.GetCtx(), A_REFRESH)) : CreateRefreshButton(string.Empty);

    /// <summary>Creates the Reset button (Java <c>createResetButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateResetButton(string? text) => CreateButton(A_RESET, null, text);

    /// <summary>Creates the Reset button with the standard text (Java <c>createResetButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateResetButton(bool withText)
        => withText ? CreateResetButton(Msg.GetMsg(Env.GetCtx(), A_RESET)) : CreateResetButton(null);

    /// <summary>Creates the Customize button (Java <c>createCustomizeButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateCustomizeButton(string? text) => CreateButton(A_CUSTOMIZE, null, text);

    /// <summary>Creates the Customize button with the standard text (Java <c>createCustomizeButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateCustomizeButton(bool withText)
        => withText ? CreateCustomizeButton(Msg.GetMsg(Env.GetCtx(), A_CUSTOMIZE)) : CreateCustomizeButton(null);

    /// <summary>Creates the History button (F9) (Java <c>createHistoryButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateHistoryButton(string? text) => CreateButton(A_HISTORY, Keys.F9, text);

    /// <summary>Creates the History button with the standard text (Java <c>createHistoryButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateHistoryButton(bool withText)
        => withText ? CreateHistoryButton(Msg.GetMsg(Env.GetCtx(), A_HISTORY)) : CreateHistoryButton(null);

    /// <summary>Creates the Zoom button (Java <c>createZoomButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateZoomButton(string? text) => CreateButton(A_ZOOM, null, text);

    /// <summary>Creates the Zoom button with the standard text (Java <c>createZoomButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateZoomButton(bool withText)
        => withText ? CreateZoomButton(Msg.GetMsg(Env.GetCtx(), A_ZOOM)) : CreateZoomButton(null);

    /// <summary>Creates the Process button (Shift+F4) (Java <c>createProcessButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateProcessButton(string? text) => CreateButton(A_PROCESS, Keys.F4 | Keys.Shift, text);

    /// <summary>Creates the Process button with the standard text (Java <c>createProcessButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateProcessButton(bool withText)
        => withText ? CreateProcessButton(Msg.GetMsg(Env.GetCtx(), A_PROCESS)) : CreateProcessButton(null);

    /// <summary>Creates the Print button (F12) (Java <c>createPrintButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreatePrintButton(string? text) => CreateButton(A_PRINT, Keys.F12, text);

    /// <summary>Creates the Print button with the standard text (Java <c>createPrintButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreatePrintButton(bool withText)
        => withText ? CreatePrintButton(Msg.GetMsg(Env.GetCtx(), A_PRINT)) : CreatePrintButton(null);

    /// <summary>Creates the Help button (F1) (Java <c>createHelpButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateHelpButton(string? text) => CreateButton(A_HELP, Keys.F1, text);

    /// <summary>Creates the Help button with the standard text (Java <c>createHelpButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateHelpButton(bool withText)
        => withText ? CreateHelpButton(Msg.GetMsg(Env.GetCtx(), A_HELP)) : CreateHelpButton(null);

    /// <summary>Creates the Export button (Java <c>createExportButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateExportButton(string? text) => CreateButton(A_EXPORT, null, text);

    /// <summary>Creates the Export button with the standard text (Java <c>createExportButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateExportButton(bool withText)
        => withText ? CreateExportButton(Msg.GetMsg(Env.GetCtx(), A_EXPORT)) : CreateExportButton(null);

    /// <summary>Creates the Delete button (F3) (Java <c>createDeleteButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateDeleteButton(string? text) => CreateButton(A_DELETE, Keys.F3, text);

    /// <summary>Creates the Delete button with the standard text (Java <c>createDeleteButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateDeleteButton(bool withText)
        => withText ? CreateDeleteButton(Msg.GetMsg(Env.GetCtx(), A_DELETE)) : CreateDeleteButton(null);

    /// <summary>Creates the Product Attribute button with the standard text (Java <c>createPAttributeButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreatePAttributeButton(bool withText)
        => withText ? CreatePAttributeButton(Msg.GetMsg(Env.GetCtx(), A_PATTRIBUTE)) : CreatePAttributeButton(null);

    /// <summary>Creates the Product Attribute button (Java <c>createPAttributeButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreatePAttributeButton(string? text) => CreateButton(A_PATTRIBUTE, null, text);

    /// <summary>Creates the New button with the standard text (Java <c>createNewButton(boolean)</c>).</summary>
    /// <param name="withText">whether the button carries text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateNewButton(bool withText)
        => withText ? CreateNewButton(Msg.GetMsg(Env.GetCtx(), A_NEW)) : CreateNewButton(null);

    /// <summary>Creates the New button (F2) (Java <c>createNewButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    public static CButton CreateNewButton(string? text) => CreateButton(A_NEW, Keys.F2, text);

    /// <summary>Creates one of the panel's buttons through an <see cref="AppsAction"/>.</summary>
    /// <param name="action">the action command.</param>
    /// <param name="accelerator">the accelerator, or <see langword="null"/>.</param>
    /// <param name="text">the text.</param>
    /// <returns>the button.</returns>
    private static CButton CreateButton(string action, Keys? accelerator, string? text)
    {
        var appsAction = new AppsAction(action, accelerator, text);
        var button = (CButton)appsAction.GetButton()!;
        button.Padding = s_insets;
        return button;
    }

    /// <summary>Adds a component to the left side of the panel (Java <c>addComponent</c>).</summary>
    /// <param name="button">the component.</param>
    public void AddComponent(Control button)
    {
        ArgumentNullException.ThrowIfNull(button);
        m_addlButtons.Controls.Add(button);
    }

    /// <summary>Adds a button created from an action to the left side (Java <c>addButton(String, String, Icon)</c>).</summary>
    /// <param name="action">the action command.</param>
    /// <param name="toolTipText">the tooltip text.</param>
    /// <param name="icon">the icon (unused; the action resolves it, as in Java).</param>
    /// <returns>the button.</returns>
    public CButton AddButton(string action, string? toolTipText, Image? icon)
    {
        _ = icon;
        var appsAction = new AppsAction(action, null, toolTipText);
        var button = (CButton)appsAction.GetButton()!;
        AddComponent(button);
        return button;
    }

    /// <summary>The OK button (Java <c>getOKButton</c>).</summary>
    /// <returns>the button.</returns>
    public CButton GetOKButton() => m_ok;

    /// <summary>The Cancel button (Java <c>getCancelButton</c>).</summary>
    /// <returns>the button.</returns>
    public CButton GetCancelButton() => m_cancel;

    /// <summary>Shows or hides the OK button (Java <c>setOKVisible</c>).</summary>
    /// <param name="value">the flag.</param>
    public void SetOKVisible(bool value)
    {
        m_ok.Visible = value;
        m_ok.Enabled = value;
    }

    /// <summary>Whether the OK button is visible (Java <c>isOKVisible</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsOKVisible() => m_ok.Visible;

    /// <summary>Shows or hides the Cancel button (Java <c>setCancelVisible</c>).</summary>
    /// <param name="value">the flag.</param>
    public void SetCancelVisible(bool value)
    {
        m_cancel.Visible = value;
        m_cancel.Enabled = value;
    }

    /// <summary>Whether the Cancel button is visible (Java <c>isCancelVisible</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsCancelVisible() => m_cancel.Visible;

    /// <summary>The Reset button, or <see langword="null"/> (Java <c>getResetButton</c>).</summary>
    /// <returns>the button.</returns>
    public CButton? GetResetButton() => m_reset;

    /// <summary>The Customize button, or <see langword="null"/> (Java <c>getCustomizeButton</c>).</summary>
    /// <returns>the button.</returns>
    public CButton? GetCustomizeButton() => m_customize;

    /// <summary>The History button, or <see langword="null"/> (Java <c>getHistoryButton</c>).</summary>
    /// <returns>the button.</returns>
    public CButton? GetHistoryButton() => m_history;

    /// <summary>The Zoom button, or <see langword="null"/> (Java <c>getZoomButton</c>).</summary>
    /// <returns>the button.</returns>
    public CButton? GetZoomButton() => m_zoom;

    /// <summary>The Refresh button, or <see langword="null"/> (Java <c>getRefreshButton</c>).</summary>
    /// <returns>the button.</returns>
    public CButton? GetRefreshButton() => m_refresh;

    /// <summary>
    /// Registers a listener for every button, raising it with the Java action command (Java <c>addActionListener</c>). When
    /// the listener is a <see cref="Form"/>, the OK and Cancel buttons also become its accept/cancel buttons.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(AppsAction.ActionListenerHandler listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        m_listeners.Add(listener);

        //	Java: ((AppsAction)bOK.getAction()).setDelegate(al) for OK, Cancel, Refresh, Reset, Customize, History and Zoom
        //	(ConfirmPanel.java:694-708). WinForms has no action delegate, so each button's Click is wired once to Raise(...) with the
        //	Java action command; without this the dialog's OK/Cancel had no handler and only the window's X closed it.
        if (!m_wired)
        {
            m_wired = true;
            WireButton(m_ok, A_OK);
            WireButton(m_cancel, A_CANCEL);
            if (m_refresh is not null)
            {
                WireButton(m_refresh, A_REFRESH);
            }

            if (m_reset is not null)
            {
                WireButton(m_reset, A_RESET);
            }

            if (m_customize is not null)
            {
                WireButton(m_customize, A_CUSTOMIZE);
            }

            if (m_history is not null)
            {
                WireButton(m_history, A_HISTORY);
            }

            if (m_zoom is not null)
            {
                WireButton(m_zoom, A_ZOOM);
            }
        }

        //	Java sets the root pane's default button when the listener is a dialog/frame.
        if (listener.Target is Form form)
        {
            form.AcceptButton = m_ok;
            form.CancelButton = m_cancel;
        }
    }

    /// <summary>Wires the click of a button to the registered listeners, tagged with <paramref name="actionCommand"/>.</summary>
    /// <param name="button">the button.</param>
    /// <param name="actionCommand">the Java action command.</param>
    public void WireButton(CButton button, string actionCommand)
    {
        ArgumentNullException.ThrowIfNull(button);
        //	Idempotent: a dialog may wire its buttons explicitly (the port used to do that because AddActionListener did not wire
        //	anything) and AddActionListener now wires the standard buttons as Java's setDelegate did — the same (button, command)
        //	pair must raise once.
        if (!m_wiredButtons.Add((button, actionCommand)))
        {
            return;
        }

        button.Click += (_, _) => Raise(actionCommand, button);
    }

    /// <summary>Raises every registered listener.</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control.</param>
    private void Raise(string actionCommand, Control? source)
    {
        foreach (var listener in m_listeners)
        {
            listener(actionCommand, source);
        }
    }

    /// <summary>
    /// Enables or disables the panel and its buttons (Java <c>setEnabled</c>). The OK/Cancel and optional buttons are
    /// always toggled; the Reset button is not part of the Java list and is left alone there, so it is left alone here too.
    /// </summary>
    /// <param name="enabled">the flag.</param>
    public void SetEnabled(bool enabled)
    {
        base.Enabled = enabled;
        m_ok.Enabled = enabled;
        m_cancel.Enabled = enabled;

        if (m_refresh is not null)
        {
            m_refresh.Enabled = enabled;
        }

        if (m_customize is not null)
        {
            m_customize.Enabled = enabled;
        }

        if (m_history is not null)
        {
            m_history.Enabled = enabled;
        }

        if (m_zoom is not null)
        {
            m_zoom.Enabled = enabled;
        }
    }
}
