using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui;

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
    public static void setIdGenerator(IIdGenerator? generator) => idGenerator = generator;

    /// <summary>Gets (and lazily creates from MSysConfig) the generator (Java <c>getIdGenerator</c>).</summary>
    public static IIdGenerator getIdGenerator()
    {
        if (idGenerator is null)
        {
            var classname = MSysConfig.GetValue(SYSCONFIG_IdGenerator, SYSCONFIG_IdGenerator_Default) ?? SYSCONFIG_IdGenerator_Default;
            try
            {
                //	Java: Thread.currentThread().getContextClassLoader().loadClass(classname).newInstance().
                idGenerator = create(classname);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException("Could not create the id generator " + classname, exception);
            }
        }

        return idGenerator;
    }

    private static IIdGenerator create(string classname)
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
    public string? nextComponentUuid(IDesktopAttributes desktop, object? comp) => getIdGenerator().nextComponentUuid(desktop, comp);

    /// <inheritdoc />
    public string? nextDesktopId(IDesktopAttributes desktop) => getIdGenerator().nextDesktopId(desktop);

    /// <inheritdoc />
    public string? nextPageUuid(object? page) => getIdGenerator().nextPageUuid(page);
}
