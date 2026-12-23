using System.Windows.Forms.Layout;
using Compiere.Plaf;

namespace Compiere.Swing;

/// <summary>
/// Adempiere panel supporting coloured backgrounds. Port of <c>org.compiere.swing.CPanel</c>.
/// </summary>
/// <remarks>
/// <para>Every constructor, the background logic and the tab-level client property are reproduced. The panel is transparent
/// until a background is set, exactly like Java's <c>setOpaque(false)</c>/<c>setOpaque(true)</c> pair: transparency is
/// expressed as <see cref="Color.Transparent"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> → <see cref="Panel"/>; <c>setBackground(Color)</c> → <see cref="Control.BackColor"/> override;
/// <c>putClientProperty</c> → <see cref="ClientProperties"/>.</item>
/// <item><c>java.awt.LayoutManager</c> has no WinForms counterpart as a value, but <see cref="Control.LayoutEngine"/> is
/// virtual: the constructor's layout is stored and returned from the <see cref="LayoutEngine"/> override, so a caller can
/// still supply a layout engine. The Java constructors that only choose the double-buffering strategy are kept (a
/// <see langword="null"/> layout means the default engine).</item>
/// <item><c>isDoubleBuffered</c> → <see cref="Control.DoubleBuffered"/>.</item>
/// <item><c>AdempiereLookAndFeel.TABLEVEL</c> is the same key as <see cref="CompiereLookAndFeel.TABLEVEL"/> (both are
/// <c>"TabLevel"</c>); the port uses the one constant.</item>
/// </list>
/// </remarks>
public class CPanel : Panel
{
    private LayoutEngine? m_layout;

    private Border? m_border;

    /// <summary>Sets the border; its insets become the panel padding (Java <c>setBorder</c>).</summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public void SetBorder(Border? border)
    {
        m_border = border;
        BorderSupport.Apply(this, border);
    }

    /// <summary>The border, or <see langword="null"/> (Java <c>getBorder</c>).</summary>
    /// <returns>the border.</returns>
    public Border? GetBorder() => m_border;

    /// <summary>
    /// Creates a panel with the given layout engine and buffering strategy (Java <c>CPanel(LayoutManager, boolean)</c>).
    /// </summary>
    /// <param name="layout">the layout engine, or <see langword="null"/> for the default one.</param>
    /// <param name="isDoubleBuffered">whether the panel is double-buffered.</param>
    public CPanel(LayoutEngine? layout, bool isDoubleBuffered)
    {
        m_layout = layout;
        DoubleBuffered = isDoubleBuffered;
        Init();
    }    /// <summary>Creates a buffered panel with the given layout engine (Java <c>CPanel(LayoutManager)</c>).</summary>
    /// <param name="layout">the layout engine, or <see langword="null"/>.</param>
    public CPanel(LayoutEngine? layout)
        : this(layout, true)
    {
    }

    /// <summary>Creates a panel with the given buffering strategy (Java <c>CPanel(boolean)</c>).</summary>
    /// <param name="isDoubleBuffered">whether the panel is double-buffered.</param>
    public CPanel(bool isDoubleBuffered)
        : this(null, isDoubleBuffered)
    {
    }

    /// <summary>Creates a buffered panel with the default layout (Java <c>CPanel()</c>).</summary>
    public CPanel()
        : this(null, true)
    {
    }

    /// <summary>Creates a panel with an initial background colour (Java <c>CPanel(CompiereColor)</c>).</summary>
    /// <param name="bc">the background colour.</param>
    public CPanel(CompiereColor bc)
        : this()
    {
        SetBackgroundColor(bc);
    }

    /// <summary>The Swing-style layout manager (Java <c>Container.getLayout</c>), or <see langword="null"/>.</summary>
    private Compiere.Swing.Layout.ILayoutManager? m_swingLayout;

    /// <summary>
    /// Sets the Swing-style layout manager (Java <c>setLayout(LayoutManager)</c>): the manager computes the panel's preferred size and
    /// places the children, exactly as in Java, so a ported dialog can be built with Java's construction code.
    /// </summary>
    /// <param name="layout">the layout manager, or <see langword="null"/> to return to the WinForms default.</param>
    public void SetLayout(Compiere.Swing.Layout.ILayoutManager? layout)
    {
        m_swingLayout = layout;
        PerformLayout();
        Invalidate();
    }

    /// <summary>The Swing-style layout manager (Java <c>getLayout</c>).</summary>
    /// <returns>the layout manager, or <see langword="null"/>.</returns>
    public Compiere.Swing.Layout.ILayoutManager? GetLayout() => m_swingLayout;

    /// <inheritdoc />
    public override Size GetPreferredSize(Size proposedSize)
        => m_swingLayout is null ? base.GetPreferredSize(proposedSize) : m_swingLayout.PreferredSize(this, proposedSize);

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        m_swingLayout?.LayoutContainer(this);
    }

    /// <summary>The supplied layout engine, if any (Java's layout manager).</summary>
    public override LayoutEngine LayoutEngine => m_layout ?? base.LayoutEngine;

    /// <summary>Common init: the panel starts transparent (Java <c>init</c>).</summary>
    private void Init()
    {
        UIManager.ApplyControlDefaults(this);
        base.BackColor = Color.Transparent;
        BorderSupport.Attach(this, () => m_border);
    }

    /// <summary>
    /// Paints the panel's <see cref="CompiereColor"/> background (Java's <c>CompierePanelUI</c> paints the client property in
    /// <c>update</c>). A plain panel keeps its transparent WinForms background, which shows the parent's theme colour as
    /// Swing's non-opaque panels do; only the Compiere gradient/texture backgrounds need painting here.
    /// </summary>
    /// <param name="e">the paint arguments.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        try
        {
            if (Compiere.Swing.ClientProperties.Get<CompiereColor>(this, CompiereLookAndFeel.BACKGROUND) is { } background)
            {
                background.Paint(e.Graphics, this);
            }
        }
        catch (Exception)
        {
            //	Java swallows the property lookup failure in CompierePanelUI.updateIt as well.
        }

        base.OnPaint(e);
    }

    /// <summary>
    /// The background colour: setting it also stores the <see cref="CompiereColor"/> background, like Java's
    /// <c>setBackground(Color)</c>.
    /// </summary>
    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            if (value.Equals(base.BackColor))
            {
                return;
            }

            base.BackColor = value;
            SetBackgroundColor(new CompiereColor(value));
        }
    }

    /// <summary>
    /// Sets the <see cref="CompiereColor"/> background; <see langword="null"/> restores the standard one (Java
    /// <c>setBackgroundColor(CompiereColor)</c>).
    /// </summary>
    /// <param name="bg">the background, or <see langword="null"/>.</param>
    public void SetBackgroundColor(CompiereColor? bg)
    {
        bg ??= new CompiereColor(global::Adempiere.Plaf.AdempierePLAF.GetFormBackground());
        //	Not transparent.
        base.BackColor = bg.GetFlatColor();
        ClientProperties.Put(this, CompiereLookAndFeel.BACKGROUND, bg);
    }

    /// <summary>The <see cref="CompiereColor"/> background, or <see langword="null"/> (Java <c>getBackgroundColor</c>).</summary>
    /// <returns>the background.</returns>
    public CompiereColor? GetBackgroundColor()
    {
        try
        {
            return ClientProperties.Get<CompiereColor>(this, CompiereLookAndFeel.BACKGROUND);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("CPanel - ClientProperty: " + exception.Message);
        }

        return null;
    }

    /// <summary>
    /// Sets the tab hierarchy level; 0 removes the property (Java <c>setTabLevel</c>).
    /// </summary>
    /// <param name="level">the level.</param>
    public void SetTabLevel(int level)
    {
        if (level == 0)
        {
            ClientProperties.Remove(this, CompiereLookAndFeel.TABLEVEL);
        }
        else
        {
            ClientProperties.Put(this, CompiereLookAndFeel.TABLEVEL, level);
        }
    }

    /// <summary>The tab hierarchy level, or 0 (Java <c>getTabLevel</c>).</summary>
    /// <returns>the level.</returns>
    public int GetTabLevel()
    {
        try
        {
            return ClientProperties.Get(this, CompiereLookAndFeel.TABLEVEL) is int level ? level : 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("ClientProperty: " + exception.Message);
        }

        return 0;
    }

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("CPanel [");
        sb.Append(base.ToString());
        var bg = GetBackgroundColor();
        if (bg is not null)
        {
            sb.Append(bg);
        }

        sb.Append(']');
        return sb.ToString();
    }
}
