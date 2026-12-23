using Compiere.Apps;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Tabbed pane of a window (or of a workbench): one tab per model tab, each hosting the tab's grid controller / table / single
/// record panel, plus the dynamic show/hide of tabs by their display logic. Port of
/// <c>org.compiere.grid.VTabbedPane</c> (367 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java structure (kept in the port):</b> Java extends <c>CTabbedPane</c>, keeps three parallel lists Ã¢â‚¬â€
/// <c>tabNames</c>, <c>gTabs</c> (the <c>GridTab</c> models) and <c>components</c> (the tab elements: a
/// <see cref="GridController"/>, a sort tab, Ã¢â‚¬Â¦) Ã¢â‚¬â€ and add/hide/show tabs by name. The port keeps the same three lists and the
/// same by-name operations; the WinForms pages are tracked in a nameÃ¢â€ â€™page map.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTabbedPane</c> Ã¢â€ â€™ <see cref="TabControl"/> through the ported <see cref="CTabbedPane"/> (so
/// <c>SCROLL_TAB_LAYOUT</c>, <c>setTabPlacement</c> and <c>insertTab</c> have the ported counterparts);
/// <c>getTabCount()</c> Ã¢â€ â€™ <see cref="TabControl.TabPages"/><c>.Count</c>; <c>indexOfTab(name)</c> Ã¢â€ â€™
/// <see cref="IndexOfTab"/>; <c>removeTabAt(i)</c> Ã¢â€ â€™ <see cref="TabPageCollection.RemoveAt"/>;
/// <c>removeAll()</c> Ã¢â€ â€™ <see cref="TabPageCollection.Clear"/>; <c>setSelectedIndex</c> Ã¢â€ â€™ <see cref="SetSelectedIndex"/>
/// (the method Java overrides; the WinForms property is still set, see its remarks).</item>
/// <item><c>super.setTabPlacement(...)</c> in <c>setWorkbench</c> Ã¢â€ â€™ <see cref="CTabbedPane.SetTabPlacement(int)"/>, and
/// <c>VTabbedPane.setTabPlacement(int)</c> is ported as a <see langword="new"/> no-op: Java constructs (but never throws) an
/// <c>IllegalAccessError</c> there, so the call has no effect and only tells the reader not to use it. The same no-op and
/// documentation are kept.</item>
/// <item><c>Icon</c> Ã¢â€ â€™ <see cref="Image"/>: <c>gTab.getIcon()</c> has no ported counterpart (the ported <see cref="GridTab"/>
/// documents the omission of <c>getIcon</c>, because <c>MImage.getIcon</c> is itself not ported), so tabs are inserted without
/// an image; <c>setDisabledIconAt(index, Env.getImageIcon("Cancel10.gif"))</c> Ã¢â‚¬â€ a <see cref="TabPage"/> cannot show a separate
/// disabled icon and the port ships no GIF icons Ã¢â‚¬â€ is applied with the ported <see cref="AIcon"/> cancel glyph and kept per tab
/// in <see cref="m_disabledIcons"/> (documented gap of the rendering, not of the bookkeeping).</item>
/// <item><c>ArrayIndexOutOfBoundsException</c> around <c>super.addTab</c> (issue 2424: "Do not rethrow to the ui") Ã¢â€ â€™
/// <see cref="ArgumentOutOfRangeException"/>/<see cref="ArgumentException"/> caught and logged with Java's message shape.</item>
/// <item><c>ChangeListener</c> (<c>tp.removeChangeListener(aPanel)</c> in <see cref="Dispose(APanel)"/>) Ã¢â€ â€™ WinForms has no
/// change-listener list; the ported pane exposes <see cref="TabControl.SelectedIndexChanged"/> as the change event and
/// registers no listener of the <see cref="APanel"/> on the inner panes, so there is nothing to remove (documented).</item>
/// <item><c>JTabbedPane.isEnabledAt(index)</c> Ã¢â€ â€™ <see cref="IsEnabledAt"/>: a WinForms tab header cannot be disabled, so the
/// state is enforced by cancelling the <see cref="TabControl.Selecting"/> event (Java's UI refused the selection the same
/// way). <c>super.isEnabledAt(index)</c> has no counterpart and is therefore <see langword="true"/>.</item>
/// <item><c>Env.getImageIcon</c> Ã¢â€ â€™ <see cref="AIcon.GetIcon(char,int,Color?)"/>; <c>ADialog.warn(0, this, "TabSwitchJump[Go]",
/// title)</c> Ã¢â€ â€™ the ported three-argument <see cref="ADialog.Warn(int,IWin32Window?,string?)"/> with Java's own message
/// composition (<c>Msg.getMsg</c> + <c>"\n"</c> + the title), because the four-argument overloads are not ported.</item>
/// <item><c>Evaluator.evaluateLogic(gc, logic)</c> Ã¢â€ â€™ <see cref="Evaluator.EvaluateLogic(Evaluatee,string?)"/> Ã¢â‚¬â€ the ported
/// <see cref="GridController"/> is the <see cref="Evaluatee"/>.</item>
/// <item><b>Port-only behaviour (pre-existing, preserved):</b> the pane is built from a <see cref="GridWindow"/>
/// (<see cref="VTabbedPane(GridWindow)"/>), initialises and queries a tab when it is first selected and shows a loading
/// placeholder while that runs; Java instead received one <c>addTab</c> call per tab from <c>APanel</c> and the controllers
/// were created eagerly. <see cref="DataRefresh"/> is the port's "re-read the selected tab" member. Java's
/// <c>APanel(GridController,integral)</c> builds <c>new VTabbedPane(false)</c>, which the port exposes as
/// <see cref="VTabbedPane(bool)"/>.</item>
/// </list>
/// </remarks>
public class VTabbedPane : CTabbedPane
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    /// <remarks>Java declares it per class; the constant hides the one <see cref="CTabbedPane"/> declares for its own Java
    /// class, which is what the <see langword="new"/> keeps explicit (no serialization happens in .NET).</remarks>
    public new const long SerialVersionUid = 716455372513747084L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VTabbedPane));

    /// <summary>The disabled tab icon, created once (Java <c>static Icon s_disabledIcon</c>).</summary>
    private static Image? s_disabledIcon;

    /// <summary>The window the pane was built from, or <see langword="null"/> for the <see cref="VTabbedPane(bool)"/>
    /// constructor (port-only, see the class remarks).</summary>
    private readonly GridWindow? m_mWindow;

    /// <summary>Whether this is a workbench pane (Java <c>m_workbenchTab</c>).</summary>
    private bool m_workbenchTab;

    /// <summary>The dependent columns the tab display logic reacts to (Java <c>m_dependents</c>).</summary>
    private readonly List<string> m_dependents = [];

    /// <summary>The tab elements, one per tab (Java <c>components</c>): a <see cref="GridController"/>, a table, a panel, or
    /// <see langword="null"/> until the ported pane has built the tab's content.</summary>
    private readonly List<Control?> components = [];

    /// <summary>The model tabs, one per tab (Java <c>gTabs</c>).</summary>
    private readonly List<GridTab?> gTabs = [];

    /// <summary>The tab names, one per tab (Java <c>tabNames</c>).</summary>
    private readonly List<string?> tabNames = [];


    /// <summary>The built content of each tab, by name (port-only).</summary>
    private readonly Dictionary<string, Control> m_content = new(StringComparer.Ordinal);

    /// <summary>The disabled icon per tab index (port-only record of Java's <c>setDisabledIconAt</c>).</summary>
    private readonly List<Image?> m_disabledIcons = [];

    /// <summary>
    /// Creates a pane for a workbench or a window (Java <c>VTabbedPane(boolean isWorkbench)</c>): the tab placement is chosen by
    /// <see cref="SetWorkbench"/>, the scrolling tab layout policy is installed (the closest WinForms equivalent, see
    /// <see cref="CTabbedPane.SetTabLayoutPolicy"/>) and the pane is made non-focusable, as in Java.
    /// </summary>
    /// <param name="isWorkbench">whether the pane shows a workbench (tabs at the bottom) or a window.</param>
    public VTabbedPane(bool isWorkbench)
        : this(null, isWorkbench)
    {
    }

    /// <summary>
    /// Creates the pane for a window and one placeholder page per model tab (the pre-existing port API). Every page gets its
    /// content Ã¢â‚¬â€ a <see cref="VPanel"/> for a single-row tab, a <see cref="VTable"/> otherwise Ã¢â‚¬â€ the first time it is selected
    /// (see <see cref="InitSelectedTab"/>).
    /// </summary>
    /// <param name="gridWindow">the window.</param>
    public VTabbedPane(GridWindow gridWindow)
        : this(gridWindow, false)
    {
    }

    /// <summary>Common construction of both public constructors (port-only).</summary>
    /// <param name="gridWindow">the window, or <see langword="null"/> for a workbench pane.</param>
    /// <param name="isWorkbench">whether the pane shows a workbench.</param>
    private VTabbedPane(GridWindow? gridWindow, bool isWorkbench)
    {
        m_mWindow = gridWindow;

        //	Java: setTabLayoutPolicy(SCROLL_TAB_LAYOUT); setWorkbench(isWorkbench); setFocusable(false).
        SetTabLayoutPolicy(SCROLL_TAB_LAYOUT);
        SetWorkbench(isWorkbench);
        SetStyle(ControlStyles.Selectable, false);

        Selecting += OnSelecting;
        SelectedIndexChanged += (_, _) => InitSelectedTab();

        if (gridWindow is null)
        {
            return;
        }

        for (var index = 0; index < gridWindow.GetTabCount(); index++)
        {
            var tab = gridWindow.GetTab(index);
            if (tab is null)
            {
                continue;
            }

            AddTab(tab.GetName() ?? ("Tab " + tab.GetTabNo()), tab, null);
        }

        if (TabPages.Count > 0)
        {
            SelectedIndex = 0;
            InitSelectedTab();
        }
    }

    /// <summary>The window the pane was built from (the pre-existing port member).</summary>
    /// <returns>the window; <see langword="null"/> for a workbench pane built through <see cref="VTabbedPane(bool)"/>.</returns>
    public GridWindow GetGridWindow() => m_mWindow!;

    /// <summary>
    /// Adds a tab (Java <c>addTab</c>): the name, the model tab and the tab element are recorded in the three parallel lists,
    /// the page is inserted with the tab's description as tooltip, and the tab's dependent columns are registered for
    /// <see cref="Evaluate"/>.
    /// </summary>
    /// <param name="tabName">the tab name/title.</param>
    /// <param name="gTab">the grid tab model, or <see langword="null"/>.</param>
    /// <param name="tabElement">the tab element (<see cref="GridController"/>, table or panel), or <see langword="null"/>.</param>
    public void AddTab(string tabName, GridTab? gTab, Control? tabElement)
    {
        ArgumentNullException.ThrowIfNull(tabName);

        var index = TabPages.Count;
        tabNames.Add(tabName);
        gTabs.Add(gTab);
        components.Add(tabElement);

        try
        {
            log.Fine(tabName + " GridTab.Icon: (not ported) tabElement:" + tabElement
                + " GridTab.Description:" + gTab?.GetDescription());
            //	Java: super.addTab(tabName, gTab.getIcon(), tabElement, gTab.getDescription()); gTab.getIcon() is not ported
            //	(see the class remarks).
            InsertTab(tabName, null, tabElement, gTab?.GetDescription(), index);
        }
        catch (Exception e) when (e is ArgumentOutOfRangeException or ArgumentException)
        {
            //	See https://github.com/adempiere/adempiere/issues/2424 - do not rethrow to the UI.
            log.Config(e + " catched. addTab(" + tabName + ")! Do not rethrow to the ui.");
        }
        if (index < TabPages.Count)
        {
            //	WinForms has no indexOfTab(title): the page is named after the tab (the title may differ, because InsertTab strips
            //	the '&' mnemonic), so IndexOfTab finds it again.
            TabPages[index].Name = tabName;
        }

        if (gTab is not null)
        {
            var dependents = gTab.GetDependentOn();
            foreach (var name in dependents)
            {
                if (!m_dependents.Contains(name))
                {
                    m_dependents.Add(name);
                }
            }
        }

        //	Java: if (s_disabledIcon == null) s_disabledIcon = Env.getImageIcon("Cancel10.gif");
        s_disabledIcon ??= AIcon.GetIcon(AIcon.Cancel, 10);
        try
        {
            //	Java: setDisabledIconAt(index, s_disabledIcon) Ã¢â‚¬â€ a TabPage has no disabled icon; the image is recorded so the
            //	per-tab value is not lost (the same treatment the port gives other Swing-only render attributes).
            while (m_disabledIcons.Count <= index)
            {
                m_disabledIcons.Add(null);
            }

            m_disabledIcons[index] = s_disabledIcon;
        }
        catch (Exception e) when (e is ArgumentOutOfRangeException)
        {
            log.Config(e + " catched. setDisabledIconAt! Do not rethrow to the ui.");
        }
    }

    /// <summary>Hides a tab by name (Java's private <c>hideTab</c>): the page is removed from the strip; the tab lists keep the
    /// tab, so <see cref="ShowTab"/> can insert it again in its original order.</summary>
    /// <param name="tabName">the tab name.</param>
    private void HideTab(string tabName)
    {
        var tabIndex = IndexOfTab(tabName);
        if (tabIndex == -1)
        {
            return;
        }

        TabPages.RemoveAt(tabIndex);
    }

    /// <summary>Shows a tab by name again (Java's private <c>showTab</c>): the page is inserted before the first visible tab that
    /// follows it in the model order, so the strip keeps Java's ordering.</summary>
    /// <param name="tabName">the tab name.</param>
    private void ShowTab(string tabName)
    {
        if (IndexOfTab(tabName) != -1)
        {
            return;	//	already visible
        }

        var insertAt = 0;
        for (var i = 0; i < tabNames.Count; i++)
        {
            var name = tabNames[i];
            if (name is null)
            {
                continue;
            }

            if (string.Equals(name, tabName, StringComparison.Ordinal))
            {
                var element = i < components.Count ? components[i] : null;
                var tab = i < gTabs.Count ? gTabs[i] : null;
                InsertTab(name, null, element, tab?.GetDescription(), insertAt);
                if (insertAt < TabPages.Count)
                {
                    TabPages[insertAt].Name = name;
                }

                break;
            }

            if (IndexOfTab(name) != -1)
            {
                insertAt++;	//	tab is visible, insert after it
            }
        }
    }

    /// <summary>
    /// The index of a visible tab by its name (the port's <c>indexOfTab(name)</c>, which WinForms does not declare).
    /// </summary>
    /// <param name="tabName">the tab name.</param>
    /// <returns>the page index, or -1.</returns>
    private int IndexOfTab(string? tabName)
    {
        if (string.IsNullOrEmpty(tabName))
        {
            return -1;
        }

        for (var i = 0; i < TabPages.Count; i++)
        {
            var page = TabPages[i];
            if (string.Equals(page.Name, tabName, StringComparison.Ordinal)
                || string.Equals(page.Text, tabName, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// The index of the visible tab of a model tab (Java <c>findTabindex</c>): the models are compared by reference, exactly as
    /// Java's <c>==</c> did.
    /// </summary>
    /// <param name="gridTab">the model tab.</param>
    /// <returns>the tab index, or -1 when the tab is not visible / not found.</returns>
    public int FindTabindex(GridTab gridTab)
    {
        ArgumentNullException.ThrowIfNull(gridTab);

        for (var i = 0; i < gTabs.Count; i++)
        {
            if (!ReferenceEquals(gTabs[i], gridTab))
            {
                continue;
            }

            return i < tabNames.Count ? IndexOfTab(tabNames[i]) : -1;
        }

        return -1;
    }

    /// <summary>
    /// Sets the workbench (tabs at the bottom) or window (tabs at the left/right, per the login language) placement (Java
    /// <c>setWorkbench</c>).
    /// </summary>
    /// <param name="isWorkbench">whether the pane is a workbench.</param>
    /// <summary>
    /// Sets whether the pane is a workbench (Java <c>setWorkbench</c>): a workbench keeps its tabs at the bottom, a normal window
    /// gets a vertical strip down the side â€” LEFT for left-to-right languages, RIGHT otherwise, exactly as Java
    /// (<c>Language.getLoginLanguage().isLeftToRight() ? JTabbedPane.LEFT : JTabbedPane.RIGHT</c>).
    /// </summary>
    /// <remarks>
    /// The vertical strip needs <see cref="TabControl.Multiline"/> in WinForms (see <see cref="CTabbedPane.SetTabPlacement"/>); it is set
    /// by that method for LEFT/RIGHT, and the tab pages are then laid out inside the remaining area just as Swing's LEFT placement did.
    /// </remarks>
    /// <param name="isWorkbench">whether the pane shows a workbench.</param>
    public void SetWorkbench(bool isWorkbench)
    {
        m_workbenchTab = isWorkbench;
        base.SetTabPlacement(isWorkbench
            ? SwingConstants.BOTTOM
            : Compiere.Util.Language.GetLoginLanguage().IsLeftToRight() ? SwingConstants.LEFT : SwingConstants.RIGHT);
    }

    /// <summary>Whether the pane is a workbench (Java <c>isWorkbench</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsWorkbench() => m_workbenchTab;

    /// <summary>
    /// Do not use: Java declares this override to reject direct use of <c>setTabPlacement</c> (the placement is owned by
    /// <see cref="SetWorkbench"/>), but its body only <i>constructs</i> an <c>IllegalAccessError</c> and never throws it, so the
    /// call has no effect. The port keeps the no-op and the warning (a <see langword="new"/> member hiding
    /// <see cref="CTabbedPane.SetTabPlacement(int)"/>).
    /// </summary>
    /// <param name="notUsed">the placement, ignored as in Java.</param>
    public new void SetTabPlacement(int notUsed)
    {
        _ = notUsed;
        _ = new InvalidOperationException("Do not use VTabbedPane.setTabPlacement directly");
    }

    /// <summary>
    /// Disposes all contained panes and grid controllers (Java <c>dispose(APanel)</c>): each nested <see cref="VTabbedPane"/>
    /// is disposed, each <see cref="GridController"/> loses the data-status listener and is disposed, and the pages are
    /// removed.
    /// </summary>
    /// <param name="aPanel">the application panel that was registered as listener.</param>
    public void Dispose(APanel aPanel)
    {
        ArgumentNullException.ThrowIfNull(aPanel);

        for (var i = 0; i < components.Count; i++)
        {
            switch (components[i])
            {
                case VTabbedPane pane:
                    //	Java: tp.removeChangeListener(aPanel) Ã¢â‚¬â€ neither the ported pane nor Java's JTabbedPane keeps a list of
                    //	change listeners on the pane itself (see the class remarks).
                    pane.Dispose(aPanel);
                    break;

                case GridController controller:
                    controller.RemoveDataStatusListener(aPanel);
                    controller.Dispose();
                    break;
            }
        }

        //	Java: removeAll().
        TabPages.Clear();
        m_content.Clear();
    }

    /// <summary>
    /// Whether the tab is enabled (Java <c>isEnabledAt(int)</c>, bug [ 1637763 ]): Java's super value (always enabled in the
    /// port, see the class remarks) is combined with the display logic of the tab's grid controller.
    /// </summary>
    /// <param name="index">the tab index.</param>
    /// <returns>the flag.</returns>
    public bool IsEnabledAt(int index)
    {
        if (index < 0 || index >= TabPages.Count)
        {
            return false;
        }

        var controller = GetControllerAt(index);
        return controller is null || IsDisplay(controller);
    }

    /// <summary>
    /// Whether the display logic of a controller lets its tab be shown (Java's private <c>isDisplay</c>, bug [ 1637763 ]).
    /// </summary>
    /// <param name="gc">the controller.</param>
    /// <returns>the flag.</returns>
    private bool IsDisplay(GridController gc)
    {
        var logic = gc.GetDisplayLogic();
        if (!string.IsNullOrEmpty(logic))
        {
            if (!Evaluator.EvaluateLogic(gc, logic))
            {
                log.Info("Not displayed - " + logic);
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Selects a tab (Java <c>setSelectedIndex(int)</c>): a tab whose display logic hides it is not selected, a jump over more
    /// than one tab level is validated against the parent tabs' data (and reported with <c>TabSwitchJump[Go]</c>), and the
    /// window mnemonics are switched off on the old and on the new tab.
    /// </summary>
    /// <param name="index">the tab index.</param>
    public void SetSelectedIndex(int index)
    {
        if (index < 0 || index >= TabPages.Count)
        {
            return;	//	Java would throw IndexOutOfBoundsException
        }

        var newGC = GetControllerAt(index);

        //	Display.
        if (newGC is not null && !IsDisplay(newGC))
        {
            return;
        }

        var oldIndex = SelectedIndex;
        if (newGC is not null && oldIndex >= 0 && index != oldIndex)
        {
            var oldGC = GetControllerAt(oldIndex);
            if (oldGC is not null)
            {
                if (newGC.GetTabLevel() > oldGC.GetTabLevel() + 1)
                {
                    //	Validate: search for the right tab.
                    GridController? rightGC = null;
                    var canJump = true;
                    var currentLevel = newGC.GetTabLevel();
                    for (var i = index - 1; i >= 0; i--)
                    {
                        var gc = GetControllerAt(i);
                        if (gc is null)
                        {
                            continue;
                        }

                        //	Can only skip a level if all parent data are not stale.
                        if (gc.GetTabLevel() < currentLevel)
                        {
                            if (gc.GetTabLevel() == oldGC.GetTabLevel() + 1)
                            {
                                rightGC = gc;
                            }

                            if (!gc.IsCurrent())
                            {
                                canJump = false;
                            }

                            currentLevel = gc.GetTabLevel();
                        }
                    }

                    if (!canJump)
                    {
                        var message = rightGC is not null
                            ? Msg.GetMsg(Env.GetCtx(), "TabSwitchJumpGo") + "\n" + rightGC.GetTitle()
                            : Msg.GetMsg(Env.GetCtx(), "TabSwitchJump");
                        ADialog.Warn(0, FindForm(), message);
                        return;
                    }
                }

                oldGC.SetMnemonics(false);
            }
        }

        //	Switch (Java: super.setSelectedIndex(index)).
        SelectedIndex = index;
        newGC?.SetMnemonics(true);
    }

    /// <summary>
    /// Evaluates the tab logic (Java <c>evaluate(DataStatusEvent)</c>): when the changed column is one of the registered
    /// dependent columns (or the event carries no column), every non-included grid controller's tab is shown or hidden by its
    /// display logic.
    /// </summary>
    /// <param name="e">the data-status event, or <see langword="null"/> to re-evaluate every tab.</param>
    public void Evaluate(DataStatusEvent? e)
    {
        var process = e is null;
        string? columnName = null;
        if (!process)
        {
            columnName = e!.GetColumnName();
            process = columnName is not null ? m_dependents.Contains(columnName) : true;
        }

        if (!process)
        {
            return;
        }

        log.Config(columnName ?? string.Empty);
        for (var i = 0; i < components.Count; i++)
        {
            if (components[i] is not GridController gc)
            {
                continue;
            }

            //	Ignore included tabs.
            if (gc.IsDetailGrid())
            {
                continue;
            }

            var display = IsDisplay(gc);
            var name = i < tabNames.Count ? tabNames[i] : null;
            if (name is null)
            {
                continue;
            }

            if (display)
            {
                ShowTab(name);
            }
            else
            {
                HideTab(name);
            }
        }
    }

    /// <summary>
    /// The string representation (Java <c>toString</c>): the pane kind, the selected index and the tab count.
    /// </summary>
    /// <returns>the text.</returns>
    public override string ToString()
        => (m_workbenchTab ? "WorkbenchTab" : "WindowTab")
            + " - selected " + SelectedIndex + " of " + TabPages.Count;

    /// <summary>Re-reads the content of the selected tab (pre-existing port member: the model query and the ported table are
    /// not bound to each other, so the host reloads the rows / the editor values).</summary>
    public void DataRefresh()
    {
        switch (GetSelectedComponent())
        {
            case VTable table:
                table.LoadRows();
                break;
            case VPanel panel:
                panel.RefreshValues();
                break;
        }
    }

    /// <summary>The model tab of the selected page (the pre-existing port member).</summary>
    /// <returns>the tab, or <see langword="null"/>.</returns>
    public GridTab? GetSelectedTab()
    {
        if (SelectedIndex < 0 || SelectedIndex >= TabPages.Count)
        {
            return null;
        }

        return GetTabForPage(TabPages[SelectedIndex]);
    }

    /// <summary>The content control of the selected page Ã¢â‚¬â€ a <see cref="VTable"/> or a <see cref="VPanel"/> (the pre-existing
    /// port member).</summary>
    /// <returns>the control, or <see langword="null"/> until the content has been built.</returns>
    public Control? GetSelectedComponent()
    {
        if (SelectedIndex < 0 || SelectedIndex >= TabPages.Count)
        {
            return null;
        }

        var page = TabPages[SelectedIndex];
        return m_content.TryGetValue(page.Name, out var control) ? control : null;
    }

    /// <summary>
    /// The grid controller of a tab (port-only helper of <see cref="IsEnabledAt"/> and <see cref="SetSelectedIndex"/>): the
    /// element registered through <see cref="AddTab"/> when it is a controller, otherwise a controller among the page's
    /// controls (the window path hosts tables/panels, so this is <see langword="null"/> there).
    /// </summary>
    /// <param name="index">the tab index.</param>
    /// <returns>the controller, or <see langword="null"/>.</returns>
    private GridController? GetControllerAt(int index)
    {
        if (index < 0 || index >= TabPages.Count)
        {
            return null;
        }

        var page = TabPages[index];
        var modelIndex = page.Name.Length > 0 ? tabNames.IndexOf(page.Name) : -1;
        if (modelIndex >= 0 && modelIndex < components.Count && components[modelIndex] is GridController registered)
        {
            return registered;
        }

        foreach (Control control in page.Controls)
        {
            if (control is GridController controller)
            {
                return controller;
            }
        }

        return null;
    }

    /// <summary>The model tab of a page (port-only helper: the three parallel lists first, the window model as fallback).</summary>
    /// <param name="page">the page.</param>
    /// <returns>the tab, or <see langword="null"/>.</returns>
    private GridTab? GetTabForPage(TabPage page)
    {
        var modelIndex = page.Name.Length > 0 ? tabNames.IndexOf(page.Name) : -1;
        if (modelIndex >= 0 && modelIndex < gTabs.Count)
        {
            return gTabs[modelIndex];
        }

        if (m_mWindow is not null)
        {
            var index = TabPages.IndexOf(page);
            return index >= 0 ? m_mWindow.GetTab(index) : null;
        }

        return null;
    }

    /// <summary>Cancels the selection of a tab whose display logic hides it (the WinForms counterpart of Java's
    /// <c>isEnabledAt</c> override, see the class remarks).</summary>
    /// <param name="sender">the pane.</param>
    /// <param name="e">the event.</param>
    private void OnSelecting(object? sender, TabControlCancelEventArgs e)
    {
        _ = sender;
        if (e.Action == TabControlAction.Selecting && !IsEnabledAt(e.TabPageIndex))
        {
            e.Cancel = true;
        }
    }

    /// <summary>
    /// Initialises and queries the selected tab on first show, exactly like Java's
    /// <c>VTabbedPane</c>/<c>APanel</c> calling <c>gridTab.initTab(false)</c> when a tab becomes visible (port-only).
    /// </summary>
    private void InitSelectedTab()
    {
        if (SelectedIndex < 0 || SelectedIndex >= TabPages.Count)
        {
            return;
        }

        var page = TabPages[SelectedIndex];
        var tab = GetTabForPage(page);
        if (tab is null)
        {
            return;
        }

        //	When the window panel registered its tab element (GridController / APanelTab), the Java path applies: APanel.StateChanged
        //	initialises and queries the tab. The port-only lazy page builder below must not replace that element (it cleared the page,
        //	ran a second tab.Query on a worker thread and then swapped in a fresh VPanel/VTable — which reset the loaded rows to -1/0
        //	and detached the registered controller).
        var modelIndex = page.Name.Length > 0 ? tabNames.IndexOf(page.Name) : -1;
        if (modelIndex >= 0 && modelIndex < components.Count && components[modelIndex] is not null)
        {
            return;
        }

        page.Controls.Clear();
        var status = new Label
        {
            Text = "Loading " + (tab.GetName() ?? "tab") + "Ã¢â‚¬Â¦",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
        };
        page.Controls.Add(status);

        //	Initialising a tab runs the dictionary lookups and the record query, which can take seconds on a large table. Java
        //	did it on the event thread and froze the frame; here it runs on a worker and the tab shows a loading state, so the
        //	window stays responsive and a slow/blocked query cannot hang the whole client.
        var work = System.Threading.Tasks.Task.Run(() =>
        {
            _ = tab.InitTab(false);
            tab.Query(false);
        });

        if (!work.Wait(TimeSpan.FromSeconds(10)))
        {
            SetStatusText("Still loading " + tab.GetName() + "Ã¢â‚¬Â¦");
            work.ContinueWith(_ => BuildContent(page, tab), TaskContinuationOptions.OnlyOnRanToCompletion);
            work.ContinueWith(_ => SetStatusText("Could not load " + tab.GetName()),
                TaskContinuationOptions.OnlyOnFaulted);
            return;
        }

        BuildContent(page, tab);
    }

    /// <summary>Builds the content control of a tab once its model is ready (must run on the UI thread; port-only).</summary>
    /// <param name="page">the page.</param>
    /// <param name="tab">the tab.</param>
    private void BuildContent(TabPage page, GridTab tab)
    {
        void Build()
        {
            if (IsDisposed || !TabPages.Contains(page))
            {
                return;
            }

            var content = tab.IsSingleRow() ? (Control)new VPanel(tab) : new VTable(tab);
            //	The tab element fills its page, as Swing's tabbed pane lays the component out over the whole tab body
            content.Dock = DockStyle.Fill;
            m_content[page.Name] = content;
            var modelIndex = page.Name.Length > 0 ? tabNames.IndexOf(page.Name) : -1;
            if (modelIndex >= 0 && modelIndex < components.Count)
            {
                components[modelIndex] = content;
            }

            page.Controls.Clear();
            page.Controls.Add(content);
        }

        if (InvokeRequired)
        {
            BeginInvoke(Build);
        }
        else
        {
            Build();
        }
    }

    /// <summary>Sets the text of the loading placeholder of the selected page (port-only).</summary>
    /// <param name="text">the text.</param>
    private void SetStatusText(string text)
    {
        void Apply()
        {
            if (!IsDisposed && SelectedIndex >= 0 && SelectedIndex < TabPages.Count)
            {
                var page = TabPages[SelectedIndex];
                if (page.Controls.Count == 1 && page.Controls[0] is Label label)
                {
                    label.Text = text;
                }
            }
        }

        if (InvokeRequired)
        {
            BeginInvoke(Apply);
        }
        else
        {
            Apply();
        }
    }
}