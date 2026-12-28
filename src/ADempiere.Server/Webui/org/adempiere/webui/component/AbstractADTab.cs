using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.panel;
using org.adempiere.webui.part;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.AbstractADTab</c> (Java 377 lines): the abstract tab container. It keeps the
/// tab-panel list and the dependent-variable names of every added tab, resolves whether a tab may be displayed / is
/// read-only / can be navigated to, prepares the window context of the tab being selected (clearing all tab fields and
/// re-applying the parent tabs' values), builds the tab path, evaluates the tab logic on data-status events and
/// exposes the tab count/panel accessors.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>AbstractUIPart</c> → the ported <see cref="AbstractUIPart"/>; <c>IADTab</c> → <see cref="IADTab"/>;
/// <c>IADTabPanel</c> → <see cref="IADTabPanel"/> (the Java <c>tabPanelList</c> and the <c>adWindowPanel</c> field are
/// typed with the ported interfaces/class instead of <c>object</c>).</item>
/// <item><c>Arrays</c>/<c>ArrayList</c>/<c>Collections.reverse</c> → <see cref="List{T}"/> and
/// <see cref="List{T}.Reverse"/>.</item>
/// <item><c>DataStatusEvent</c> → the ported <see cref="DataStatusEvent"/> (<c>getColumnName()</c> is
/// <see cref="DataStatusEvent.GetColumnName()"/>); <c>updateSelectedIndex</c> additionally guards out-of-range indexes
/// (Java lets <c>List.get</c> throw) returning <see langword="false"/> as the previous port did.</item>
/// <item><c>AbstractADTab</c> keeps <c>getSelectedIndex()</c> abstract: the concrete tab containers (e.g.
/// <see cref="CompositeADTab"/>) supply it, as in Java.</item>
/// </list>
/// </remarks>
public abstract class AbstractADTab : AbstractUIPart, IADTab
{
    /// <summary>Logger (Java <c>private static CLogger log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(AbstractADTab));

    /// <summary>List of dependent variables (Java <c>ArrayList&lt;String&gt; m_dependents</c>).</summary>
    private readonly List<string> m_dependents = [];

    /// <summary>The tab panels (Java <c>protected List&lt;IADTabPanel&gt; tabPanelList</c>).</summary>
    protected readonly List<IADTabPanel> tabPanelList = [];

    /// <summary>The window panel (Java <c>protected AbstractADWindowPanel adWindowPanel</c>).</summary>
    protected AbstractADWindowPanel? adWindowPanel;

    /// <summary>The selected index (kept for the port's bookkeeping; Java reads it through <c>getSelectedIndex()</c>).</summary>
    protected int SelectedIndexValue = -1;

    /// <summary>Java abstract <c>getSelectedIndex()</c> (implemented by the concrete tab container).</summary>
    public abstract int getSelectedIndex();

    /// <summary>Java abstract <c>getSelectedTabpanel()</c> (from <see cref="IADTab"/>).</summary>
    public abstract object? getSelectedTabpanel();

    /// <summary>Java abstract <c>addSelectionEventListener(EventListener)</c> (from <see cref="IADTab"/>).</summary>
    public abstract void addSelectionEventListener(object? listener);

    /// <summary>Java abstract <c>getTabSelectionComponent()</c> (from <see cref="IADTab"/>).</summary>
    public abstract object? getTabSelectionComponent();

    /// <summary>Java abstract <c>isUseExternalSelection()</c> (from <see cref="IADTab"/>).</summary>
    public abstract bool isUseExternalSelection();

    /// <summary>Java abstract <c>setTabplacement(int)</c> (from <see cref="IADTab"/>).</summary>
    public abstract void setTabplacement(int tabPlacement);

    /// <summary>Java abstract <c>findADTabpanel(GridTab)</c> (from <see cref="IADTab"/>).</summary>
    public abstract object? findADTabpanel(GridTab gTab);

    /// <summary>
    /// Java <c>addTab(GridTab gTab, IADTabPanel tabPanel)</c>: adds the tab panel and collects the grid tab's dependent
    /// columns into <c>m_dependents</c> (without duplicates), then lets the subclass build the tab UI.
    /// </summary>
    public void addTab(GridTab gTab, IADTabPanel tabPanel)
    {
        tabPanelList.Add(tabPanel);
        var dependents = gTab.GetDependentOn();
        for (var i = 0; i < dependents.Count; i++)
        {
            var name = dependents[i];
            if (!m_dependents.Contains(name))
            {
                m_dependents.Add(name);
            }
        }

        doAddTab(gTab, tabPanel);
    }

    /// <summary>Java abstract <c>doAddTab</c>.</summary>
    protected abstract void doAddTab(GridTab tab, IADTabPanel tabPanel);

    /// <summary>Java <c>isEnabledAt(int index)</c>: always enabled.</summary>
    public bool isEnabledAt(int index)
    {
        _ = index;
        return true;
    }

    /// <summary>Java private <c>isReadOnly(IADTabPanel newTab)</c>: the grid tab's read-only flag.</summary>
    private bool isReadOnly(IADTabPanel newTab)
    {
        return newTab.getGridTab() is GridTab gTab && gTab.IsReadOnly();
    }

    /// <summary>Java private <c>isDisplay(IADTabPanel newTab)</c>: the grid tab's displayed flag.</summary>
    private bool isDisplay(IADTabPanel newTab)
    {
        return newTab.getGridTab() is GridTab gTab && gTab.IsDisplayed();
    }

    /// <summary>
    /// Java <c>updateSelectedIndex(int oldIndex, int newIndex)</c>: refuses hidden tabs, checks navigation, prepares the
    /// window context and informs the subclass about the selection change.
    /// </summary>
    public bool updateSelectedIndex(int oldIndex, int newIndex)
    {
        if (newIndex < 0 || newIndex >= tabPanelList.Count)
        {
            return false;
        }

        var newTab = tabPanelList[newIndex];

        if (!isDisplay(newTab))
        {
            return false;
        }

        var canJump = true;

        if (newIndex != oldIndex)
        {
            canJump = canNavigateTo(oldIndex, newIndex);
            if (canJump)
            {
                prepareContext(newIndex, newTab);
                doTabSelectionChanged(oldIndex, newIndex);
            }
        }

        return canJump;
    }

    /// <summary>
    /// Java private <c>prepareContext(int newIndex, IADTabPanel newTab)</c>: clears the window context columns of all
    /// tab fields and re-applies the values of the parent tabs (lower tab level, excluding <see cref="WSortTab"/>).
    /// </summary>
    private void prepareContext(int newIndex, IADTabPanel newTab)
    {
        //  update context
        if (newTab != null && (adWindowPanel == null || !adWindowPanel.isEmbedded()))
        {
            var parents = new List<int>();
            //  get parent list
            if (newIndex > 0)
            {
                var currentLevel = newTab.getTabLevel();
                for (var i = newIndex - 1; i >= 0; i--)
                {
                    var adtab = tabPanelList[i];
                    if (adtab.getGridTab() == null)
                    {
                        continue;
                    }

                    if (adtab is WSortTab)
                    {
                        continue;
                    }

                    if (adtab.getTabLevel() < currentLevel || i == 0)
                    {
                        parents.Add(i);
                    }
                }

                parents.Reverse();
            }
            else
            {
                parents.Add(0);
            }

            //  clear context
            for (var i = 0; i < tabPanelList.Count; i++)
            {
                var adtab = tabPanelList[i];
                if (adtab.getGridTab() == null)
                {
                    continue;
                }

                if (adtab is WSortTab)
                {
                    continue;
                }

                var fields = ((GridTab)adtab.getGridTab()!).GetFields();
                foreach (var gf in fields)
                {
                    Env.SetContext(Env.GetCtx(), gf.GetWindowNo(), gf.GetColumnName(), string.Empty);
                }
            }

            //  add parent value to context
            if (parents.Count > 0)
            {
                foreach (var i in parents)
                {
                    var adtab = tabPanelList[i];
                    var fields = ((GridTab)adtab.getGridTab()!).GetFields();
                    foreach (var gf in fields)
                    {
                        if (gf.GetValue() != null)  //  preserve value of tab above if null on current tab
                        {
                            gf.UpdateContext();
                        }
                    }
                }
            }
        }
    }

    /// <summary>Java abstract <c>doTabSelectionChanged(int oldIndex, int newIndex)</c>.</summary>
    protected abstract void doTabSelectionChanged(int oldIndex, int newIndex);

    /// <summary>Java <c>isReadOnly(int index)</c> (FR [ 1115 ]): whether the tab at the index is read-only.</summary>
    public virtual bool isReadOnly(int index)
    {
        if (index >= tabPanelList.Count)
        {
            return false;
        }

        if (index < 0)
        {
            return true;
        }

        var newTab = tabPanelList[index];
        if (newTab is ADTabPanel)
        {
            if (!isReadOnly(newTab))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Java <c>isDisplay(int index)</c>: whether the tab at the index is displayed.</summary>
    public virtual bool isDisplay(int index)
    {
        if (index >= tabPanelList.Count)
        {
            return false;
        }

        if (index < 0)
        {
            return false;
        }

        var newTab = tabPanelList[index];
        if (newTab is ADTabPanel)
        {
            if (!isDisplay(newTab))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Java <c>canNavigateTo(int fromIndex, int toIndex)</c>: moving to a deeper tab level requires that every shallower
    /// parent tab between the two is the current one.
    /// </summary>
    public virtual bool canNavigateTo(int fromIndex, int toIndex)
    {
        if (toIndex < 0 || toIndex >= tabPanelList.Count)
        {
            return false;
        }

        var newTab = tabPanelList[toIndex];
        if (newTab is ADTabPanel)
        {
            if (!isDisplay(newTab))
            {
                return false;
            }
        }

        var canJump = true;

        if (toIndex != fromIndex)
        {
            var oldTabpanel = fromIndex >= 0 && fromIndex < tabPanelList.Count ? tabPanelList[fromIndex] : null;
            if (oldTabpanel != null)
            {
                var oldTab = oldTabpanel;
                if (newTab.getTabLevel() > oldTab.getTabLevel())
                {
                    var currentLevel = newTab.getTabLevel();
                    for (var i = toIndex - 1; i >= 0; i--)
                    {
                        var tabPanel = tabPanelList[i];
                        if (tabPanel.getTabLevel() < currentLevel)
                        {
                            if (!tabPanel.isCurrent())
                            {
                                canJump = false;
                                break;
                            }

                            currentLevel = tabPanel.getTabLevel();
                        }
                    }
                }
            }
        }

        return canJump;
    }

    /// <summary>Java <c>getPath()</c>: the full tab path ("parent > child").</summary>
    public virtual string getPath()
    {
        var path = new System.Text.StringBuilder();
        var s = getSelectedIndex();
        if (s <= 0)
        {
            s = 0;
        }

        if (tabPanelList.Count == 0 || s >= tabPanelList.Count)
        {
            return path.ToString();
        }

        var p = tabPanelList[s];
        for (var i = 0; i <= s; i++)
        {
            string? n = null;
            if (i == s)
            {
                n = p.getTitle();
            }
            else
            {
                var t = tabPanelList[i];
                if (t.getTabLevel() < p.getTabLevel())
                {
                    n = t.getTitle();
                }
            }

            if (n != null)
            {
                if (path.Length > 0)
                {
                    path.Append(" > ");
                }

                path.Append(n);
            }
        }

        return path.ToString();
    }

    /// <summary>
    /// Java <c>evaluate(DataStatusEvent e)</c>: evaluates the tab logic when the event is null, has no column name or
    /// names one of the tab's dependent columns.
    /// </summary>
    public virtual void evaluate(object? e)
    {
        var process = e == null;
        string? columnName = null;
        if (!process && e is DataStatusEvent dse)
        {
            columnName = dse.GetColumnName();
            if (columnName != null)
            {
                process = m_dependents.Contains(columnName);
            }
            else
            {
                process = true;
            }
        }

        if (process)
        {
            log.Fine("evaluate: updateTabState");
            updateTabState();
        }
    }

    /// <summary>Java abstract <c>updateTabState()</c>.</summary>
    protected abstract void updateTabState();

    /// <summary>Java <c>getTabCount()</c>: the number of tab panels present.</summary>
    public int getTabCount()
    {
        return tabPanelList.Count;
    }

    /// <summary>Java <c>getADTabpanel(int index)</c>: the tab panel at the index; out-of-range throws
    /// <see cref="IndexOutOfRangeException"/> (Java <c>IndexOutOfBoundsException</c>).</summary>
    public object? getADTabpanel(int index)
    {
        try
        {
            var tabPanel = tabPanelList[index];
            return tabPanel;
        }
        catch (Exception ex)
        {
            throw new IndexOutOfRangeException(ex.Message);
        }
    }

    /// <summary>Java <c>setSelectedIndex(int newIndex)</c>: updates the selected index from the current one.</summary>
    public void setSelectedIndex(int newIndex)
    {
        var oldIndex = getSelectedIndex();
        updateSelectedIndex(oldIndex, newIndex);
        SelectedIndexValue = newIndex;
    }

    /// <summary>Java <c>setADWindowPanel(AbstractADWindowPanel abstractADWindowPanel)</c>.</summary>
    public void setADWindowPanel(AbstractADWindowPanel abstractADWindowPanel)
    {
        adWindowPanel = abstractADWindowPanel;
    }
}
