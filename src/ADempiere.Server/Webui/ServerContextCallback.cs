namespace org.adempiere.webui;

/// <summary>
/// Port of <c>org.adempiere.webui.ServerContextCallback</c> (53 J): Java's InvocationHandler proxy over ServerContext.getCurrentInstance().
/// </summary>
/// <remarks>
/// The Java class is a <c>java.lang.reflect.InvocationHandler</c> used with a ByteBuddy-generated Properties subclass
/// (<c>ZkContextProvider</c>). .NET has no dynamic proxy of that shape: the port keeps the two fast paths (getProperty(String) and
/// getProperty(String, String)) as <see cref="Invoke"/> over the context dictionary; other methods return null (Java reflects on
/// Properties - there is no such dictionary method surface here).
/// </remarks>
public class ServerContextCallback
{
    /// <summary>The Java <c>invoke(proxy, method, args)</c>.</summary>
    public object? invoke(IDictionary<string, string> context, string methodName, object?[]? args)
    {
        if (methodName == "getProperty")
        {
            if (args is [string key])
            {
                return context.TryGetValue(key, out var value) ? value : null;
            }

            if (args is [string key2, string defaultProperty])
            {
                return context.TryGetValue(key2, out var value) ? value : defaultProperty;
            }
        }

        return null;
    }
}
