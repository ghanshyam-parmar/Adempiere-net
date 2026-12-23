using System.Reflection;

namespace Adempiere.Util;

/// <summary>
/// Resolves a Java class name (as the dictionary stores it) to the ported C# <see cref="Type"/>.
/// </summary>
/// <remarks>
/// <para><b>Why this exists.</b> Adempiere keeps implementation class names as data: <c>AD_Process.Classname</c>,
/// <c>AD_Form.Classname</c>, <c>AD_ReportView</c> report classes, … They carry the **Java** package (<c>org.compiere.process.DiscountSchemaReSeq</c>).
/// The port lives in C# namespaces (<c>Compiere.Process.DiscountSchemaReSeq</c>), so <c>Type.GetType(javaName)</c> can never succeed and every
/// process reported "No Instance for org.compiere.process.X".</para>
/// <para><b>Mapping.</b> Java's package prefixes are mapped to the port's namespaces: <c>org.compiere.&lt;p&gt;</c> → <c>Compiere.&lt;P&gt;</c>
/// and <c>org.adempiere.&lt;p&gt;</c> → <c>Adempiere.&lt;P&gt;</c> (the port keeps Java's sub-package names, only capitalised). A C# name is
/// returned unchanged when it already resolves, so callers may pass either form.</para>
/// <para><b>Search order.</b> Direct name in the calling assembly and the Core assembly, then the mapped name in both, then any loaded
/// assembly (the client assembly carries the grid/form classes).</para>
/// </remarks>
public static class JavaClassNameMapper
{
    /// <summary>
    /// Java class name → ported C# name for the classes the port groups in a namespace that is not the mechanical translation.
    /// </summary>
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["org.compiere.project.model.validator.ProjectProcessorModelValidator"] =
            "Compiere.Project.Model.Validator.ProjectProcessorModelValidator",
        ["org.compiere.project.services.ProjectProcessorService"] =
            "Compiere.Project.Services.ProjectProcessorService",
        ["org.eevolution.project.model.validator.ProjectModelValidator"] =
            "Compiere.Project.Model.Validator.ProjectModelValidator",
        ["org.compiere.request.model.validator.RequestModelValidator"] =
            "Compiere.Request.Model.Validator.RequestModelValidator",
        ["org.compiere.crm.model.validator.CustomerRelationshipManagement"] =
            "Compiere.Crm.Model.Validator.CustomerRelationshipManagement",
        ["org.eevolution.wms.model.validator.WarehouseManagement"] =
            "Compiere.Wms.Model.Validator.WarehouseManagement",
        ["org.eevolution.freight.model.validator.Freight"] =
            "Compiere.Freight.Model.Validator.Freight",
        ["org.eevolution.model.FreightModelValidator"] =
            "Adempiere.Eevolution.Model.FreightModelValidator",
        ["org.eevolution.freight.engine.FreightRule"] =
            "Adempiere.Eevolution.Freight.Engine.FreightRule",
        ["org.eevolution.model.LiberoValidator"] =
            "Adempiere.Eevolution.Model.LiberoValidator",
        ["org.eevolution.manufacturing.model.validator.Libero"] =
            "Compiere.Manufacturing.Model.Validator.Libero",
        ["org.compiere.asset.model.validator.FixedAsset"] =
            "Compiere.Asset.Model.Validator.FixedAsset",
        ["compiere.model.MyValidator"] =
            "Compiere.Extend.Model.MyValidator",
    };

    /// <summary>Maps a Java class name to the ported C# type name.</summary>
    /// <param name="javaClassName">the Java class name, e.g. <c>org.compiere.process.DiscountSchemaReSeq</c>.</param>
    /// <returns>the C# type name, e.g. <c>Compiere.Process.DiscountSchemaReSeq</c>; unchanged when no mapping applies.</returns>
    public static string MapName(string? javaClassName)
    {
        if (string.IsNullOrWhiteSpace(javaClassName))
        {
            return string.Empty;
        }

        var name = javaClassName.Trim();
        //	Port-only alias table: a few Java classes live in a C# namespace that is not the mechanical
        //	"org.compiere.x.y" -> "Compiere.X.y" translation (the port groups them by feature instead).
        if (Aliases.TryGetValue(name, out var alias))
        {
            return alias;
        }

        if (name.StartsWith("org.compiere.", StringComparison.Ordinal))
        {
            return "Compiere." + Capitalise(name["org.compiere.".Length..]);
        }

        if (name.StartsWith("org.adempiere.", StringComparison.Ordinal))
        {
            return "Adempiere." + Capitalise(name["org.adempiere.".Length..]);
        }

        //	The e-Evolution packages are ported under Adempiere.Eevolution.* (the port groups them with the other add-ons).
        if (name.StartsWith("org.eevolution.", StringComparison.Ordinal))
        {
            return "Adempiere.Eevolution." + Capitalise(name["org.eevolution.".Length..]);
        }

        //	java.* / javax.* / com.* have no ported counterpart (documented library gaps); the caller reports the class as unavailable.
        return name;
    }

    /// <summary>Resolves a Java class name to the ported type.</summary>
    /// <param name="javaClassName">the Java class name from the dictionary.</param>
    /// <param name="preferredAssembly">the assembly to search first (normally the caller's or the Core assembly).</param>
    /// <returns>the type, or <see langword="null"/> when it is not ported.</returns>
    public static Type? Resolve(string? javaClassName, Assembly? preferredAssembly = null)
    {
        if (string.IsNullOrWhiteSpace(javaClassName))
        {
            return null;
        }

        var mapped = MapName(javaClassName);
        var coreAssembly = typeof(JavaClassNameMapper).Assembly;
        var assemblies = new List<Assembly>(4);
        if (preferredAssembly is not null)
        {
            assemblies.Add(preferredAssembly);
        }

        if (!assemblies.Contains(coreAssembly))
        {
            assemblies.Add(coreAssembly);
        }

        //	1. the name may already be a C# name (callers sometimes store the ported form).
        foreach (var assembly in assemblies)
        {
            var type = assembly.GetType(javaClassName.Trim(), false);
            if (type is not null)
            {
                return type;
            }
        }

        //	2. the mapped C# name.
        foreach (var assembly in assemblies)
        {
            var type = assembly.GetType(mapped, false);
            if (type is not null)
            {
                return type;
            }
        }

        //	3. anywhere else that is loaded (the WinForms client holds the form/grid classes).
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assemblies.Contains(assembly))
            {
                continue;
            }

            var type = assembly.GetType(mapped, false);
            if (type is not null)
            {
                return type;
            }
        }

        return null;
    }

    /// <summary>Capitalises the first character of a relative package path (Java lower case → C# Pascal case).</summary>
    private static string Capitalise(string relative) =>
        relative.Length == 0 || char.IsUpper(relative[0])
            ? relative
            : char.ToUpperInvariant(relative[0]) + relative[1..];
}
