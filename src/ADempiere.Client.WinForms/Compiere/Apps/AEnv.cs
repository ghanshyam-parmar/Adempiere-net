using Compiere.Apps.Forms;
using Compiere.Db.Core;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Application environment: window placement/showing, zoom, workflow start, window registry, cache reset, UI refresh and
/// application exit. Port of <c>org.compiere.apps.AEnv</c>.
/// </summary>
/// <remarks>
/// <para>Java keeps the opened frames in <c>s_hiddenWindows</c> and the window value objects in <c>s_windows</c>
/// (<c>CCache&lt;Integer, GridWindowVO&gt;</c>). The port keeps the same two collections with the same behaviour:</para>
/// <list type="bullet">
/// <item><see cref="GetMWindowVO"/> reuses a cached <see cref="GridWindowVO"/> for the same <c>AD_Window_ID</c> when
/// <c>Ini.isCacheWindow()</c> is on, then clones it for the new window number, exactly as Java does.</item>
/// <item><see cref="HideWindow"/>/<see cref="ShowWindow(int)"/> keep up to ten hidden windows with LRU eviction.</item>
/// </list>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Window</c>/<c>Frame</c>/<c>Dialog</c> and <c>CFrame</c> → <see cref="Form"/>: WinForms has one window
/// type, so Java's <c>showWindow(Window)</c>, <c>showCenterScreen(Window)</c>, <c>showCenterScreen(FormFrame)</c>,
/// <c>showCenterWindow</c>, <c>showScreen</c>, <c>positionCenterScreen</c>, <c>positionCenterWindow</c> and
/// <c>positionScreen</c> all take a <see cref="Form"/> (plus the Java <see cref="FormFrame"/> overload, kept verbatim).</item>
/// <item><c>window.pack()</c> has no WinForms counterpart (a form's size comes from its layout/anchor rules): the size the
/// caller set is used, which is the behaviour the ported callers already document.</item>
/// <item><c>Toolkit.getScreenInsets(gc)</c>/<c>GraphicsConfiguration.getBounds()</c> → <see cref="Screen.WorkingArea"/> of the
/// window's screen, which is the same rectangle without the task bar.</item>
/// <item><c>SwingConstants</c> positions → the ported <see cref="SwingConstants"/> integer constants with Java's values.</item>
/// <item><c>AMenu.getWindowManager()</c> (the Java window manager lives in the main frame) → <see cref="GetWindowManager"/>:
/// the port owns one <see cref="WindowManager"/> in <c>AEnv</c> because the ported <see cref="AMenu"/> uses a document tab
/// strip instead of free frames. <see cref="AddToWindowManager(AWindow)"/> keeps the Java overload for dictionary windows
/// (they are document tabs in the ported shell, so it only records the window);
/// <see cref="AddToWindowManager(CFrame)"/> and <see cref="AddToWindowManager(FormFrame)"/> are the Java overloads and do
/// the real registration. <see cref="FindWindow"/> is the port's replacement for
/// <c>WindowManager.find(AD_Window_ID)</c> for <see cref="AWindow"/>s, which are not <see cref="CFrame"/>s in the port.</item>
/// <item><c>DB.isSOTrx(tableName, whereClause)</c> is not part of the ported <see cref="DB"/>: the zoom methods read the
/// <c>IsSOTrx</c> column of the matching row themselves, which is what the Java helper did (the same substitution
/// <c>Viewer</c> already carries).</item>
/// <item><c>Env.getImageIcon(name + "16.gif")</c> (the Java GIF set) → <see cref="AIcon"/> glyphs mapped in
/// <see cref="GetButtonIcon"/>; <c>setMargin(new Insets(0,0,0,0))</c> → <see cref="Control.Padding"/>;
/// <c>setToolTipText</c> → a shared <see cref="ToolTip"/> (a WinForms control has no tooltip property); <c>DefaultCapable</c>
/// has no counterpart (WinForms derives the default button from <see cref="Form.AcceptButton"/>).</item>
/// <item><c>SwingUtilities.updateComponentTreeUI</c>/<c>RepaintManager.markCompletelyDirty</c> (the look-and-feel refresh) →
/// <see cref="ApplyTheme"/> plus a layout/invalidate/refresh pass over every open form; the Swing repaint bookkeeping has no
/// WinForms counterpart because WinForms invalidates from the message loop.</item>
/// <item><c>Env.getContainers()</c> (the Swing window-number registry) → <see cref="Application.OpenForms"/> plus the hidden
/// window list, which is the complete set of client windows in the port.</item>
/// <item>The application-server helpers are implemented against the ported <see cref="CConnection"/> and
/// <see cref="Compiere.Interfaces.Server"/> (both are ported): <see cref="IsServerActive"/>,
/// <see cref="CacheReset"/>, <see cref="PostImmediate"/> and <see cref="GetServerVersion"/> keep Java's bodies.
/// <c>CLogMgt.enable(false/true)</c> is not ported (the ported <see cref="CLogMgt"/> has levels only), so the level is saved
/// and restored around the connect attempt instead.</item>
/// <item><c>Thread.sleep(sec*1000)</c> → <see cref="Thread.Sleep(int)"/>; <c>InterruptedException</c> → the
/// <see cref="Exception"/> Java caught.</item>
/// </list>
/// <para>The menu half of the Java class (<c>getMenu</c>, <c>addMenuItem</c>, <c>actionPerformed</c>, <c>setTextMnemonic</c>,
/// <c>getMnemonic</c>, <c>isWorkflowProcess</c>, <c>canAccessInfo</c>) lives in <c>AEnv.Menus.cs</c>, the other partial of this
/// class.</para>
/// </remarks>
public static partial class AEnv
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AEnv));

    /// <summary>Window value objects by <c>AD_Window_ID</c> (Java <c>s_windows</c>).</summary>
    private static readonly Dictionary<int, GridWindowVO> s_windows = [];

    /// <summary>Hidden windows (Java <c>s_hiddenWindows</c>).</summary>
    private static readonly List<AWindow> s_hiddenWindows = [];

    /// <summary>Closing-window indicator (Java <c>s_closingWindows</c>).</summary>
    private static bool s_closingWindows;

    /// <summary>The main frame, when it is open (Java kept the <c>AMenu</c> instance to reach the window menu).</summary>
    private static AMenu? s_amenu;

    /// <summary>
    /// The windows opened by the client (Java keeps this <see cref="WindowManager"/> inside <c>AMenu</c>; see the type
    /// remarks).
    /// </summary>
    private static readonly WindowManager s_windowManager = new();

    /// <summary>Shared tooltip for the buttons <see cref="GetButton"/> creates (Java's <c>setToolTipText</c>).</summary>
    private static ToolTip? s_buttonToolTip;

    /// <summary>Server re-tries (Java <c>s_serverTries</c>).</summary>
    private static int s_serverTries;

    /// <summary>The application server (Java <c>s_server</c>).</summary>
    private static Compiere.Interfaces.Server? s_server;

    /// <summary>Workflow process window id, cached (Java <c>s_workflow_Window_ID</c>).</summary>
    private static int s_workflow_Window_ID;

    /// <summary>Registers the main frame (Java <c>AEnv</c> holds the <c>AMenu</c> it is running in).</summary>
    /// <param name="menu">the main frame.</param>
    public static void SetMainMenu(AMenu? menu) => s_amenu = menu;

    /// <summary>Returns the main frame, or <see langword="null"/> (Java <c>AEnv.getAMenu</c>).</summary>
    /// <returns>the main frame.</returns>
    public static AMenu? GetAMenu() => s_amenu;

    /// <summary>
    /// Returns the main frame of a calling container, or <see langword="null"/> (Java <c>AEnv.getAMenu(CFrame)</c>: the Java
    /// body also ignores its argument and answers the main window).
    /// </summary>
    /// <param name="frame">the calling frame (unused, as in Java).</param>
    /// <returns>the main frame.</returns>
    public static AMenu? GetAMenu(Form? frame)
    {
        _ = frame;
        return s_amenu;
    }

    /// <summary>The window manager of the client (see the type remarks).</summary>
    /// <returns>the manager.</returns>
    public static WindowManager GetWindowManager() => s_windowManager;

    /// <summary>Whether the application is exiting (Java keeps this in <c>Adempiere</c>/<c>AEnv.exit</c>).</summary>
    public static bool IsExit { get; private set; }

    /// <summary>
    /// Gets the window value object, from the cache when possible (Java <c>AEnv.getMWindowVO</c>).
    /// </summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="AD_Window_ID">window id.</param>
    /// <param name="AD_Menu_ID">menu id (0 when opened directly).</param>
    /// <returns>the value object, or <see langword="null"/>.</returns>
    public static GridWindowVO? GetMWindowVO(int windowNo, int AD_Window_ID, int AD_Menu_ID)
    {
        Log.Config("Window=" + windowNo + ", AD_Window_ID=" + AD_Window_ID);
        GridWindowVO? mWindowVO = null;
        if (AD_Window_ID != 0 && Ini.IsCacheWindow())
        {
            if (s_windows.TryGetValue(AD_Window_ID, out var cached))
            {
                mWindowVO = cached.Clone(windowNo);
                Log.Info("Cached=" + mWindowVO);
            }
        }

        //	Create Window Model on Client.
        if (mWindowVO is null)
        {
            Log.Config("create local");
            mWindowVO = GridWindowVO.Create(Env.GetCtx(), windowNo, AD_Window_ID, AD_Menu_ID);
            if (mWindowVO is not null)
            {
                s_windows[AD_Window_ID] = mWindowVO;
            }
        }

        return mWindowVO;
    }

    /// <summary>
    /// Whether the process runs unattended (port-only): the self-test and the UI smoke open the real windows to measure them, and those
    /// windows must not appear on the user's desktop. When set, <see cref="ShowWindow"/> keeps every window off-screen and out of the task
    /// bar and never activates it, so a diagnostic run does not steal the focus from whatever the user is doing.
    /// </summary>
    public static bool Unattended { get; set; }

    /// <summary>Shows a window (Java <c>AEnv.showWindow(Window)</c>): visible, de-iconified, then to the front.</summary>
    /// <param name="window">the window.</param>
    public static void ShowWindow(Form window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (Unattended)
        {
            //	Diagnostics still need a real handle and a normally placed window — the ink measurements use DrawToBitmap, which paints
            //	nothing for a window moved off-screen or minimized — but the window is kept out of the task bar and is never activated, so
            //	it does not take the focus from whatever the user is doing.
            window.ShowInTaskbar = false;
            window.Visible = true;
            return;
        }

        //	Java AEnv.showWindow: window.setVisible(true); de-iconify; window.toFront().
        window.Visible = true;
        if (window.WindowState == FormWindowState.Minimized)
        {
            window.WindowState = FormWindowState.Normal;
        }

        window.BringToFront();
        window.Activate();
    }

    /// <summary>Shows a window centered on the screen (Java <c>AEnv.showCenterScreen</c>).</summary>
    /// <param name="window">the window.</param>
    public static void ShowCenterScreen(Form window)
    {
        PositionCenterScreen(window);
        ShowWindow(window);
    }

    /// <summary>Shows the window of a form host centered on the screen (Java <c>AEnv.showCenterScreen(FormFrame)</c>).</summary>
    /// <param name="frame">the form host, or <see langword="null"/>.</param>
    public static void ShowCenterScreen(FormFrame frame)
    {
        if (frame?.GetWindow() is { } window)
        {
            ShowCenterScreen(window);
        }
    }

    /// <summary>Positions a window in the center of the screen (Java <c>AEnv.positionCenterScreen</c>).</summary>
    /// <param name="window">the window.</param>
    public static void PositionCenterScreen(Form window)
    {
        ArgumentNullException.ThrowIfNull(window);
        var screen = Screen.FromControl(window).WorkingArea;
        window.StartPosition = FormStartPosition.Manual;
        window.Location = new Point(
            screen.X + ((screen.Width - window.Width) / 2),
            screen.Y + ((screen.Height - window.Height) / 2));
    }

    /// <summary>
    /// Positions a window relative to a <see cref="SwingConstants"/> position on the screen (Java
    /// <c>AEnv.positionScreen</c>).
    /// </summary>
    /// <param name="window">the window.</param>
    /// <param name="position">one of the <see cref="SwingConstants"/> compass positions.</param>
    public static void PositionScreen(Form window, int position)
    {
        ArgumentNullException.ThrowIfNull(window);

        //	Java: window.pack() — a form has no pack (see the type remarks).
        var screen = Screen.FromControl(window).WorkingArea;
        var size = window.Size;
        if (size.Height > screen.Height)
        {
            size.Height = screen.Height;
        }

        if (size.Width > screen.Width)
        {
            size.Width = screen.Width;
        }

        window.Size = size;

        //	Center.
        var x = screen.X + ((screen.Width - size.Width) / 2);
        var y = screen.Y + ((screen.Height - size.Height) / 2);
        switch (position)
        {
            case SwingConstants.NORTH_WEST:
                x = screen.X;
                y = screen.Y;
                break;
            case SwingConstants.NORTH:
                y = screen.Y;
                break;
            case SwingConstants.NORTH_EAST:
                x = screen.Right - size.Width;
                y = screen.Y;
                break;
            case SwingConstants.WEST:
                x = screen.X;
                break;
            case SwingConstants.EAST:
                x = screen.Right - size.Width;
                break;
            case SwingConstants.SOUTH:
                y = screen.Bottom - size.Height;
                break;
            case SwingConstants.SOUTH_WEST:
                x = screen.X;
                y = screen.Bottom - size.Height;
                break;
            case SwingConstants.SOUTH_EAST:
                x = screen.Right - size.Width;
                y = screen.Bottom - size.Height;
                break;
            case SwingConstants.CENTER:
            default:
                break;
        }

        window.StartPosition = FormStartPosition.Manual;
        window.Location = new Point(x, y);
    }

    /// <summary>Shows a window at a screen position (Java <c>AEnv.showScreen</c>).</summary>
    /// <param name="window">the window.</param>
    /// <param name="position">one of the <see cref="SwingConstants"/> compass positions.</param>
    public static void ShowScreen(Form window, int position)
    {
        PositionScreen(window, position);
        ShowWindow(window);
    }

    /// <summary>Shows a window centered over its parent (Java <c>AEnv.showCenterWindow</c>).</summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the window to show.</param>
    public static void ShowCenterWindow(Form? parent, Form window)
    {
        PositionCenterWindow(parent, window);
        ShowWindow(window);
    }

    /// <summary>
    /// Returns the ported frame that contains <paramref name="container"/>, or <see langword="null"/> (Java
    /// <c>Env.getFrame(Container)</c>).
    /// </summary>
    /// <remarks>
    /// Java walks <c>Container.getParent()</c> until it finds a <c>JFrame</c> and returns it (a plain <c>JDialog</c> yields
    /// <see langword="null"/>). The port walks <see cref="Control.Parent"/> until it finds the port's <c>JFrame</c>, the
    /// <see cref="CFrame"/>; a dialog-hosted form therefore yields <see langword="null"/> exactly as in Java.
    /// </remarks>
    /// <param name="container">the control whose enclosing frame is wanted, or <see langword="null"/>.</param>
    /// <returns>the enclosing <see cref="CFrame"/>, or <see langword="null"/>.</returns>
    public static CFrame? GetFrame(Control? container)
    {
        var element = container;
        while (element is not null)
        {
            if (element is CFrame frame)
            {
                return frame;
            }

            element = element.Parent;
        }

        return null;
    }

    /// <summary>
    /// Positions a window in the center of its parent, clamped to the screen (Java
    /// <c>AEnv.positionCenterWindow</c>).
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the window to position.</param>
    public static void PositionCenterWindow(Form? parent, Form window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (parent is null || parent.IsDisposed)
        {
            PositionCenterScreen(window);
            return;
        }

        //	Java: window.pack() — a form has no pack (see the type remarks).
        var screen = Screen.FromControl(window).WorkingArea;

        //	Fit on screen.
        var size = window.Size;
        if (size.Height > screen.Height)
        {
            size.Height = screen.Height;
        }

        if (size.Width > screen.Width)
        {
            size.Width = screen.Width;
        }

        window.Size = size;

        //	Center in parent.
        var parentBounds = parent.Bounds;
        //	Parent is in the upper left corner.
        if (parentBounds.X == parentBounds.Y && parentBounds.X == 0)
        {
            PositionCenterScreen(window);
            return;
        }

        //	Find the middle.
        var x = parentBounds.X + ((parentBounds.Width - size.Width) / 2);
        if (x < 0)
        {
            x = 0;
        }

        var y = parentBounds.Y + ((parentBounds.Height - size.Height) / 2);
        if (y < 0)
        {
            y = 0;
        }

        //	Is it on screen? (The port keeps the absolute screen coordinates so the clamp also works on a second monitor,
        //	which the Java code got from the window's GraphicsConfiguration.)
        if (x + size.Width > screen.Right)
        {
            x = screen.Right - size.Width;
        }

        if (x < screen.Left)
        {
            x = screen.Left;
        }

        if (y + size.Height > screen.Bottom)
        {
            y = screen.Bottom - size.Height;
        }

        if (y < screen.Top)
        {
            y = screen.Top;
        }

        window.StartPosition = FormStartPosition.Manual;
        window.Location = new Point(x, y);
    }

    /// <summary>Shows a window maximized (Java <c>AEnv.showMaximized</c>).</summary>
    /// <param name="window">the window.</param>
    public static void ShowMaximized(Form window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.WindowState = FormWindowState.Maximized;
        ShowWindow(window);
    }

    /// <summary>Registers an opened dictionary window (Java <c>addToWindowManager(CFrame)</c> for an <c>AWindow</c>).</summary>
    /// <param name="window">the window.</param>
    /// <remarks>
    /// Java's <c>AWindow</c> is a <c>CFrame</c>, so it was registered with the window manager. The port's
    /// <see cref="AWindow"/> is a plain <see cref="Form"/> and the ported shell shows windows as document tabs
    /// (<see cref="AMenu.OpenWindowTab"/>), which is where they are tracked; this overload only records the window (see the
    /// type remarks).
    /// </remarks>
    public static void AddToWindowManager(AWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        Log.Fine(window.Name);
    }

    /// <summary>Registers an opened frame (Java <c>AEnv.addToWindowManager(CFrame)</c>).</summary>
    /// <param name="frame">the frame.</param>
    public static void AddToWindowManager(CFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        //	Java adds unconditionally (AEnv.addToWindowManager(CFrame): getWindowManager().add(frame)).
        s_windowManager.Add(frame);
    }

    /// <summary>Registers the frame of a form host (Java <c>AEnv.addToWindowManager(FormFrame)</c>).</summary>
    /// <param name="frame">the form host.</param>
    public static void AddToWindowManager(FormFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (frame.IsDialog())
        {
            return;	//	Add to window manager
        }

        if (frame.GetCFrame() is { } cframe)
        {
            AddToWindowManager(cframe);
        }
    }

    /// <summary>
    /// Finds an open dictionary window by id — the port's replacement for <c>WindowManager.find(AD_Window_ID)</c>, which
    /// cannot see an <see cref="AWindow"/> (see the type remarks).
    /// </summary>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <returns>the window, or <see langword="null"/>.</returns>
    public static AWindow? FindWindow(int AD_Window_ID)
    {
        foreach (Form form in Application.OpenForms)
        {
            if (form is AWindow window && window.GetAD_Window_ID() == AD_Window_ID)
            {
                return window;
            }
        }

        return null;
    }

    /// <summary>
    /// Hides a window instead of closing it, keeping up to ten for reuse (Java <c>AEnv.hideWindow</c>).
    /// </summary>
    /// <param name="window">the window being closed.</param>
    /// <returns><see langword="true"/> when the window was hidden and must not be disposed.</returns>
    public static bool HideWindow(AWindow window)
    {
        if (!Ini.IsCacheWindow() || s_closingWindows)
        {
            return false;
        }

        foreach (var hidden in s_hiddenWindows)
        {
            if (hidden.GetAD_Window_ID() == window.GetAD_Window_ID())
            {
                return false;	//	already there
            }
        }

        if (window.GetAD_Window_ID() == 0)
        {
            return false;	//	workbench
        }

        s_hiddenWindows.Add(window);
        window.Visible = false;
        Log.Info(window.ToString());
        if (s_hiddenWindows.Count > 10)
        {
            var toClose = s_hiddenWindows[0];	//	sort of lru
            s_hiddenWindows.RemoveAt(0);
            try
            {
                s_closingWindows = true;
                toClose.Dispose();
            }
            finally
            {
                s_closingWindows = false;
            }
        }

        return true;
    }

    /// <summary>Re-shows a hidden window (Java <c>AEnv.showWindow(int AD_Window_ID)</c>).</summary>
    /// <param name="AD_Window_ID">window id.</param>
    /// <returns>the window, or <see langword="null"/> when it was not hidden.</returns>
    public static AWindow? ShowWindow(int AD_Window_ID)
    {
        for (var i = 0; i < s_hiddenWindows.Count; i++)
        {
            var hidden = s_hiddenWindows[i];
            if (hidden.GetAD_Window_ID() == AD_Window_ID)
            {
                s_hiddenWindows.RemoveAt(i);
                Log.Info(hidden.ToString());
                hidden.Visible = true;
                if (hidden.WindowState == FormWindowState.Minimized)
                {
                    hidden.WindowState = FormWindowState.Normal;
                }

                hidden.Activate();
                return hidden;
            }
        }

        return null;
    }

    /// <summary>Closes every hidden window and every registered frame (Java <c>AEnv.closeWindows</c>).</summary>
    internal static void CloseWindows()
    {
        s_closingWindows = true;
        try
        {
            foreach (var hidden in s_hiddenWindows.ToArray())
            {
                hidden.Dispose();
            }

            s_hiddenWindows.Clear();
            //	Java closes these from AMenu.dispose (its WindowManager); the port owns the manager here, so the two Java
            //	close paths are joined in this method.
            s_windowManager.Close();
        }
        finally
        {
            s_closingWindows = false;
        }
    }

    /// <summary>Zooms to a record of a table (Java <c>AEnv.zoom(int AD_Table_ID, int Record_ID)</c>).</summary>
    /// <param name="AD_Table_ID">the table id.</param>
    /// <param name="Record_ID">the record id.</param>
    public static void Zoom(int AD_Table_ID, int Record_ID)
    {
        string? tableName = null;
        var AD_Window_ID = 0;
        var PO_Window_ID = 0;
        const string Sql = "SELECT TableName, AD_Window_ID, PO_Window_ID FROM AD_Table WHERE AD_Table_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { AD_Table_ID }, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                tableName = JdbcRead.GetString(reader, 0);
                AD_Window_ID = JdbcRead.GetInt(reader, 1);
                PO_Window_ID = JdbcRead.GetInt(reader, 2);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        //	Nothing to Zoom to.
        if (tableName is null || AD_Window_ID == 0)
        {
            return;
        }

        //	PO Zoom?
        var isSOTrx = true;
        if (PO_Window_ID != 0)
        {
            var whereClause = tableName + "_ID=" + Record_ID;
            isSOTrx = IsSOTrx(tableName, whereClause);
            if (!isSOTrx)
            {
                AD_Window_ID = PO_Window_ID;
            }
        }

        Log.Config(tableName + " - Record_ID=" + Record_ID + " (IsSOTrx=" + isSOTrx + ")");
        var frame = new AWindow();
        if (!frame.InitWindow(AD_Window_ID, MQuery.GetEqualQuery(tableName + "_ID", Record_ID)))
        {
            frame.Dispose();
            return;
        }

        AddToWindowManager(frame);
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            ShowMaximized(frame);
        }
        else
        {
            ShowCenterScreen(frame);
        }
    }

    /// <summary>Zooms to the record of a query (Java <c>AEnv.zoom(MQuery)</c>).</summary>
    /// <param name="query">the query carrying the table and the restrictions.</param>
    public static void Zoom(MQuery? query)
    {
        if (query is null || string.IsNullOrEmpty(query.GetTableName()))
        {
            return;
        }

        var tableName = query.GetTableName()!;
        var AD_Window_ID = 0;
        var PO_Window_ID = 0;
        const string Sql = "SELECT AD_Window_ID, PO_Window_ID FROM AD_Table WHERE TableName=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { tableName }, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                AD_Window_ID = JdbcRead.GetInt(reader, 0);
                PO_Window_ID = JdbcRead.GetInt(reader, 1);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        //	Nothing to Zoom to.
        if (AD_Window_ID == 0)
        {
            return;
        }

        //	PO Zoom?
        var isSOTrx = true;
        if (PO_Window_ID != 0)
        {
            isSOTrx = IsSOTrx(tableName, query.GetWhereClause(false));
            if (!isSOTrx)
            {
                AD_Window_ID = PO_Window_ID;
            }
        }

        Log.Config(query + " (IsSOTrx=" + isSOTrx + ")");
        var frame = new AWindow();
        if (!frame.InitWindow(AD_Window_ID, query))
        {
            frame.Dispose();
            return;
        }

        AddToWindowManager(frame);
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            ShowMaximized(frame);
        }
        else
        {
            ShowCenterScreen(frame);
        }
    }

    /// <summary>Zooms to a window/query from a control (Java <c>AEnv.zoom(Component, int, MQuery)</c>).</summary>
    /// <param name="invoker">the control that raised the zoom (the Java graphics configuration has no counterpart).</param>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <param name="query">the query.</param>
    public static void Zoom(Control? invoker, int AD_Window_ID, MQuery? query)
    {
        _ = invoker;
        if (query is null || string.IsNullOrEmpty(query.GetTableName()))
        {
            return;
        }

        var frame = new AWindow();
        if (!frame.InitWindow(AD_Window_ID, query))
        {
            frame.Dispose();
            return;
        }

        AddToWindowManager(frame);
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            ShowMaximized(frame);
        }
        else
        {
            ShowCenterScreen(frame);
        }
    }

    /// <summary>Creates a button for an action icon (Java <c>AEnv.getButton</c>).</summary>
    /// <param name="iconName">the icon/action name (also the message key of the tooltip).</param>
    /// <returns>the button.</returns>
    public static CButton GetButton(string iconName)
    {
        var button = new CButton(GetButtonIcon(iconName))
        {
            //	Java: button.setMargin(new Insets(0, 0, 0, 0)). A WinForms button has no margin; the padding is the
            //	equivalent the ported callers use.
            Padding = Padding.Empty,
        };

        s_buttonToolTip ??= new ToolTip();
        s_buttonToolTip.SetToolTip(button, Msg.GetMsg(Env.GetCtx(), iconName));
        return button;
    }

    /// <summary>Opens the record of a table by <c>AD_Table_ID</c> in its window (Java <c>AEnv.startWorkflowProcess</c>).</summary>
    /// <param name="AD_Table_ID">optional table id.</param>
    /// <param name="Record_ID">optional record id.</param>
    public static void StartWorkflowProcess(int AD_Table_ID, int Record_ID)
    {
        if (s_workflow_Window_ID == 0)
        {
            return;
        }

        MQuery? query = null;
        if (AD_Table_ID != 0 && Record_ID != 0)
        {
            query = new MQuery("AD_WF_Process");
            query.AddRestriction("AD_Table_ID", MQuery.EQUAL, AD_Table_ID);
            query.AddRestriction("Record_ID", MQuery.EQUAL, Record_ID);
        }

        var frame = new AWindow();
        if (!frame.InitWindow(s_workflow_Window_ID, query))
        {
            frame.Dispose();
            return;
        }

        AddToWindowManager(frame);
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            ShowMaximized(frame);
        }
        else
        {
            ShowCenterScreen(frame);
        }
    }

    /// <summary>Resets the cache of a table/record on the application server (Java <c>AEnv.cacheReset</c>).</summary>
    /// <param name="tableName">the table name.</param>
    /// <param name="Record_ID">the record id.</param>
    public static void CacheReset(string tableName, int Record_ID)
    {
        Log.Config("TableName=" + tableName + ", Record_ID=" + Record_ID);

        //	Try to get from server when enabled.
        if (!IsServerActive())
        {
            return;
        }

        Log.Config("trying server");
        try
        {
            var server = CConnection.Get().GetServer();
            if (server is not null)
            {
                _ = server.CacheReset(tableName, Record_ID);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "ex", e);
            s_server = null;
        }
    }

    /// <summary>Posts a document immediately (Java <c>AEnv.postImmediate</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="AD_Client_ID">the client id of the document.</param>
    /// <param name="AD_Table_ID">the table id of the document.</param>
    /// <param name="Record_ID">the record id of the document.</param>
    /// <param name="force">whether to force the posting.</param>
    /// <returns><see langword="null"/> on success, otherwise the error.</returns>
    public static string? PostImmediate(int windowNo, int AD_Client_ID, int AD_Table_ID, int Record_ID, bool force)
    {
        Log.Config("Window=" + windowNo
            + ", AD_Table_ID=" + AD_Table_ID + "/" + Record_ID
            + ", Force=" + force);

        //	Java: DocumentEngine.postImmediate(Env.getCtx(), AD_Client_ID, AD_Table_ID, Record_ID, force, null).
        return DocumentEngine.PostImmediate(Env.GetCtx(), AD_Client_ID, AD_Table_ID, Record_ID, force, null);
    }

    /// <summary>
    /// Updates every window after a look-and-feel change (Java <c>AEnv.updateUI</c>).
    /// </summary>
    public static void UpdateUI()
    {
        var updated = UpdateBaseUI();
        foreach (var frame in s_windowManager.GetWindows())
        {
            if (!updated.Add(frame))
            {
                continue;
            }

            ApplyTheme(frame);
            frame.PerformLayout();
            frame.Invalidate(true);
            frame.Refresh();
        }
    }

    /// <summary>
    /// Applies the theme to every open window (Java <c>AEnv.updateBaseUI</c>, which walked <c>Env.getContainers()</c>).
    /// </summary>
    /// <returns>the forms that were updated.</returns>
    public static HashSet<Form> UpdateBaseUI()
    {
        var updated = new HashSet<Form>();

        //	Java: for (Container c : Env.getContainers()) — the port's registry of windows is Application.OpenForms.
        foreach (Form window in Application.OpenForms)
        {
            UpdateWindow(window, updated);
        }

        foreach (var hidden in s_hiddenWindows)
        {
            UpdateWindow(hidden, updated);
        }

        return updated;
    }

    /// <summary>Applies the theme to one window and records it (the body of Java's update loop).</summary>
    /// <param name="window">the window.</param>
    /// <param name="updated">the set of already updated windows.</param>
    private static void UpdateWindow(Form window, HashSet<Form> updated)
    {
        if (window is null || !updated.Add(window))
        {
            return;
        }

        ApplyTheme(window);
        window.PerformLayout();
        window.Invalidate(true);
        window.Refresh();
    }

    /// <summary>Exits the application (Java <c>AEnv.exit(int status)</c>).</summary>
    /// <param name="status">exit status.</param>
    public static void Exit(int status)
    {
        IsExit = true;
        CloseWindows();
        //	Java: System.exit(status) — the process ends immediately. Application.Exit() only posts a quit request, so the caller
        //	(AMenu's constructor, InitSystem's build check) kept running on disposed windows and threw ObjectDisposedException.
        CLogger.GetCLogger(typeof(AEnv)).Info("AEnv.Exit(" + status + ")");
        CLogFile.Get(false, null, true)?.Close();
        Environment.Exit(status);
    }

    /// <summary>Logs out and restarts the login (Java <c>AEnv.logout</c>).</summary>
    public static void Logout()
    {
        IsExit = true;
        CloseWindows();
        Application.Restart();
    }

    /// <summary>
    /// Applies the application theme to a control tree: window background, control font and text colour from
    /// <see cref="Compiere.Plaf.CompiereTheme"/>. Only standard WinForms properties are set — the controls keep their
    /// default rendering (Java got the same effect through the Swing look-and-feel).
    /// </summary>
    /// <param name="control">root control.</param>
    public static void ApplyTheme(Control? control)
    {
        if (control is null)
        {
            return;
        }

        var theme = Compiere.Plaf.CompiereTheme.GetTheme();
        control.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Field();
        control.BackColor = theme.GetSecondary3();
        control.ForeColor = theme.GetBlack();

        foreach (Control child in control.Controls)
        {
            //	Menu/tool/status strips and the tab strip are WinForms chrome that Swing painted with the theme: let the
            //	UIManager defaults (theme colours + the theme-driven ToolStrip renderer) style them.
            if (child is ToolStrip or TabControl)
            {
                Compiere.Swing.UIManager.ApplyControlDefaults(child);
                continue;
            }

            if (child is TextBox or ComboBox or DateTimePicker or CheckBox or DataGridView or TreeView or TabControl)
            {
                child.BackColor = theme.GetWhite();
                child.ForeColor = theme.GetBlack();
                continue;
            }

            ApplyTheme(child);
        }
    }

    /// <summary>
    /// Whether an application server is active (Java <c>AEnv.isServerActive</c>): asks
    /// <see cref="CConnection.IsAppsServerOK(bool)"/> and retries twice, as Java does.
    /// </summary>
    /// <returns><see langword="true"/> when the application server answers.</returns>
    public static bool IsServerActive()
    {
        var contactAgain = s_server is null && s_serverTries == 0;
        var ok = CConnection.Get().IsAppsServerOK(contactAgain);
        if (ok)
        {
            s_serverTries = 0;
            return true;
        }

        if (s_serverTries > 1)	//	try twice
        {
            return false;
        }

        //	Try to connect. Java: CLogMgt.enable(false) — the ported CLogMgt has no enable, so the level is saved/restored.
        var level = CLogMgt.GetLevel();
        try
        {
            CLogMgt.SetLevel(LogLevel.Off);
            s_serverTries++;
            Log.Config("try #" + s_serverTries);
            ok = CConnection.Get().IsAppsServerOK(true);
            if (ok)
            {
                s_serverTries = 0;
            }
        }
        catch (Exception)
        {
            ok = false;
            s_server = null;
        }
        finally
        {
            CLogMgt.SetLevel(level);
        }

        return ok;
    }

    /// <summary>The application-server version, or <see langword="null"/> (Java <c>AEnv.getServerVersion</c>).</summary>
    /// <returns>the version.</returns>
    public static string? GetServerVersion() => CConnection.Get().GetServerVersion();

    /// <summary>Sleeps for a number of seconds (Java <c>AEnv.sleep</c>).</summary>
    /// <param name="sec">the seconds.</param>
    public static void Sleep(int sec)
    {
        Log.Info("Start - Seconds=" + sec);
        try
        {
            Thread.Sleep(sec * 1000);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, "", e);
        }

        Log.Info("End");
    }

    /// <summary>
    /// Whether a row is a sales transaction (Java <c>DB.isSOTrx(tableName, whereClause)</c>, which is not part of the ported
    /// <see cref="DB"/>; see the type remarks).
    /// </summary>
    /// <param name="tableName">the table name.</param>
    /// <param name="whereClause">the where clause identifying the row.</param>
    /// <returns><see langword="true"/> when the row's <c>IsSOTrx</c> is <c>Y</c> (or unknown).</returns>
    private static bool IsSOTrx(string tableName, string whereClause)
    {
        try
        {
            var value = DB.GetSQLValueStringEx(null, "SELECT IsSOTrx FROM " + tableName + " WHERE " + whereClause);
            return value is null || value == "Y";
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "isSOTrx - " + tableName, e);
            return true;
        }
    }

    /// <summary>Maps a Java button icon name to the port's Font Awesome glyph (see the type remarks).</summary>
    /// <param name="iconName">the Java icon name, without the size suffix.</param>
    /// <returns>the glyph image, or <see langword="null"/> when the icon has no glyph (as a missing Java image).</returns>
    private static Image? GetButtonIcon(string iconName)
    {
        var glyph = iconName switch
        {
            "Save" => AIcon.Save,
            "Delete" => AIcon.Delete,
            "New" => AIcon.New,
            "Previous" => AIcon.Previous,
            "Next" => AIcon.Next,
            //	Java's Zoom16.gif is the Query glyph in the ported classes (see VButton).
            "Zoom" => AIcon.Query,
            "Query" => AIcon.Query,
            "Refresh" or "Reset" => AIcon.Refresh,
            "Ignore" or "Cancel" => AIcon.Cancel,
            "Export" => '\uf56e',	//	fa-file-export (see the ported Attachment)
            "Import" => '\uf56f',	//	fa-file-import (see the ported Attachment)
            "PrintScreen" or "Print" => AIcon.Camera,
            "EMailSupport" or "Mail" => AIcon.Mail,
            "Help" => AIcon.Help,
            _ => '\0',
        };

        return glyph == '\0' ? null : AIcon.GetIcon(glyph, 16);
    }
}
