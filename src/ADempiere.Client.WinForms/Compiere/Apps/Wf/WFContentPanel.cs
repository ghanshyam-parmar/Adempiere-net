using Compiere.Model.Wf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Wf;

/// <summary>
/// Workflow content panel: the canvas that owns the <see cref="WFNode"/> boxes and the <see cref="WFLine"/> connectors,
/// places the nodes through a <see cref="WFLayoutManager"/>, paints the lines, drags nodes in read/write mode and offers the
/// node/line popup actions. Port of <c>org.compiere.apps.wf.WFContentPanel</c>.
/// </summary>
/// <remarks>
/// <para>Java is a <c>CPanel</c> with a <c>WFLayoutManager</c> that implements <c>MouseListener</c>, <c>MouseMotionListener</c>
/// and <c>ActionListener</c> and registers itself as the listener of every node it holds. The port extends
/// <see cref="CPanel"/> with a <see cref="WFLayoutManager"/> and keeps the listener callbacks as methods, because .NET has
/// delegates instead of listener interfaces; the panel subscribes them itself (its own click, and each node's
/// click/press/release/move).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MouseListener</c>/<c>MouseMotionListener</c> → the <see cref="Control.MouseClick"/>,
/// <see cref="Control.MouseDown"/>, <see cref="Control.MouseMove"/> and <see cref="Control.MouseUp"/> handlers
/// (<see cref="MouseClicked"/>, <see cref="MousePressed"/>, <see cref="MouseDragged"/>, <see cref="MouseReleased"/>,
/// <see cref="MouseMoved"/>, <see cref="MouseEntered"/>, <see cref="MouseExited"/>); the sender is Java's
/// <c>e.getSource()</c>. A Java <c>mouseDragged</c> is a <see cref="Control.MouseMove"/> with the left button down.</item>
/// <item><c>addMouseListener</c>/<c>addMouseMotionListener</c> → <c>MouseClick +=</c>/<c>MouseDown +=</c>/<c>MouseUp +=</c>/
/// <c>MouseMove +=</c> on the node, added in <see cref="Add(Control,bool)"/> and removed in <see cref="RemoveAll"/>.</item>
/// <item><c>SwingUtilities.isRightMouseButton(e)</c> → <see cref="MouseEventArgs.Button"/> is
/// <see cref="MouseButtons.Right"/>; <c>SwingUtilities.convertPoint(comp, x, y, this)</c> →
/// <see cref="Control.PointToClient(Point)"/> of the node's <see cref="Control.PointToScreen(Point)"/>.</item>
/// <item><c>paintComponent(Graphics)</c> → <see cref="OnPaint"/>: lines first, then the drag position.</item>
/// <item><c>getComponentAt(Point)</c>/<c>getComponentAt(int, int)</c> (the <c>Container</c> overrides) → the ported
/// <see cref="GetComponentAt(Point)"/>/<see cref="GetComponentAt(int,int)"/> over <see cref="Control.GetChildAtPoint(Point)"/>
/// plus the node scan; Java's <c>super.getComponentAt</c> could return the container itself, which the port reproduces.</item>
/// <item><c>removeAll()</c> (the <c>Container</c> override) → <see cref="RemoveAll"/>: it detaches the listeners of the
/// canvas' controls, clears both lists and then clears <see cref="Control.Controls"/> (Java called
/// <c>super.removeAll()</c>, which WinForms spells <c>Controls.Clear()</c>).</item>
/// <item><c>WFLayoutManager</c> → the ported <see cref="WFLayoutManager"/>, installed with
/// <c>base(new WFLayoutManager())</c>; its <see cref="WFLayoutManager.LayoutContainer"/> calls back into the
/// <see cref="CreateLines"/> of this panel, as Java's did.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>JMenuItem</c> → <see cref="CMenuItem"/> (a
/// <see cref="ToolStripMenuItem"/>); <c>addSeparator()</c> → <see cref="ToolStripSeparator"/>. A WinForms context menu has no
/// caption, so the Java menu title (the node name) is dropped. Java showed the node popup at node-relative coordinates passed
/// to the panel; the port converts them, which is the position Java intended.</item>
/// <item><c>JOptionPane.showInputDialog(this, message, title, QUESTION_MESSAGE)</c> → <see cref="ShowInputDialog"/>, a small
/// <see cref="Form"/> with a <see cref="CTextField"/>, because WinForms ships no input dialog (the same substitution
/// <c>WFPanel</c> documents).</item>
/// <item><c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>Dimension</c>/<c>Insets</c>/<c>Point</c>/
/// <c>Rectangle</c> → the WinForms structs; <c>invalidate()</c>/<c>validate()</c>/<c>repaint()</c> →
/// <see cref="Control.Invalidate()"/>/<see cref="Control.PerformLayout()"/>.</item>
/// <item><b>Null guards (port-only):</b> Java dereferenced <c>m_wf</c> in the node popup and in the new-node action without a
/// check (an <c>NullPointerException</c> outside the editor mode). The port tests <c>m_wf</c> first, because a
/// <see langword="null"/> dereference is a crash the port does not reproduce; the behaviour for a loaded workflow is
/// unchanged.</item>
/// <item>The previous context menu is disposed when a new one replaces it (Java leaked a new <c>JPopupMenu</c> per click);
/// a <see cref="ContextMenuStrip"/> owns native resources, so the port releases the old one.</item>
/// </list>
/// <para><b>Nested type:</b> <see cref="WFPopupItem"/> — the Java inner class <c>WFContentPanel.WFPopupItem</c>. Java's inner
/// class reached the enclosing panel implicitly; a C# nested class passes it explicitly, which is the documented difference.</para>
/// </remarks>
public class WFContentPanel : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 4868946962536126669L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WFContentPanel));

    /// <summary>The font of the drag position label (Java's <c>new Font("Dialog", Font.PLAIN, 10)</c>).</summary>
    private static readonly Font s_dragFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();

    /// <summary>Hosting panel (Java <c>m_parent</c>).</summary>
    private readonly WFPanel m_parent;

    /// <summary>The node boxes (Java <c>m_nodes</c>).</summary>
    private readonly List<WFNode> m_nodes = [];

    /// <summary>The connectors (Java <c>m_lines</c>).</summary>
    private readonly List<WFLine> m_lines = [];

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

    /// <summary>
    /// Creates the canvas for its panel (Java <c>WFContentPanel(WFPanel)</c>): the layout manager is installed, the
    /// new-node popup is built and the item's action is wired.
    /// </summary>
    /// <param name="parent">the hosting panel.</param>
    public WFContentPanel(WFPanel parent)
        : base(new WFLayoutManager())
    {
        ArgumentNullException.ThrowIfNull(parent);

        m_parent = parent;
        //	Java's canvas was an opaque JPanel (the setOpaque/setBackground calls are commented out there).
        DoubleBuffered = true;
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();
        //
        _ = m_NewPopupMenu.Items.Add(m_NewMenuNode);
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
            MouseClick += MouseClicked;
        }
        else
        {
            MouseClick -= MouseClicked;
        }
    }

    /// <summary>The workflow being edited, or <see langword="null"/> (Java <c>setWorkflow</c>).</summary>
    /// <param name="wf">the workflow.</param>
    public void SetWorkflow(MWorkflow wf) => m_wf = wf;

    /// <summary>
    /// Removes every node/line and their listeners (Java <c>removeAll</c>).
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
    /// control — it is painted by the canvas — so it is kept in the line list only; see the <see cref="WFLine"/> remarks.
    /// </summary>
    /// <param name="line">the line.</param>
    /// <returns>the added line.</returns>
    public WFLine Add(WFLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        m_lines.Add(line);
        return line;
    }

    /// <summary>
    /// Adds a component and its mouse handlers (Java <c>add(Component, boolean)</c>).
    /// </summary>
    /// <param name="comp">the node (the only component kind that is added).</param>
    /// <param name="rw">whether the node may be moved (only honoured in read/write mode).</param>
    /// <returns>the added component.</returns>
    public Control Add(Control comp, bool rw)
    {
        ArgumentNullException.ThrowIfNull(comp);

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
        node.MouseClick += MouseClicked;
        node.MouseDown += MousePressed;
        node.MouseUp += MouseReleased;
        if (m_readWrite && rw)	//	can be moved
        {
            node.MouseMove += MouseDragged;
        }
    }

    /// <summary>Removes a node's mouse handlers (Java's <c>removeMouseListener</c>/<c>removeMouseMotionListener</c>).</summary>
    /// <param name="node">the node.</param>
    private void UnwireNode(WFNode node)
    {
        node.MouseClick -= MouseClicked;
        node.MouseDown -= MousePressed;
        node.MouseUp -= MouseReleased;
        node.MouseMove -= MouseDragged;
    }

    /// <summary>
    /// Creates the node bounds of every line; called by the layout manager (Java <c>createLines</c>).
    /// </summary>
    /// <remarks>
    /// Java declares the method <c>protected</c>, which its <c>WFLayoutManager</c> (same package) can call. The port keeps it
    /// <see langword="internal"/> — the same assembly-wide reach without widening the public API.
    /// </remarks>
    internal void CreateLines()
    {
        log.Fine("Lines #" + m_lines.Count);
        foreach (var line in m_lines)
        {
            var from = FindBounds(line.GetAD_WF_Node_ID());
            var to = FindBounds(line.GetAD_WF_Next_ID());
            line.SetFromTo(from, to);
            //	same bounds as parent
        }	//	for all lines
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

    /// <summary>Gets the component at a point (Java <c>getComponentAt(Point)</c>).</summary>
    /// <param name="p">the point.</param>
    /// <returns>the node at the point, else the child of the canvas, else the canvas itself.</returns>
    public Control? GetComponentAt(Point p) => GetComponentAt(p.X, p.Y);

    /// <summary>
    /// Gets the node at x/y, ignoring the lines (Java <c>getComponentAt(int, int)</c>).
    /// </summary>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <returns>the node at the position, else the child of the canvas, else the canvas itself.</returns>
    public Control? GetComponentAt(int x, int y)
    {
        var comp = GetChildAtPoint(new Point(x, y));
        if (comp is WFNode)
        {
            return comp;
        }

        foreach (var node in m_nodes)
        {
            var xx = x - node.Left;
            var yy = y - node.Top;
            if (node.ClientRectangle.Contains(xx, yy))
            {
                return node;
            }
        }

        return comp ?? this;
    }

    /// <summary>
    /// Mouse clicked: the new-node popup on the empty canvas, or — for a node — the node/line popup in read/write mode and
    /// the node selection otherwise (Java <c>mouseClicked</c>).
    /// </summary>
    /// <param name="sender">the canvas or the node that was clicked (Java's <c>e.getSource()</c>).</param>
    /// <param name="e">the mouse arguments.</param>
    public void MouseClicked(object? sender, MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (m_readWrite && e.Button == MouseButtons.Right)
        {
            var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
            if (ReferenceEquals(sender, this) && m_wf is not null)
            {
                m_NewPopupMenu.Show(this, e.Location);
            }
            else if (sender is WFNode selectedNode)
            {
                ShowNodePopup(selectedNode, e, adClientId);
            }
        }

        //	Selection
        else if (sender is WFNode selected)
        {
            log.Fine(selected.ToString() ?? string.Empty);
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
    /// <param name="adClientId">the current client id.</param>
    private void ShowNodePopup(WFNode selected, MouseEventArgs e, int adClientId)
    {
        var wf = m_wf;
        var node = selected.GetModel();
        m_LinePopupMenu?.Dispose();	//	the previous node menu is no longer shown
        var popup = new ContextMenuStrip();
        m_LinePopupMenu = popup;
        if (node.AD_Client_ID == adClientId)
        {
            var title = Msg.GetMsg(Env.GetCtx(), "DeleteNode") + ": " + node.GetName(false);
            AddMenuItem(popup, title, node, -1);
            _ = popup.Items.Add(new ToolStripSeparator());
        }

        if (wf is null)
        {
            //	Java dereferenced m_wf here (see the class remarks); the port stops instead of crashing.
            popup.Show(this, PointToClient(selected.PointToScreen(e.Location)));
            return;
        }

        var nodes = wf.GetNodes(true, adClientId);
        var lines = node.GetTransitions(adClientId);
        //	Add New Line.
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

        _ = popup.Items.Add(new ToolStripSeparator());
        //	Delete Lines.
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

        popup.Show(this, PointToClient(selected.PointToScreen(e.Location)));
    }

    /// <summary>
    /// Mouse entered (Java <c>mouseEntered</c>); the Java body is empty.
    /// </summary>
    /// <param name="sender">the source.</param>
    /// <param name="e">the mouse arguments.</param>
    public void MouseEntered(object? sender, MouseEventArgs e)
    {
        _ = sender;
        _ = e;
    }

    /// <summary>
    /// Mouse exited (Java <c>mouseExited</c>); the Java body is empty.
    /// </summary>
    /// <param name="sender">the source.</param>
    /// <param name="e">the mouse arguments.</param>
    public void MouseExited(object? sender, MouseEventArgs e)
    {
        _ = sender;
        _ = e;
    }

    /// <summary>
    /// Mouse pressed on a node: prepares the drag when the node is editable (Java <c>mousePressed</c>).
    /// </summary>
    /// <param name="sender">the node (Java's <c>e.getSource()</c>).</param>
    /// <param name="e">the mouse arguments.</param>
    public void MousePressed(object? sender, MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (sender is WFNode node)
        {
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
    }

    /// <summary>
    /// Drags the pressed node (Java <c>mouseDragged</c>; a <see cref="Control.MouseMove"/> with the left button down).
    /// </summary>
    /// <param name="sender">the node (Java's <c>e.getSource()</c>).</param>
    /// <param name="e">the mouse arguments.</param>
    public void MouseDragged(object? sender, MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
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

        //	Move Node.
        if (m_draggedNode is not null)
        {
            m_dragged = true;
            //	If not converted to the coordinate system of the parent, it gets jumpy.
            var mousePosition = PointToClient(m_draggedNode.PointToScreen(e.Location));
            m_draggedStart ??= mousePosition;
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
    /// <param name="sender">the source.</param>
    /// <param name="e">the mouse arguments.</param>
    public void MouseReleased(object? sender, MouseEventArgs e)
    {
        _ = sender;
        _ = e;
        m_dragged = false;
        m_draggedNode = null;
        m_draggedStart = null;
        Invalidate();
    }

    /// <summary>
    /// Mouse moved (Java <c>mouseMoved</c>); the Java body is empty.
    /// </summary>
    /// <param name="sender">the source.</param>
    /// <param name="e">the mouse arguments.</param>
    public void MouseMoved(object? sender, MouseEventArgs e)
    {
        _ = sender;
        _ = e;
    }

    /// <summary>
    /// Adds an item that adds a line or deletes a node/line (Java's <c>addMenuItem(JPopupMenu, String, MWFNode, int)</c>).
    /// </summary>
    /// <param name="menu">the popup.</param>
    /// <param name="title">the item text.</param>
    /// <param name="node">the source node.</param>
    /// <param name="AD_WF_NodeTo_ID">the target node id, or <c>-1</c> to delete the node.</param>
    private void AddMenuItem(ContextMenuStrip menu, string title, MWFNode node, int AD_WF_NodeTo_ID)
    {
        var item = new WFPopupItem(this, title, node, AD_WF_NodeTo_ID);
        _ = menu.Items.Add(item);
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
        var item = new WFPopupItem(this, title, line);
        _ = menu.Items.Add(item);
        item.Click += (_, _) => ActionPerformed(item);
    }

    /// <summary>
    /// Action listener of the popup items (Java <c>actionPerformed</c>): creates a node, or executes a popup item.
    /// </summary>
    /// <param name="source">the item that raised the action (Java's <c>e.getSource()</c>).</param>
    public void ActionPerformed(object? source)
    {
        log.Info(source?.ToString() ?? "null");

        //	Add new Node.
        if (ReferenceEquals(source, m_NewMenuNode))
        {
            log.Info("Create New Node");
            var wf = m_wf;
            if (wf is null)
            {
                //	Java used m_wf unconditionally (see the class remarks).
                return;
            }

            //	Java: Util.cleanAmp(Msg.getMsg(Env.getCtx(), "Name")). Written fully qualified: in the Compiere.Apps.Wf
            //	namespace the simple name Util would bind to the Compiere.Util namespace.
            var nameLabel = Compiere.Util.Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "Name")) ?? string.Empty;
            var name = ShowInputDialog(FindForm(), nameLabel, Msg.GetMsg(Env.GetCtx(), "CreateNewNode"));
            if (!string.IsNullOrEmpty(name))
            {
                var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
                var node = new MWFNode(wf, name, name);
                node.SetClientOrg(adClientId, 0);
                node.SaveEx();
                m_parent.Load(wf.AD_Workflow_ID, true);
            }
        }
        //	Add/Delete Line.
        else if (source is WFPopupItem item)
        {
            item.Execute();
        }
    }

    /// <summary>
    /// Paints the connectors and the drag position (Java <c>paintComponent</c>).
    /// </summary>
    /// <param name="e">the paint arguments.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        //	Paint Lines.
        foreach (var line in m_lines)
        {
            line.Paint(g);
        }

        //	Paint Position = right next to the box.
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

    /// <summary>
    /// Popup item that adds a line, deletes a node or deletes a line. Port of the Java inner class
    /// <c>WFContentPanel.WFPopupItem</c> (a <c>JMenuItem</c>).
    /// </summary>
    /// <remarks>
    /// Java's inner class is package-private and reached the enclosing panel implicitly; the port keeps the Java reach
    /// (<see langword="internal"/>) and passes the panel explicitly, which is the documented difference of a C# nested class.
    /// </remarks>
    internal sealed class WFPopupItem : CMenuItem
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public const long SerialVersionUid = 4634863991042969718L;

        /// <summary>The canvas that owns the popup (Java's enclosing <c>WFContentPanel</c> instance).</summary>
        private readonly WFContentPanel m_canvas;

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
        public WFPopupItem(WFContentPanel canvas, string title, MWFNode node, int AD_WF_NodeTo_ID)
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
        public WFPopupItem(WFContentPanel canvas, string title, MWFNodeNext line)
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
            var wf = m_canvas.m_wf;
            //	Add Line.
            if (m_node is not null && m_AD_WF_NodeTo_ID > 0)
            {
                var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
                var newLine = new MWFNodeNext(m_node, m_AD_WF_NodeTo_ID);
                newLine.SetClientOrg(adClientId, 0);
                newLine.SaveEx();
                log.Info("Add Line to " + m_node + " -> " + newLine);
                if (wf is not null)
                {
                    m_canvas.m_parent.Load(wf.AD_Workflow_ID, true);
                }
            }
            //	Delete Node.
            else if (m_node is not null && m_AD_WF_NodeTo_ID == -1)
            {
                log.Info("Delete Node: " + m_node);
                m_node.Delete(false);
                if (wf is not null)
                {
                    m_canvas.m_parent.Load(wf.AD_Workflow_ID, true);
                }
            }
            //	Delete Line.
            else if (m_line is not null)
            {
                log.Info("Delete Line: " + m_line);
                m_line.Delete(false);
                if (wf is not null)
                {
                    m_canvas.m_parent.Load(wf.AD_Workflow_ID, true);
                }
            }
            else
            {
                log.Severe("No Action??");
            }
        }
    }
}
