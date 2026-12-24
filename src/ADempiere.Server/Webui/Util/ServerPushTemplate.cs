namespace Adempiere.Server.Webui.Util;

/// <summary>
/// Port of <c>org.adempiere.webui.util.ServerPushTemplate</c> (75 J): runs an <see cref="IServerPushCallback"/> on the ZK desktop from a
/// server-push worker thread (Java <c>Executions.activate(desktop, 10 min)</c> ... <c>deactivate</c>).
/// </summary>
/// <remarks>
/// ZK's <c>Desktop</c>/<c>Executions.activate</c> does not exist in Blazor Server: a Blazor circuit dispatches work to its renderer with
/// <see cref="Microsoft.AspNetCore.Components.ComponentBase.InvokeAsync(Action)"/> on the circuit's SynchronizationContext. The port keeps
/// the Java shape (desktop handle, <see cref="Execute"/>) and an optional dispatcher the caller supplies; without a dispatcher the callback
/// runs on the calling thread (the caller must be on the circuit context).
/// </remarks>
public class ServerPushTemplate
{
    private readonly object? desktop;

    /// <summary>Optional dispatcher (Blazor: <c>InvokeAsync</c> on the owning component).</summary>
    private readonly Action<Action>? dispatcher;

    /// <summary>Creates the template for a desktop (Java <c>ServerPushTemplate(Desktop)</c>).</summary>
    public ServerPushTemplate(object? desktop)
    {
        this.desktop = desktop;
    }

    /// <summary>Creates the template with a dispatcher to the UI context.</summary>
    public ServerPushTemplate(object? desktop, Action<Action>? dispatcher)
    {
        this.desktop = desktop;
        this.dispatcher = dispatcher;
    }

    /// <summary>Runs the callback on the UI context (Java <c>execute(IServerPushCallback)</c>).</summary>
    public void Execute(IServerPushCallback callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        if (dispatcher is not null)
        {
            dispatcher(callback.UpdateUI);
            return;
        }

        callback.UpdateUI();
    }

    /// <summary>The desktop handle (Java <c>getDesktop()</c>).</summary>
    public object? GetDesktop() => desktop;
}
