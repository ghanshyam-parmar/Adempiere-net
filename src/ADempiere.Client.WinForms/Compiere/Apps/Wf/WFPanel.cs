using System.Text;
using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Wf;
using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Wf;

/// <summary>
/// Workflow editor panel: workflow selector, read/write node canvas (<see cref="WFNode"/> boxes joined by lines) and the
/// node information area below it. Port of <c>org.compiere.apps.wf.WFPanel</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>PropertyChangeListener</c> (listening to the selected property of every
/// <see cref="WFNode"/>), <c>ActionListener</c> and <c>FormPanel</c> (a form hosted in a <c>FormFrame</c>). The port extends
/// <see cref="CPanel"/> and keeps the two listener callbacks as methods, because .NET has delegates instead of listener
/// interfaces.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>: the Java <c>CENTER</c> (the scroll pane around the canvas) is
/// <see cref="DockStyle.Fill"/> and the <c>SOUTH</c> area is a bottom-docked panel holding the info pane (fill) above the
/// navigation buttons (bottom). The <c>mainLayout</c>/<c>southLayout</c> fields disappear because WinForms docking needs no
/// layout object (the same substitution as <c>VCreateFromPanel</c>).</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>getViewport().add(comp, null)</c> → the pane's own control
/// collection (the ported pane is its own viewport).</item>
/// <item><c>JButton</c> → <see cref="CButton"/>; <c>setIcon(Icon)</c> → <see cref="Control.Image"/>;
/// <c>setMargin(Insets)</c> → <see cref="Control.Padding"/> (Java's <c>Insets(top,left,bottom,right)</c> is
/// <c>Padding(left,top,right,bottom)</c>); <c>setRequestFocusEnabled(false)</c> → <see cref="Control.TabStop"/>;
/// <c>JTextPane</c> → <see cref="CTextPane"/>; <c>JTextField</c>-less here.</item>
/// <item><c>new CComboBox(pp)</c> → <see cref="CComboBox"/> with the same <see cref="KeyNamePair"/> items. Java guarded the
/// query with <c>DB.getKeyNamePairs(sql, true)</c> whose second argument means "prepend the empty pair"; the ported
/// <see cref="DB.GetKeyNamePairs"/> uses that argument as "first row only", so the port reads every row and prepends
/// <see cref="KeyNamePair.EMPTY"/> itself (see <see cref="LoadPanel"/>).</item>
/// <item><c>AutoCompletion.enable(workflow)</c> (<c>org.compiere.grid.ed.AutoCompletion</c>) is not ported;
/// <see cref="CComboBox.SetAutoReducible"/> is the ported combo's own filter-as-you-type mechanism and is enabled instead.</item>
/// <item><c>AEnv.getButton(name)</c> — the ported <see cref="AEnv"/> does not declare it, so <see cref="NewButton"/> builds the
/// same button through the ported <see cref="AppsAction"/> (which is what Java's <c>AEnv.getButton</c> used) and adds the
/// Font Awesome glyph of the action, because <see cref="AppsAction"/>'s glyph table has no entry for
/// <c>Reset</c>/<c>Save</c>/<c>Ignore</c>.</item>
/// <item><c>Env.getImageIcon("wfStart24.gif")</c> → the Font Awesome glyph of the same arrow (the client ships no GIFs; see
/// <see cref="WFIcon"/> and <see cref="AIcon"/>).</item>
/// <item><c>CompiereColor.setBackground(Component)</c> → <see cref="CompiereColor.SetBackground"/>; a
/// <c>JTextPane</c> background is <see cref="Control.BackColor"/>; <c>setContentType("text/html")</c> →
/// <see cref="CTextPane.SetContentType"/> (the ported pane is a <see cref="RichTextBox"/> that shows the HTML markup as
/// text — a documented visual gap shared with every HTML pane of the client).</item>
/// <item><c>FormPanel.init(int, FormFrame)</c>/<c>dispose()</c>: the ported client has no <c>FormFrame</c>, so the form
/// contract is <see cref="Init"/> taking the owning <see cref="Form"/> (the same substitution the ported <c>AEnv</c> makes by
/// accepting a <see cref="Form"/>). Java's <c>dispose()</c> closed the frame; the port's <see cref="Dispose"/> closes it only
/// when the frame does not own this panel (see the method remarks).</item>
/// <item><c>addPropertyChangeListener(WFNode.PROPERTY_SELECTED, this)</c> → the ported node's
/// <see cref="WFNode.SelectedChanged"/> event. Java received the <i>new</i> value in the event; the ported event fires
/// before the node field is assigned, so the check is queued to the message loop where
/// <see cref="WFNode.IsSelected"/> already has the new value (see <see cref="OnNodeSelectedChanged"/>).</item>
/// <item><c>new AMenuStartItem(node_ID, false, name, menu).start()</c> → <see cref="StartNodeItem"/>: the ported
/// <see cref="AMenuStartItem"/> only dispatches an <c>AD_Menu_ID</c> synchronously and has no workflow-node path, so the node
/// action dispatch is implemented here against the ported <see cref="AWindow"/> (forms, processes and smart browses report
/// that they are not ported yet, the same way <see cref="AMenuStartItem"/> does).</item>
/// <item><c>AWindow frame = new AWindow(null)</c> → the ported <see cref="AWindow"/> has a parameterless constructor (it
/// creates its own frame); <c>frame.initWindow(id, query)</c> → <see cref="AWindow.InitWindow"/>,
/// <c>AEnv.addToWindowManager</c>/<c>AEnv.showCenterScreen</c> → the ported statics. The frame is disposed when the window
/// could not be initialised instead of leaking it, as AWindow's own callers do.</item>
/// <item><c>AdempierePLAF.getFieldBackground_Inactive()</c> → the ported
/// <see cref="AdempierePLAF.GetFieldBackground_Inactive"/>.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>Point</c>/<c>Dimension</c>/<c>Insets</c> → the WinForms
/// structs; <c>validate()</c>/<c>repaint()</c> → <see cref="Control.PerformLayout"/> and
/// <see cref="Control.Invalidate"/>.</item>
/// <item><c>MWorkflow.WORKFLOWTYPE_General</c> is not declared by the ported <see cref="MWorkflow"/> (it only declares the
/// document-process/value/manufacturing values); <see cref="WORKFLOWTYPE_General"/> carries the Java value <c>"G"</c> here
/// and is reported as a gap.</item>
/// <item><c>main(String[])</c> is the Java test harness (<c>Adempiere.startupEnvironment</c> + a bare <c>JFrame</c>); it is
    /// omitted because the port's entry point is <c>Adempiere.Main</c> and the ported client has no
/// <c>startupEnvironment</c> call to make (the same omission as the other ported classes).</item>
/// </list>
/// <para><b>Local stand-ins (documented, not stubs).</b> The Java panel owns a <c>WFContentPanel</c> and adds <c>WFLine</c>
/// objects to it; neither class is ported in this checkout, and this port may not add files. The nested types
/// <see cref="WfContentPanel"/> and <see cref="WfLine"/>, plus the popup item <see cref="WfPopupItem"/>, therefore
/// reproduce the behaviour <c>WFPanel</c> depends on: the node/line canvas with its drag, selection and popup actions, the
/// line geometry and painting, and the Java layout manager (grid placement of nodes that sit at 0,0, line creation and the
/// virtual size — kept inside <see cref="WfContentPanel"/> instead of the separate <c>WFLayoutManager</c> class). They stay
/// private so a later standalone port of those three classes can replace them without an API clash.</para>
/// <para>The class has no nested type in Java; the nested types listed above are the local stand-ins described in the
/// previous paragraph.</para>
/// </remarks>
public class WFPanel : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 4478193785606693055L;

    /// <summary>
    /// Workflow type "General" (Java <c>MWorkflow.WORKFLOWTYPE_General</c>, which the ported <see cref="MWorkflow"/> does not
    /// declare — see the class remarks).
    /// </summary>
    private const string WORKFLOWTYPE_General = "G";

    /// <summary>
    /// Where clause of the workflow selector: general, document-process and document-value workflows (Java
    /// <c>WORKFLOW_WhereClause</c>).
    /// </summary>
    private static readonly string WORKFLOW_WhereClause =
        "WorkflowType IN ("
        + DB.To_String(WORKFLOWTYPE_General)
        + "," + DB.To_String(MWorkflow.WORKFLOWTYPE_DocumentProcess)
        + "," + DB.To_String(MWorkflow.WORKFLOWTYPE_DocumentValue)
        + ")";

    /// <summary>Glyph of the "start" navigation button (Java <c>wfStart24.gif</c>: <c>fa-backward-step</c>).</summary>
    private const char GLYPH_WF_START = '\uf048';

    /// <summary>Glyph of the "back" navigation button (Java <c>wfBack24.gif</c>: <c>fa-arrow-left</c>).</summary>
    private const char GLYPH_WF_BACK = '\uf060';

    /// <summary>Glyph of the "next" navigation button (Java <c>wfNext24.gif</c>: <c>fa-arrow-right</c>).</summary>
    private const char GLYPH_WF_NEXT = '\uf061';

    /// <summary>Glyph of the "end" navigation button (Java <c>wfEnd24.gif</c>: <c>fa-forward-step</c>).</summary>
    private const char GLYPH_WF_END = '\uf051';

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WFPanel));

    /// <summary>The font of the drag position label (Java's <c>new Font("Dialog", Font.PLAIN, 10)</c>).</summary>
    private static readonly Font s_dragFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();

    /// <summary>The font of a line description (Java's <c>new Font("Dialog", Font.PLAIN, 9)</c>).</summary>
    private static readonly Font s_lineFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();

    /// <summary>Menu link, or <see langword="null"/> in read/write editor mode (Java <c>m_menu</c>).</summary>
    private AMenu? m_menu;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>Hosting form, or <see langword="null"/> (Java <c>m_frame</c>; the Java type is <c>FormFrame</c>).</summary>
    private Form? m_frame;

    /// <summary>The workflow being shown, or <see langword="null"/> (Java <c>m_wf</c>).</summary>
    private MWorkflow? m_wf;

    /// <summary>Context (Java <c>m_ctx</c>, a <c>Properties</c> in Java).</summary>
    private readonly IDictionary<string, object?> m_ctx = Env.GetCtx();

    /// <summary>The active (started) node, or <see langword="null"/> (Java <c>m_activeNode</c>).</summary>
    private WFNode? m_activeNode;

    /// <summary>Read/write mode; see <see cref="WFNode"/> (Java <c>m_readWrite</c>).</summary>
    private bool m_readWrite;

    /// <summary>Where clause of the workflow selector (Java <c>m_WF_whereClause</c>).</summary>
    private string? m_WF_whereClause;

    /// <summary>Window id used by the zoom action (Java <c>m_WF_Window_ID</c>).</summary>
    private int m_WF_Window_ID = -1;

    //	UI
    /// <summary>South panel holding the info pane and the buttons (Java <c>southPanel</c>).</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>Node/line canvas (Java <c>centerPanel</c>; a <c>WFContentPanel</c> in Java).</summary>
    private readonly WfContentPanel m_centerPanel;

    /// <summary>Scroll pane of the info pane (Java <c>infoScrollPane</c>).</summary>
    private readonly CScrollPane m_infoScrollPane = new();

    /// <summary>Info pane showing the workflow/node help (Java <c>infoTextPane</c>).</summary>
    private readonly CTextPane m_infoTextPane = new();

    /// <summary>Panel of the navigation buttons (Java <c>buttonPanel</c>, a <c>JPanel</c> with its default flow layout).</summary>
    private readonly FlowLayoutPanel m_buttonPanel = new();

    /// <summary>Start button (Java <c>wfStart</c>).</summary>
    private readonly CButton m_wfStart = new();

    /// <summary>Back button (Java <c>wfBack</c>).</summary>
    private readonly CButton m_wfBack = new();

    /// <summary>Next button (Java <c>wfNext</c>).</summary>
    private readonly CButton m_wfNext = new();

    /// <summary>End button (Java <c>wfEnd</c>).</summary>
    private readonly CButton m_wfEnd = new();

    /// <summary>Panel of the workflow selector and layout actions (Java <c>loadPanel</c>, flow layout).</summary>
    private readonly FlowLayoutPanel m_loadPanel = new()
    {
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
    };

    /// <summary>Workflow selector (Java <c>workflow</c>).</summary>
    private CComboBox m_workflow = new();

    /// <summary>Reset-layout button (Java <c>bResetLayout</c>).</summary>
    private readonly CButton m_bResetLayout = NewButton("Reset");

    /// <summary>Save-layout button (Java <c>bSaveLayout</c>).</summary>
    private readonly CButton m_bSaveLayout = NewButton("Save");

    /// <summary>Zoom button (Java <c>bZoom</c>).</summary>
    private readonly CButton m_bZoom = NewButton("Zoom");

    /// <summary>Ignore (reload) button (Java <c>bIgnore</c>).</summary>
    private readonly CButton m_bIgnore = NewButton("Ignore");

    /// <summary>Creates the workflow panel in editor mode (Java <c>WFPanel()</c>, the <c>FormPanel</c> constructor).</summary>
    public WFPanel()
        : this(null, WORKFLOW_WhereClause, -1)
    {
    }

    /// <summary>Creates the workflow panel for a menu (Java <c>WFPanel(AMenu)</c>).</summary>
    /// <param name="menu">the menu, or <see langword="null"/> for editor mode.</param>
    public WFPanel(AMenu? menu)
        : this(menu, WORKFLOW_WhereClause, -1)
    {
    }

    /// <summary>Creates the workflow panel (Java <c>WFPanel(AMenu, String, int)</c>).</summary>
    /// <param name="menu">the menu, or <see langword="null"/> when the panel is used as an editor.</param>
    /// <param name="wfWhereClause">the where clause of the workflow selector.</param>
    /// <param name="wfWindow_ID">the window id of the zoom action, or a value <c>&lt;= 0</c> to look it up.</param>
    public WFPanel(AMenu? menu, string? wfWhereClause, int wfWindow_ID)
    {
        m_centerPanel = new WfContentPanel(this);
        m_menu = menu;
        m_readWrite = menu is null;
        m_WF_whereClause = wfWhereClause;
        m_WF_Window_ID = wfWindow_ID;
        log.Info("RW=" + m_readWrite);
        try
        {
            JbInit();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "WFPanel", e);
        }
    }

    /// <summary>
    /// Static init: canvas in a scroll pane, info pane and navigation buttons
    /// (Java <c>jbInit</c>).
    /// </summary>
    /// <exception cref="Exception">propagated to the constructor, which logs it as Java did.</exception>
    private void JbInit()
    {
        CompiereColor.SetBackground(this);

        //	Center: the node/line canvas inside Java's centerScrollPane. The canvas keeps an absolute location and size
        //	(the layout drives its size), which is what makes the scroll pane produce scroll bars.
        m_centerPanel.Location = Point.Empty;
        var centerScrollPane = new CScrollPane(m_centerPanel) { Dock = DockStyle.Fill };

        //	Info.
        m_infoScrollPane.GetViewport().Controls.Add(m_infoTextPane);
        m_infoTextPane.Dock = DockStyle.Fill;
        m_infoScrollPane.MinimumSize = new Size(200, 140);
        m_infoTextPane.BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        m_infoTextPane.SetEditable(false);
        m_infoTextPane.TabStop = false;	//	Java: setRequestFocusEnabled(false)
        m_infoTextPane.SetContentType("text/html");

        //	South.
        m_southPanel.Dock = DockStyle.Bottom;
        m_southPanel.Height = 190;	//	Java preferred size of the info pane (140) plus the button row
        m_buttonPanel.Dock = DockStyle.Bottom;
        m_buttonPanel.AutoSize = true;
        m_buttonPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_infoScrollPane.Dock = DockStyle.Fill;
        m_southPanel.Controls.Add(m_infoScrollPane);
        m_southPanel.Controls.Add(m_buttonPanel);
        Controls.Add(centerScrollPane);
        Controls.Add(m_southPanel);

        //	Buttons.
        m_wfStart.Image = NavigationIcon(GLYPH_WF_START);
        m_wfStart.Padding = new Padding(10, 0, 10, 0);
        m_wfStart.TabStop = false;	//	Java: setRequestFocusEnabled(false)
        m_wfStart.Click += (_, _) => ActionPerformed(m_wfStart);
        m_wfStart.ToolTipText = Msg.GetMsg(m_ctx, "WFStart");
        m_wfBack.Image = NavigationIcon(GLYPH_WF_BACK);
        m_wfBack.Padding = new Padding(15, 0, 15, 0);
        m_wfBack.TabStop = false;
        m_wfBack.Click += (_, _) => ActionPerformed(m_wfBack);
        m_wfBack.ToolTipText = Msg.GetMsg(m_ctx, "WFPrevious");
        m_wfNext.Image = NavigationIcon(GLYPH_WF_NEXT);
        m_wfNext.Padding = new Padding(15, 0, 15, 0);
        m_wfNext.TabStop = false;
        m_wfNext.Click += (_, _) => ActionPerformed(m_wfNext);
        m_wfNext.ToolTipText = Msg.GetMsg(m_ctx, "WFNext");
        m_wfEnd.Image = NavigationIcon(GLYPH_WF_END);
        m_wfEnd.Padding = new Padding(10, 0, 10, 0);
        m_wfEnd.TabStop = false;
        m_wfEnd.Click += (_, _) => ActionPerformed(m_wfEnd);
        m_wfEnd.ToolTipText = Msg.GetMsg(m_ctx, "WFExit");
        m_buttonPanel.Controls.Add(m_wfStart);
        m_buttonPanel.Controls.Add(m_wfBack);
        m_buttonPanel.Controls.Add(m_wfNext);
        m_buttonPanel.Controls.Add(m_wfEnd);
    }

    /// <summary>
    /// Initializes the panel for its hosting form (Java <c>FormPanel.init(int, FormFrame)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting form, or <see langword="null"/> (the ported client has no <c>FormFrame</c>).</param>
    public void Init(int WindowNo, Form? frame)
    {
        m_WindowNo = WindowNo;
        m_frame = frame;
        //
        log.Fine("WindowNo=" + WindowNo);
        try
        {
            LoadPanel();
            Size = new Size(500, 500);	//	Java: setPreferredSize(new Dimension(500, 500))
            if (frame is not null)
            {
                //	Java: frame.getContentPane().add(this, BorderLayout.CENTER) and the load panel NORTH. The fill child is
                //	added first so the top child keeps its edge space (WinForms dock layout order).
                Dock = DockStyle.Fill;
                frame.Controls.Add(this);
                m_loadPanel.Dock = DockStyle.Top;
                frame.Controls.Add(m_loadPanel);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "init", e);
        }
    }

    /// <summary>
    /// Releases the panel (Java <c>FormPanel.dispose()</c>).
    /// </summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    /// <remarks>
    /// Java disposed the <c>FormFrame</c>. In WinForms the form owns its own lifetime — disposing a form from a child that
    /// the form is disposing would recurse — so the port disposes the frame only when the frame does not own this panel and
    /// otherwise just releases the reference (documented gap).
    /// </remarks>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            var frame = m_frame;
            m_frame = null;
            //	Java: m_frame.dispose(). The frame only goes when it does not own this panel — disposing a form from a child
            //	the form is disposing would recurse.
            if (frame is not null && !frame.IsDisposed && !ReferenceEquals(frame, FindForm()))
            {
                frame.Dispose();
            }
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Builds the workflow selector and the layout buttons (Java <c>loadPanel</c>).
    /// </summary>
    private void LoadPanel()
    {
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT AD_Workflow_ID, Name FROM AD_Workflow "
                + (!Compiere.Util.Util.IsEmpty(m_WF_whereClause, true) ? " WHERE " + m_WF_whereClause : "")
                + " ORDER BY 2",
            "AD_Workflow", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);	//	all
        //	Java: DB.getKeyNamePairs(sql, true) — the second argument means "prepend the empty pair". The ported overload
        //	reads it as "first row only", so every row is read and the empty pair is prepended here.
        var pairs = DB.GetKeyNamePairs(sql);
        var pp = new KeyNamePair[pairs.Length + 1];
        pp[0] = KeyNamePair.EMPTY;
        pairs.CopyTo(pp, 1);
        //
        m_workflow = new CComboBox(pp.Cast<object?>().ToArray());
        m_workflow.SetAutoReducible(true);	//	Java: AutoCompletion.enable(workflow)
        m_loadPanel.Controls.Add(m_workflow);
        m_workflow.SelectedIndexChanged += (_, _) => ActionPerformed(m_workflow);
        //
        m_loadPanel.Controls.Add(m_bIgnore);
        m_bIgnore.Click += (_, _) => ActionPerformed(m_bIgnore);
        m_loadPanel.Controls.Add(m_bResetLayout);
        m_bResetLayout.Click += (_, _) => ActionPerformed(m_bResetLayout);
        m_loadPanel.Controls.Add(m_bSaveLayout);
        m_bSaveLayout.Click += (_, _) => ActionPerformed(m_bSaveLayout);
        m_loadPanel.Controls.Add(m_bZoom);
        m_bZoom.Click += (_, _) => ActionPerformed(m_bZoom);
    }

    /// <summary>
    /// Loads the workflow selected in the selector (Java <c>load(boolean)</c>).
    /// </summary>
    /// <param name="readWrite">whether the nodes can be moved.</param>
    private void Load(bool readWrite)
    {
        if (m_workflow.SelectedItem is not KeyNamePair pp)
        {
            return;
        }

        Load(pp.Key, readWrite);
    }

    /// <summary>
    /// Loads a workflow and its nodes (Java <c>load(int, boolean)</c>).
    /// </summary>
    /// <param name="AD_Workflow_ID">the workflow id.</param>
    /// <param name="readWrite">whether the nodes can be moved.</param>
    public void Load(int AD_Workflow_ID, bool readWrite)
    {
        log.Fine("RW=" + readWrite + " - AD_Workflow_ID=" + AD_Workflow_ID);
        if (AD_Workflow_ID == 0)
        {
            return;
        }

        var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
        //	Get Workflow.
        var wf = new MWorkflow(Env.GetCtx(), AD_Workflow_ID, null);
        m_wf = wf;
        m_centerPanel.RemoveAll();
        m_centerPanel.SetReadWrite(readWrite);
        if (readWrite)
        {
            m_centerPanel.SetWorkflow(wf);
        }

        //	Add nodes for paint and their lines.
        var nodes = wf.GetNodes(true, adClientId);
        foreach (var node in nodes)
        {
            var wfn = new WFNode(node);
            wfn.SelectedChanged += OnNodeSelectedChanged;
            var rw = readWrite && (adClientId == node.AD_Client_ID);
            m_centerPanel.Add(wfn, rw);
            //	Add lines.
            foreach (var next in node.GetTransitions(adClientId))
            {
                m_centerPanel.Add(new WfLine(next));
            }
        }

        //	Info text.
        var msg = new StringBuilder("<HTML>");
        msg.Append("<H2>").Append(wf.GetName(true)).Append("</H2>");
        var s = wf.GetDescription(true);
        if (!string.IsNullOrEmpty(s))
        {
            msg.Append("<B>").Append(s).Append("</B>");
        }

        s = wf.GetHelp(true);
        if (!string.IsNullOrEmpty(s))
        {
            msg.Append("<BR>").Append(s);
        }

        msg.Append("</HTML>");
        m_infoTextPane.SetText(msg.ToString());
        m_infoTextPane.SetCaretPosition(0);

        //	Layout.
        m_centerPanel.PerformLayout();
        m_centerPanel.Invalidate();
        PerformLayout();
    }

    /// <summary>
    /// Property-change listener of the nodes (Java <c>propertyChange(PropertyChangeEvent)</c>): starts the node that became
    /// selected.
    /// </summary>
    /// <param name="source">the node, or <see langword="null"/>.</param>
    public void PropertyChange(WFNode? source)
    {
        if (source is not null && source.IsSelected())
        {
            Start(source);
        }
    }

    /// <summary>
    /// Forwards a node's <see cref="WFNode.SelectedChanged"/> event to <see cref="PropertyChange"/> after the node has
    /// assigned its new state (the ported event fires before the assignment; see the class remarks).
    /// </summary>
    /// <param name="sender">the node.</param>
    /// <param name="e">the event arguments (unused).</param>
    private void OnNodeSelectedChanged(object? sender, EventArgs e)
    {
        _ = e;
        if (sender is not WFNode node || IsDisposed)
        {
            return;
        }

        try
        {
            if (IsHandleCreated)
            {
                BeginInvoke(new Action(() => PropertyChange(node)));
            }
            else
            {
                PropertyChange(node);
            }
        }
        catch (InvalidOperationException)
        {
            //	The handle went away while the notification was queued.
        }
        catch (Exception ex) when (ex is not ObjectDisposedException)
        {
            //	The handle went away while the notification was queued (Java caught every Exception here).
        }
    }

    /// <summary>
    /// Action listener of the selector and the buttons (Java <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(Control? source)
    {
        var wf = m_wf;
        if (wf is null && !ReferenceEquals(source, m_workflow))
        {
            return;
        }

        Cursor = Cursors.WaitCursor;
        var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
        //	Editing.
        if (ReferenceEquals(source, m_bZoom))
        {
            Zoom();
        }
        else if (ReferenceEquals(source, m_bIgnore) && wf is not null)
        {
            Load(wf.AD_Workflow_ID, true);
        }
        else if (ReferenceEquals(source, m_workflow))
        {
            Load(true);
        }
        else if (ReferenceEquals(source, m_bSaveLayout) && wf is not null)
        {
            if (wf.AD_Client_ID == adClientId)
            {
                wf.SaveEx();
            }

            foreach (var node in wf.GetNodes(false, adClientId))
            {
                if (node.AD_Client_ID == adClientId)
                {
                    node.SaveEx();
                }
            }
        }
        else if (ReferenceEquals(source, m_bResetLayout))
        {
            ResetLayout();
        }
        //	Buttons.
        else if (ReferenceEquals(source, m_wfStart) || m_activeNode is null)
        {
            if (wf is not null)
            {
                Start(wf.AD_WF_Node_ID);
            }
        }
        else if (ReferenceEquals(source, m_wfBack) && wf is not null)
        {
            Start(wf.GetPrevious(m_activeNode!.GetAD_WF_Node_ID(), adClientId));
        }
        else if (ReferenceEquals(source, m_wfNext) && wf is not null)
        {
            Start(wf.GetNext(m_activeNode!.GetAD_WF_Node_ID(), adClientId));
        }
        else if (ReferenceEquals(source, m_wfEnd) && wf is not null)
        {
            Start(wf.GetLast(m_activeNode!.GetAD_WF_Node_ID(), adClientId));
        }

        //
        Cursor = Cursors.Default;
    }

    /// <summary>
    /// Starts a node: shows its text, optionally opens its window/form and updates the navigation buttons
    /// (Java <c>start(WFNode)</c>).
    /// </summary>
    /// <param name="node">the node.</param>
    public void Start(WFNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        log.Fine("Node=" + node);
        var model = node.GetModel();
        //	Info text.
        var msg = new StringBuilder("<HTML>");
        msg.Append("<H2>").Append(model.GetName(true)).Append("</H2>");
        var s = model.GetDescription(true);
        if (!string.IsNullOrEmpty(s))
        {
            msg.Append("<B>").Append(s).Append("</B>");
        }

        s = model.GetHelp(true);
        if (!string.IsNullOrEmpty(s))
        {
            msg.Append("<BR>").Append(s);
        }

        msg.Append("</HTML>");
        m_infoTextPane.SetText(msg.ToString());
        m_infoTextPane.SetCaretPosition(0);

        //	Load the window/form of the node.
        if (m_menu is not null)
        {
            StartNodeItem(model);
        }

        //
        m_activeNode = node;
        //
        var wf = m_wf;
        if (wf is null)
        {
            return;
        }

        var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
        var first = wf.IsFirst(node.GetAD_WF_Node_ID(), adClientId);
        var last = wf.IsLast(node.GetAD_WF_Node_ID(), adClientId);
        m_wfStart.Enabled = !first;
        m_wfBack.Enabled = !first;
        m_wfNext.Enabled = !last;
        m_wfEnd.Enabled = !last;
    }

    /// <summary>
    /// Starts the node with the given id (Java <c>start(int)</c>).
    /// </summary>
    /// <param name="AD_WF_Node_ID">the node id.</param>
    public void Start(int AD_WF_Node_ID)
    {
        if (AD_WF_Node_ID == 0)
        {
            return;
        }

        //
        foreach (Control comp in m_centerPanel.Controls)
        {
            if (comp is WFNode node && node.GetAD_WF_Node_ID() == AD_WF_Node_ID)
            {
                Start(node);
                return;
            }
        }
    }

    /// <summary>
    /// Moves every canvas component to the origin (Java <c>resetLayout</c>).
    /// </summary>
    public void ResetLayout()
    {
        var p0 = new Point(0, 0);
        foreach (Control comp in m_centerPanel.Controls)
        {
            comp.Location = p0;
        }

        m_centerPanel.PerformLayout();
    }

    /// <summary>
    /// Zooms to the workflow in its window (Java <c>zoom</c>).
    /// </summary>
    /// <exception cref="AdempiereException">when no window is defined for the workflow table.</exception>
    private void Zoom()
    {
        if (m_WF_Window_ID <= 0)
        {
            var wfTable = MTable.Get(m_ctx, MWorkflow.Table_ID);
            m_WF_Window_ID = wfTable is null ? 0 : wfTable.Get_ValueAsInt(wfTable.GetColumnIndex("AD_Window_ID"));
        }

        if (m_WF_Window_ID <= 0)
        {
            throw new AdempiereException("@NotFound@ @AD_Window_ID@");
        }

        MQuery? query = null;
        if (m_wf is not null)
        {
            query = MQuery.GetEqualQuery("AD_Workflow_ID", m_wf.AD_Workflow_ID);
        }

        var frame = new AWindow();
        if (!frame.InitWindow(m_WF_Window_ID, query))
        {
            frame.Dispose();	//	Java leaked the frame; the port releases it as AWindow's own callers do
            return;
        }

        AEnv.AddToWindowManager(frame);
        AEnv.ShowCenterScreen(frame);
    }

    /// <summary>
    /// Dispatches the action of a workflow node — Java's
    /// <c>new AMenuStartItem(node_ID, false, name, menu).start()</c>.
    /// </summary>
    /// <param name="node">the node whose action is started.</param>
    /// <remarks>
    /// The ported <see cref="AMenuStartItem"/> has no workflow-node path (it dispatches an <c>AD_Menu_ID</c> only), so the
    /// dispatch is done here: a user window is opened through the ported <see cref="AWindow"/>, and the form/process/smart
    /// browse branches report that they are not ported yet, exactly as <see cref="AMenuStartItem"/> does for menu items.
    /// </remarks>
    private void StartNodeItem(MWFNode node)
    {
        switch (node.Action)
        {
            case MWFNode.ACTION_UserWindow when node.AD_Window_ID > 0:
            {
                var window = new AWindow();
                if (!window.InitWindow(node.AD_Window_ID, null))
                {
                    window.Dispose();
                    return;
                }

                AEnv.AddToWindowManager(window);
                AEnv.ShowCenterScreen(window);
                break;
            }

            case MWFNode.ACTION_UserForm when node.AD_Form_ID > 0:
                ADialog.Info(m_WindowNo, this, "Forms are not ported yet: " + node.GetName(false));
                break;
            case MWFNode.ACTION_AppsProcess:
            case MWFNode.ACTION_AppsReport:
            case MWFNode.ACTION_AppsTask:
                ADialog.Info(m_WindowNo, this, "Processes are not ported yet: " + node.GetName(false));
                break;
            case MWFNode.ACTION_SmartBrowse:
                ADialog.Info(m_WindowNo, this, "Smart Browse is not ported yet: " + node.GetName(false));
                break;
            default:
                log.Config("Action=" + node.Action);
                break;
        }
    }

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("WFPanel[");
        if (m_wf is not null)
        {
            sb.Append(m_wf.AD_Workflow_ID);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Builds one of the layout buttons the way Java's <c>AEnv.getButton(name)</c> did (through an
    /// <see cref="AppsAction"/>) and adds the action's Font Awesome glyph, which the ported action table lacks.
    /// </summary>
    /// <param name="action">the action/AD_Message name.</param>
    /// <returns>the button.</returns>
    private static CButton NewButton(string action)
    {
        var appsAction = new AppsAction(action, null, text: null);
        var button = (CButton)appsAction.GetButton()!;
        var glyph = action switch
        {
            "Reset" => AIcon.Refresh,
            "Save" => AIcon.Save,
            "Zoom" => AIcon.Query,
            "Ignore" => AIcon.Cancel,
            _ => '\0',
        };
        if (glyph != '\0' && AIcon.GetIcon(glyph) is { } image)
        {
            button.Image = image;
            button.Text = string.Empty;
        }

        return button;
    }

    /// <summary>Resolves a navigation icon (Java's <c>Env.getImageIcon("wf…24.gif")</c>).</summary>
    /// <param name="glyph">the Font Awesome glyph.</param>
    /// <returns>the 24 px image, or <see langword="null"/> when the font is unavailable.</returns>
    private static Image? NavigationIcon(char glyph) => AIcon.GetIcon(glyph, AIcon.LargeIconSize);

    /// <summary>
    /// Workflow canvas: owns the <see cref="WFNode"/> boxes and the <see cref="WfLine"/> connectors, places the nodes,
    /// paints the lines, drags nodes in read/write mode and offers the node/line popup actions. Local stand-in for the
    /// (unported) Java class <c>org.compiere.apps.wf.WFContentPanel</c>; see the <see cref="WFPanel"/> remarks.
    /// </summary>
    /// <remarks>
    /// <para><b>Documented substitutions:</b></para>
    /// <list type="bullet">
    /// <item><c>MouseListener</c>/<c>MouseMotionListener</c> → the <see cref="Control.MouseClick"/>,
    /// <see cref="Control.MouseDown"/>, <see cref="Control.MouseMove"/> and <see cref="Control.MouseUp"/> handlers. A Java
    /// <c>mouseDragged</c> is a <see cref="Control.MouseMove"/> with the left button down.</item>
    /// <item><c>SwingUtilities.convertPoint(comp, x, y, this)</c> → <see cref="Control.PointToClient"/> of the node's
    /// <see cref="Control.PointToScreen"/>.</item>
    /// <item><c>paintComponent(Graphics)</c> → <see cref="OnPaint"/> (lines first, then the drag position).</item>
    /// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>JMenuItem</c> → <see cref="CMenuItem"/> (a
    /// <see cref="ToolStripMenuItem"/>); <c>addSeparator()</c> → <see cref="ToolStripSeparator"/>. A WinForms context menu has
    /// no caption, so the Java menu title (the node name) is dropped. Java showed the node popup at coordinates that were
    /// relative to the node but passed to the panel; the port converts them, which is the position Java intended.</item>
    /// <item><c>WFLayoutManager</c> (not ported) → the layout pass of this class (the fields and methods of the Java layout
    /// manager are kept as <see cref="OnLayout"/> plus <see cref="LayoutContainer"/>/<see cref="NeedLayout"/>/
    /// <see cref="CreateLines"/>); <c>preferredLayoutSize</c> becomes the panel's <see cref="Control.Size"/> (the pane inside
    /// <see cref="CScrollPane"/> scrolls on the child size).</item>
    /// <item><c>JOptionPane.showInputDialog</c> → <see cref="ShowInputDialog"/>, a small <see cref="Form"/> with a
    /// <see cref="CTextField"/>, because WinForms ships no input dialog (documented in <c>PLAFEditor</c> as well).</item>
    /// <item><c>MWFNode.getName()</c> → <see cref="MWFNode.GetName"/> with <see langword="false"/> (untranslated, which
    /// is what Java's no-argument <c>getName</c> returned).</item>
    /// </list>
    /// </remarks>
    private sealed class WfContentPanel : CPanel
    {
        /// <summary>Hosting panel (Java <c>m_parent</c>).</summary>
        private readonly WFPanel m_parent;

        /// <summary>The node boxes (Java <c>m_nodes</c>).</summary>
        private readonly List<WFNode> m_nodes = [];

        /// <summary>The connectors (Java <c>m_lines</c>).</summary>
        private readonly List<WfLine> m_lines = [];

        /// <summary>Point where the current drag started, or <see langword="null"/> (Java <c>m_draggedStart</c>).</summary>
        private Point? m_draggedStart;

        /// <summary>The node being dragged, or <see langword="null"/> (Java <c>m_draggedNode</c>).</summary>
        private WFNode? m_draggedNode;

        /// <summary>Whether a drag is in progress (Java <c>m_dragged</c>).</summary>
        private bool m_dragged;

        /// <summary>Read/write mode (Java <c>m_readWrite</c>).</summary>
        private bool m_readWrite;

        /// <summary>The workflow being edited, or <see langword="null"/> (Java <c>m_wf</c>).</summary>
        private MWorkflow? m_wf;

        /// <summary>Popup of the empty canvas: create a node (Java <c>m_NewPopupMenu</c>).</summary>
        private readonly ContextMenuStrip m_NewPopupMenu = new();

        /// <summary>"Create new node" item (Java <c>m_NewMenuNode</c>).</summary>
        private readonly CMenuItem m_NewMenuNode = new(Msg.GetMsg(Env.GetCtx(), "CreateNewNode"));

        /// <summary>Popup of a node: add/delete lines, delete the node (Java <c>m_LinePopupMenu</c>).</summary>
        private ContextMenuStrip? m_LinePopupMenu;

        /// <summary>Guards the layout pass against the re-entrancy caused by resizing the panel.</summary>
        private bool m_inLayout;

        /// <summary>Creates the canvas for its panel (Java <c>WFContentPanel(WFPanel)</c>).</summary>
        /// <param name="parent">the hosting panel.</param>
        public WfContentPanel(WFPanel parent)
        {
            m_parent = parent;
            DoubleBuffered = true;
            //	Java's canvas was an opaque JPanel (the setOpaque/setBackground calls are commented out there).
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();
            m_NewPopupMenu.Items.Add(m_NewMenuNode);
            m_NewMenuNode.Click += (_, _) => ActionPerformed(m_NewMenuNode);
        }

        /// <summary>
        /// Toggles read/write mode; the canvas only reports clicks to itself when it is editable
        /// (Java <c>setReadWrite</c>).
        /// </summary>
        /// <param name="readWrite">the mode.</param>
        public void SetReadWrite(bool readWrite)
        {
            m_readWrite = readWrite;
            if (m_readWrite)
            {
                MouseClick += OnCanvasMouseClick;
            }
            else
            {
                MouseClick -= OnCanvasMouseClick;
            }
        }

        /// <summary>The workflow being edited (Java <c>setWorkflow</c>).</summary>
        /// <param name="wf">the workflow.</param>
        public void SetWorkflow(MWorkflow wf) => m_wf = wf;

        /// <summary>
        /// Removes every node/line and their handlers (Java <c>removeAll</c>).
        /// </summary>
        public void RemoveAll()
        {
            m_nodes.Clear();
            m_lines.Clear();
            foreach (Control component in Controls)
            {
                if (component is WFNode node)
                {
                    UnwireNode(node);
                }
            }

            Controls.Clear();
        }

        /// <summary>
        /// Adds a connector to the canvas (Java's <c>add(Component, boolean)</c> line branch). A line is not a WinForms
        /// control — it is painted by the canvas — so it is kept in the line list only.
        /// </summary>
        /// <param name="line">the line.</param>
        public void Add(WfLine line) => m_lines.Add(line);

        /// <summary>
        /// Adds a component and its mouse handlers (Java <c>add(Component, boolean)</c>).
        /// </summary>
        /// <param name="comp">the node (the only component kind that is added).</param>
        /// <param name="rw">whether the node may be moved (only honoured in read/write mode).</param>
        /// <returns>the added component.</returns>
        public Control Add(Control comp, bool rw)
        {
            //	Node.
            if (comp is WFNode node)
            {
                m_nodes.Add(node);
                WireNode(node, rw);
            }

            Controls.Add(comp);
            return comp;
        }

        /// <summary>Wires a node's mouse handlers (Java's <c>addMouseListener</c>/<c>addMouseMotionListener</c>).</summary>
        /// <param name="node">the node.</param>
        /// <param name="rw">whether the node may be moved.</param>
        private void WireNode(WFNode node, bool rw)
        {
            node.MouseClick += OnNodeMouseClick;
            node.MouseDown += OnNodeMouseDown;
            node.MouseUp += OnNodeMouseUp;
            if (m_readWrite && rw)
            {
                node.MouseMove += OnNodeMouseMove;
            }
        }

        /// <summary>Removes a node's mouse handlers (Java's <c>removeMouseListener</c>/<c>removeMouseMotionListener</c>).</summary>
        /// <param name="node">the node.</param>
        private void UnwireNode(WFNode node)
        {
            node.MouseClick -= OnNodeMouseClick;
            node.MouseDown -= OnNodeMouseDown;
            node.MouseUp -= OnNodeMouseUp;
            node.MouseMove -= OnNodeMouseMove;
        }

        /// <summary>
        /// Creates the node bounds of every line; called by the layout (Java <c>createLines</c>).
        /// </summary>
        private void CreateLines()
        {
            log.Fine("Lines #" + m_lines.Count);
            foreach (var line in m_lines)
            {
                var from = FindBounds(line.GetAD_WF_Node_ID());
                var to = FindBounds(line.GetAD_WF_Next_ID());
                line.SetFromTo(from, to);
            }
        }

        /// <summary>
        /// Returns the bounds of a node (Java <c>findBounds</c>).
        /// </summary>
        /// <param name="AD_WF_Node_ID">the node id.</param>
        /// <returns>the bounds, or <see langword="null"/> when the node is not on the canvas.</returns>
        private Rectangle? FindBounds(int AD_WF_Node_ID)
        {
            foreach (var node in m_nodes)
            {
                if (node.GetAD_WF_Node_ID() == AD_WF_Node_ID)
                {
                    return node.Bounds;
                }
            }

            return null;
        }

        /// <summary>
        /// Mouse click on the empty canvas: the new-node popup (Java <c>mouseClicked</c>).
        /// </summary>
        /// <param name="sender">the canvas.</param>
        /// <param name="e">the mouse arguments.</param>
        private void OnCanvasMouseClick(object? sender, MouseEventArgs e)
        {
            _ = sender;
            if (m_readWrite && e.Button == MouseButtons.Right && m_wf is not null)
            {
                m_NewPopupMenu.Show(this, e.Location);
            }

            m_dragged = false;
        }

        /// <summary>
        /// Mouse click on a node: the node/line popup in read/write mode, the node selection otherwise
        /// (Java <c>mouseClicked</c>).
        /// </summary>
        /// <param name="sender">the node.</param>
        /// <param name="e">the mouse arguments.</param>
        private void OnNodeMouseClick(object? sender, MouseEventArgs e)
        {
            if (sender is not WFNode selected)
            {
                return;
            }

            if (m_readWrite && e.Button == MouseButtons.Right)
            {
                ShowNodePopup(selected, e);
            }
            else
            {
                log.Fine(selected.ToString());
                foreach (var node in m_nodes)
                {
                    node.SetSelected(selected.GetAD_WF_Node_ID() == node.GetAD_WF_Node_ID());
                }
            }

            m_dragged = false;
        }

        /// <summary>Builds and shows the popup of a node (Java <c>mouseClicked</c> right-button branch).</summary>
        /// <param name="selected">the node.</param>
        /// <param name="e">the mouse arguments.</param>
        private void ShowNodePopup(WFNode selected, MouseEventArgs e)
        {
            var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
            var node = selected.GetModel();
            m_LinePopupMenu?.Dispose();	//	the previous node menu is no longer shown
            var popup = new ContextMenuStrip();
            m_LinePopupMenu = popup;
            if (node.GetAD_Client_ID() == adClientId)
            {
                var title = Msg.GetMsg(Env.GetCtx(), "DeleteNode") + ": " + node.GetName(false);
                AddMenuItem(popup, title, node, -1);
                popup.Items.Add(new ToolStripSeparator());
            }

            var wf = m_wf;
            if (wf is not null)
            {
                var nodes = wf.GetNodes(true, adClientId);
                var lines = node.GetTransitions(adClientId);
                //	Add new line.
                foreach (var candidate in nodes)
                {
                    if (candidate.AD_WF_Node_ID == node.AD_WF_Node_ID)
                    {
                        continue;	//	same
                    }

                    var found = false;
                    foreach (var line in lines)
                    {
                        if (candidate.AD_WF_Node_ID == line.AD_WF_Next_ID)
                        {
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        var title = Msg.GetMsg(Env.GetCtx(), "AddLine")
                            + ": " + node.GetName(false) + " -> " + candidate.GetName(false);
                        AddMenuItem(popup, title, node, candidate.AD_WF_Node_ID);
                    }
                }

                popup.Items.Add(new ToolStripSeparator());
                //	Delete lines.
                foreach (var line in lines)
                {
                    if (line.AD_Client_ID != adClientId)
                    {
                        continue;
                    }

                    var next = MWFNode.Get(Env.GetCtx(), line.AD_WF_Next_ID);
                    var title = Msg.GetMsg(Env.GetCtx(), "DeleteLine")
                        + ": " + node.GetName(false) + " -> " + next.GetName(false);
                    AddMenuItem(popup, title, line);
                }
            }

            popup.Show(this, PointToClient(selected.PointToScreen(e.Location)));
        }

        /// <summary>
        /// Mouse pressed on a node: prepares the drag (Java <c>mousePressed</c>).
        /// </summary>
        /// <param name="sender">the node.</param>
        /// <param name="e">the mouse arguments.</param>
        private void OnNodeMouseDown(object? sender, MouseEventArgs e)
        {
            if (sender is not WFNode node)
            {
                return;
            }

            if (node.IsEditable())
            {
                m_draggedNode = node;
                m_draggedStart = PointToClient(node.PointToScreen(e.Location));
            }
            else
            {
                m_dragged = false;
                m_draggedNode = null;
                m_draggedStart = null;
            }
        }

        /// <summary>
        /// Drags the pressed node (Java <c>mouseDragged</c>; a <see cref="Control.MouseMove"/> with the left button down).
        /// </summary>
        /// <param name="sender">the node.</param>
        /// <param name="e">the mouse arguments.</param>
        private void OnNodeMouseMove(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            //	Nothing selected.
            if (m_draggedNode is null || !ReferenceEquals(sender, m_draggedNode))
            {
                if (sender is WFNode other)
                {
                    if (other.IsEditable())
                    {
                        m_draggedNode = other;
                    }

                    m_draggedStart = null;
                }
            }

            //	Move node.
            if (m_draggedNode is not null)
            {
                m_dragged = true;
                var mousePosition = PointToClient(m_draggedNode.PointToScreen(e.Location));
                m_draggedStart ??= mousePosition;
                //	If not converted to the coordinate system of the parent, it gets jumpy.
                var xDelta = mousePosition.X - m_draggedStart.Value.X;
                var yDelta = mousePosition.Y - m_draggedStart.Value.Y;
                var newLocation = m_draggedNode.Location;
                newLocation.X += xDelta;
                if (newLocation.X < 0)
                {
                    newLocation.X = 0;
                }

                newLocation.Y += yDelta;
                if (newLocation.Y < 0)
                {
                    newLocation.Y = 0;
                }

                m_draggedNode.SetLocation(newLocation.X, newLocation.Y);
                m_draggedStart = mousePosition;
                Invalidate();
                PerformLayout();
                Invalidate();
            }
        }

        /// <summary>
        /// Mouse released: ends the drag (Java <c>mouseReleased</c>).
        /// </summary>
        /// <param name="sender">the node.</param>
        /// <param name="e">the mouse arguments.</param>
        private void OnNodeMouseUp(object? sender, MouseEventArgs e)
        {
            _ = sender;
            _ = e;
            m_dragged = false;
            m_draggedNode = null;
            m_draggedStart = null;
            Invalidate();
        }

        /// <summary>
        /// Adds an item that adds a line or deletes a node/line (Java's <c>addMenuItem</c>).
        /// </summary>
        /// <param name="menu">the popup.</param>
        /// <param name="title">the item text.</param>
        /// <param name="node">the source node.</param>
        /// <param name="AD_WF_NodeTo_ID">the target node id, or <c>-1</c> to delete the node.</param>
        private void AddMenuItem(ContextMenuStrip menu, string title, MWFNode node, int AD_WF_NodeTo_ID)
        {
            var item = new WfPopupItem(this, title, node, AD_WF_NodeTo_ID);
            menu.Items.Add(item);
            item.Click += (_, _) => ActionPerformed(item);
        }

        /// <summary>
        /// Adds a line-deletion item (Java's <c>addMenuItem(JPopupMenu, String, MWFNodeNext)</c>).
        /// </summary>
        /// <param name="menu">the popup.</param>
        /// <param name="title">the item text.</param>
        /// <param name="line">the line to delete.</param>
        private void AddMenuItem(ContextMenuStrip menu, string title, MWFNodeNext line)
        {
            var item = new WfPopupItem(this, title, line);
            menu.Items.Add(item);
            item.Click += (_, _) => ActionPerformed(item);
        }

        /// <summary>
        /// Reloads the workflow in the hosting panel (Java's <c>m_parent.load(m_wf.getAD_Workflow_ID(), true)</c>).
        /// </summary>
        public void Reload()
        {
            var wf = m_wf;
            if (wf is not null)
            {
                m_parent.Load(wf.AD_Workflow_ID, true);
            }
        }

        /// <summary>
        /// Action listener of the popup items (Java <c>actionPerformed</c>). The source is the Java <c>ActionEvent</c>
        /// source, i.e. a popup item (<see cref="ToolStripItem"/>), not a control.
        /// </summary>
        /// <param name="source">the item that was selected.</param>
        public void ActionPerformed(object? source)
        {
            log.Info("Popup item");
            switch (source)
            {
                //	Create a new node.
                case ToolStripMenuItem item when ReferenceEquals(item, m_NewMenuNode):
                {
                    log.Info("Create New Node");
                    var nameLabel = Compiere.Util.Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "Name")) ?? string.Empty;
                    var name = ShowInputDialog(FindForm(), nameLabel, Msg.GetMsg(Env.GetCtx(), "CreateNewNode"));
                    var wf = m_wf;
                    if (!string.IsNullOrEmpty(name) && wf is not null)
                    {
                        var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
                        var node = new MWFNode(wf, name, name);
                        node.SetClientOrg(adClientId, 0);
                        node.SaveEx();
                        Reload();
                    }

                    break;
                }

                //	Add/delete line or delete node.
                case WfPopupItem popupItem:
                    popupItem.Execute();
                    break;
            }
        }

        /// <summary>
        /// Lays the canvas out, creates the lines and sizes the canvas
        /// (Java <c>WFLayoutManager.layoutContainer</c>).
        /// </summary>
        /// <param name="levent">the layout arguments.</param>
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (m_inLayout || IsDisposed)
            {
                return;
            }

            m_inLayout = true;
            try
            {
                LayoutContainer();
            }
            finally
            {
                m_inLayout = false;
            }
        }

        /// <summary>Places the nodes and creates the lines (Java <c>layoutContainer</c>).</summary>
        private void LayoutContainer()
        {
            var insets = Padding;
            var width = insets.Left;
            var height = insets.Top;

            //	We need to layout.
            if (NeedLayout())
            {
                var x = 5;
                var y = 5;
                foreach (Control comp in Controls)
                {
                    if (comp.Visible && comp is WFNode node)
                    {
                        var ps = node.GetPreferredSize(Size.Empty);
                        node.SetLocation(x, y);
                        node.SetBounds(x, y, ps.Width, ps.Height);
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
                foreach (Control comp in Controls)
                {
                    if (comp.Visible && comp is WFNode node)
                    {
                        var ps = node.GetPreferredSize(Size.Empty);
                        var loc = node.Location;
                        width = Math.Max(width, node.Location.X + ps.Width);
                        height = Math.Max(height, node.Location.Y + ps.Height);
                        node.SetBounds(loc.X, loc.Y, ps.Width, ps.Height);
                    }
                }
            }

            //	Create the lines.
            CreateLines();

            //	Calculate the size.
            width += insets.Right;
            height += insets.Bottom;
            Size = new Size(width, height);
        }

        /// <summary>
        /// Whether a node sits at the origin and the canvas therefore has to place all nodes
        /// (Java <c>needLayout</c>).
        /// </summary>
        /// <returns><see langword="true"/> when a layout pass is needed.</returns>
        private bool NeedLayout()
        {
            var p00 = new Point(0, 0);
            foreach (Control comp in Controls)
            {
                if (comp is WFNode node && node.Location.Equals(p00))
                {
                    log.Fine(node.ToString());
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Paints the connectors and the drag position (Java <c>paintComponent</c>).
        /// </summary>
        /// <param name="e">the paint arguments.</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            foreach (var line in m_lines)
            {
                line.Paint(g);
            }

            //	Paint position right next to the box.
            if (m_dragged && m_draggedNode is not null)
            {
                var loc = m_draggedNode.Location;
                var text = "(" + loc.X + "," + loc.Y + ")";
                loc.X += m_draggedNode.Width;
                using var brush = new SolidBrush(Color.Magenta);
                g.DrawString(text, s_dragFont, brush, loc.X, loc.Y);
            }
        }

        /// <summary>
        /// Asks for a text value in a small modal dialog — the substitute for
        /// <c>JOptionPane.showInputDialog</c>, which WinForms does not provide.
        /// </summary>
        /// <param name="owner">the owner window, or <see langword="null"/>.</param>
        /// <param name="message">the prompt.</param>
        /// <param name="title">the dialog title.</param>
        /// <returns>the entered text, or <see langword="null"/> when the dialog was cancelled.</returns>
        private static string? ShowInputDialog(IWin32Window? owner, string message, string title)
        {
            using var dialog = new Form
            {
                Text = title,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                ClientSize = new Size(380, 130),
            };
            var label = new CLabel(message) { Location = new Point(12, 14), AutoSize = true };
            var input = new CTextField { Location = new Point(12, 40), Width = 350 };
            var ok = new CButton(Msg.GetMsg(Env.GetCtx(), "Ok"))
            {
                DialogResult = DialogResult.OK,
                Location = new Point(200, 85),
            };
            var cancel = new CButton(Msg.GetMsg(Env.GetCtx(), "Cancel"))
            {
                DialogResult = DialogResult.Cancel,
                Location = new Point(290, 85),
            };
            dialog.Controls.Add(label);
            dialog.Controls.Add(input);
            dialog.Controls.Add(ok);
            dialog.Controls.Add(cancel);
            dialog.AcceptButton = ok;
            dialog.CancelButton = cancel;
            return dialog.ShowDialog(owner) == DialogResult.OK ? input.Text : null;
        }
    }

    /// <summary>
    /// One connector between two workflow nodes. Local stand-in for the (unported) Java class
    /// <c>org.compiere.apps.wf.WFLine</c>; see the <see cref="WFPanel"/> remarks.
    /// </summary>
    /// <remarks>
    /// <para>Java extends <c>java.awt.Component</c> and paints itself in <c>paint(Graphics)</c> from the panel's paint loop
    /// (the line is never added as a real component). The port keeps the same shape: a plain class whose
    /// <see cref="Paint"/> is called from the canvas' <see cref="OnPaint"/>, so the lines stay behind the node controls
    /// exactly as in Java.</para>
    /// <para><b>Documented substitutions:</b></para>
    /// <list type="bullet">
    /// <item><c>Polygon</c> + <c>addPoint</c> → a <see cref="List{T}"/> of <see cref="Point"/> filled by
    /// <see cref="AddPoint"/> and passed to <see cref="Graphics.FillPolygon"/>/
    /// <see cref="Graphics.DrawPolygon"/>.</item>
    /// <item><c>TextLayout</c>/<c>getAscent</c>/<c>getAdvance</c> → <see cref="Graphics.MeasureString"/> and
    /// <see cref="Graphics.DrawString"/>; the ascent is approximated with 80 % of the measured
    /// height (GDI+ has no ascent accessor on a measured string).</item>
    /// <item><c>SwingConstants.TOP/RIGHT/LEFT/BOTTOM</c> → the ported <see cref="Compiere.Swing.SwingConstants"/>, which
    /// repeats the Swing values.</item>
    /// <item><c>Color</c> constants and <c>fillOval</c> → <see cref="SolidBrush"/> and
    /// <see cref="Graphics.FillEllipse"/>.</item>
    /// </list>
    /// </remarks>
    private sealed class WfLine
    {
        /// <summary>The transition model (Java <c>m_next</c>).</summary>
        private readonly MWFNodeNext m_next;

        /// <summary>Bounds of the source node, or <see langword="null"/> (Java <c>m_from</c>).</summary>
        private Rectangle? m_from;

        /// <summary>Bounds of the target node, or <see langword="null"/> (Java <c>m_to</c>).</summary>
        private Rectangle? m_to;

        /// <summary>Description of the line, or <see langword="null"/> (Java <c>m_description</c>).</summary>
        private readonly string? m_description;

        /// <summary>Visited value (Java <c>m_visited</c>).</summary>
        private bool m_visited;

        /// <summary>Creates the line for a transition (Java <c>WFLine(MWFNodeNext)</c>).</summary>
        /// <param name="next">the transition model.</param>
        public WfLine(MWFNodeNext next)
        {
            m_next = next;
            var description = next.Description;
            m_description = string.IsNullOrEmpty(description)
                ? description
                : "{" + next.SeqNo + ": " + description + "}";
        }

        /// <summary>The bounds of the source node, or <see langword="null"/> (Java <c>getFrom</c>).</summary>
        /// <returns>the bounds.</returns>
        public Rectangle? GetFrom() => m_from;

        /// <summary>The bounds of the target node, or <see langword="null"/> (Java <c>getTo</c>).</summary>
        /// <returns>the bounds.</returns>
        public Rectangle? GetTo() => m_to;

        /// <summary>Sets the two node bounds (Java <c>setFromTo</c>).</summary>
        /// <param name="from">the source bounds, or <see langword="null"/>.</param>
        /// <param name="to">the target bounds, or <see langword="null"/>.</param>
        public void SetFromTo(Rectangle? from, Rectangle? to)
        {
            m_from = from;
            m_to = to;
        }

        /// <summary>The source node id (Java <c>getAD_WF_Node_ID</c>).</summary>
        /// <returns>the node id.</returns>
        public int GetAD_WF_Node_ID() => m_next.AD_WF_Node_ID;	//	Node →

        /// <summary>The target node id (Java <c>getAD_WF_Next_ID</c>).</summary>
        /// <returns>the node id.</returns>
        public int GetAD_WF_Next_ID() => m_next.AD_WF_Next_ID;	//	→ Next

        /// <summary>Sets the visited state (Java <c>setVisited</c>).</summary>
        /// <param name="visited">the state.</param>
        public void SetVisited(bool visited) => m_visited = visited;

        /// <summary>The visited state (port accessor for the Java field <c>m_visited</c>).</summary>
        /// <returns>the state.</returns>
        public bool IsVisited() => m_visited;

        /// <summary>From: right - to: top, i.e. left \ down (Java <c>isRightTop</c>).</summary>
        /// <returns>the flag.</returns>
        private bool IsRightTop()
            => m_from is { } from && m_to is { } to
               && from.X + from.Width <= to.X
               && from.Y + from.Height <= to.Y;

        /// <summary>From: bottom - to: top, i.e. top | down (Java <c>isBottomTop</c>).</summary>
        /// <returns>the flag.</returns>
        private bool IsBottomTop()
            => m_from is { } from && m_to is { } to && from.Y + from.Height <= to.Y;

        /// <summary>From: top - to: bottom, i.e. bottom / up (Java <c>isTopBottom</c>).</summary>
        /// <returns>the flag.</returns>
        private bool IsTopBottom()
            => m_from is { } from && m_to is { } to && to.Y + to.Height <= from.Y;

        /// <summary>From: left - to: right, i.e. right o &lt;- o left (Java <c>isLeftRight</c>).</summary>
        /// <returns>the flag.</returns>
        private bool IsLeftRight()
            => m_from is { } from && m_to is { } to && to.X + to.Width <= from.X;

        /// <summary>
        /// Paints the line, its arrow and its description (Java <c>paint</c>).
        /// </summary>
        /// <param name="g">the graphics.</param>
        public void Paint(Graphics g)
        {
            if (m_from is not { } fromRect || m_to is not { } toRect)
            {
                return;
            }

            var arrow = new List<Point>();
            Point from;
            Point to;

            //
            if (IsRightTop())
            {
                from = AddPoint(arrow, fromRect, SwingConstants.RIGHT, true);
                to = AddPoint(arrow, toRect, SwingConstants.TOP, false);
            }
            else if (IsBottomTop())
            {
                from = AddPoint(arrow, fromRect, SwingConstants.BOTTOM, true);
                to = AddPoint(arrow, toRect, SwingConstants.TOP, false);
            }

            //
            else if (IsTopBottom())
            {
                from = AddPoint(arrow, fromRect, SwingConstants.TOP, true);
                to = AddPoint(arrow, toRect, SwingConstants.BOTTOM, false);
            }
            else if (IsLeftRight())
            {
                from = AddPoint(arrow, fromRect, SwingConstants.LEFT, true);
                to = AddPoint(arrow, toRect, SwingConstants.RIGHT, false);
            }
            else	//	if (isRightLeft())
            {
                from = AddPoint(arrow, fromRect, SwingConstants.RIGHT, true);
                to = AddPoint(arrow, toRect, SwingConstants.LEFT, false);
            }

            /*
             *	Paint arrow:
             *	Unconditional: no fill - black text
             *	Conditional: red fill - red text
             *	Visited: green line
             *	NotVisited: black line
             *	Split/Join: AND: magenta dot -- XOR: -
             */
            var points = arrow.ToArray();
            if (!m_next.IsUnconditional())
            {
                using var fill = new SolidBrush(Color.Red);
                g.FillPolygon(fill, points);	//	fill
            }

            using (var pen = new Pen(m_visited ? Color.Green : Color.Black))
            {
                g.DrawPolygon(pen, points);	//	line
            }

            //	Paint dot for AND from.
            if (m_next.IsFromSplitAnd())
            {
                using var brush = new SolidBrush(Color.Magenta);
                g.FillEllipse(brush, from.X - 3, from.Y - 3, 6, 6);
            }

            //	Paint dot for AND to.
            if (m_next.IsToJoinAnd())
            {
                using var brush = new SolidBrush(Color.Magenta);
                g.FillEllipse(brush, to.X - 3, to.Y - 3, 6, 6);
            }

            //	Paint description in red.
            if (m_description is not null)
            {
                var size = g.MeasureString(m_description, s_lineFont);
                using var brush = new SolidBrush(m_next.IsUnconditional() ? Color.Black : Color.Red);

                //	Mid point.
                var x = from.X < to.X
                    ? from.X + ((to.X - from.X) / 2)
                    : to.X + ((from.X - to.X) / 2);
                var y = from.Y < to.Y
                    ? from.Y + ((to.Y - from.Y) / 2)
                    : to.Y + ((from.Y - to.Y) / 2);

                //	Adjust |
                y -= (int)(size.Height * 0.8F) - 3;	//	above center (Java: layout.getAscent() - 3)

                //	Adjust -
                x -= (int)(size.Width / 2F);	//	center (Java: layout.getAdvance() / 2)
                if (x < 2)
                {
                    x = 2;
                }

                g.DrawString(m_description, s_lineFont, brush, x, y);
            }
        }

        /// <summary>
        /// Adds the arrow point of a rectangle side and returns the docking position two points away
        /// (Java <c>addPoint</c>).
        /// </summary>
        /// <param name="arrow">the polygon points collected so far.</param>
        /// <param name="rect">the node bounds.</param>
        /// <param name="pos">one of the <see cref="SwingConstants"/> side values.</param>
        /// <param name="from">whether the point is the base (from) or the tip (to) of the arrow.</param>
        /// <returns>the docking position.</returns>
        private static Point AddPoint(List<Point> arrow, Rectangle rect, int pos, bool from)
        {
            var x = rect.X;
            var y = rect.Y;
            Point point;

            if (pos == SwingConstants.TOP)
            {
                x += rect.Width / 2;
                if (from)
                {
                    arrow.Add(new Point(x - 2, y));
                    arrow.Add(new Point(x + 2, y));
                }
                else
                {
                    arrow.Add(new Point(x, y));
                }

                point = new Point(x, y - 2);
            }
            else if (pos == SwingConstants.RIGHT)
            {
                x += rect.Width;
                y += rect.Height / 2;
                if (from)
                {
                    arrow.Add(new Point(x, y - 2));
                    arrow.Add(new Point(x, y + 2));
                }
                else
                {
                    arrow.Add(new Point(x, y));
                }

                point = new Point(x + 2, y);
            }
            else if (pos == SwingConstants.LEFT)
            {
                y += rect.Height / 2;
                if (from)
                {
                    arrow.Add(new Point(x, y - 2));
                    arrow.Add(new Point(x, y + 2));
                }
                else
                {
                    arrow.Add(new Point(x, y));
                }

                point = new Point(x - 2, y);
            }
            else	//	if (pos == SwingConstants.BOTTOM)
            {
                x += rect.Width / 2;
                y += rect.Height;
                if (from)
                {
                    arrow.Add(new Point(x - 2, y));
                    arrow.Add(new Point(x + 2, y));
                }
                else
                {
                    arrow.Add(new Point(x, y));
                }

                point = new Point(x, y + 2);
            }

            return point;
        }

        /// <summary>The string representation (Java <c>toString</c>).</summary>
        /// <returns>the text.</returns>
        public override string ToString()
            => "WFLine[" + GetAD_WF_Node_ID() + "->" + GetAD_WF_Next_ID() + "]";
    }

    /// <summary>
    /// Popup item that adds a line, deletes a node or deletes a line. Local stand-in for the Java inner class
    /// <c>WFContentPanel.WFPopupItem</c> (a <c>JMenuItem</c>); see the <see cref="WFPanel"/> remarks.
    /// </summary>
    private sealed class WfPopupItem : CMenuItem
    {
        /// <summary>The canvas that owns the popup (Java's enclosing <c>WFContentPanel</c> instance).</summary>
        private readonly WfContentPanel m_canvas;

        /// <summary>The node, or <see langword="null"/> for a line-deletion item (Java <c>m_node</c>).</summary>
        private readonly MWFNode? m_node;

        /// <summary>The line to delete, or <see langword="null"/> (Java <c>m_line</c>).</summary>
        private readonly MWFNodeNext? m_line;

        /// <summary>The target node id, or <c>-1</c> to delete the node (Java <c>m_AD_WF_NodeTo_ID</c>).</summary>
        private readonly int m_AD_WF_NodeTo_ID;

        /// <summary>Creates an "add line"/"delete node" item (Java <c>WFPopupItem(String, MWFNode, int)</c>).</summary>
        /// <param name="canvas">the canvas that owns the popup.</param>
        /// <param name="title">the item text.</param>
        /// <param name="node">the source node.</param>
        /// <param name="AD_WF_NodeTo_ID">the target node id, or <c>-1</c> to delete the node.</param>
        public WfPopupItem(WfContentPanel canvas, string title, MWFNode node, int AD_WF_NodeTo_ID)
            : base(title)
        {
            m_canvas = canvas;
            m_node = node;
            m_AD_WF_NodeTo_ID = AD_WF_NodeTo_ID;
        }

        /// <summary>Creates a line-deletion item (Java <c>WFPopupItem(String, MWFNodeNext)</c>).</summary>
        /// <param name="canvas">the canvas that owns the popup.</param>
        /// <param name="title">the item text.</param>
        /// <param name="line">the line to delete.</param>
        public WfPopupItem(WfContentPanel canvas, string title, MWFNodeNext line)
            : base(title)
        {
            m_canvas = canvas;
            m_line = line;
        }

        /// <summary>
        /// Executes the item: adds the line, deletes the node or deletes the line, then reloads the workflow
        /// (Java <c>execute</c>).
        /// </summary>
        public void Execute()
        {
            //	Add line.
            if (m_node is not null && m_AD_WF_NodeTo_ID > 0)
            {
                var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
                var newLine = new MWFNodeNext(m_node, m_AD_WF_NodeTo_ID);
                newLine.SetClientOrg(adClientId, 0);
                newLine.SaveEx();
                log.Info("Add Line to " + m_node + " -> " + newLine);
                m_canvas.Reload();
            }
            //	Delete node.
            else if (m_node is not null && m_AD_WF_NodeTo_ID == -1)
            {
                log.Info("Delete Node: " + m_node);
                m_node.Delete(false);
                m_canvas.Reload();
            }
            //	Delete line.
            else if (m_line is not null)
            {
                log.Info("Delete Line: " + m_line);
                m_line.Delete(false);
                m_canvas.Reload();
            }
            else
            {
                log.Severe("No Action??");
            }
        }
    }
}
