using System.Data.Common;
using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Adempiere.Eevolution.Model;

/// <summary>
/// Quality Management specification line (a condition of a QM specification).
/// Line-for-line port of <c>org.eevolution.model.MQMSpecificationLine</c> (190 Java lines), Java package
/// <c>org.eevolution.model</c> → C# namespace <see cref="Adempiere.Eevolution.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Compiere.Model</c> files of the same batch; the namespace (not the folder) follows the Java
/// package.</para>
/// <para><b>Ported members</b> (Java line ranges): the standard constructor (37-44), the load constructor (52-55),
/// <c>evaluate</c> (62-73), <c>compareNumber</c> (80-148) and <c>compareString</c> (155-188).</para>
/// <para><b>Base class</b>: Java extends the generated <c>X_QM_SpecificationLine</c>; the ported generated row
/// <see cref="X_QM_SpecificationLine"/> is the base. The Java generated getters used by the class become the generated
/// properties: <c>getValue()</c> → <see cref="X_QM_SpecificationLine.Value"/>, <c>getOperation()</c> →
/// <see cref="X_QM_SpecificationLine.Operation"/>.</para>
/// <para><b>Reference-list constants declared here</b>: Java's generated <c>X_QM_SpecificationLine</c> carries the
/// <c>OPERATION_*</c> constants of list <c>AD_Ref_List</c> 205; the C# generated row
/// (<c>Domains\Models\X_QM_SpecificationLine.cs</c>) emits no constants, so they are declared on this model with the
/// Java values — the same treatment the ported <c>MWFNextCondition</c> gives its <c>OPERATION_*</c> constants. The values
/// are operation-list 205 and <b>differ</b> from the workflow operation list: <c>Gt</c> is <c>"&gt;&gt;"</c>,
/// <c>Le</c> is <c>"&lt;&lt;"</c> and range (<c>X</c>) is <c>"AB"</c>. They must not be taken from
/// <c>MWFNextCondition</c>.</para>
/// <para><b>Upstream behaviour preserved (not "fixed")</b>: in <c>compareNumber</c> the Java code compares
/// <c>value1B</c> (the line's condition value) against <c>value2B</c> (the range end) and never uses the freshly parsed
/// <c>valueObjB</c>; in <c>compareString</c> it compares the record value <c>valueObjS</c> against <c>value2S</c> and
/// uses <c>value1S</c> only in the range (<c>OPERATION_X</c>) branch. Both are reproduced exactly as written upstream.
/// </para>
/// <para><b>Other documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>valueObj instanceof Number</c> → a CLR numeric type pattern (<c>byte</c>/<c>sbyte</c>/<c>short</c>/
/// <c>ushort</c>/<c>int</c>/<c>uint</c>/<c>long</c>/<c>ulong</c>/<c>float</c>/<c>double</c>/<c>decimal</c>), the CLR
/// equivalent of Java's <c>Number</c>; <c>((Number) valueObj)</c> → the boxed value passed as
/// <see cref="object"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>new BigDecimal(Integer.intValue())</c> → the <see cref="int"/>
/// assignment (implicitly converted); the <c>String.valueOf(valueObj)</c> fallback branch keeps its
/// <see cref="decimal.Parse(string, IFormatProvider)"/> of the same text with
/// <see cref="CultureInfo.InvariantCulture"/>. <c>BigDecimal.compareTo</c> → <see cref="decimal.CompareTo(decimal)"/>
/// (sign-only result, identical semantics).</item>
/// <item><c>java.lang.String.compareTo</c> → <see cref="string.CompareOrdinal(string?, string?)"/> (ordinal char
/// comparison, identical for non-null operands; a null condition value yields an ordering instead of the Java
/// <c>NullPointerException</c> — <c>QM_SpecificationLine.Value</c> is a required column, so the operand is never
/// null).</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/> (the port's house rule for Java's unchecked
/// argument exception); <c>e.toString()</c> in the log text → <see cref="Exception.ToString()"/>.</item>
/// <item><c>log.fine(...)</c> → the private static <see cref="CLogger"/> of this class: Java's <c>log</c> is the instance
/// logger inherited from <c>PO</c>, and the ported <see cref="PO"/> has no instance logger (same rule as the ported
/// <c>MWFNextCondition</c>).</item>
/// <item><b>Omitted dead local</b>: the Java <c>compareNumber</c> parses the record value into the local
/// <c>valueObjB</c> and never reads it (all comparisons use <c>value1B</c>/<c>value2B</c>). Per the port's dead-code rule
/// (see <c>MView.s_log</c>) the local is not emitted; the conversion is kept as a side effect because its
/// failure is what routes a non-numeric record value to <c>compareString</c>, exactly as in Java. The remaining Java
/// <c>BigDecimal value1B = null</c>/<c>value2B = null</c> initialisers are never read either and become non-nullable
/// <see cref="decimal"/> locals (every path assigns before use or returns from the <c>catch</c>).</item>
/// </list>
/// <para><b>Omitted Java members</b>: none. The empty <c>if (QM_SpecificationLine_ID == 0) { }</c> branch of the standard
/// constructor is kept as an empty block with a comment so the shape of the source stays visible.</para>
/// </remarks>
public class MQMSpecificationLine : X_QM_SpecificationLine
{
    /// <summary>Operation: equals.</summary>
    public const string OPERATION_Eq = "==";

    /// <summary>Operation: greater than.</summary>
    public const string OPERATION_Gt = ">>";

    /// <summary>Operation: greater than or equal.</summary>
    public const string OPERATION_GtEq = ">=";

    /// <summary>Operation: less than.</summary>
    public const string OPERATION_Le = "<<";

    /// <summary>Operation: less than or equal.</summary>
    public const string OPERATION_LeEq = "<=";

    /// <summary>Operation: like.</summary>
    public const string OPERATION_Like = "~~";

    /// <summary>Operation: not equals.</summary>
    public const string OPERATION_NotEq = "!=";

    /// <summary>Operation: SQL.</summary>
    public const string OPERATION_Sql = "SQ";

    /// <summary>Operation: range.</summary>
    public const string OPERATION_X = "AB";

    /// <summary>Logger (Java's <c>log</c> inherited from <c>PO</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MQMSpecificationLine));

    /// <summary>Standard Constructor (Java <c>MQMSpecificationLine(Properties, int, String)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="qmSpecificationLineId">QM_SpecificationLine_ID.</param>
    /// <param name="trxName">transaction name.</param>
    public MQMSpecificationLine(IDictionary<string, object?> ctx, int qmSpecificationLineId, string? trxName = null)
        : base(ctx, qmSpecificationLineId, trxName)
    {
        if (qmSpecificationLineId == 0)
        {
            //	Java keeps an empty default branch here.
        }
    } //	MQMSpecification

    /// <summary>Load Constructor (Java <c>MQMSpecificationLine(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction name.</param>
    public MQMSpecificationLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    } //	MQMSpecification

    /// <summary>Evaluate Condition (Java <c>evaluate</c>).</summary>
    /// <param name="valueObj">value to compare.</param>
    /// <param name="value1">comparator.</param>
    /// <returns><see langword="true"/> if true.</returns>
    public bool Evaluate(object? valueObj, string? value1)
    {
        var result = false;
        if (valueObj is byte or sbyte or short or ushort or int or uint or long or ulong or float or double
            or decimal)
        {
            result = CompareNumber(valueObj, value1, Value);
        }
        else
        {
            result = CompareString(valueObj, value1, Value);
        }

        //
        //log.fine(resultStr + " -> " + result
        //	+ (m_numeric ? " (#)" : " ($)"));
        return result;
    } //	evaluate

    /// <summary>Compare Number (Java <c>compareNumber</c>).</summary>
    /// <param name="valueObj">comparator.</param>
    /// <param name="value1">condition value.</param>
    /// <param name="value2">range end value.</param>
    /// <returns><see langword="true"/> if operation.</returns>
    private bool CompareNumber(object valueObj, string? value1, string? value2)
    {
        decimal value1B;
        decimal value2B;
        //	Omitted Java local: the Java source parses the record value into the local "valueObjB" but no member reads
        //	it (every comparison below uses value1B/value2B), so — per the port's dead-code rule (see MView.s_log) — the
        //	local is not emitted. The conversion is kept because its failure is what routes a non-numeric record value
        //	to CompareString, exactly as in Java.
        try
        {
            if (valueObj is not (decimal or int))
            {
                _ = decimal.Parse(valueObj.ToString() ?? "", CultureInfo.InvariantCulture);
            }
        }
        catch (Exception e)
        {
            Log.Fine("compareNumber - valueObj=" + valueObj + " - " + e.ToString());
            return CompareString(valueObj, value1, value2);
        }

        try
        {
            value1B = decimal.Parse(value1 ?? "", CultureInfo.InvariantCulture);
            value2B = decimal.Parse(value2 ?? "", CultureInfo.InvariantCulture);
        }
        catch (Exception e)
        {
            Log.Fine("compareNumber - value1=" + value1 + " - " + e.ToString());
            return CompareString(valueObj, value1, value2);
        }

        var op = Operation;

        if (OPERATION_Eq.Equals(op))
        {
            return value1B.CompareTo(value2B) == 0;
        }
        else if (OPERATION_Gt.Equals(op))
        {
            return value1B.CompareTo(value2B) > 0;
        }
        else if (OPERATION_GtEq.Equals(op))
        {
            return value1B.CompareTo(value2B) >= 0;
        }
        else if (OPERATION_Le.Equals(op))
        {
            return value1B.CompareTo(value2B) < 0;
        }
        else if (OPERATION_LeEq.Equals(op))
        {
            return value1B.CompareTo(value2B) <= 0;
        }
        else if (OPERATION_Like.Equals(op))
        {
            return value1B.CompareTo(value2B) == 0;
        }
        else if (OPERATION_NotEq.Equals(op))
        {
            return value1B.CompareTo(value2B) != 0;
        }
        //
        else if (OPERATION_Sql.Equals(op))
        {
            throw new ArgumentException("SQL not Implemented");
        }
        //
        else if (OPERATION_X.Equals(op))
        {
            if (value1B.CompareTo(value2B) < 0)
            {
                return false;
            }

            //	To
            try
            {
                value2B = decimal.Parse(value2 ?? "", CultureInfo.InvariantCulture);
                return value1B.CompareTo(value2B) <= 0;
            }
            catch (Exception e)
            {
                Log.Fine("compareNumber - value2=" + value2 + " - " + e.ToString());
                return false;
            }
        }

        //
        throw new ArgumentException("Unknown Operation=" + op);
    } //	compareNumber

    /// <summary>Compare String (Java <c>compareString</c>).</summary>
    /// <param name="valueObj">comparator.</param>
    /// <param name="value1S">condition value.</param>
    /// <param name="value2S">range end value.</param>
    /// <returns><see langword="true"/> if operation.</returns>
    private bool CompareString(object? valueObj, string? value1S, string? value2S)
    {
        //m_numeric = false;
        var valueObjS = valueObj is null ? "null" : valueObj.ToString() ?? "";
        //
        var op = Operation;
        if (OPERATION_Eq.Equals(op))
        {
            return string.CompareOrdinal(valueObjS, value2S) == 0;
        }
        else if (OPERATION_Gt.Equals(op))
        {
            return string.CompareOrdinal(valueObjS, value2S) > 0;
        }
        else if (OPERATION_GtEq.Equals(op))
        {
            return string.CompareOrdinal(valueObjS, value2S) >= 0;
        }
        else if (OPERATION_Le.Equals(op))
        {
            return string.CompareOrdinal(valueObjS, value2S) < 0;
        }
        else if (OPERATION_LeEq.Equals(op))
        {
            return string.CompareOrdinal(valueObjS, value2S) <= 0;
        }
        else if (OPERATION_Like.Equals(op))
        {
            return string.CompareOrdinal(valueObjS, value2S) == 0;
        }
        else if (OPERATION_NotEq.Equals(op))
        {
            return string.CompareOrdinal(valueObjS, value2S) != 0;
        }
        //
        else if (OPERATION_Sql.Equals(op))
        {
            throw new ArgumentException("SQL not Implemented");
        }
        //
        else if (OPERATION_X.Equals(op))
        {
            if (string.CompareOrdinal(valueObjS, value1S) < 0)
            {
                return false;
            }

            //	To
            return string.CompareOrdinal(valueObjS, value2S) <= 0;
        }

        //
        throw new ArgumentException("Unknown Operation=" + op);
    } //	compareString
} //	MForcastLine
