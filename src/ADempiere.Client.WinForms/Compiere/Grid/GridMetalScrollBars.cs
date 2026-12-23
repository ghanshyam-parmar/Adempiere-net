namespace Compiere.Grid;

/// <summary>
/// Gives a ported grid a Java-style (Metal) vertical scroll bar (port-only helper).
/// </summary>
/// <remarks>
/// <para>
/// <b>Why:</b> Java's <c>JTable</c> scrolls inside a <c>JScrollPane</c> whose bar is painted by <c>MetalScrollBarUI</c> (grey 3D
/// bar with bumps and arrow buttons). A WinForms <see cref="DataGridView"/> paints its scroll bars with the native window class,
/// which ignores the theme and cannot be owner-drawn. This helper hides the native vertical bar and docks a
/// <see cref="Compiere.Swing.CMetalScrollBar"/> that paints the Metal bar and drives
/// <see cref="DataGridView.FirstDisplayedScrollingRowIndex"/>.
/// </para>
/// <para>
/// <b>Scope of the substitution:</b> only the vertical bar is replaced (the grids' primary axis); the horizontal bar stays native
/// when the grid asks for it, and the bar is hidden when every row fits. Wheel/keyboard scrolling keeps working through the grid
/// itself and is mirrored into the bar through the grid's <see cref="DataGridView.Scroll"/> event.
/// </para>
/// <para>
/// <b>Attach rule:</b> the helper is idempotent per grid and stores its state in <see cref="System.Windows.Forms.Control.Tag"/>
/// under a private key, so a grid that is re-created (or a table that swaps its model) keeps a single bar.
/// </para>
/// </remarks>
internal static class GridMetalScrollBars
{
    private const string AttachKey = "Compiere.Grid.MetalScrollBar";

    /// <summary>Attaches the Metal vertical scroll bar to a grid (no-op when already attached).</summary>
    /// <param name="grid">the grid.</param>
    public static void Attach(DataGridView grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (grid.Tag is string tag && tag == AttachKey)
        {
            return;
        }

        var bar = new Compiere.Swing.CMetalScrollBar
        {
            Dock = DockStyle.Right,
            Name = "cc_metalVScroll",
            Visible = false,
        };

        var state = new State(grid, bar);
        grid.Tag = AttachKey;
        grid.Controls.Add(bar);
        bar.BringToFront();

        bar.ValueChanged += (_, _) =>
        {
            if (state.Syncing)
            {
                return;
            }

            state.Syncing = true;
            try
            {
                if (bar.Value >= 0 && bar.Value < grid.RowCount
                    && grid.FirstDisplayedScrollingRowIndex != bar.Value)
                {
                    grid.FirstDisplayedScrollingRowIndex = bar.Value;
                }
            }
            finally
            {
                state.Syncing = false;
            }
        };

        void Refresh(object? sender, EventArgs args) => state.UpdateRange();
        grid.Scroll += (_, _) => state.UpdateValue();
        grid.Resize += Refresh;
        grid.RowsAdded += (_, _) => state.UpdateRange();
        grid.RowsRemoved += (_, _) => state.UpdateRange();
        grid.DataBindingComplete += Refresh;
        grid.VisibleChanged += Refresh;
    }

    /// <summary>Per-grid scroll-bar state (range, visible row count and the re-entrancy guard).</summary>
    private sealed class State
    {
        private const int ScrollBarWidth = 17;

        private readonly DataGridView m_grid;
        private readonly Compiere.Swing.CMetalScrollBar m_bar;

        public State(DataGridView grid, Compiere.Swing.CMetalScrollBar bar)
        {
            m_grid = grid;
            m_bar = bar;

            //	The native vertical bar is replaced; the grid keeps its own horizontal policy.
            if (grid.ScrollBars is ScrollBars.Vertical or ScrollBars.Both)
            {
                grid.ScrollBars = grid.ScrollBars == ScrollBars.Both ? ScrollBars.Horizontal : ScrollBars.None;
            }

            UpdateRange();
        }

        /// <summary>Whether the grid or the bar is currently being synchronised.</summary>
        public bool Syncing { get; set; }

        /// <summary>Recomputes the bar's range from the grid and shows/hides it.</summary>
        public void UpdateRange()
        {
            if (m_grid.IsDisposed || m_bar.IsDisposed)
            {
                return;
            }

            var rows = m_grid.RowCount;
            var visible = Math.Max(1, m_grid.DisplayedRowCount(false));
            var needed = rows > visible;
            m_bar.Visible = needed;
            Width = needed ? ScrollBarWidth : 0;
            if (!needed)
            {
                return;
            }

            Syncing = true;
            try
            {
                m_bar.SmallChange = 1;
                m_bar.LargeChange = visible;
                m_bar.SetRange(0, Math.Max(0, rows - 1));
                UpdateValue();
            }
            finally
            {
                Syncing = false;
            }
        }

        /// <summary>Mirrors the grid's current first displayed row into the bar.</summary>
        public void UpdateValue()
        {
            if (!m_bar.Visible || m_grid.IsDisposed)
            {
                return;
            }

            var first = m_grid.FirstDisplayedScrollingRowIndex;
            if (first < 0)
            {
                return;
            }

            Syncing = true;
            try
            {
                m_bar.Value = first;
            }
            finally
            {
                Syncing = false;
            }
        }

        private int Width
        {
            set
            {
                if (m_bar.Width != value)
                {
                    m_bar.Width = value;
                }
            }
        }
    }
}
