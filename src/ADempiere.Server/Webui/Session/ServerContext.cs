namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.ServerContext</c> (73 J): the per-thread server context (ThreadLocal Properties).</summary>
public static class ServerContext
{
    private static readonly ThreadLocal<IDictionary<string, object?>?> Current = new();

    /// <summary>Java <c>getCurrentInstance()</c>.</summary>
    public static IDictionary<string, object?>? GetCurrentInstance() => Current.Value;

    /// <summary>Java <c>dispose()</c>.</summary>
    public static void Dispose() => Current.Value = null;

    /// <summary>Java <c>setCurrentInstance(Properties ctx)</c>.</summary>
    public static void SetCurrentInstance(IDictionary<string, object?>? ctx) => Current.Value = ctx;
}
