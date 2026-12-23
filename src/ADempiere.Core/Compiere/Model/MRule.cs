using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Rule (script) definition with the context-variable naming conventions.
/// Port of <c>org.compiere.model.MRule</c>.
/// </summary>
/// <remarks>
/// Documented gaps: <c>getScriptEngine()</c> and <c>setContext(ScriptEngine, …)</c> need the JSR-223 scripting API
/// (<c>javax.script</c>), which has no counterpart here; they are omitted rather than stubbed. The reference-list constants
/// (<c>RULETYPE_*</c>, <c>EVENTTYPE_*</c>) are declared with their Java values.
/// </remarks>
public class MRule : X_AD_Rule
{
    /// <summary>Global or login context variable prefix.</summary>
    public const string GLOBAL_CONTEXT_PREFIX = "G_";

    /// <summary>Window context variable prefix.</summary>
    public const string WINDOW_CONTEXT_PREFIX = "W_";

    /// <summary>Method call arguments prefix.</summary>
    public const string ARGUMENTS_PREFIX = "A_";

    /// <summary>Process parameters prefix.</summary>
    public const string PARAMETERS_PREFIX = "P_";

    /// <summary>Script prefix.</summary>
    public const string SCRIPT_PREFIX = "@script:";

    /// <summary>Rule type: aspect-oriented program.</summary>
    public const string RULETYPE_AspectOrientProgram = "A";

    /// <summary>Rule type: JSR-223 scripting APIs.</summary>
    public const string RULETYPE_JSR223ScriptingAPIs = "S";

    /// <summary>Rule type: JSR-94 rule engine API.</summary>
    public const string RULETYPE_JSR94RuleEngineAPI = "R";

    /// <summary>Rule type: SQL.</summary>
    public const string RULETYPE_SQL = "Q";

    /// <summary>Event type: callout.</summary>
    public const string EVENTTYPE_Callout = "C";

    /// <summary>Event type: process.</summary>
    public const string EVENTTYPE_Process = "P";

    /// <summary>Event type: model validator table event.</summary>
    public const string EVENTTYPE_ModelValidatorTableEvent = "T";

    /// <summary>Event type: model validator document event.</summary>
    public const string EVENTTYPE_ModelValidatorDocumentEvent = "D";

    /// <summary>Event type: model validator login event.</summary>
    public const string EVENTTYPE_ModelValidatorLoginEvent = "L";

    /// <summary>Event type: human resource payroll.</summary>
    public const string EVENTTYPE_HumanResourcePayroll = "H";

    /// <summary>Event type: measure for performance analysis.</summary>
    public const string EVENTTYPE_MeasureForPerformanceAnalysis = "M";

    /// <summary>Event type: GL reconciliation.</summary>
    public const string EVENTTYPE_GLReconciliation = "R";

    private static readonly CCache<int, MRule> s_cache = new("AD_Rule", 100);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRule));

    /// <summary>The cached rule, or <see langword="null"/>.</summary>
    public static MRule? Get(IDictionary<string, object?> ctx, int adRuleId)
    {
        var cached = s_cache.Get(adRuleId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MRule(ctx, adRuleId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(adRuleId, retValue);
        }

        return retValue;
    }

    /// <summary>The cached rule by value, or <see langword="null"/>.</summary>
    public static MRule? Get(IDictionary<string, object?> ctx, string? ruleValue)
    {
        if (ruleValue is null)
        {
            return null;
        }

        foreach (var cached in s_cache.Values())
        {
            if (ruleValue.Equals(cached.Value))
            {
                return cached;
            }
        }

        //
        const string WhereClause = "Value=?";
        var retValue = new Query(ctx, I_AD_Rule.Table_Name, WhereClause, null)
            .SetParameters(ruleValue)
            .SetOnlyActiveRecords(true)
            .First<MRule>();

        if (retValue is not null)
        {
            s_cache.Put(retValue.Get_ValueAsInt(retValue.GetColumnIndex("AD_Rule_ID")), retValue);
        }

        return retValue;
    }

    /// <summary>The login-event rules of the model validator.</summary>
    public static List<MRule> GetModelValidatorLoginRules(IDictionary<string, object?> ctx)
    {
        const string WhereClause = "EventType=?";
        return new Query(ctx, I_AD_Rule.Table_Name, WhereClause, null)
            .SetParameters(EVENTTYPE_ModelValidatorLoginEvent)
            .SetOnlyActiveRecords(true)
            .List<MRule>();
    }

    /// <summary>Loads a rule by ID.</summary>
    public MRule(IDictionary<string, object?> ctx, int adRuleId, string? trxName = null)
        : base(ctx, adRuleId, trxName)
    {
    }

    /// <summary>Creates a rule from the current reader row.</summary>
    public MRule(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Validate format for scripts: must be engine:name, where engine is groovy, jython or beanshell.
        if (RULETYPE_JSR223ScriptingAPIs.Equals(RuleType))
        {
            var engineName = GetEngineName();
            if (engineName is null
                || !(engineName.Equals("groovy", StringComparison.OrdinalIgnoreCase)
                     || engineName.Equals("jython", StringComparison.OrdinalIgnoreCase)
                     || engineName.Equals("beanshell", StringComparison.OrdinalIgnoreCase)))
            {
                Log.SaveError("Error", Msg.GetMsg(GetCtx(), "WrongScriptValue"));
                return false;
            }
        }

        if (Is_ValueChanged(COLUMNNAME_Script) || Is_ValueChanged(COLUMNNAME_EntityType))
        {
            Set_ValueNoCheck("IsRuleClassGenerated", "N");
        }

        return true;
    }

    /// <inheritdoc />
    public override string ToString() => "MRule[" + GetID() + "-" + Value + "]";

    /// <summary>The script engine name (the part before ':').</summary>
    public string? GetEngineName()
    {
        var value = Value ?? "";
        var colonPosition = value.IndexOf(':');
        if (colonPosition < 0)
        {
            return null;
        }

        return value[..colonPosition];
    }

    /// <summary>Converts a context key to the script variable name.</summary>
    public static string ConvertKey(string key, int windowNo)
    {
        var k = windowNo + "|";
        if (key.StartsWith(k, StringComparison.Ordinal))
        {
            var retValue = WINDOW_CONTEXT_PREFIX + key[k.Length..];
            return retValue.Replace("|", "_");
        }

        string converted;
        if (key.StartsWith('#'))
        {
            converted = GLOBAL_CONTEXT_PREFIX + key[1..];
        }
        else
        {
            converted = key;
        }

        return converted.Replace("#", "_");
    }
}
