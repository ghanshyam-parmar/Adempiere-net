using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Server.Webui;

/// <summary>Port of <c>org.adempiere.webui.ClientInfo</c> (35 J): the browser client info fields.</summary>
public class ClientInfo
{
    /// <summary>colorDepth.</summary>
    public int colorDepth;

    /// <summary>desktopWidth.</summary>
    public int desktopWidth;

    /// <summary>desktopHeight.</summary>
    public int desktopHeight;

    /// <summary>desktopXOffset.</summary>
    public int desktopXOffset;

    /// <summary>desktopYOffset.</summary>
    public int desktopYOffset;

    /// <summary>screenHeight.</summary>
    public int screenHeight;

    /// <summary>screenWidth.</summary>
    public int screenWidth;

    /// <summary>timeZone (Java TimeZone -> TimeZoneInfo).</summary>
    public TimeZoneInfo? timeZone;
}

/// <summary>
/// Port of <c>org.adempiere.webui.IWebClient</c> (59 J). The ZK types of the Java signatures (<c>IDesktop</c>, <c>Page</c>,
/// <c>Keylistener</c>) have no .NET counterpart - the port uses object; the List is <see cref="System.Collections.IList"/>.
/// </summary>
public interface IWebClient
{
    /// <summary>Java <c>loginCompleted</c>.</summary>
    void LoginCompleted();

    /// <summary>Java <c>logout</c>.</summary>
    void Logout();

    /// <summary>Java <c>getApplicationDesktop</c>.</summary>
    object? GetApplicationDesktop();

    /// <summary>Java <c>changeRole(MUser)</c>.</summary>
    void ChangeRole(MUser user);

    /// <summary>Java <c>getPage</c>.</summary>
    object? GetPage();

    /// <summary>Java <c>getChildren</c>.</summary>
    System.Collections.IList GetChildren();

    /// <summary>Java <c>detach</c>.</summary>
    void Detach();

    /// <summary>Java <c>clearDesktop</c>.</summary>
    void ClearDesktop();

    /// <summary>Java <c>getKeylistener</c>.</summary>
    object? GetKeylistener();
}

/// <summary>Substitute for the two ZK attribute calls the id generators use (<c>Desktop.getAttribute/setAttribute</c>).</summary>
public interface IDesktopAttributes
{
    /// <summary>Java <c>Desktop.getAttribute(String)</c>.</summary>
    object? GetAttribute(string name);

    /// <summary>Java <c>Desktop.setAttribute(String, Object)</c>.</summary>
    void SetAttribute(string name, object? value);
}

/// <summary>Substitute for <c>org.zkoss.zk.ui.util.IdGenerator</c>.</summary>
public interface IIdGenerator
{
    /// <summary>Java <c>nextComponentUuid(Desktop, Component)</c>.</summary>
    string? NextComponentUuid(IDesktopAttributes desktop, object? comp);

    /// <summary>Java <c>nextDesktopId(Desktop)</c>.</summary>
    string? NextDesktopId(IDesktopAttributes desktop);

    /// <summary>Java <c>nextPageUuid(Page)</c>.</summary>
    string? NextPageUuid(object? page);
}

/// <summary>Substitute for the ZK <c>Component</c> attribute access used by SahiIdGenerator_v1 (component attributes).</summary>
public interface IComponentAttributes
{
    /// <summary>Java <c>Component.getAttribute(String)</c>.</summary>
    object? GetAttribute(string name);
}

/// <summary>
/// Port of <c>org.adempiere.webui.AdempiereIdGenerator</c> (88 J): the delegating ZK id generator selected by MSysConfig.
/// </summary>
public class AdempiereIdGenerator : IIdGenerator
{
    /// <summary>org.adempiere.webui.IdGenerator.</summary>
    public const string SYSCONFIG_IdGenerator = "org.adempiere.webui.IdGenerator";

    /// <summary>org.adempiere.webui.SahiIdGenerator.</summary>
    public const string SYSCONFIG_IdGenerator_Default = "org.adempiere.webui.SahiIdGenerator";

    /// <summary>zk_component_prefix.</summary>
    public const string ZK_COMPONENT_PREFIX_ATTRIBUTE = "zk_component_prefix";

    private static IIdGenerator? idGenerator;

    /// <summary>Sets the generator (Java <c>setIdGenerator</c>).</summary>
    public static void SetIdGenerator(IIdGenerator? generator) => idGenerator = generator;

    /// <summary>Gets (and lazily creates from MSysConfig) the generator (Java <c>getIdGenerator</c>).</summary>
    public static IIdGenerator GetIdGenerator()
    {
        if (idGenerator is null)
        {
            var classname = MSysConfig.GetValue(SYSCONFIG_IdGenerator, SYSCONFIG_IdGenerator_Default) ?? SYSCONFIG_IdGenerator_Default;
            try
            {
                //	Java: Thread.currentThread().getContextClassLoader().loadClass(classname).newInstance().
                idGenerator = Create(classname);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException("Could not create the id generator " + classname, exception);
            }
        }

        return idGenerator;
    }

    private static IIdGenerator Create(string classname)
    {
        if (classname.EndsWith("SahiIdGenerator_v1", StringComparison.Ordinal))
        {
            return new SahiIdGenerator_v1();
        }

        if (classname.EndsWith("SahiIdGenerator", StringComparison.Ordinal))
        {
            return new SahiIdGenerator();
        }

        if (classname.EndsWith("AdempiereIdGenerator", StringComparison.Ordinal))
        {
            return new AdempiereIdGenerator();
        }

        //	Try the .NET name: org.adempiere.webui.X -> Adempiere.Server.Webui.X
        var type = Type.GetType(classname) ?? Type.GetType("Adempiere.Server.Webui." + classname[(classname.LastIndexOf('.') + 1)..]);
        if (type is not null && Activator.CreateInstance(type) is IIdGenerator instance)
        {
            return instance;
        }

        throw new InvalidOperationException("Unknown id generator: " + classname);
    }

    /// <inheritdoc />
    public string? NextComponentUuid(IDesktopAttributes desktop, object? comp) => GetIdGenerator().NextComponentUuid(desktop, comp);

    /// <inheritdoc />
    public string? NextDesktopId(IDesktopAttributes desktop) => GetIdGenerator().NextDesktopId(desktop);

    /// <inheritdoc />
    public string? NextPageUuid(object? page) => GetIdGenerator().NextPageUuid(page);
}

/// <summary>Port of <c>org.adempiere.webui.SahiIdGenerator</c> (62 J): the zk_comp_N uuid generator.</summary>
public class SahiIdGenerator : IIdGenerator
{
    /// <inheritdoc />
    public string? NextComponentUuid(IDesktopAttributes desktop, object? comp)
    {
        var i = int.Parse((desktop.GetAttribute("Id_Num") ?? "0").ToString()!, System.Globalization.CultureInfo.InvariantCulture);
        i++; // Start from 1
        desktop.SetAttribute("Id_Num", i.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return "zk_comp_" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public string? NextDesktopId(IDesktopAttributes desktop)
    {
        if (desktop.GetAttribute("Id_Num") is null)
        {
            desktop.SetAttribute("Id_Num", "0");
        }

        return null;
    }

    /// <inheritdoc />
    public string? NextPageUuid(object? page) => null;
}

/// <summary>Port of <c>org.adempiere.webui.SahiIdGenerator_v1</c> (65 J): uses the zk_component_ID attribute when present.</summary>
public class SahiIdGenerator_v1 : IIdGenerator
{
    /// <inheritdoc />
    public string? NextComponentUuid(IDesktopAttributes desktop, object? comp)
    {
        var i = int.Parse((desktop.GetAttribute("Id_Num") ?? "0").ToString()!, System.Globalization.CultureInfo.InvariantCulture);
        i++; // Start from 1
        if (comp is IComponentAttributes attributes)
        {
            var id = attributes.GetAttribute("zk_component_ID") as string;
            if (!string.IsNullOrEmpty(id))
            {
                //	Java: desktop.getComponentByUuidIfAny(id) != null - uniqueness check; the port has no component registry.
                desktop.SetAttribute("Id_Num", i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                return id + "_" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            var prefix = attributes.GetAttribute("zk_component_prefix") as string;
            if (string.IsNullOrEmpty(prefix))
            {
                prefix = "zk_comp_";
            }

            desktop.SetAttribute("Id_Num", i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return prefix + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        desktop.SetAttribute("Id_Num", i.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return "zk_comp_" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public string? NextDesktopId(IDesktopAttributes desktop) => new SahiIdGenerator().NextDesktopId(desktop);

    /// <inheritdoc />
    public string? NextPageUuid(object? page) => null;
}

