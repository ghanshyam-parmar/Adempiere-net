using Compiere.Plaf;

namespace Compiere.Swing;

/// <summary>
/// Vertical scroll bar painted the way Java's <c>MetalScrollBarUI</c> paints a <c>JScrollBar</c> (port-only control).
/// </summary>
/// <remarks>
/// <para>
/// <b>Why a control and not a paint hook:</b> WinForms scroll bars are native <c>ScrollBar</c> windows and cannot be
/// owner-drawn, so the only way to reproduce Java's scroll-bar pixels is to hide the native bar and place this control instead.
/// <see cref="Grid.GridMetalScrollBars"/> docks it on the ported grids.
/// </para>
/// <para>
/// <b>Painting</b> is the shared <see cref="MetalScrollBarPainter"/> (the same geometry and sequence the Avalonia client uses), so
/// the bar looks identical on both UI back ends. This class only adds the input handling: arrow clicks change
/// <see cref="Value"/> by <see cref="SmallChange"/>, track clicks page by <see cref="LargeChange"/>, and dragging the thumb maps
/// the pointer travel to the value range.
/// </para>
/// </remarks>
public sealed class CMetalScrollBar : Control
{
    private int m_value;
    private int m_maximum;
    private bool m_dragging;
    private int m_dragStartY = -1;
    private int m_dragStartValue;

    /// <summary>Creates the bar (vertical orientation).</summary>
    public CMetalScrollBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = false;
        Width = SystemInformation.VerticalScrollBarWidth;
        Visible = false;
    }

    /// <summary>The current value (Java <c>JScrollBar.getValue</c>).</summary>
    public int Value
    {
        get => m_value;
        set
        {
            var clamped = Math.Clamp(value, Minimum, Math.Max(Minimum, Maximum));
            if (clamped == m_value)
            {
                return;
            }

            m_value = clamped;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The inclusive upper value (Java <c>getMaximum</c> minus the model's extent).</summary>
    public int Maximum
    {
        get => m_maximum;
        set
        {
            m_maximum = Math.Max(Minimum, value);
            m_value = Math.Clamp(m_value, Minimum, m_maximum);
            Invalidate();
        }
    }

    /// <summary>The lower value (Java <c>getMinimum</c>).</summary>
    public int Minimum { get; private set; }

    /// <summary>The amount a track click changes the value (Java <c>getBlockIncrement</c>).</summary>
    public int LargeChange { get; set; } = 1;

    /// <summary>The amount an arrow click changes the value (Java <c>getUnitIncrement</c>).</summary>
    public int SmallChange { get; set; } = 1;

    /// <summary>Raised whenever <see cref="Value"/> changes.</summary>
    public event EventHandler? ValueChanged;

    /// <summary>The scrollable range of the bar.</summary>
    /// <param name="minimum">the lower value.</param>
    /// <param name="maximum">the upper value.</param>
    public void SetRange(int minimum, int maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
        m_value = Math.Clamp(m_value, Minimum, Maximum);
        Invalidate();
    }

    private MetalScrollBarLayout BarLayout
        => MetalScrollBarPainter.Layout(ClientRectangle, Value, Minimum, Maximum, LargeChange);

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPaint(e);

        var painter = new WinFormsPainter(e.Graphics);
        MetalScrollBarPainter.Paint(painter, BarLayout, atMinimum: Value <= Minimum, atMaximum: Value >= Maximum);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var layout = BarLayout;
        if (layout.UpButton.Contains(e.Location))
        {
            Value -= SmallChange;
            return;
        }

        if (layout.DownButton.Contains(e.Location))
        {
            Value += SmallChange;
            return;
        }

        if (layout.Thumb.Contains(e.Location))
        {
            m_dragging = true;
            m_dragStartY = e.Y;
            m_dragStartValue = Value;
            Capture = true;
            return;
        }

        //	Track click: page towards the pointer.
        Value += e.Y < layout.Thumb.Top ? -LargeChange : LargeChange;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseMove(e);
        if (!m_dragging)
        {
            return;
        }

        var layout = BarLayout;
        var travel = layout.Track.Height - layout.Thumb.Height;
        if (travel <= 0)
        {
            return;
        }

        var delta = e.Y - m_dragStartY;
        var range = Maximum - Minimum;
        var moved = (int)Math.Round(delta * (double)range / travel);
        Value = m_dragStartValue + moved;
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseUp(e);
        m_dragging = false;
        Capture = false;
    }
}
