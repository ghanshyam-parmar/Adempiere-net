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
}
