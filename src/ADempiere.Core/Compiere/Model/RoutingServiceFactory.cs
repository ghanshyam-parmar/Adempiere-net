using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Creates and caches routing-service instances per client.
/// Port of <c>org.compiere.model.RoutingServiceFactory</c>.
/// </summary>
/// <remarks>
/// Java loads the service class through the class loader; the port resolves it by name with
/// <see cref="Type.GetType(string)"/> and instantiates it with <see cref="Activator"/>, which is the C# equivalent.
/// </remarks>
public class RoutingServiceFactory
{
    /// <summary>The default routing service class name.</summary>
    public const string DEFAULT_ServiceName = "org.compiere.model.DefaultRoutingService";

    private static RoutingServiceFactory? s_instance;
    private static readonly Dictionary<int, string> s_serviceClassnames = [];
    private static readonly Dictionary<int, RoutingService> s_services = [];

    /// <summary>The singleton factory.</summary>
    public static RoutingServiceFactory Get()
    {
        s_instance ??= new RoutingServiceFactory();
        return s_instance;
    }

    /// <summary>Registers a routing-service class name for a client (0 = default).</summary>
    public static void RegisterServiceClassname(int adClientId, string? serviceClassname)
        => s_serviceClassnames[adClientId > 0 ? adClientId : 0] = serviceClassname ?? "";

    private RoutingServiceFactory()
    {
    }

    private static string GetRoutingServiceClassname(int adClientId)
    {
        if (s_serviceClassnames.TryGetValue(adClientId, out var classname) && classname is not null)
        {
            return classname;
        }

        if (adClientId != 0 && s_serviceClassnames.TryGetValue(0, out var defaultClassname)
            && defaultClassname is not null)
        {
            return defaultClassname;
        }

        return DEFAULT_ServiceName;
    }

    /// <summary>The routing service of a client (cached).</summary>
    public RoutingService GetRoutingService(int adClientId)
    {
        if (s_services.TryGetValue(adClientId, out var service) && service is not null)
        {
            return service;
        }

        var classname = GetRoutingServiceClassname(adClientId);
        try
        {
            var cl = global::Adempiere.Util.JavaClassNameMapper.Resolve(classname)
                     ?? throw new InvalidOperationException("Class not found: " + classname);
            service = (RoutingService)Activator.CreateInstance(cl)!;
            s_services[adClientId] = service;
        }
        catch (Exception ex)
        {
            throw new global::Adempiere.Exceptions.AdempiereException(ex);
        }

        return service;
    }

    /// <summary>The routing service of the context client.</summary>
    public RoutingService GetRoutingService(IDictionary<string, object?> ctx)
        => GetRoutingService(Env.GetAD_Client_ID(ctx));

    /// <summary>The routing service of the current client.</summary>
    public RoutingService GetRoutingService() => GetRoutingService(Env.GetCtx());
}
