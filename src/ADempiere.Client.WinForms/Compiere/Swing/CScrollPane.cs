using Compiere.Plaf;

namespace Compiere.Swing;

/// <summary>
/// Adempiere scroll pane: a transparent scrolling viewport around a view control. Port of
/// <c>org.compiere.swing.CScrollPane</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JScrollPane</c> with a viewport, scrollbars and optional headers. The port derives from
/// <see cref="Panel"/> with <see cref="ScrollableControl.AutoScroll"/>, which is WinForms' viewport: the view is added as
/// a child and the panel scrolls when the child is larger than the client area.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The <c>*_SCROLLBAR_*</c> policies are kept as constants and stored. WinForms decides the two axes at runtime
/// (there is no per-axis "always/never" switch on a plain panel): any policy other than <c>NEVER</c> enables
/// <see cref="ScrollableControl.AutoScroll"/>, and <c>NEVER</c> for both disables it.</item>
/// <item><c>getViewport()</c> returns the pane itself — the WinForms viewport <i>is</i> the scrollable control; the Java
/// call <c>getViewport().setOpaque(false)</c> becomes the transparent background of the pane.</item>
/// </list>
/// </remarks>
public class CScrollPane : Panel
{
    /// <summary>Vertical scrollbar as needed (Java <c>VERTICAL_SCROLLBAR_AS_NEEDED</c>).</summary>
    public const int VERTICAL_SCROLLBAR_AS_NEEDED = 20;

    /// <summary>Vertical scrollbar never (Java <c>VERTICAL_SCROLLBAR_NEVER</c>).</summary>
    public const int VERTICAL_SCROLLBAR_NEVER = 21;

    /// <summary>Vertical scrollbar always (Java <c>VERTICAL_SCROLLBAR_ALWAYS</c>).</summary>
    public const int VERTICAL_SCROLLBAR_ALWAYS = 22;

    /// <summary>Horizontal scrollbar as needed (Java <c>HORIZONTAL_SCROLLBAR_AS_NEEDED</c>).</summary>
    public const int HORIZONTAL_SCROLLBAR_AS_NEEDED = 20;

    /// <summary>Horizontal scrollbar never (Java <c>HORIZONTAL_SCROLLBAR_NEVER</c>).</summary>
    public const int HORIZONTAL_SCROLLBAR_NEVER = 21;

    /// <summary>Horizontal scrollbar always (Java <c>HORIZONTAL_SCROLLBAR_ALWAYS</c>).</summary>
    public const int HORIZONTAL_SCROLLBAR_ALWAYS = 22;

    private readonly Control? m_view;

    /// <summary>Creates a scroll pane with both scrollbars as needed (Java <c>CScrollPane()</c>).</summary>
    public CScrollPane()
        : this(null, VERTICAL_SCROLLBAR_AS_NEEDED, HORIZONTAL_SCROLLBAR_AS_NEEDED)
    {
    }

    /// <summary>Creates a scroll pane with the given policies (Java <c>CScrollPane(int, int)</c>).</summary>
    /// <param name="vsbPolicy">the vertical policy.</param>
    /// <param name="hsbPolicy">the horizontal policy.</param>
    public CScrollPane(int vsbPolicy, int hsbPolicy)
        : this(null, vsbPolicy, hsbPolicy)
    {
    }

    /// <summary>Creates a scroll pane around a view (Java <c>CScrollPane(Component)</c>).</summary>
    /// <param name="view">the view.</param>
    public CScrollPane(Control? view)
        : this(view, VERTICAL_SCROLLBAR_AS_NEEDED, HORIZONTAL_SCROLLBAR_AS_NEEDED)
    {
    }

    /// <summary>Creates a scroll pane around a view with the given policies (Java <c>CScrollPane(Component, int, int)</c>).</summary>
    /// <param name="view">the view.</param>
    /// <param name="vsbPolicy">the vertical policy.</param>
    /// <param name="hsbPolicy">the horizontal policy.</param>
    public CScrollPane(Control? view, int vsbPolicy, int hsbPolicy)
    {
        VerticalScrollBarPolicy = vsbPolicy;
        HorizontalScrollBarPolicy = hsbPolicy;
        AutoScroll = vsbPolicy != VERTICAL_SCROLLBAR_NEVER || hsbPolicy != HORIZONTAL_SCROLLBAR_NEVER;
        SetOpaque(false);

        if (view is not null)
        {
            m_view = view;
            Controls.Add(view);
        }
    }

    /// <summary>The stored vertical scrollbar policy (Java <c>getVerticalScrollBarPolicy</c>).</summary>
    public int VerticalScrollBarPolicy { get; }

    /// <summary>The stored horizontal scrollbar policy (Java <c>getHorizontalScrollBarPolicy</c>).</summary>
    public int HorizontalScrollBarPolicy { get; }

    /// <summary>The viewport — in the port the pane is its own viewport (Java <c>getViewport</c>).</summary>
    /// <returns>this pane.</returns>
    public Control GetViewport() => this;

    /// <summary>The view control, or <see langword="null"/> (Java <c>getViewport().getView()</c>).</summary>
    /// <returns>the view.</returns>
    public Control? GetView() => m_view;

    /// <summary>
    /// Sets the <see cref="CompiereColor"/> background; <see langword="null"/> restores the standard one (Java
    /// <c>setBackgroundColor(CompiereColor)</c>).
    /// </summary>
    /// <param name="bg">the background, or <see langword="null"/>.</param>
    public void SetBackgroundColor(CompiereColor? bg)
    {
        bg ??= new CompiereColor(global::Adempiere.Plaf.AdempierePLAF.GetFormBackground());
        ClientProperties.Put(this, Compiere.Plaf.CompiereLookAndFeel.BACKGROUND, bg);
    }

    /// <summary>Sets opacity: transparent paints the parent through (Java <c>setOpaque</c> mapping).</summary>
    /// <param name="opaque">whether the pane paints its background.</param>
    public void SetOpaque(bool opaque) => base.BackColor = opaque ? SystemColors.Control : Color.Transparent;
}
