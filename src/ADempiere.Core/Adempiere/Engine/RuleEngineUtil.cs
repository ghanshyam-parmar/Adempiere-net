using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Rule-engine helpers deriving the generated class and package names of a rule.
/// Port of <c>org.adempiere.engine.RuleEngineUtil</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java strips a list of accented characters and symbols with a regex; the port uses the same
/// character class, spelled with the equivalent Unicode escapes so the source stays ASCII-clean.
/// </remarks>
public class RuleEngineUtil
{
    /// <summary>The generated class name of a rule, or <see langword="null"/>.</summary>
    public static string? GetClassName(MRule rule)
    {
        if (rule is null || rule.Get_ValueAsInt(rule.GetColumnIndex("AD_Rule_ID")) <= 0)
        {
            return null;
        }

        // Same character class as Java: +^: &, accented vowels/n/tilde/c-cedilla, $()*#/>
        return System.Text.RegularExpressions.Regex.Replace(rule.Value ?? "",
            "[+^: &\u00e1\u00e0\u00e4\u00e9\u00e8\u00eb\u00ed\u00ec\u00ef\u00f3\u00f2\u00f6\u00fa\u00f9\u00f1\u00c1\u00c0\u00c4\u00c9\u00c8\u00cb\u00cd\u00cc\u00cf\u00d3\u00d2\u00d6\u00da\u00d9\u00dc\u00d1\u00e7\u00c7$()*#/><]",
            "_");
    }

    /// <summary>The generated package name of a rule, or <see langword="null"/>.</summary>
    public static string? GetPackageName(MRule rule)
    {
        if (rule is null || rule.Get_ValueAsInt(rule.GetColumnIndex("AD_Rule_ID")) <= 0)
        {
            return null;
        }

        var entityType = MEntityType.Get(rule.GetCtx(), rule.EntityType);
        var packageName = entityType?.ModelPackage ?? "org.spin.model";
        // (Java computes an unused index here; kept as a no-op for fidelity.)
        _ = packageName.LastIndexOf('.');
        //
        return packageName + "." + "engine";
    }

    /// <summary>The fully qualified generated class name of a rule, or <see langword="null"/>.</summary>
    public static string? GetCompleteClassName(MRule rule)
    {
        var packageName = GetPackageName(rule);
        if (packageName is null)
        {
            return null;
        }

        var className = GetClassName(rule);
        if (className is null)
        {
            return null;
        }

        return packageName + "." + className;
    }
}
