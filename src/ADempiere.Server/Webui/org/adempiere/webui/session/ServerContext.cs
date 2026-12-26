namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.ServerContext</c> (73 J): the per-thread server context (ThreadLocal Properties).</summary>
public static class ServerContext
{
    private static readonly ThreadLocal<IDictionary<string, object?>?> Current = new();

    /// <summary>Java <c>getCurrentInstance()</c>.</summary>
    public static IDictionary<string, object?>? getCurrentInstance() => Current.Value ??= initialValue();

    /// <summary>Java <c>initialValue()</c>: a new empty server context.</summary>
    public static IDictionary<string, object?> initialValue() => new Dictionary<string, object?>();

    /// <summary>Java <c>dispose()</c>.</summary>
    public static void dispose() => Current.Value = null;

    /// <summary>Java <c>setCurrentInstance(Properties ctx)</c>.</summary>
    public static void setCurrentInstance(IDictionary<string, object?>? ctx) => Current.Value = ctx;
}
