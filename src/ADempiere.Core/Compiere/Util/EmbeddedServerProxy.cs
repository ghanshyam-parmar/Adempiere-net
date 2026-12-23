using Compiere.Interfaces;

namespace Compiere.Util;

/// <summary>
/// Proxy that forwards server calls to an in-process <c>ServerBean</c> instance via reflection.
/// Port of <c>org.adempiere.util.EmbeddedServerProxy</c>.
/// </summary>
/// <remarks>
/// Java implements <c>java.lang.reflect.InvocationHandler</c>; the port does the reflective lookup and delegation in
/// <see cref="Invoke"/>, which is the same mechanism without the JDK proxy machinery.
/// </remarks>
public class EmbeddedServerProxy
{
    private readonly Server? server;

    /// <summary>Creates the proxy, loading <c>Compierce.Session.ServerBean</c> reflectively.</summary>
    public EmbeddedServerProxy()
    {
        var clazz = Type.GetType("Compiere.Session.ServerBean");
        if (clazz is null || Activator.CreateInstance(clazz) is not Server bean)
        {
            throw new InvalidOperationException("Failed to load org.compiere.session.ServerBean.");
        }

        server = bean;
    }

    /// <summary>The wrapped server.</summary>
    public Server? GetServer() => server;

    /// <summary>Invokes a method on the wrapped server by name and arguments.</summary>
    public object? Invoke(System.Reflection.MethodInfo method, object?[]? args)
    {
        var target = typeof(Server).GetMethod(method.Name, [.. method.GetParameters().Select(p => p.ParameterType)]);
        if (target is null)
        {
            throw new MissingMethodException(typeof(Server).FullName, method.Name);
        }

        return target.Invoke(server, args);
    }
}
