namespace Compiere.Apps;

/// <summary>
/// Convenience adapter that tunnels window events: it installs itself on a form and forwards the close event to a
/// <see cref="WindowStateListenerHandler"/>, so a single handler receives the event a plain state listener would not.
/// Port of <c>org.compiere.apps.AWindowListener</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>java.awt.event.WindowAdapter</c>, registers itself with <c>win.addWindowListener(this)</c> and
/// forwards <c>windowClosed</c> to the <c>WindowStateListener</c>. Only <c>WINDOW_CLOSED</c> is implemented there, so only
/// that event is forwarded here; the other <c>WindowAdapter</c> callbacks are no-ops in Java and are therefore not
/// declared.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Window</c> → <see cref="Form"/>; the registration <c>win.addWindowListener(this)</c> →
/// <see cref="Form.FormClosed"/>.</item>
/// <item><c>WindowStateListener.windowStateChanged(WindowEvent)</c> → <see cref="WindowStateListenerHandler"/>, called
/// with the form and the <see cref="FormClosedEventArgs"/>. WinForms has no <c>WindowEvent</c> type (the closed event is a
/// <see cref="FormClosedEventArgs"/>), so the event object is passed as-is instead of being re-wrapped.</item>
/// <item><see cref="WindowClosed"/> is public as in Java. The Java class has no <c>dispose</c>; the subscription ends with
/// the form, so none is invented.</item>
/// </list>
/// </remarks>
public sealed class AWindowListener
{
    /// <summary>
    /// Receives the forwarded window event (Java <c>WindowStateListener.windowStateChanged</c>).
    /// </summary>
    /// <param name="window">the form that raised the event.</param>
    /// <param name="e">the close arguments.</param>
    public delegate void WindowStateListenerHandler(Form window, FormClosedEventArgs e);

    /// <summary>The form being monitored (Java <c>m_window</c>).</summary>
    private readonly Form m_window;

    /// <summary>The forwarding listener (Java <c>m_listener</c>).</summary>
    private readonly WindowStateListenerHandler m_listener;

    /// <summary>
    /// Creates the adapter, registers it on the form and forwards its close event to the listener
    /// (Java <c>AWindowListener(Window, WindowStateListener)</c>).
    /// </summary>
    /// <param name="win">the form to monitor.</param>
    /// <param name="listener">the listener receiving the forwarded event.</param>
    public AWindowListener(Form win, WindowStateListenerHandler listener)
    {
        ArgumentNullException.ThrowIfNull(win);
        ArgumentNullException.ThrowIfNull(listener);

        m_window = win;
        m_listener = listener;

        //	Java: win.addWindowListener(this).
        win.FormClosed += OnFormClosed;
    }

    /// <summary>
    /// Invoked when the form has been closed and forwarded to the listener (Java <c>windowClosed</c>).
    /// </summary>
    /// <param name="e">the event to be forwarded.</param>
    public void WindowClosed(FormClosedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        m_listener(m_window, e);
    }

    /// <summary>The <see cref="Form.FormClosed"/> handler that forwards the event (Java's registration callback).</summary>
    /// <param name="sender">the form.</param>
    /// <param name="e">the close arguments.</param>
    private void OnFormClosed(object? sender, FormClosedEventArgs e)
    {
        _ = sender;
        WindowClosed(e);
    }
}
