using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Adempiere.Eevolution.Freight.Engine;

/// <summary>
/// Freight rule engine: caches the freight rule implementations by class name and resolves the shipper's <c>CalculationClass</c>
/// (or the default <see cref="FreightRule"/>).
/// Port of <c>org.eevolution.freight.engine.FreightEngine</c> (112 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java's <c>Class.forName(className)</c> + <c>getDeclaredConstructor().newInstance()</c> →
/// <see cref="Adempiere.Util.JavaClassNameMapper.Resolve"/> + <see cref="Activator.CreateInstance(Type)"/>; the Java package name constant is
/// the Java string (used to build the default rule class name) and the mapper alias
/// <c>org.eevolution.freight.engine.FreightRule</c> resolves it to the ported <see cref="FreightRule"/>.</para>
/// </remarks>
public class FreightEngine
{
    /// <summary>Package for Freight Rule classes (Java <c>packageName</c>).</summary>
    public const string PackageName = "org.eevolution.freight.engine";

    private static FreightEngine? instanceFreightEngine;

    /// <summary>Freight Rule (negative cache), Java <c>freightRuleNoImplement</c>.</summary>
    private static readonly SortedSet<string> FreightRuleNoImplement = [];

    /// <summary>Logger.</summary>
    protected static readonly CLogger Log = CLogger.GetCLogger(typeof(FreightEngine));

    /// <summary>Cache Freight Rules (Java <c>freightRules</c>).</summary>
    private readonly Dictionary<string, FreightRuleInterface> freightRules = new(StringComparer.Ordinal);

    /// <summary>Creates the engine and registers the default rules (Java <c>FreightEngine()</c>).</summary>
    public FreightEngine()
    {
        RegisterRules(true);
    }

    /// <summary>The singleton (Java <c>get()</c>).</summary>
    /// <returns>the engine.</returns>
    public static FreightEngine Get()
    {
        instanceFreightEngine ??= new FreightEngine();
        return instanceFreightEngine;
    }

    /// <summary>Registers the default freight rules (Java <c>registerRules</c>).</summary>
    /// <param name="reset">whether to clear the cache first.</param>
    protected void RegisterRules(bool reset)
    {
        if (reset)
        {
            freightRules.Clear();
        }

        _ = GetFreightRuleFactory(null, "C"); // MOrder.FREIGHTCOSTRULE_Calculated
        _ = GetFreightRuleFactory(null, "I"); // MOrder.FREIGHTCOSTRULE_FreightIncluded
        _ = GetFreightRuleFactory(null, "L"); // MOrder.FREIGHTCOSTRULE_Line
    }

    /// <summary>The Java package name (Java <c>getPackageName</c>).</summary>
    /// <returns>the package name.</returns>
    public string GetPackageName() => PackageName;

    /// <summary>Loads a rule class (Java <c>getClass</c>).</summary>
    /// <param name="className">the class name.</param>
    /// <returns>the type.</returns>
    protected Type GetClass(string className)
    {
        var type = global::Adempiere.Util.JavaClassNameMapper.Resolve(className)
                   ?? Type.GetType(className, throwOnError: false)
                   ?? throw new ClassNotFoundException("Class not found: " + className);
        return type;
    }

    /// <summary>Gets the freight rule implementation for a shipper / freight cost rule (Java <c>getFreightRuleFactory</c>).</summary>
    /// <param name="shipper">the shipper, or <see langword="null"/>.</param>
    /// <param name="freightRule">the freight cost rule.</param>
    /// <returns>the rule.</returns>
    public FreightRuleInterface GetFreightRuleFactory(X_M_Shipper? shipper, string? freightRule)
    {
        _ = freightRule;
        var className = string.Empty;
        var calculationClass = shipper?.CalculationClass;
        var useFreightRule = (shipper is not null && calculationClass is null) || shipper is null;
        if (useFreightRule)
        {
            className = GetPackageName() + ".FreightRule";
        }
        else if (calculationClass is not null)
        {
            className = calculationClass;
        }

        if (freightRules.TryGetValue(className, out var cached))
        {
            return cached;
        }

        try
        {
            var type = GetClass(className);
            if (Activator.CreateInstance(type) is FreightRuleInterface rule)
            {
                freightRules[className] = rule;
                return rule;
            }

            throw new InvalidOperationException("Not a freight rule: " + className);
        }
        catch (ClassNotFoundException exception)
        {
            _ = FreightRuleNoImplement.Add(className);
            throw new global::Adempiere.Exceptions.AdempiereException("@CalculationClass@ @NotFound@ " + exception, exception);
        }
        catch (Exception exception)
        {
            throw new global::Adempiere.Exceptions.AdempiereException(exception);
        }
    }
}

/// <summary>Placeholder for the Java <c>ClassNotFoundException</c> (the port has no checked exceptions).</summary>
public class ClassNotFoundException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">the message.</param>
    public ClassNotFoundException(string message)
        : base(message)
    {
    }
}
