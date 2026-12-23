using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Cm;

/// <summary>
/// Notifies the cluster's cache service to drop a cached item.
/// Port of <c>org.compiere.cm.CacheHandler</c>.
/// </summary>
/// <remarks>
/// Java uses <c>java.net.URLConnection</c> with <c>Proxy.NO_PROXY</c>; the port uses <see cref="HttpClient"/> without a
/// proxy, which is the same request. Failures are logged, never thrown, exactly as in the original.
/// </remarks>
public class CacheHandler
{
    private static readonly HttpClient Http = new(new HttpClientHandler { UseProxy = false });

    /// <summary>The cache service URLs (host:port).</summary>
    protected string[] cacheURLs;

    /// <summary>The logger.</summary>
    protected CLogger? log;

    /// <summary>Creates a handler for a URL, resolving cluster servers from the broadcast configuration.</summary>
    public CacheHandler(string thisURL, CLogger? tLog, IDictionary<string, object?> ctx, string? trxName)
    {
        var theseServers = X_CM_BroadcastServer.GetAllIDs("CM_BroadcastServer", "CM_WebProject_ID=0", trxName);
        if (theseServers is not null && theseServers.Length > 0)
        {
            var thisURLs = new string[theseServers.Length];
            for (var i = 0; i < theseServers.Length; i++)
            {
                var thisServer = new X_CM_BroadcastServer(ctx, theseServers[i], trxName);
                thisURLs[i] = thisServer.IP_Address ?? "";
            }

            cacheURLs = thisURLs;
        }
        else
        {
            // No cluster configuration - use the application server URL.
            cacheURLs = [thisURL];
        }

        log = tLog;
    }

    /// <summary>Creates a handler for explicit URLs.</summary>
    public CacheHandler(string[] thisURLs, CLogger? tLog)
    {
        log = tLog;
        cacheURLs = thisURLs;
    }

    /// <summary>Cleans a template from the cache.</summary>
    public void CleanTemplate(int id) => CleanTemplate("" + id);

    /// <summary>Cleans a template from the cache.</summary>
    public void CleanTemplate(string? id) => RunURLRequest("Template", id);

    /// <summary>Empties the template cache.</summary>
    public void EmptyTemplate() => RunURLRequest("Template", "0");

    /// <summary>Cleans a container from the cache.</summary>
    public void CleanContainer(int id) => CleanContainer("" + id);

    /// <summary>Cleans a container from the cache.</summary>
    public void CleanContainer(string? id) => RunURLRequest("Container", id);

    /// <summary>Cleans a container tree from the cache.</summary>
    public void CleanContainerTree(int id) => CleanContainerTree("" + id);

    /// <summary>Cleans a container tree from the cache.</summary>
    public void CleanContainerTree(string? id) => RunURLRequest("ContainerTree", id);

    /// <summary>Cleans a container element from the cache.</summary>
    public void CleanContainerElement(int id) => CleanContainerElement("" + id);

    /// <summary>Cleans a container element from the cache.</summary>
    public void CleanContainerElement(string? id) => RunURLRequest("ContainerElement", id);

    private void RunURLRequest(string cache, string? id)
    {
        foreach (var cacheUrl in cacheURLs)
        {
            var thisUrl = "http://" + cacheUrl + "/cache/Service?Cache=" + cache + "&ID=" + id;
            try
            {
                Http.GetStringAsync(thisUrl).GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                log?.Warning("Can't clean cache at:" + thisUrl
                             + " be carefull, your deployment server may use invalid or old cache data!");
            }
        }
    }

    /// <summary>Converts a JNP URL to a cache URL (host part only), or <see langword="null"/>.</summary>
    public static string? ConvertJNPURLToCacheURL(string? jnpUrl)
    {
        if (jnpUrl is null)
        {
            return null;
        }

        if (jnpUrl.Contains("jnp://", StringComparison.Ordinal))
        {
            jnpUrl = jnpUrl[(jnpUrl.IndexOf("jnp://", StringComparison.Ordinal) + 6)..];
        }

        if (jnpUrl.Contains(':'))
        {
            jnpUrl = jnpUrl[..jnpUrl.IndexOf(':')];
        }

        return jnpUrl.Length > 0 ? jnpUrl : null;
    }
}
