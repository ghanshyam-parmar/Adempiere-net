namespace org.zkoss.zk.ui.util;

/// <summary>
/// Minimal substitute for the ZK client-side effect helper <c>org.zkoss.zk.ui.util.Clients</c> used by the ported
/// zkwebui classes (<c>showBusy(message, busy)</c>). The ZK browser effect is not ported: the calls are recorded so the
/// caller (or a test) can observe the requested busy state; the UI layer performs the actual overlay.
/// </summary>
public static class Clients
{
    /// <summary>The last busy message passed to <see cref="showBusy"/> (may be null).</summary>
    public static string? LastBusyMessage { get; private set; }

    /// <summary>The last busy flag passed to <see cref="showBusy"/>.</summary>
    public static bool LastBusy { get; private set; }

    /// <summary>The number of <see cref="showBusy"/> calls.</summary>
    public static int ShowBusyCount { get; private set; }

    /// <summary>Java <c>Clients.showBusy(String message, boolean busy)</c>.</summary>
    public static void showBusy(string? message, bool busy)
    {
        LastBusyMessage = message;
        LastBusy = busy;
        ShowBusyCount++;
    }

    /// <summary>The last response key passed to <see cref="response"/> (Java <c>Clients.response(String, Object)</c>).
    /// </summary>
    public static string? LastResponseKey { get; private set; }

    /// <summary>The last response value passed to <see cref="response"/> (e.g. an <c>AuScript</c>/<c>AuFocus</c>).</summary>
    public static object? LastResponse { get; private set; }

    /// <summary>All recorded <c>response(key, value)</c> calls in order (port-only).</summary>
    public static List<(string? Key, object? Value)> Responses { get; } = [];

    /// <summary>Java <c>Clients.response(String key, Object value)</c>: records the client response request (the ZK
    /// client dispatch is not ported).</summary>
    public static void response(string? key, object? value)
    {
        LastResponseKey = key;
        LastResponse = value;
        Responses.Add((key, value));
    }

    /// <summary>Java <c>Clients.response(Object value)</c> (single-argument overload): records a response without an
    /// explicit key.</summary>
    public static void response(object? value) => response(null, value);

    /// <summary>Java <c>Clients.confirmClose(String message)</c>: records the request (the ZK close-confirmation dialog
    /// is not ported).</summary>
    public static void confirmClose(string? message) => LastConfirmClose = message;

    /// <summary>The last message passed to <see cref="confirmClose"/>.</summary>
    public static string? LastConfirmClose { get; private set; }
}
