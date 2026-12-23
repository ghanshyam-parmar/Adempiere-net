using Compiere.Apps.Forms;
using Compiere.Swing;

namespace Compiere.Apps;

/// <summary>
/// Keeps the list of open client windows, closes them (all or all but one), finds a window by <c>AD_Window_ID</c> /
/// <c>AD_Form_ID</c> and forgets a window when it is closed. Port of <c>org.compiere.apps.WindowManager</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Window</c>/<c>CFrame</c> → the ported <see cref="CFrame"/> (a <see cref="Form"/>).</item>
/// <item>The Java helper class <c>WindowEventListener</c> (a <c>ComponentListener</c> + <c>WindowListener</c>) becomes the
/// private methods <see cref="OnFormClosed"/> and <see cref="OnVisibleChanged"/> of this class, wired to the form's
/// <see cref="Form.FormClosed"/> and <see cref="Control.VisibleChanged"/> events: WinForms has no component listener, and the
/// Java <c>windowClosed</c> / <c>componentHidden</c> pair is exactly "the form closed" / "the form was hidden". The Java
/// listener also removes itself from the window before notifying the manager; the port unsubscribes in the handlers.</item>
/// <item><c>windows.toArray(new CFrame[0])</c> → <see cref="List{T}.ToArray"/> (over the ported
/// <see cref="CFrame"/> entries, see the <c>AWindow</c> note below).</item>
/// <item><b>The two window roots are not one hierarchy in the port.</b> Java's <c>AWindow</c> extends
/// <c>FormFrame</c>, which extends <c>CFrame</c>, so <c>w instanceof AWindow</c> over a <c>List&lt;CFrame&gt;</c> is a legal
/// test. The port's <see cref="AWindow"/> derives from <see cref="Form"/> directly and the ported <see cref="FormFrame"/> is a
/// plain class, so the managed list is typed <see cref="Form"/>: that keeps every managed frame (the Java list held
/// <c>CFrame</c>s) and lets <see cref="Find"/> keep the Java <c>instanceof AWindow</c> test verbatim.
/// <see cref="GetWindows"/> still returns <see cref="CFrame"/>[] — the type <see cref="WindowMenu"/> consumes — with
/// <see cref="Enumerable.OfType{TResult}"/>. Reported gap: give <see cref="AWindow"/> a <see cref="CFrame"/> (or
/// <c>FormFrame</c>) base and the list becomes <c>List&lt;CFrame&gt;</c> again.</item>
/// <item><c>window.dispose()</c> → <see cref="Form.Dispose()"/>.</item>
/// <item><c>findForm</c>: <c>new FormFrame(w)</c> → the ported <see cref="FormFrame(CFrame)"/> constructor.</item>
/// <item><c>findBrowse</c>: the Java body contains only commented-out code and returns <see langword="null"/>, so the port
/// has the same body — there is no <c>VBrowser</c> dependency (and <c>VBrowser</c> is not ported).</item>
/// </list>
/// <para>All Java members are ported: the constructor, <c>windows</c>, <c>eventListener</c> (as the event-handler methods),
/// <c>add</c>, <c>close</c>, <c>closeOthers</c>, <c>remove</c>, <c>getWindows</c>, <c>getWindowCount</c>, <c>find</c>,
/// <c>findForm</c> and <c>findBrowse</c>.</para>
/// </remarks>
public class WindowManager
{
    /// <summary>The managed windows (Java <c>windows</c>; typed <see cref="Form"/> because the port's
    /// <see cref="AWindow"/> is not a <see cref="CFrame"/>, see the type remarks).</summary>
    private List<Form> m_windows = [];

    /// <summary>Creates a window manager (Java <c>WindowManager()</c>).</summary>
    public WindowManager()
    {
    }

    /// <summary>Adds a window (Java <c>add</c>).</summary>
    /// <param name="window">the window.</param>
    public void Add(CFrame window)
    {
        m_windows.Add(window);
        window.FormClosed += OnFormClosed;
        window.VisibleChanged += OnVisibleChanged;
    }

    /// <summary>Closes all managed windows (Java <c>close</c>).</summary>
    public void Close()
    {
        foreach (var window in m_windows)
        {
            Unsubscribe(window);
            window.Dispose();
        }

        m_windows = [];
    }

    /// <summary>Closes all managed windows except one (Java <c>closeOthers</c>).</summary>
    /// <param name="window">the window to keep.</param>
    public void CloseOthers(CFrame window)
    {
        foreach (var managed in m_windows)
        {
            Unsubscribe(managed);
            if (!managed.Equals(window))
            {
                managed.Dispose();
            }
        }

        m_windows = [];
        Add(window);
    }

    /// <summary>Removes a window (Java <c>remove</c>).</summary>
    /// <param name="window">the window.</param>
    public void Remove(CFrame window)
    {
        if (m_windows.Remove(window))
        {
            Unsubscribe(window);
        }
    }

    /// <summary>The managed windows (Java <c>getWindows</c>).</summary>
    /// <returns>the array of windows.</returns>
    /// <remarks>The Java list held <see cref="CFrame"/>s; the port's list also accepts a ported <see cref="AWindow"/> (a
    /// <see cref="Form"/>), so only the <see cref="CFrame"/> entries are returned — the type the Java signature declares.</remarks>
    public CFrame[] GetWindows() => m_windows.OfType<CFrame>().ToArray();

    /// <summary>The number of managed windows (Java <c>getWindowCount</c>).</summary>
    /// <returns>the count.</returns>
    public int GetWindowCount() => m_windows.Count;

    /// <summary>Finds a dictionary window by id (Java <c>find</c>).</summary>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <returns>the window, or <see langword="null"/>.</returns>
    public AWindow? Find(int AD_Window_ID)
    {
        foreach (var window in m_windows)
        {
            if (window is AWindow aWindow && aWindow.GetAD_Window_ID() == AD_Window_ID)
            {
                return aWindow;
            }
        }

        return null;
    }

    /// <summary>Finds a form window by form id (Java <c>findForm</c>; Yamel Senih FR [ 114 ]).</summary>
    /// <param name="AD_FORM_ID">the form id.</param>
    /// <returns>the form frame, or <see langword="null"/>.</returns>
    public FormFrame? FindForm(int AD_FORM_ID)
    {
        foreach (var window in m_windows)
        {
            if (window is CFrame frame && frame.GetAD_Form_ID() == AD_FORM_ID)
            {
                return new FormFrame(frame);
            }
        }

        return null;
    }

    /// <summary>Finds a smart-browser window (Java <c>findBrowse</c>; the Java body is empty and returns <c>null</c>).</summary>
    /// <param name="AD_Browse_ID">the browse id.</param>
    /// <returns>always <see langword="null"/>.</returns>
    public object? FindBrowse(int AD_Browse_ID)
    {
        _ = AD_Browse_ID;
        return null;
    }

    /// <summary>Removes the event subscriptions of a window (Java listener removal).</summary>
    /// <param name="window">the window.</param>
    private void Unsubscribe(Form window)
    {
        window.FormClosed -= OnFormClosed;
        window.VisibleChanged -= OnVisibleChanged;
    }

    /// <summary>Handles a closed window (Java <c>windowClosed</c>).</summary>
    /// <param name="sender">the window.</param>
    /// <param name="e">the event arguments.</param>
    private void OnFormClosed(object? sender, FormClosedEventArgs e)
    {
        if (sender is CFrame window)
        {
            Unsubscribe(window);
            Remove(window);
        }
    }

    /// <summary>Handles a hidden window (Java <c>componentHidden</c>).</summary>
    /// <param name="sender">the window.</param>
    /// <param name="e">the event arguments.</param>
    private void OnVisibleChanged(object? sender, EventArgs e)
    {
        if (sender is CFrame window && !window.Visible)
        {
            Unsubscribe(window);
            Remove(window);
        }
    }
}
