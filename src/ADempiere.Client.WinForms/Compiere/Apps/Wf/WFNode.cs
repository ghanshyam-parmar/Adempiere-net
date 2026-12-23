using Compiere.Model.Wf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Wf;

/// <summary>
/// Graphical workflow node: one box of the workflow editor that paints the node's action icon and its wrapped name, and
/// looks selected (blue text, lowered bevel) or visited (green background). Port of
/// <c>org.compiere.apps.wf.WFNode</c>.
/// </summary>
/// <remarks>
/// <para>Java is a <c>JComponent</c>: a component without children that paints itself, is positioned absolutely by
/// <c>WFPanel</c> and has a Swing <c>Border</c>. The port is a <see cref="Control"/> that paints itself in
/// <see cref="OnPaint"/> and keeps the border as a field painted over the content, which is the port's border convention
/// (see <see cref="BorderSupport"/>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="Control"/> (the port's <c>java.awt.Component</c>); the control is double-buffered
/// and user-painted, the WinForms equivalent of an opaque Swing component that paints its own background.</item>
/// <item><c>setBorder(Border)</c> → the <see cref="m_border"/> field plus <see cref="Border.PaintBorder"/> in
/// <see cref="OnPaint"/>; <see cref="Control.Padding"/> receives the border insets where Java's insets took part in the
/// layout. The two Java borders are the raised/lowered bevels of
/// <see cref="BorderFactory.CreateBevelBorder(int)"/>.</item>
/// <item><c>paintComponent(Graphics)</c> → <see cref="OnPaint"/>: the <see cref="WFIcon"/> is painted at the origin, the name
/// follows it on the first line and wraps below, and the border is painted last — the same paint order as Swing
/// (<c>paintComponent</c>, then <c>paintBorder</c>).</item>
/// <item><c>AttributedString</c>/<c>TextAttribute.FONT</c>/<c>TextAttribute.FOREGROUND</c>/<c>LineBreakMeasurer</c>/
/// <c>TextLayout</c> have no GDI+ counterpart: the two attributes are the control's <see cref="GetFont"/> and
/// <see cref="Control.ForeColor"/>, and the measured line breaking is done with
/// <see cref="Graphics.MeasureString(string, Font)"/> word wrapping. The Java geometry is kept: the first line is laid out
/// in the width left of the icon (at the icon's right edge) and every further line uses the full width minus 2 points on
/// each side.</item>
/// <item><c>firePropertyChange(PROPERTY_SELECTED, old, new)</c> has no counterpart on a WinForms control: the port raises
/// <see cref="SelectedChanged"/> instead, which is the .NET shape of the same notification (the Java listener,
/// <c>WFPanel</c>, is not ported yet).</item>
/// <item><c>setToolTipText(String)</c> → a <see cref="ToolTip"/> component, because a plain <see cref="Control"/> has no
/// tooltip property (the ported <c>CButton</c>/<c>CLabel</c> add one; a raw component needs the component).</item>
/// <item><c>setBounds(int, int, int, int)</c> in the constructor routed through the overridden <c>setLocation</c> in Java,
/// which also moved the model node; the port sets the bounds and then calls <see cref="MWFNode.SetPosition"/> explicitly,
/// and keeps <see cref="SetLocation"/> as the same override for the layout manager.</item>
/// <item><c>new Font(null)</c> (the default font) and <c>new Font(name, ITALIC|BOLD, size)</c> → two static fonts derived
/// from <see cref="Control.DefaultFont"/>; caching them avoids creating a GDI+ font on every paint, which the Java code did
/// (and leaked).</item>
/// <item><c>getPreferredSize()</c> → <see cref="GetPreferredSize"/> returning the Java 120×50 node size.</item>
/// <item><c>Env.getAD_Client_ID(Env.getCtx())</c> → <see cref="Env.GetAD_Client_ID"/> of the ported <see cref="Env"/>.</item>
/// <item><c>m_moved</c> is never written in Java either; the port keeps it with a read-only accessor
/// (<see cref="IsMoved"/>) so the field is not an unused private member.</item>
/// </list>
/// </remarks>
public class WFNode : Control
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -3267215731910132678L;

    /// <summary>Selected property value (Java <c>PROPERTY_SELECTED</c>).</summary>
    public static string PROPERTY_SELECTED = "selected";

    /// <summary>Standard (raised) border (Java <c>s_border</c>).</summary>
    private static readonly Border s_border = BorderFactory.CreateBevelBorder(BevelBorder.RAISED);

    /// <summary>Selected (lowered) border (Java <c>s_borderSelected</c>).</summary>
    private static readonly Border s_borderSelected = BorderFactory.CreateBevelBorder(BevelBorder.LOWERED);

    /// <summary>Size of the node (Java <c>s_size</c>).</summary>
    private static readonly Size s_size = new(120, 50);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WFNode));

    /// <summary>The default font of the node (Java's <c>new Font(null)</c>).</summary>
    private static readonly Font s_plainFont = Control.DefaultFont;

    /// <summary>The font of an editable node (Java's bold-italic default font).</summary>
    private static readonly Font s_editableFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();

    /// <summary>The node model (Java <c>m_node</c>).</summary>
    private readonly MWFNode m_node;

    /// <summary>The node icon (Java <c>m_icon</c>).</summary>
    private readonly WFIcon m_icon;

    /// <summary>Name to paint (Java <c>m_name</c>).</summary>
    private readonly string? m_name;

    /// <summary>Selected value (Java <c>m_selected</c>).</summary>
    private bool m_selected;

    /// <summary>Visited value (Java <c>m_visited</c>).</summary>
    private bool m_visited;

    /// <summary>Whether the node was moved (Java <c>m_moved</c>; never written there either).</summary>
    private bool m_moved = false;

    /// <summary>The current Swing-like border (Java <c>JComponent.border</c>).</summary>
    private Border m_border = s_border;

    /// <summary>The tooltip component standing in for <c>setToolTipText</c>.</summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>Raised when the selected state changes (the port's <c>firePropertyChange(PROPERTY_SELECTED, …)</c>).</summary>
    public event EventHandler? SelectedChanged;

    /// <summary>Creates the node for a workflow model (Java <c>WFNode(MWFNode)</c>).</summary>
    /// <param name="node">the model node.</param>
    public WFNode(MWFNode node)
        : base()
    {
        ArgumentNullException.ThrowIfNull(node);

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        //	Java: setOpaque(true) — the control paints its own background in OnPaint.
        m_node = node;
        Name = m_node.Name ?? string.Empty;
        m_icon = new WFIcon(node.Action);
        m_name = m_node.GetName(true);
        SetBorder(s_border);

        //	Tool Tip.
        var description = node.GetDescription(true);
        if (description is not null && description.Length > 0)
        {
            m_toolTip.SetToolTip(this, description);
        }
        else
        {
            m_toolTip.SetToolTip(this, node.GetName(true) ?? string.Empty);
        }

        //	Location. Java's setBounds routed through the overridden setLocation, which also moved the model node.
        SetBounds(node.XPosition, node.YPosition, s_size.Width, s_size.Height);
        m_node.SetPosition(node.XPosition, node.YPosition);
        log.Config(node.AD_WF_Node_ID
            + "," + node.Name + " - " + Location);
        SetSelected(false);
        SetVisited(false);
    }

    /// <summary>Sets the border and its insets (Java <c>setBorder(Border)</c>).</summary>
    /// <param name="border">the border.</param>
    public void SetBorder(Border? border)
    {
        m_border = border ?? s_border;
        Padding = m_border.GetBorderInsets(this);
        Invalidate();
    }

    /// <summary>The current border (Java <c>getBorder</c>).</summary>
    /// <returns>the border.</returns>
    public Border? GetBorder() => m_border;

    /// <summary>
    /// Sets the selected state: selected is blue text with the lowered border, unselected is black text with the raised
    /// border (Java <c>setSelected</c>).
    /// </summary>
    /// <param name="selected">the state.</param>
    public void SetSelected(bool selected)
    {
        //	Java: firePropertyChange(PROPERTY_SELECTED, m_selected, selected).
        SelectedChanged?.Invoke(this, EventArgs.Empty);
        m_selected = selected;
        if (m_selected)
        {
            m_border = s_borderSelected;
            ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        }
        else
        {
            m_border = s_border;
            ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
        }

        Padding = m_border.GetBorderInsets(this);
        Invalidate();
    }

    /// <summary>
    /// Sets the visited state: visited is a green background, not visited a light-gray one (Java <c>setVisited</c>).
    /// </summary>
    /// <param name="visited">the state.</param>
    public void SetVisited(bool visited)
    {
        m_visited = visited;
        BackColor = m_visited ? global::Adempiere.Plaf.AdempierePLAF.GetSecondary1() : global::Adempiere.Plaf.AdempierePLAF.GetSecondary3();	//	state colour from the theme
        Invalidate();
    }

    /// <summary>Whether the node is selected (Java <c>isSelected</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsSelected() => m_selected;

    /// <summary>Whether the node is visited (port accessor for the Java field <c>m_visited</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsVisited() => m_visited;

    /// <summary>Whether the node was moved (port accessor for the Java field <c>m_moved</c>, which Java never writes).</summary>
    /// <returns>the state.</returns>
    public bool IsMoved() => m_moved;

    /// <summary>Gets the client id of the node (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the client id.</returns>
    public int GetAD_Client_ID() => m_node.AD_Client_ID;

    /// <summary>
    /// Whether the node may be edited, i.e. belongs to the current client (Java <c>isEditable</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsEditable() => GetAD_Client_ID() == Env.GetAD_Client_ID(Env.GetCtx());

    /// <summary>Gets the node id (Java <c>getAD_WF_Node_ID</c>).</summary>
    /// <returns>the node id.</returns>
    public int GetAD_WF_Node_ID() => m_node.AD_WF_Node_ID;

    /// <summary>Gets the node model (Java <c>getModel</c>).</summary>
    /// <returns>the model.</returns>
    public MWFNode GetModel() => m_node;

    /// <summary>
    /// Sets the location and also the model's position (Java <c>setLocation(int, int)</c>).
    /// </summary>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    public void SetLocation(int x, int y)
    {
        Location = new Point(x, y);
        m_node.SetPosition(x, y);
    }

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString()
        => "WFNode[" + GetAD_WF_Node_ID() + "-" + m_name
           + "," + Bounds + "]";

    /// <summary>
    /// The node font: italic bold when the node is editable, the default font otherwise (Java <c>getFont</c>).
    /// </summary>
    /// <returns>the font.</returns>
    public Font GetFont() => IsEditable() ? s_editableFont : s_plainFont;

    /// <summary>The preferred size of the node (Java <c>getPreferredSize</c>).</summary>
    /// <param name="proposedSize">the proposed size (ignored, as in Java).</param>
    /// <returns>the 120×50 node size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
    {
        _ = proposedSize;
        return s_size;
    }

    /// <summary>
    /// Paints the background, the action icon, the wrapped name and the border (Java <c>paintComponent</c>).
    /// </summary>
    /// <param name="e">the paint event arguments.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        //	Opaque background (Java: setOpaque(true) + setBackground).
        using (var background = new SolidBrush(BackColor))
        {
            g.FillRectangle(background, ClientRectangle);
        }

        m_icon.PaintIcon(this, g, 0, 0);
        //	Paint Text.
        PaintName(g, GetFont(), ForeColor);
        //	Java: JComponent.paint painted the border after paintComponent.
        m_border.PaintBorder(this, g, 0, 0, Width, Height);
    }

    /// <summary>
    /// Disposes the tooltip component, which has no Java counterpart to dispose (Java's <c>setToolTipText</c> used the
    /// component's own tooltip support).
    /// </summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Paints the node name: the first line beside the icon, the rest wrapped over the full width (the Java
    /// <c>LineBreakMeasurer</c> layout).
    /// </summary>
    /// <param name="g">the graphics.</param>
    /// <param name="font">the font.</param>
    /// <param name="color">the text colour.</param>
    private void PaintName(Graphics g, Font font, Color color)
    {
        var name = m_name;
        if (string.IsNullOrEmpty(name))
        {
            return;
        }

        var iconWidth = m_icon.GetIconWidth();
        var firstWidth = Math.Max(1, s_size.Width - iconWidth - 2);
        var fullWidth = Math.Max(1, s_size.Width - 4);	//	2 pt on each side
        var lineHeight = (int)Math.Ceiling(font.GetHeight(g));
        var lines = Wrap(g, name, font, firstWidth, fullWidth);

        using var brush = new SolidBrush(color);
        var y = 2;
        for (var i = 0; i < lines.Count; i++)
        {
            var x = i == 0 ? iconWidth : 2;
            g.DrawString(lines[i], font, brush, x, y);
            y += lineHeight;
        }
    }

    /// <summary>Word-wraps the name into layout lines.</summary>
    /// <param name="g">the graphics.</param>
    /// <param name="text">the name.</param>
    /// <param name="font">the font.</param>
    /// <param name="firstWidth">the width of the first line.</param>
    /// <param name="fullWidth">the width of the following lines.</param>
    /// <returns>the lines, in paint order.</returns>
    private static List<string> Wrap(Graphics g, string text, Font font, int firstWidth, int fullWidth)
    {
        var lines = new List<string>();
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var current = string.Empty;
        var width = firstWidth;

        foreach (var word in words)
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && g.MeasureString(candidate, font).Width > width)
            {
                lines.Add(current);
                current = word;
                width = fullWidth;
            }
            else
            {
                current = candidate;
            }
        }

        if (current.Length > 0)
        {
            lines.Add(current);
        }

        return lines;
    }
}
