using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Single-record form of a tab: one label/editor pair per displayed field, grouped in field groups (tab page, collapsible
/// section or plain label+separator), plus the included (detail) tabs. Port of <c>org.compiere.grid.VPanel</c> (738 Java
/// lines) â€” the panel Java's <see cref="GridController"/> shows as the single-row presentation.
/// </summary>
/// <remarks>
/// <para><b>Structure (Java â†’ port).</b> Java's <c>VPanel</c> is a <c>CTabbedPane</c> whose first tab hosts <c>m_main</c>, a
/// <c>CPanel</c> with a <c>MigLayout</c>; field groups of type <c>Tab</c> add further tab pages, type <c>Collapse</c> add a
/// <c>CollapsiblePanel</c> section to <c>m_main</c>, and type <c>Label</c> (or no group) adds a header label and a separator
/// to <c>m_main</c>. The port keeps exactly that tree: <see cref="VPanel"/> derives from <see cref="CTabbedPane"/>, its first
/// tab hosts a <see cref="CPanel"/> that is <c>m_main</c>, group tabs are further pages and collapsible groups use the ported
/// <see cref="CollapsiblePanel"/>.</para>
/// <para><b>Documented substitutions (no MigLayout, SwingX or AWT type is referenced):</b></para>
/// <list type="bullet">
/// <item><c>MigLayout</c> + <c>ConstraintParser</c>/<c>BoundSize</c>/<c>LayoutCallback</c> â†’ a <see cref="TableLayoutPanel"/>
/// with <b>four columns</b> (label | editor | label | editor) per container, i.e. two label/editor pairs per row â€” the layout
/// the port already used for this panel. <c>hidemode 3</c> ("hidden fields take no part in the grid") is reproduced because
/// <see cref="GridController.DynamicDisplay"/> only toggles <see cref="Control.Visible"/> and the layout panel skips hidden
/// cells; <c>newline</c>/<c>wrap 0</c> map to the fixed two-pair row wrapping of the grid, and <c>spanx</c> maps to
/// <see cref="TableLayoutPanel.SetColumnSpan"/>.</item>
/// <item><c>LayoutCallback.getSize(ComponentWrapper)</c> (the min/preferred size group that kept all labels equally wide and
/// all fields equally wide across the grouped panels) â†’ <see cref="GetSize"/>: it returns the same min = preferred bound for
/// a component (<c>labelMinWidth</c> for a label, <c>fieldMinWidth</c> for a field, each with the component's preferred
/// height), and <see cref="AddField"/> feeds the result back into the grid's label-column width â€” the observable effect of
/// Java's size group. <c>LayoutCallback.correctBounds(ComponentWrapper)</c> is empty in Java and is kept empty in
/// <see cref="CorrectBounds"/>.</item>
/// <item><c>DropShadowBorder</c> (SwingX, <c>marginBorder</c>) â†’ the port ships no SwingX border but has its own
/// <see cref="ShadowBorder"/> (the ported drop-shadow border), which is applied to the panel that hosts <c>m_main</c> â€” a
/// <see cref="TabControl"/> has no <c>setBorder</c>, so the shadow is drawn around the visible content instead of around the
/// tab strip.</item>
/// <item><c>Component</c> â†’ <see cref="Control"/>; <c>Container.getComponents()</c> â†’ <see cref="Control.Controls"/>;
/// <c>getTabCount()/getComponentAt(i)</c> â†’ <see cref="TabControl.TabPages"/> and the page's first child.
/// <c>JPanel</c> â†’ <see cref="CPanel"/>; <c>JLabel</c> â†’ <see cref="CLabel"/>; <c>JSeparator</c> â†’ a one-pixel
/// <see cref="Panel"/> (WinForms has no separator control); <c>Box.createVerticalStrut(1)</c> (the two invisible struts Java
/// inserts to force collapsible groups to two columns) â†’ unnecessary, the ported grid has fixed columns.</item>
/// <item><c>JXCollapsiblePane.getContentPane()</c> â†’ the ported <see cref="CollapsiblePanel.GetCollapsiblePane"/> <i>is</i> its
/// content pane (the substitution the ported control documents), so the content <see cref="Control.Controls"/> replace
/// <c>getContentPane().getComponents()</c>.</item>
/// <item><c>VEditorFactory.getEditor/getLabel</c> â†’ <see cref="VEditorFactory.GetEditor(GridTab?,GridField?,bool)"/> and
/// <see cref="VEditorFactory.GetLabel"/>; the editors are the ported <see cref="VEditor"/> classes, so
/// <c>(Component)editor</c> becomes the editor cast to <see cref="Control"/> (every ported editor is a WinForms control).</item>
/// <item><c>X_AD_FieldGroup.FIELDGROUPTYPE_Tab/Label/Collapse</b></c> â€” the ported generated class exposes the
/// <c>FieldGroupType</c> column but not the generated string constants, so the three values are declared as the private
/// constants below (they are <c>"T"</c>, <c>"L"</c> and <c>"C"</c> in the Java model).</item>
/// <item><b>Where the fields come from:</b> Java built only the layout and <see cref="GridController"/> created the editors
/// and called <c>addFieldBuffered</c>. The ported panel is constructed with the tab (<see cref="VPanel(GridTab)"/>, the
/// existing public API) and therefore runs Java's "set mnemonic for every displayed field" + "create editor and buffer the
/// field" loops itself in <see cref="BuildFields"/> â€” the same calls, in the same order, just owned by the panel because its
/// constructor has the tab. The layout-only constructors Java declares (<c>VPanel(String)</c>, <c>VPanel(String,int)</c>) are
/// ported too: they build the empty layout and a host can feed editors through <see cref="AddFieldBuffered"/>.</item>
/// <item><b>Value flow:</b> Java's <see cref="GridController"/> is the vetoable-change listener of every editor and writes the
/// value into the tab. The ported <see cref="VTabbedPane"/> also shows a panel without a controller, so the panel itself is an
/// <see cref="IVetoableChangeListener"/>: it registers on every editor and writes the value into the tab <b>only when no
/// <see cref="GridController"/> hosts it</b> (walking up the parents at event time). With a controller the panel stays
/// passive and Java's single write path applies; without one the previous port behaviour (value written straight into the tab,
/// error reported by <see cref="ADialog"/>) is preserved. <see cref="RefreshValues"/> is the pre-existing port member that
/// pushes the model values into the editors.</item>
/// <item><c>KeyStroke</c>/<c>InputMap</c> of the <c>DocAction</c> (SHIFT+F4) and <c>Posted</c> (SHIFT+F5) buttons â†’
/// <see cref="Control.KeyDown"/> on the ported <see cref="VButton"/> pressing it (<c>PerformClick</c>), which is the visible
/// effect of Java's "pressed"/"released" action bindings.</item>
/// <item><c>CLabel.setDisplayedMnemonic</c>/<c>VCheckBox.setMnemonic</c>/<c>VButton.setMnemonic</c> â†’ WinForms renders a
/// mnemonic from the <c>&amp;</c> prefix in <see cref="Control.Text"/>; <see cref="SetMnemonics"/> applies/removes that prefix
/// (reversibly, remembering the character per control) for the check boxes and buttons, and for the labels â€” whose ported
/// <see cref="CLabel"/> turns <see cref="Control.UseMnemonic"/> off â€” only records the state, because a WinForms label cannot
/// underline a character (documented gap of the <i>rendering</i>, not of the API).</item>
/// <item><c>APanel(detail, m_WindowNo)</c> of <see cref="IncludeTab"/> â†’ the ported <see cref="APanel(GridController,int)"/>
/// nested panel, added with <see cref="DockStyle.Fill"/> to the content of the included-tab section (Java set a
/// <c>BorderLayout</c> and added it <c>CENTER</c>).</item>
/// <item><c>java.awt.Font.deriveFont(BOLD+ITALIC, size)</c> â†’ <see cref="Font"/> built from the label font family;
/// <c>Insets</c> â†’ <see cref="Padding"/>; <c>Dimension</c> â†’ <see cref="Size"/>;
/// <c>AdempierePLAF.getFormBackground()</c>/<c>getFont_Label()</c>/<c>CompiereColor.getDefaultBackground()</c> â†’
/// <see cref="AdempierePLAF.GetFormBackground"/>/<see cref="AdempierePLAF.GetFont_Label"/>/
/// <see cref="CompiereColor.GetDefaultBackground"/>; <c>serialVersionUID</c> â†’ <see cref="SerialVersionUid"/>.</item>
/// </list>
/// <para><b>Java's commented-out code is not code:</b> the Java source only comments out the <c>getSize</c> call of the layout
/// callback in <c>correctBounds</c> terms; nothing else of the file is dead. The port keeps the same live behaviour.</para>
/// </remarks>
public class VPanel : CTabbedPane, IVetoableChangeListener
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    /// <remarks>Java declares it per class; the constant hides the one <see cref="CTabbedPane"/> declares for its own Java
    /// class, which is what the <see langword="new"/> keeps explicit (no serialization happens in .NET).</remarks>
    public new const long SerialVersionUid = 8227080366665213627L;

    /// <summary>Field group type "Tab" (Java <c>X_AD_FieldGroup.FIELDGROUPTYPE_Tab</c>, value <c>"T"</c>).</summary>
    private const string FieldGroupTypeTab = "T";

    /// <summary>Field group type "Label" (Java <c>X_AD_FieldGroup.FIELDGROUPTYPE_Label</c>, value <c>"L"</c>).</summary>
    private const string FieldGroupTypeLabel = "L";

    /// <summary>Field group type "Collapse" (Java <c>X_AD_FieldGroup.FIELDGROUPTYPE_Collapse</c>, value <c>"C"</c>).</summary>
    private const string FieldGroupTypeCollapse = "C";

    /// <summary>Name/title of the first tab that hosts <c>m_main</c> (Java's <c>m_tablist.put("main", m_main)</c>).</summary>
    private const string MainName = "main";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VPanel));

    /// <summary>The window number the included panels are created with (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>Show the layout grid (Java <c>debug</c>; it only appends <c>, debug</c> to the layout constraints, which the
    /// ported <see cref="TableLayoutPanel"/> has no counterpart for â€” kept so the field and the branch exist as in Java).</summary>
    private readonly bool debug = false;

    /// <summary>The default layout constraints (Java <c>defaultLayoutConstraints</c>: <c>"hidemode 3"</c> plus
    /// <c>", debug"</c> when <see cref="debug"/>). Kept for parity and logging; the ported grid always skips hidden cells.</summary>
    private readonly string defaultLayoutConstraints;

    /// <summary>The widest label so far (Java <c>labelMinWidth</c>, the label half of the <c>getSize</c> size group).</summary>
    private int labelMinWidth;

    /// <summary>The widest field so far (Java <c>fieldMinWidth</c>, the field half of the <c>getSize</c> size group).</summary>
    private int fieldMinWidth;

    /// <summary>Whether the login language is left to right (Java <c>m_leftToRight</c>; Java declares it and never reads it â€”
    /// the port reads it to pick the label alignment, since MigLayout's "align trailing" is the leading side in a right-to-left
    /// language).</summary>
    private readonly bool m_leftToRight = Language.GetLoginLanguage().IsLeftToRight();

    /// <summary>The previous field group (Java <c>m_oldFieldGroup</c>).</summary>
    private string? m_oldFieldGroup;

    /// <summary>The previous field group type (Java <c>m_oldFieldGroupType</c>).</summary>
    private string? m_oldFieldGroupType;

    /// <summary>The field-group containers by group name (Java <c>m_tablist</c>): a <see cref="CPanel"/> for a "Tab" group and
    /// a <see cref="CollapsiblePanel"/> for a "Collapse" group.</summary>
    private readonly Dictionary<string, Control> m_tablist = new(StringComparer.Ordinal);

    /// <summary>The included-tab sections by <c>AD_Tab_ID</c> (Java <c>m_tabincludelist</c>).</summary>
    private readonly Dictionary<int, CollapsiblePanel> m_tabincludelist = [];

    /// <summary>The main panel of the first tab (Java <c>m_main</c>), with the Adempiere default background.</summary>
    private readonly CPanel m_main = new(CompiereColor.GetDefaultBackground());

    /// <summary>The drop-shadow border Java set on the tabbed pane (Java <c>marginBorder</c>, a SwingX
    /// <c>DropShadowBorder</c>; the ported <see cref="ShadowBorder"/> is the port's drop-shadow border).</summary>
    private readonly Border marginBorder = new ShadowBorder();

    /// <summary>The buffered previous editor (Java <c>prevEditor</c>).</summary>
    private VEditor? prevEditor;

    /// <summary>The buffered previous field (Java <c>prevField</c>).</summary>
    private GridField? prevField;

    /// <summary>Whether the buffered field moves the next one to a new line (Java <c>wrap</c>).</summary>
    private bool wrap;

    /// <summary>The mnemonics already used in this panel (Java <c>m_mnemonics</c>).</summary>
    private readonly List<char> m_mnemonics = new(30);

    /// <summary>The controls that carry a mnemonic (Java <c>m_fields</c>), i.e. the labels, check boxes and buttons.</summary>
    private readonly List<Control> m_fields = new(30);

    /// <summary>The included grid controllers by <c>AD_Tab_ID</c> (Java <c>includedTabList</c>), so an included tab that is
    /// registered before its section exists is added when the section is created.</summary>
    private readonly Dictionary<int, GridController> includedTabList = [];

    /// <summary>The tab whose fields are shown, or <see langword="null"/> for the layout-only constructors (port-only field:
    /// Java's panel never held the tab, its controller did).</summary>
    private readonly GridTab? m_mTab;

    /// <summary>The field/editor pairs added to the panel (port-only: <see cref="RefreshValues"/> iterates them).</summary>
    private readonly List<(GridField Field, VEditor Editor)> m_fieldEditors = [];

    /// <summary>The logical grid of a container (port-only): the <see cref="TableLayoutPanel"/> that holds its label/editor
    /// pairs and the current row/slot cursor. Java's <c>MigLayout</c> kept that state inside the layout manager.</summary>
    private readonly Dictionary<Control, PanelGrid> m_grids = [];

    /// <summary>The mnemonic character currently applied to a control (port-only: makes <see cref="SetMnemonics"/> reversible
    /// when the character is shown through the <c>&amp;</c> prefix of <see cref="Control.Text"/>).</summary>
    private readonly Dictionary<Control, char> m_appliedMnemonics = [];

    /// <summary>
    /// Creates the panel for a tab (the existing port API): builds the layout and then the fields of the tab, exactly the
    /// calls Java's <see cref="GridController"/> made after it had created the panel (see <see cref="BuildFields"/>).
    /// </summary>
    /// <param name="gridTab">the tab to show.</param>
    public VPanel(GridTab gridTab)
        : this(gridTab.GetName() ?? string.Empty, gridTab.GetWindowNo())
    {
        m_mTab = gridTab;
        BuildFields();
    }

    /// <summary>Creates an empty panel with the given name (Java <c>VPanel(String Name)</c>).</summary>
    /// <param name="name">the name/title of the panel.</param>
    public VPanel(string name)
        : this(name, 0)
    {
    }

    /// <summary>
    /// Creates an empty panel (Java <c>VPanel(String Name, int WindowNo)</c>): <c>m_main</c> is added as the first tab, the
    /// field-group containers are still to be created by <see cref="AddFieldBuffered"/>, and the margin border is applied.
    /// </summary>
    /// <param name="name">the name/title of the panel.</param>
    /// <param name="windowNo">the window number the included panels use.</param>
    public VPanel(string name, int windowNo)
    {
        m_WindowNo = windowNo;
        defaultLayoutConstraints = "hidemode 3";	//	hidden fields take no part in the grid
        if (debug)
        {
            defaultLayoutConstraints += ", debug";
        }

        //	Java: m_main.setName(Name); its MigLayout gets the default constraints and the layout callback.
        m_main.Name = name;
        m_main.Dock = DockStyle.Fill;
        m_main.AutoSize = false;
        m_main.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _ = CreateGrid(m_main);
        m_tablist[MainName] = m_main;

        //	Java: this.setBorder(marginBorder). A TabControl has no border; the shadow is drawn around the panel that hosts
        //	m_main (see the class remarks).
        var host = new CPanel { Name = name, Dock = DockStyle.Fill, AutoScroll = true };
        host.Controls.Add(m_main);
        BorderSupport.Attach(host, () => marginBorder);
        BorderSupport.Apply(host, marginBorder);

        //	Java: CPanel dummy with a BorderLayout that holds m_main NORTH; this.add(dummy).
        InsertNamedTab(name, host, name);
    }

    /// <summary>The tab whose fields the panel shows (the pre-existing port member).</summary>
    /// <returns>the tab, or <see langword="null"/> for the layout-only constructors.</returns>
    public GridTab? GetMTable() => m_mTab;

    /// <summary>
    /// Creates the editors of every displayed field and adds them to the layout â€” Java's <see cref="GridController"/>
    /// "Set Softcoded Mnemonic &amp;x" + "Add Fields" loops, run by the panel because its constructor owns the tab (see the
    /// class remarks).
    /// </summary>
    private void BuildFields()
    {
        if (m_mTab is null)
        {
            return;
        }

        var fields = m_mTab.GetFields();

        //	Set Softcoded Mnemonic &x (before the editors are created, so AddField can apply the label mnemonic).
        foreach (var field in fields)
        {
            if (field is not null && field.IsDisplayed())
            {
                SetMnemonic(field);
            }
        }

        //	Add Fields.
        foreach (var field in fields)
        {
            if (field is null || !field.IsDisplayed())
            {
                continue;
            }

            var editor = VEditorFactory.GetEditor(m_mTab, field, false);
            if (editor is null)
            {
                log.Warning("Editor not created for " + field.GetColumnName());
                continue;
            }

            AddFieldBuffered(editor, field);
        }

        //	Flush the last one through.
        AddFieldBuffered(null, null);
    }

    /// <summary>
    /// Adds a field to the buffer and pushes the previously buffered field to the panel (Java <c>addFieldBuffered</c>), which
    /// is what makes <c>isSameLine</c>/<c>wrap</c> work: the decision whether a field starts a new line belongs to the
    /// <i>next</i> field.
    /// </summary>
    /// <param name="editor">the editor, or <see langword="null"/> for the final flush.</param>
    /// <param name="mField">the field model, or <see langword="null"/> for the final flush.</param>
    public void AddFieldBuffered(VEditor? editor, GridField? mField)
    {
        wrap = mField is not null && !mField.IsSameLine();

        if (prevEditor is not null && prevField is not null)
        {
            AddField(prevEditor, prevField);
        }

        prevEditor = editor;
        prevField = mField;
    }

    /// <summary>
    /// Adds the previous field and its label to the panel (Java <c>addField</c>): an included-tab section for a field that
    /// carries <c>AD_Tab_ID</c>, otherwise the label and the editor of the field group the field belongs to. The field group
    /// is created on its first field (see <see cref="AddGroup"/>).
    /// </summary>
    /// <param name="editor">the editor, or <see langword="null"/> for a field without one.</param>
    /// <param name="mField">the field model.</param>
    public void AddField(VEditor? editor, GridField? mField)
    {
        if (mField is null)
        {
            //	Java dereferences mField unconditionally; the port keeps the null guard of the buffered flush.
            return;
        }

        //	FR [ 1757088 ]: a field of an included tab creates the collapsible section the included grid goes into.
        var adTabId = mField.GetIncluded_Tab_ID();
        if (adTabId != 0)
        {
            var section = new CollapsiblePanel(string.Empty);
            m_tabincludelist[adTabId] = section;
            AddFullWidthRow(section);	//	Java: m_main.add(m_tab, "newline, spanx, growx")
            section.Name = "IncludedTab#" + adTabId;

            if (includedTabList.TryGetValue(adTabId, out var included))
            {
                IncludeTab(included);
            }

            return;
        }

        var label = VEditorFactory.GetLabel(mField);
        if (label is null && editor is null)
        {
            return;
        }

        var sameLine = mField.IsSameLine();

        //	FR [ 1757088 ]: the field group decides where the label and the editor go.
        var fieldGroup = mField.GetFieldGroup();
        var fieldGroupType = mField.GetFieldGroupType();
        if (Compiere.Util.Util.IsEmpty(fieldGroup))
        {
            fieldGroup = m_oldFieldGroup;
            fieldGroupType = m_oldFieldGroupType;
        }

        if (AddGroup(fieldGroup, fieldGroupType))
        {
            if (string.Equals(fieldGroupType, FieldGroupTypeCollapse, StringComparison.Ordinal)
                && fieldGroup is not null
                && m_tablist.TryGetValue(fieldGroup, out var groupPanel)
                && groupPanel is CollapsiblePanel collapsible)
            {
                collapsible.SetCollapsed(mField.GetIsCollapsedByDefault());
            }

            sameLine = false;
        }
        else
        {
            fieldGroup = m_oldFieldGroup;
            fieldGroupType = m_oldFieldGroupType;
        }

        //	*** The Label ***
        if (label is null)
        {
            label = new CLabel(string.Empty) { Name = mField.GetColumnName() };
        }

        //	Java: if (mField.isCreateMnemonic()) setMnemonic(label, mField.getMnemonic()).
        if (mField.IsCreateMnemonic())
        {
            SetMnemonic(label, mField.GetMnemonic());
        }

        //	Label constraints: Java's "align trailing" (+ ", newline" when not on the same line). The ported grid keeps the
        //	label in its label column; the newline becomes the row wrap of the two-pair grid.
        label.TextAlign = m_leftToRight ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;

        var container = GetGroupContainer(fieldGroup, fieldGroupType);
        var grid = CreateGrid(container);

        //	*** The Field ***
        var fieldControl = editor as Control;
        if (fieldControl is not null)
        {
            //	Long fields span all remaining columns (Java's ",spanx").
            fieldControl.Dock = DockStyle.None;	//	the ported MigLayout positions the editor
        }

        AddPair(grid, label, fieldControl);

        //	The label width is the label half of Java's size group.
        var labelSize = GetSize(label);
        if (labelSize.Width > labelMinWidth)
        {
            labelMinWidth = labelSize.Width;
            UpdateLabelColumnWidth();
        }

        if (fieldControl is null)
        {
            return;
        }

        //	Java: a collapsible group fixes the minimum size of its editors and keeps the widest field width.
        if (string.Equals(fieldGroupType, FieldGroupTypeCollapse, StringComparison.Ordinal))
        {
            fieldControl.MinimumSize = fieldControl.GetPreferredSize(Size.Empty);
        }

        if (!mField.IsLongField())
        {
            var fieldSize = GetSize(fieldControl);
            if (fieldSize.Width > fieldMinWidth)
            {
                fieldMinWidth = fieldSize.Width;
            }
        }

        //	Link the label to the field (Java's setLabelFor) â€” the ported label focuses it on click.
        label.SetLabelFor(fieldControl);

        //	Java's else-branch (setMnemonic(editor, ...) when there is no label) is unreachable there too: the label is
        //	created above when the factory returns none.

        //	Initial value: Java's GridController.updateSingleRow pushed the field value into the editor; doing it here (before
        //	the vetoable-change registration) keeps the display right for a panel built after the tab has loaded its data.
        if (editor is not null)
        {
            editor.SetValue(mField.GetValue());

            //	Value flow: the panel writes into the tab only when no GridController hosts it (see the class remarks).
            editor.AddVetoableChangeListener(this);
            m_fieldEditors.Add((mField, editor));
        }

        _ = sameLine;	//	Java keeps the flag for the constraints only; the ported grid always places two pairs per row.
    }

    /// <summary>
    /// Adds a field group when it is new (Java <c>addGroup</c>): a "Tab" group gets its own tab page, a "Collapse" group a
    /// <see cref="CollapsiblePanel"/> section of <c>m_main</c>, and a "Label" group (or no group) a bold/italic header label
    /// and a separator. The first call normalises the previous group to the empty string, so a field without a group is added
    /// to <c>m_main</c>.
    /// </summary>
    /// <param name="fieldGroup">the field group name (may be empty/ <see langword="null"/>).</param>
    /// <param name="fieldGroupType">the field group type (<c>"T"</c>, <c>"L"</c>, <c>"C"</c>).</param>
    /// <returns><see langword="true"/> when a group was added.</returns>
    private bool AddGroup(string? fieldGroup, string? fieldGroupType)
    {
        //	First time - add top.
        if (m_oldFieldGroup is null)
        {
            m_oldFieldGroup = string.Empty;
            m_oldFieldGroupType = string.Empty;
        }

        if (string.IsNullOrEmpty(fieldGroup)
            || string.Equals(fieldGroup, m_oldFieldGroup, StringComparison.Ordinal))
        {
            return false;
        }

        //	FR [ 1757088 ]: an already created group is not created twice.
        if (m_tablist.ContainsKey(fieldGroup))
        {
            return false;
        }

        if (string.Equals(fieldGroupType, FieldGroupTypeTab, StringComparison.Ordinal))
        {
            //	Java: a CPanel with the Adempiere form background and its own MigLayout, hosted NORTH in a dummy panel with an
            //	empty (10,12,0,12) border, added as a tab page of the VPanel.
            var tab = new CPanel
            {
                Name = fieldGroup,
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = AdempierePLAF.GetFormBackground(),
            };
            _ = CreateGrid(tab);

            var dummy = new CPanel { Name = fieldGroup, Dock = DockStyle.Fill };
            dummy.Controls.Add(tab);
            var dummyBorder = BorderFactory.CreateEmptyBorder(10, 12, 0, 12);
            BorderSupport.Attach(dummy, () => dummyBorder);
            BorderSupport.Apply(dummy, dummyBorder);

            InsertNamedTab(fieldGroup, dummy, fieldGroup);
            m_tablist[fieldGroup] = tab;
        }
        else if (string.Equals(fieldGroupType, FieldGroupTypeCollapse, StringComparison.Ordinal))
        {
            //	Java: a CollapsiblePanel whose JXCollapsiblePane is not animated and gets the form background; the section is
            //	added to m_main spanning the width.
            var collapsible = new CollapsiblePanel(fieldGroup) { Name = fieldGroup };
            var content = collapsible.GetCollapsiblePane();
            content.BackColor = AdempierePLAF.GetFormBackground();
            var contentPanel = new CPanel { Name = fieldGroup, Dock = DockStyle.Fill };
            content.Controls.Add(contentPanel);
            _ = CreateGrid(contentPanel);
            AddFullWidthRow(collapsible);	//	Java: m_main.add(collapsibleSection, "newline, spanx, growx")
            m_tablist[fieldGroup] = collapsible;

            //	Java also inserts two invisible struts (and two empty labels) so a collapsible group keeps at least two
            //	columns; the ported grid has fixed columns, so nothing is inserted (see the class remarks).
        }
        else
        {
            //	Label group (or an unknown type, which Java treats as a label group too).
            var label = new CLabel(fieldGroup, SwingConstants.LEADING);
            label.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	no per-class style: the theme font is used
            AddFullWidthRow(label);		//	Java: m_main.add(label, "newline, alignx leading, spanx, growx")

            //	Java: m_main.add(new JSeparator(), "newline, spanx, growx") â€” the port has no separator control.
            AddFullWidthRow(new Panel { Height = 1, BackColor = global::Adempiere.Plaf.AdempierePLAF.GetSecondary2() });
        }

        m_oldFieldGroup = fieldGroup;
        m_oldFieldGroupType = fieldGroupType;
        return true;
    }

    /// <summary>
    /// Sets the mnemonic of a field from its header's <c>&amp;x</c> marker (Java <c>setMnemonic(GridField)</c>): the character
    /// is assigned to the field and reserved in <see cref="m_mnemonics"/>; a conflict is logged, as in Java.
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetMnemonic(GridField mField)
    {
        if (mField is null || mField.IsCreateMnemonic())
        {
            return;
        }

        var text = mField.GetHeader();
        var pos = text?.IndexOf('&') ?? -1;

        //	We have a mnemonic - creates Ctrl_Shift_.
        if (pos != -1 && text is not null && text.Length > pos + 1)	//	Java's "length() > pos" could not fail; the port guards the character it reads
        {
            var mnemonic = char.ToUpperInvariant(text[pos + 1]);
            if (mnemonic != ' ')
            {
                if (!m_mnemonics.Contains(mnemonic))
                {
                    mField.SetMnemonic(mnemonic);
                    m_mnemonics.Add(mnemonic);
                }
                else
                {
                    log.Warning(mField.GetColumnName()
                        + " - Conflict - Already exists: " + mnemonic + " (" + text + ")");
                }
            }
        }
    }

    /// <summary>
    /// Sets the mnemonic of a label (Java's private <c>setMnemonic(CLabel, char)</c>): the <c>&amp;</c> marker is removed from
    /// the text and the predefined (or the first free) character is stored as the label's saved mnemonic.
    /// </summary>
    /// <param name="label">the label.</param>
    /// <param name="predefinedMnemonic">the predefined mnemonic, or 0.</param>
    private void SetMnemonic(CLabel label, char predefinedMnemonic)
    {
        var text = label.Text;
        var pos = text.IndexOf('&');
        if (pos != -1 && predefinedMnemonic != 0)
        {
            text = text.Remove(pos, 1);
            label.Text = text;
            label.SetSavedMnemonic(predefinedMnemonic);
            m_fields.Add(label);
            log.Finest(predefinedMnemonic + " - " + label.Name);
        }
        else
        {
            var mnemonic = GetMnemonic(text, label);
            if (mnemonic != 0)
            {
                label.SetSavedMnemonic(mnemonic);
            }

            //	label.setDisplayedMnemonic(mnemonic) â€” the ported label has no displayed mnemonic (see SetMnemonics).
        }
    }

    /// <summary>
    /// Sets the mnemonic of a check box or button (Java's private <c>setMnemonic(VEditor, char)</c>); other editors are
    /// ignored, as in Java. A <see cref="VButton"/> for <c>DocAction</c>/<c>Posted</c> gets Java's SHIFT+F4/SHIFT+F5 binding
    /// instead of a mnemonic.
    /// </summary>
    /// <param name="editor">the editor.</param>
    /// <param name="predefinedMnemonic">the predefined mnemonic, or 0.</param>
    private void SetMnemonic(VEditor editor, char predefinedMnemonic)
    {
        if (editor is VCheckBox checkBox)
        {
            var text = checkBox.Text;
            var pos = text.IndexOf('&');
            if (pos != -1 && predefinedMnemonic != 0)
            {
                text = text.Remove(pos, 1);
                checkBox.Text = text;
                checkBox.SetSavedMnemonic(predefinedMnemonic);
                m_fields.Add(checkBox);
                log.Finest(predefinedMnemonic + " - " + checkBox.Name);
            }
            else
            {
                var mnemonic = GetMnemonic(text, checkBox);
                if (mnemonic != 0)
                {
                    checkBox.SetSavedMnemonic(mnemonic);
                }

                //	cb.setMnemonic(mnemonic) â€” WinForms renders the '&' prefix instead (see SetMnemonics).
            }

            return;
        }

        if (editor is VButton button)
        {
            var text = button.Text;
            var pos = text.IndexOf('&');
            if (pos != -1 && predefinedMnemonic != 0)
            {
                text = text.Remove(pos, 1);
                button.Text = text;
                button.SetSavedMnemonic(predefinedMnemonic);
                m_fields.Add(button);
                log.Finest(predefinedMnemonic + " - " + button.Name);
            }
            else if (string.Equals(button.GetColumnName(), "DocAction", StringComparison.Ordinal))
            {
                BindShiftFunctionKey(button, Keys.F4);
            }
            else if (string.Equals(button.GetColumnName(), "Posted", StringComparison.Ordinal))
            {
                BindShiftFunctionKey(button, Keys.F5);
            }
            else
            {
                var mnemonic = GetMnemonic(text, button);
                if (mnemonic != 0)
                {
                    button.SetSavedMnemonic(mnemonic);
                }
            }
        }
    }

    /// <summary>
    /// Port of Java's <c>getMnemonic(String, Component)</c>: the first free character of the text, first at the beginning of a
    /// word and then anywhere; 0 when every character is taken or the text has none (a whitespace-only text returns 0 â€”
    /// Java's fix for issue 3124).
    /// </summary>
    /// <param name="text">the text.</param>
    /// <param name="source">the component the mnemonic is for.</param>
    /// <returns>the mnemonic, or 0.</returns>
    private char GetMnemonic(string? text, Control source)
    {
        if (string.IsNullOrEmpty(text) || text.Trim().Length == 0)
        {
            return '\0';
        }

        var originalText = text;
        text = text.Trim().ToUpperInvariant();
        var mnemonic = text[0];
        if (m_mnemonics.Contains(mnemonic))
        {
            mnemonic = '\0';

            //	Beginning of a new word.
            var index = text.IndexOf(' ');
            while (index != -1 && text.Length > index + 1)	//	Java's "length() > index" cannot fail; the port guards charAt(index+1)
            {
                var candidate = text[index + 1];
                if (char.IsLetterOrDigit(candidate) && !m_mnemonics.Contains(candidate))
                {
                    mnemonic = candidate;
                    break;
                }

                index = text.IndexOf(' ', index + 1);
            }

            //	Any character.
            if (mnemonic == '\0')
            {
                for (var i = 1; i < text.Length; i++)
                {
                    var candidate = text[i];
                    if (char.IsLetterOrDigit(candidate) && !m_mnemonics.Contains(candidate))
                    {
                        mnemonic = candidate;
                        break;
                    }
                }
            }

            //	Nothing found.
            if (mnemonic == '\0')
            {
                log.Finest("None for: " + originalText);
                return '\0';	//	if the first char were returned, the first occurrence would be invalid
            }
        }

        m_mnemonics.Add(mnemonic);
        m_fields.Add(source);
        log.Finest(mnemonic + " - " + source.Name);
        return mnemonic;
    }

    /// <summary>
    /// Sets (or removes) the window-level mnemonics (Java <c>setMnemonics</c>): every registered label, check box and button
    /// gets its saved mnemonic applied when <paramref name="set"/> is <see langword="true"/> and removed when it is
    /// <see langword="false"/>. Java called <c>setDisplayedMnemonic(saved)/setDisplayedMnemonic(0)</c> for the labels and
    /// <c>setMnemonic(saved)/setMnemonic(0)</c> for the check boxes and buttons; WinForms shows a mnemonic through the
    /// <c>&amp;</c> prefix of the text, so the port inserts/removes that marker (reversibly) â€” see the class remarks for the
    /// label-rendering gap.
    /// </summary>
    /// <param name="set">whether the mnemonics are set.</param>
    public void SetMnemonics(bool set)
    {
        var size = m_fields.Count;
        for (var i = 0; i < size; i++)
        {
            var control = m_fields[i];
            switch (control)
            {
                case CLabel label:
                {
                    //	Java displayed the saved mnemonic on the JLabel; the ported CLabel turns UseMnemonic off, so the state
                    //	is recorded and the saved character kept (no rendering to toggle).
                    var saved = label.GetSavedMnemonic();
                    m_appliedMnemonics[label] = set ? saved : '\0';
                    break;
                }

                case VCheckBox checkBox:
                    ApplyMnemonicPrefix(checkBox, set ? checkBox.GetSavedMnemonic() : '\0');
                    break;

                case VButton button:
                    ApplyMnemonicPrefix(button, set ? button.GetSavedMnemonic() : '\0');
                    break;
            }
        }
    }

    /// <summary>
    /// Inserts or removes the <c>&amp;</c> mnemonic prefix of a control's text (port-only helper of
    /// <see cref="SetMnemonics"/>): the WinForms way of showing a mnemonic, and the reversible counterpart of Java's
    /// <c>setMnemonic(int)</c>.
    /// </summary>
    /// <param name="control">the check box or button.</param>
    /// <param name="mnemonic">the mnemonic to apply, or <c>'\0'</c> to remove the applied one.</param>
    private void ApplyMnemonicPrefix(Control control, char mnemonic)
    {
        if (m_appliedMnemonics.TryGetValue(control, out var applied) && applied != '\0')
        {
            control.Text = RemoveMnemonicPrefix(control.Text, applied);
            m_appliedMnemonics.Remove(control);
        }

        if (mnemonic == '\0')
        {
            return;
        }

        var text = control.Text;
        for (var i = 0; i < text.Length; i++)
        {
            if (char.ToUpperInvariant(text[i]) != char.ToUpperInvariant(mnemonic))
            {
                continue;
            }

            control.Text = text.Insert(i, "&");
            m_appliedMnemonics[control] = mnemonic;
            return;
        }
    }

    /// <summary>Removes the <c>&amp;</c> marker before a character (port-only helper of <see cref="ApplyMnemonicPrefix"/>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="mnemonic">the mnemonic character.</param>
    /// <returns>the text without the marker.</returns>
    private static string RemoveMnemonicPrefix(string text, char mnemonic)
    {
        for (var i = 0; i < text.Length - 1; i++)
        {
            if (text[i] == '&' && char.ToUpperInvariant(text[i + 1]) == char.ToUpperInvariant(mnemonic))
            {
                return text.Remove(i, 1);
            }
        }

        return text;
    }

    /// <summary>
    /// Binds SHIFT+F4 / SHIFT+F5 to a <c>DocAction</c>/<c>Posted</c> button (the port's substitute for Java's
    /// <c>InputMap</c> "pressed"/"released" bindings, see the class remarks).
    /// </summary>
    /// <param name="button">the button.</param>
    /// <param name="functionKey">the function key.</param>
    private static void BindShiftFunctionKey(VButton button, Keys functionKey)
    {
        button.KeyDown += (_, e) =>
        {
            if (e.Shift && e.KeyCode == functionKey)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                button.PerformClick();
            }
        };
    }

    /// <summary>Sets the background to <c>AD_Color_ID</c> â€” a no-op, as in Java (Java <c>setBackground(int)</c> has an empty
    /// body; the tab-level colour is the <see cref="CTabbedPane"/> background).</summary>
    /// <param name="AD_Color_ID">the colour id, ignored as in Java.</param>
    public void SetBackground(int AD_Color_ID)
    {
        _ = AD_Color_ID;
    }

    /// <summary>
    /// Collects the controls of a container and of its collapsible / nested containers (Java <c>findChildComponents</c>, FR
    /// [ 1757088 ]). Java flattened one nested <see cref="CPanel"/> level of a collapsible content pane and recursed into
    /// plain <see cref="CPanel"/> children; the port recurses into every layout container it uses
    /// (<see cref="CPanel"/>/<see cref="TableLayoutPanel"/>) so the editors inside a field-group grid are found too.
    /// </summary>
    /// <param name="container">the container.</param>
    /// <param name="list">the list to fill.</param>
    private void FindChildComponents(Control container, List<Control> list)
    {
        foreach (Control component in container.Controls)
        {
            list.Add(component);
            if (component is CollapsiblePanel collapsible)
            {
                //	Java: collapsiblePanel.getCollapsiblePane().getContentPane().getComponents() â€” the ported pane is its own
                //	content pane, so its controls are the content.
                FindChildComponents(collapsible.GetCollapsiblePane(), list);
            }
            else if (component is CPanel or TableLayoutPanel)
            {
                FindChildComponents(component, list);
            }
        }
    }

    /// <summary>
    /// All controls of the panel, recursively (Java <c>getComponentsRecursive</c>, FR [ 1757088 ]): the component of every tab
    /// page and, for a <see cref="CPanel"/>, everything below it.
    /// </summary>
    /// <returns>the controls.</returns>
    public Control[] GetComponentsRecursive()
    {
        var list = new List<Control>();
        for (var i = 0; i < TabPages.Count; i++)
        {
            foreach (Control component in TabPages[i].Controls)
            {
                list.Add(component);
                if (component is CPanel or TableLayoutPanel)
                {
                    FindChildComponents(component, list);
                }
            }
        }

        return [.. list];
    }

    /// <summary>
    /// Includes the grid controller of an included tab (Java <c>includeTab</c>, FR [ 1757088 ]): its section â€” created by
    /// <see cref="AddField"/> for the field that carries the <c>AD_Tab_ID</c> â€” gets the tab name as title and a nested
    /// <see cref="APanel"/> showing the controller; the controller is remembered so an <c>includeTab</c> that runs before the
    /// section exists is applied when the section is created.
    /// </summary>
    /// <param name="detail">the grid controller of the included tab.</param>
    public void IncludeTab(GridController detail)
    {
        var tabId = detail.GetMTab()?.GetAD_Tab_ID() ?? 0;
        if (m_tabincludelist.TryGetValue(tabId, out var section))
        {
            var name = detail.GetMTab()?.GetName() ?? string.Empty;
            section.SetTitle(name);

            //	Java: section.getCollapsiblePane().getContentPane().setLayout(new BorderLayout()); add(panel, CENTER).
            var content = section.GetCollapsiblePane();
            content.SuspendLayout();
            content.Controls.Clear();
            var panel = new APanel(detail, m_WindowNo) { Dock = DockStyle.Fill };
            content.Controls.Add(panel);
            content.ResumeLayout();
        }

        //	This can be called before addField.
        if (!includedTabList.ContainsKey(tabId))
        {
            includedTabList[tabId] = detail;
        }
    }

    /// <summary>
    /// The preferred size of the panel (port-only override): a <see cref="TabControl"/> reports its fixed default size, while
    /// Java's <c>CTabbedPane</c> preferred size followed the content it hosted. The port adds the content's preferred size (the
    /// size of the label/editor grid of the first tab) plus the tab strip and the margin border, so the ported grid controller
    /// can size the single-row area with <c>GetPreferredSize</c> the way Java did.
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = base.GetPreferredSize(proposedSize);
        var border = marginBorder.GetBorderInsets(this);
        var content = m_main.GetPreferredSize(Size.Empty);
        if (content.Width > 0)
        {
            size.Width = Math.Max(size.Width, content.Width + border.Horizontal);
        }

        if (content.Height > 0)
        {
            //	The strip height is the part of the control the pages do not use once the control has a handle; before that it
            //	is 0 and only the content height matters.
            var strip = Math.Max(0, Height - DisplayRectangle.Height);
            size.Height = Math.Max(size.Height, content.Height + strip + border.Vertical);
        }

        return size;
    }

    /// <summary>
    /// Java's <c>LayoutCallback.getSize(ComponentWrapper)</c>: the size group of a component â€” its minimum and preferred size
    /// are the same value (<c>w:w</c> in Java's <c>BoundSize</c>), <c>labelMinWidth</c> for a label and
    /// <c>fieldMinWidth</c> for a field, with the component's preferred height. <see cref="AddField"/> uses the result to keep
    /// all label columns equally wide, which is what the layout callback achieved in Java.
    /// </summary>
    /// <param name="component">the label or field.</param>
    /// <returns>the min = preferred size.</returns>
    public Size GetSize(Control component)
    {
        ArgumentNullException.ThrowIfNull(component);

        var width = component is CLabel ? labelMinWidth : fieldMinWidth;
        var height = component.GetPreferredSize(Size.Empty).Height;
        return new Size(width, height);
    }

    /// <summary>
    /// Java's <c>LayoutCallback.correctBounds(ComponentWrapper)</c> â€” an empty method there too (the size group alone gave the
    /// layout the bounds it needed), kept so the callback's member set is complete.
    /// </summary>
    /// <param name="component">the component, ignored as in Java.</param>
    public void CorrectBounds(Control component)
    {
        _ = component;
    }

    /// <summary>
    /// Copies the model values of the shown fields into their editors (the pre-existing port member; Java did the same through
    /// <c>GridController.updateSingleRow</c> on every row change, which the ported panel also receives as property changes).
    /// </summary>
    public void RefreshValues()
    {
        foreach (var (field, editor) in m_fieldEditors)
        {
            editor.SetValue(field.GetValue());
        }
    }

    /// <summary>
    /// Vetoable-change listener of the panel (port-only bridge, see the class remarks): when no <see cref="GridController"/>
    /// hosts the panel, an editor's new value is written straight into the tab â€” the behaviour the pre-existing ported panel
    /// had (it committed the control values with <see cref="GridTab.SetValue(string?,object?)"/> and reported the error with
    /// <see cref="ADialog"/>). With a controller the panel stays passive and Java's single write path applies.
    /// </summary>
    /// <param name="e">the event; <see cref="PropertyChangeEvent.PropertyName"/> is the column name.</param>
    public void VetoableChange(PropertyChangeEvent e)
    {
        if (e is null || m_mTab is null)
        {
            return;
        }

        //	The row-save property is not a field value (Java's GridController handled it).
        if (string.Equals(e.PropertyName, GridTable.PROPERTY, StringComparison.Ordinal))
        {
            return;
        }

        if (IsHostedByGridController())
        {
            return;
        }

        if (e.Source is VEditor editor && !editor.IsReadWrite())
        {
            return;
        }

        var error = m_mTab.SetValue(e.PropertyName, e.NewValue);
        if (!string.IsNullOrEmpty(error))
        {
            ADialog.Warn(0, FindForm(), error);
        }
    }

    /// <summary>
    /// Whether a <see cref="GridController"/> is an ancestor of the panel (port-only helper of <see cref="VetoableChange"/>):
    /// the controller adds the panel to its own layout before any edit can happen, so the answer is stable at event time.
    /// </summary>
    /// <returns>the flag.</returns>
    private bool IsHostedByGridController()
    {
        for (Control? parent = Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is GridController)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Inserts a tab page with the given title and also records the name as the page's <see cref="Control.Name"/> (port-only
    /// helper: Java's <c>getComponentAt(i)</c>/<c>getName()</c> naming, which the ported <see cref="VTabbedPane"/> uses to key
    /// its pages).
    /// </summary>
    /// <param name="name">the tab name and title.</param>
    /// <param name="component">the page content.</param>
    /// <param name="toolTip">the tooltip, or <see langword="null"/>.</param>
    private void InsertNamedTab(string name, Control component, string? toolTip)
    {
        var index = TabPages.Count;
        InsertTab(name, null, component, toolTip, index);
        if (index < TabPages.Count)
        {
            TabPages[index].Name = name;
        }
    }

    /// <summary>
    /// The container the fields of a group go into (Java added the label/editor to <c>m_tablist</c>'s panel for a
    /// "Tab" group, to its collapsible content pane for a "Collapse" group and to <c>m_main</c> otherwise).</summary>
    /// <param name="fieldGroup">the group name, or <see langword="null"/>.</param>
    /// <param name="fieldGroupType">the group type.</param>
    /// <returns>the container.</returns>
    private CPanel GetGroupContainer(string? fieldGroup, string? fieldGroupType)
    {
        if (fieldGroup is not null && m_tablist.TryGetValue(fieldGroup, out var container))
        {
            if (string.Equals(fieldGroupType, FieldGroupTypeCollapse, StringComparison.Ordinal)
                && container is CollapsiblePanel collapsible
                && collapsible.GetCollapsiblePane() is Panel pane
                && pane.Controls.Count > 0 && pane.Controls[0] is CPanel contentPanel)
            {
                return contentPanel;
            }

            return container as CPanel ?? m_main;
        }

        return m_main;
    }

    /// <summary>
    /// The logical grid of a container, created on first use (port-only): the <see cref="TableLayoutPanel"/> with the four
    /// label/editor columns of the layout substitution and the row/slot cursor (Java's <c>MigLayout</c> kept that state).
    /// </summary>
    /// <param name="container">the container.</param>
    /// <returns>the grid.</returns>
    private PanelGrid CreateGrid(CPanel container)
    {
        if (m_grids.TryGetValue(container, out var existing))
        {
            return existing;
        }

        //	Java: new MigLayout(defaultLayoutConstraints) with the four-column label/editor grid; the port uses the ported subset.
        //	The label columns start at the Java default width and are widened later by the label size group
        //	(UpdateLabelColumnWidth), because labelMinWidth is still 0 while the first grid is created.
        var layout = new Compiere.Swing.Layout.MigLayout(defaultLayoutConstraints + ", fillx, wrap 4",
            "[150:150][grow][150:150][grow]");
        container.SetLayout(layout);
        var grid = new PanelGrid(layout) { Container = container };
        m_grids[container] = grid;
        return grid;
    }

    /// <summary>
    /// Height of one label/editor row, in pixels (port-only constant).
    /// </summary>
    /// <remarks>
    /// Java's <c>MigLayout</c> gave every row the preferred height of its components (~25 px in Swing plus the 2 px label margin).
    /// The port first built the rows with <see cref="SizeType.AutoSize"/>, but a cell that contains a docked label/editor pair
    /// reports the <i>wrapper's</i> preferred height, and the ported editors' wrappers (border panel + inner control) report
    /// values up to ~100 px, so every row became three to four times too tall: a 38-field tab grew to ~1.600 px inside a ~100 px
    /// page and only the first row stayed visible. A fixed row height keeps the panel at the same compact size as Java â€” the
    /// editors are docked inside the row, so they still fill it.


    /// <summary>
    /// Adds a label/editor pair to the grid of a container (port-only: the two <c>m_tab.add(...)</c> calls of Java's
    /// <c>addField</c>): the label goes into the next label column and the editor into the editor column next to it; after two
    /// pairs the grid wraps to the next row.
    /// </summary>
    /// <param name="grid">the grid.</param>
    /// <param name="label">the label.</param>
    /// <param name="editor">the editor, or <see langword="null"/>.</param>
    private static void AddPair(PanelGrid grid, CLabel label, Control? editor)
    {
        //	Java: m_tab.add(label, constraints); m_tab.add(field, constraints) â€” two label/editor pairs per row, the editor growing
        //	and the row wrapping after the second pair. The constraints are explicit so a missing editor cannot shift the grid.
        var position = grid.Slot == 0 && grid.AnyPlaced ? "newline, " : string.Empty;
        label.Dock = DockStyle.None;	//	the ported MigLayout positions the label
        label.AutoSize = false;
        label.Margin = new Padding(0, 2, 8, 0);
        if (editor is null)
        {
            grid.Layout.Add(grid.Container!, label, position + "insets 4 0 0 8, spanx 2, wrap");
        }
        else
        {
            grid.Layout.Add(grid.Container!, label, position + "insets 4 0 0 8");
            editor.Margin = new Padding(0, 0, 0, 0);
            grid.Layout.Add(grid.Container!, editor, grid.Slot == 1 ? "growx, wrap" : "growx");
        }

        grid.AnyPlaced = true;
        grid.Slot++;
        if (grid.Slot >= 2)
        {
            grid.Slot = 0;
        }
    }

    /// <summary>
    /// Adds a full-width row to <c>m_main</c> (port-only: Java's <c>m_main.add(component, "newline, spanx, growx")</c>): a
    /// group header, a separator or an included-tab section starts a new row and spans every column.
    /// </summary>
    /// <param name="component">the component.</param>
    private void AddFullWidthRow(Control component)
    {
        var grid = CreateGrid(m_main);
        grid.Layout.Add(m_main, component, "newline, spanx, growx");
    }

    /// <summary>Applies the current label width to the two label columns of every grid (port-only: the effect of Java's
    /// <c>getSize</c> size group).</summary>
    private void UpdateLabelColumnWidth()
    {
        if (labelMinWidth <= 0)
        {
            return;
        }

        foreach (var grid in m_grids.Values)
        {
            grid.Layout.SetColumnWidth(0, labelMinWidth);
            grid.Layout.SetColumnWidth(2, labelMinWidth);
        }
    }
    /// <summary>
    /// A logical grid of a container (port-only nested type, see <see cref="CreateGrid"/>): the ported MigLayout of the
    /// container, so a label/editor pair can be appended to it.
    /// </summary>
    private sealed class PanelGrid
    {
        /// <summary>Creates the grid over a ported MigLayout.</summary>
        /// <param name="layout">the layout manager of the container.</param>
        public PanelGrid(Compiere.Swing.Layout.MigLayout layout) => Layout = layout;

        /// <summary>The layout manager of the container (Java's <c>m_main</c> MigLayout).</summary>
        public Compiere.Swing.Layout.MigLayout Layout { get; }

        /// <summary>The container the layout manages.</summary>
        public Control? Container { get; init; }

        /// <summary>The label/editor slot inside the current row (0 or 1).</summary>
        public int Slot { get; set; }

        /// <summary>Whether the grid already holds a component (the next pair then starts a new row).</summary>
        public bool AnyPlaced { get; set; }
    }
}