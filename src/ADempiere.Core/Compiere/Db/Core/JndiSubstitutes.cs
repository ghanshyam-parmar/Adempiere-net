namespace Compiere.Db.Core;

/// <summary>
/// Substitutes for the JNDI types <c>CConnection</c> uses (<c>javax.naming.*</c>), which .NET does not provide.
/// </summary>
/// <remarks>
/// ADempiere uses JNDI to reach an application server's <c>Status</c>/<c>Server</c> EJB objects. A .NET port has no naming
/// service, so the port keeps the same shape (environment dictionary, <see cref="InitialContext.Lookup"/>,
/// <see cref="NamingException"/>) and supports an explicit in-process registry instead. Nothing is bound by default,
/// which reproduces Java's "not available" path.
/// </remarks>
public static class Context
{
    /// <summary>The environment key holding the provider URL.</summary>
    public const string PROVIDER_URL = "java.naming.provider.url";

    /// <summary>The environment key holding the initial context factory.</summary>
    public const string INITIAL_CONTEXT_FACTORY = "java.naming.factory.initial";
}

/// <summary>Base naming exception (Java's <c>javax.naming.NamingException</c>).</summary>
public class NamingException : Exception
{
    /// <summary>Creates a naming exception.</summary>
    public NamingException()
    {
    }

    /// <summary>Creates a naming exception with a message.</summary>
    public NamingException(string? message)
        : base(message)
    {
    }

    /// <summary>Creates a naming exception with a message and cause.</summary>
    public NamingException(string? message, Exception? inner)
        : base(message, inner)
    {
    }
}

/// <summary>Communication failure with the naming service (Java's <c>javax.naming.CommunicationException</c>).</summary>
public class CommunicationException : NamingException
{
    /// <summary>Creates a communication exception.</summary>
    public CommunicationException()
    {
    }

    /// <summary>Creates a communication exception with a message.</summary>
    public CommunicationException(string? message)
        : base(message)
    {
    }

    /// <summary>Creates a communication exception with a message and cause.</summary>
    public CommunicationException(string? message, Exception? inner)
        : base(message, inner)
    {
    }
}

/// <summary>
/// Minimal naming context over an in-process registry (Java's <c>javax.naming.InitialContext</c>).
/// </summary>
public class InitialContext
{
    private static readonly Dictionary<string, object> Registry = [];
    private readonly Dictionary<string, string> environment;

    /// <summary>Creates a context over the given environment.</summary>
    public InitialContext(Dictionary<string, string>? environment = null)
        => this.environment = environment ?? [];

    /// <summary>Binds an object to a name (port-side equivalent of deploying an EJB).</summary>
    public static void Bind(string name, object value) => Registry[name] = value;

    /// <summary>Removes a binding.</summary>
    public static void Unbind(string name) => Registry.Remove(name);

    /// <summary>The context environment.</summary>
    public Dictionary<string, string> GetEnvironment() => environment;

    /// <summary>Looks an object up by name, throwing when unbound.</summary>
    public object? Lookup(string? name)
    {
        if (name is not null && Registry.TryGetValue(name, out var value))
        {
            return value;
        }

        throw new CommunicationException("Name " + name + " is not bound");
    }

    /// <summary>Lists the bound names.</summary>
    public List<string> List(string? prefix = null)
        => Registry.Keys
            .Where(key => prefix is null || key.StartsWith(prefix, StringComparison.Ordinal))
            .OrderBy(key => key, StringComparer.Ordinal)
            .ToList();
}
