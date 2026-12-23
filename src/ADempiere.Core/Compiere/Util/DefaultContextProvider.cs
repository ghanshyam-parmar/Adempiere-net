using System.Diagnostics;
using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Default context provider.
/// Port of <c>org.compiere.util.DefaultContextProvider</c> (59 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java: <c>public class DefaultContextProvider implements ContextProvider</c>, where the ported contract is
/// <see cref="Compiere.Model.ContextProvider"/>. <c>java.util.Properties</c> → the port's
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>? (the same context shape as
/// <see cref="Env.GetCtx"/>).
/// </para>
/// <para>Browser substitution (<c>java.awt.Desktop</c> is not ported):</para>
/// <list type="bullet">
/// <item><c>new java.net.URI(url)</c> → <see cref="Uri"/>: both throw for a malformed URL, which the Java
/// <c>catch (Exception)</c> catches and logs.</item>
/// <item><c>java.awt.Desktop.getDesktop().browse(uri)</c> → the platform's default browser through
/// <see cref="System.Diagnostics.Process.Start(ProcessStartInfo)"/>: ShellExecute on Windows, <c>open</c> on macOS and <c>xdg-open</c>
/// elsewhere. A launch failure propagates to the same catch block.</item>
/// <item><c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/> (the ported exceptions keep the Java message;
/// see <c>AdempiereException</c>).</item>
/// </list>
/// </remarks>
public class DefaultContextProvider : ContextProvider
{
    /// <summary>Logging.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(DefaultContextProvider));

    /// <summary>Context (Java's <c>private static Properties s_ctx</c>).</summary>
    private static readonly IDictionary<string, object?> s_ctx = new Dictionary<string, object?>();

    /// <summary>Unix browser (unused in the Java class as well).</summary>
    private const string UNIX_BROWSER = "netscape";

    /// <summary>Mac browser (unused in the Java class as well).</summary>
    private const string MAC_BROWSER = "open";

    /// <summary>Google Maps URL prefix (Java <c>public static String GOOGLE_MAPS_URL_PREFIX</c>).</summary>
    public static string GOOGLE_MAPS_URL_PREFIX = "http://local.google.com/maps?q=";

    /// <summary>Returns the context.</summary>
    /// <returns>The context.</returns>
    public IDictionary<string, object?> GetContext()
    {
        return s_ctx;
    }

    /// <summary>Shows a URL in the platform's default browser.</summary>
    /// <param name="url">URL.</param>
    /// <param name="title">Title (unused in the Java class as well).</param>
    public void ShowURL(string? url, string? title)
    {
        try
        {
            var uri = new Uri(url!);	//	Java: java.net.URI uri = new java.net.URI(url);
            Browse(uri);	//	Java: java.awt.Desktop.getDesktop().browse(uri);
        }
        catch (Exception e)	//	Java: catch (Exception e)
        {
            s_log.Warning(e.Message);	//	Java: s_log.warning(e.getLocalizedMessage());
        }
    }

    /// <summary>
    /// Java <c>java.awt.Desktop.getDesktop().browse(uri)</c>: opens the URI with the platform's default browser.
    /// </summary>
    /// <param name="uri">URI to open.</param>
    private static void Browse(Uri uri)
    {
        var url = uri.AbsoluteUri;
        if (OperatingSystem.IsWindows())
        {
            System.Diagnostics.Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        else if (OperatingSystem.IsMacOS())
        {
            System.Diagnostics.Process.Start("open", url);
        }
        else
        {
            System.Diagnostics.Process.Start("xdg-open", url);
        }
    }
}

