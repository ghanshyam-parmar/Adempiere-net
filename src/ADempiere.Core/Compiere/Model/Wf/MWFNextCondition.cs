using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Wf;

/// <summary>
/// Transition condition of a workflow node.
/// Port of <c>org.compiere.wf.MWFNextCondition</c>.
/// </summary>
/// <remarks>
/// Documented substitutions: <c>Env.parseVariable</c> is not ported — the <c>@SQL=</c> branch logs and keeps the raw text
/// (documented); <c>Number</c>/<c>Boolean</c> instanceof tests become CLR type checks over the PO value.
/// The <c>ANDOR_*</c> / <c>OPERATION_*</c> reference-list constants are declared here with the Java values.
/// </remarks>
public class MWFNextCondition : X_AD_WF_NextCondition
{
    /// <summary>And/Or: and.</summary>
    public const string ANDOR_And = "A";

    /// <summary>And/Or: or.</summary>
    public const string ANDOR_Or = "O";

    /// <summary>Operation: equals.</summary>
    public const string OPERATION_Eq = "==";

    /// <summary>Operation: greater than.</summary>
    public const string OPERATION_Gt = ">";

    /// <summary>Operation: greater than or equal.</summary>
    public const string OPERATION_GtEq = ">=";

    /// <summary>Operation: less than.</summary>
    public const string OPERATION_Le = "<";

    /// <summary>Operation: less than or equal.</summary>
    public const string OPERATION_LeEq = "<=";

    /// <summary>Operation: like.</summary>
    public const string OPERATION_Like = "~~";

    /// <summary>Operation: not equals.</summary>
    public const string OPERATION_NotEq = "!=";

    /// <summary>Operation: SQL.</summary>
    public const string OPERATION_Sql = "SQ";

    /// <summary>Operation: range.</summary>
    public const string OPERATION_X = "X";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MWFNextCondition));

    private bool m_numeric = true;

    /// <summary>Loads a condition by ID.</summary>
    public MWFNextCondition(IDictionary<string, object?> ctx, int id, string? trxName = null)
        : base(ctx, id, trxName)
    {
    }

    /// <summary>Creates a condition from the current reader row.</summary>
    public MWFNextCondition(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Whether the condition joins with OR.</summary>
    public bool IsOr() => ANDOR_Or.Equals(AndOr);

    /// <summary>Evaluates the condition against an activity's record.</summary>
    public bool Evaluate(MWFActivity activity)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Column_ID")) == 0)
        {
            throw new InvalidOperationException("No Column defined - " + this);
        }

        var po = activity.GetPO();
        if (po is null || po.GetID() == 0)
        {
            throw new InvalidOperationException("Could not evaluate " + po + " - " + this);
        }

        //
        var valueObj = po.Get_ValueOfColumn(Get_ValueAsInt(GetColumnIndex("AD_Column_ID")));
        valueObj ??= "";
        var value1 = GetDecodedValue(Value, po); // F3P: added value decoding
        value1 ??= "";
        var value2 = GetDecodedValue(Value2, po); // F3P: added value decoding
        value2 ??= "";

        var resultStr = "PO:{" + valueObj + "} " + Operation + " Condition:{" + value1 + "}";
        if (OPERATION_Sql.Equals(Operation))
        {
            throw new ArgumentException("SQL Operator not implemented yet: " + resultStr);
        }

        if (OPERATION_X.Equals(Operation))
        {
            resultStr += "{" + value2 + "}";
        }

        bool result;
        if (valueObj is decimal or int or long or double or float)
        {
            result = CompareNumber(valueObj, value1, value2);
        }
        else if (valueObj is bool)
        {
            result = CompareBoolean((bool)valueObj, value1, value2);
        }
        else
        {
            result = CompareString(valueObj, value1, value2);
        }

        //
        Log.Fine(resultStr + " -> " + result + (m_numeric ? " (#)" : " ($)"));
        return result;
    }

    /// <summary>Decodes a condition value (<c>@COL=</c> and <c>@SQL=</c> prefixes).</summary>
    protected string? GetDecodedValue(string? sValue, PO po)
    {
        var sRet = sValue;
        if (sValue is not null && sValue.StartsWith('@'))
        {
            if (sValue.StartsWith("@COL=", StringComparison.Ordinal))
            {
                var o = po.Get_Value(sValue[5..]);
                if (o is not null)
                {
                    sRet = o.ToString();
                }
            }
            else if (sValue.StartsWith("@SQL=", StringComparison.Ordinal))
            {
                // Documented substitution: Env.parseVariable is not ported.
                Log.Log(LogLevel.Config, "(" + sValue + ") - Default SQL variable parse failed: not supported");
            }
        }

        return sRet;
    }

    private bool CompareNumber(object valueObj, string value1, string value2)
    {
        decimal valueObjB;
        decimal value1B;
        try
        {
            valueObjB = valueObj switch
            {
                decimal d => d,
                int i => i,
                long l => l,
                double db => (decimal)db,
                float f => (decimal)f,
                _ => decimal.Parse(valueObj.ToString() ?? "",
                    System.Globalization.CultureInfo.InvariantCulture)
            };
        }
        catch (Exception e)
        {
            Log.Fine("compareNumber - valueObj=" + valueObj + " - " + e);
            return CompareString(valueObj, value1, value2);
        }

        try
        {
            value1B = decimal.Parse(value1, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception e)
        {
            Log.Fine("compareNumber - value1=" + value1 + " - " + e);
            return CompareString(valueObj, value1, value2);
        }

        var op = Operation;
        if (OPERATION_Eq.Equals(op)) return valueObjB.CompareTo(value1B) == 0;
        if (OPERATION_Gt.Equals(op)) return valueObjB.CompareTo(value1B) > 0;
        if (OPERATION_GtEq.Equals(op)) return valueObjB.CompareTo(value1B) >= 0;
        if (OPERATION_Le.Equals(op)) return valueObjB.CompareTo(value1B) < 0;
        if (OPERATION_LeEq.Equals(op)) return valueObjB.CompareTo(value1B) <= 0;
        if (OPERATION_Like.Equals(op)) return valueObjB.CompareTo(value1B) == 0;
        if (OPERATION_NotEq.Equals(op)) return valueObjB.CompareTo(value1B) != 0;
        if (OPERATION_Sql.Equals(op)) throw new ArgumentException("SQL not Implemented");
        if (OPERATION_X.Equals(op))
        {
            if (valueObjB.CompareTo(value1B) < 0)
            {
                return false;
            }

            // To.
            try
            {
                var value2B = decimal.Parse(value2, System.Globalization.CultureInfo.InvariantCulture);
                return valueObjB.CompareTo(value2B) <= 0;
            }
            catch (Exception e)
            {
                Log.Fine("compareNumber - value2=" + value2 + " - " + e);
                return false;
            }
        }

        throw new ArgumentException("Unknown Operation=" + op);
    }

    private bool CompareString(object valueObj, string value1S, string value2S)
    {
        m_numeric = false;
        var valueObjS = valueObj.ToString() ?? "";
        //
        var op = Operation;
        if (OPERATION_Eq.Equals(op)) return string.CompareOrdinal(valueObjS, value1S) == 0;
        if (OPERATION_Gt.Equals(op)) return string.CompareOrdinal(valueObjS, value1S) > 0;
        if (OPERATION_GtEq.Equals(op)) return string.CompareOrdinal(valueObjS, value1S) >= 0;
        if (OPERATION_Le.Equals(op)) return string.CompareOrdinal(valueObjS, value1S) < 0;
        if (OPERATION_LeEq.Equals(op)) return string.CompareOrdinal(valueObjS, value1S) <= 0;
        if (OPERATION_Like.Equals(op)) return string.CompareOrdinal(valueObjS, value1S) == 0;
        if (OPERATION_NotEq.Equals(op)) return string.CompareOrdinal(valueObjS, value1S) != 0;
        if (OPERATION_Sql.Equals(op)) throw new ArgumentException("SQL not Implemented");
        if (OPERATION_X.Equals(op))
        {
            if (string.CompareOrdinal(valueObjS, value1S) < 0)
            {
                return false;
            }

            // To.
            return string.CompareOrdinal(valueObjS, value2S) <= 0;
        }

        throw new ArgumentException("Unknown Operation=" + op);
    }

    private bool CompareBoolean(bool valueObj, string value1S, string value2S)
    {
        m_numeric = false;
        //
        var value1B = bool.TryParse(value1S, out var parsed) && parsed || "Y".Equals(value1S, StringComparison.OrdinalIgnoreCase);
        //
        var op = Operation;
        if (OPERATION_Eq.Equals(op)) return valueObj == value1B;
        if (OPERATION_NotEq.Equals(op)) return valueObj != value1B;
        throw new ArgumentException("Not Supported =" + op);
    }

    /// <inheritdoc />
    public override string ToString()
        => "MWFNextCondition[" + GetID() + ",SeqNo=" + Get_ValueAsInt(GetColumnIndex("SeqNo")) + "]";
}
