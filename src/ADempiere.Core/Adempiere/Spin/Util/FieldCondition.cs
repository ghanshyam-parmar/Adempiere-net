using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Style condition of a grid field: holds the style sheet plus the logic expression and is the <see cref="Evaluatee"/>
/// that resolves the expression variables from the field's grid context.
/// Port of <c>org.spin.util.FieldCondition</c> (148 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.io.Serializable</c> and <c>serialVersionUID</c> are marker/conduit members for Java's binary
/// serialization. This type has no .NET serialization contract, so they are not reproduced.</item>
/// <item><c>HashMap&lt;String, Object&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; the Java property accessors become
/// <see cref="GetStyleSheet"/>/<see cref="SetStyleSheet"/>/<see cref="GetCondition"/>/<see cref="SetCondition"/>/<see cref="SetValue"/>.</item>
/// <item><b>Tab context gap (precise)</b>: when <c>GridFieldVO.TabNo != 0</c> Java calls
/// <c>Env.getContext(ctx, WindowNo, TabNo, variableName, false, true)</c>. The ported <see cref="Env"/> only exposes the
/// window-level lookups — <see cref="Env.GetContext(IDictionary{string,object?},int,string?,bool)"/> and
/// <see cref="Env.GetContext(IDictionary{string,object?},int,string?)"/> — so the port returns the window-level value
/// (<c>onlyWindow: false</c>, i.e. with the global <c>#</c> fallback) for that branch; tab-scoped context entries are
/// therefore not visible here. Tab-scoped storage is not ported at all (<c>GridTab</c> documents the same gap).</item>
/// <item><c>String.valueOf(value.get(variableName))</c> renders a missing/absent entry as the literal text
/// <c>"null"</c>; the port keeps that rendering.</item>
/// <item><c>Evaluator.evaluateLogic</c> → <see cref="Evaluator.EvaluateLogic(Evaluatee,string?)"/>; the
/// <c>if (…evaluateLogic…) return true; return false;</c> tail is written as a direct return of the evaluation.</item>
/// </list>
/// </remarks>
public class FieldCondition : Evaluatee
{
    /// <summary>Style.</summary>
    private string? styleSheet;

    /// <summary>Condition for It.</summary>
    private string? condition;

    /// <summary>Value.</summary>
    private Dictionary<string, object?>? value;

    /// <summary>GridField.</summary>
    private readonly GridFieldVO? gridFieldVO;

    /// <summary>
    /// Create from field condition and grid field VO.
    /// </summary>
    /// <param name="fieldCondition">Field condition.</param>
    /// <param name="gridFieldVO">Grid field VO.</param>
    public FieldCondition(MADFieldCondition fieldCondition, GridFieldVO? gridFieldVO)
    {
        SetStyleSheet(fieldCondition.Stylesheet);
        SetCondition(fieldCondition.Condition);
        this.gridFieldVO = gridFieldVO;
    }

    /// <summary>
    /// Get Style Sheet.
    /// </summary>
    /// <returns>the styleSheet.</returns>
    public string? GetStyleSheet()
        => styleSheet;

    /// <summary>
    /// Set Style Sheet.
    /// </summary>
    /// <param name="styleSheet">the styleSheet to set.</param>
    public void SetStyleSheet(string? styleSheet)
        => this.styleSheet = styleSheet;

    /// <summary>
    /// Get Condition.
    /// </summary>
    /// <returns>the condition.</returns>
    public string? GetCondition()
        => condition;

    /// <summary>
    /// Set Condition.
    /// </summary>
    /// <param name="condition">the condition to set.</param>
    public void SetCondition(string? condition)
        => this.condition = condition;

    /// <summary>
    /// Set Value.
    /// </summary>
    /// <param name="value">Values by variable name.</param>
    public void SetValue(Dictionary<string, object?>? value)
        => this.value = value;

    /// <summary>
    /// Get Variable Value (Evaluatee).
    /// </summary>
    /// <param name="variableName">Name.</param>
    /// <returns>value.</returns>
    public string? Get_ValueAsString(string? variableName)
    {
        if (value is not null)
        {
            //	Java: String.valueOf(value.get(variableName)) — a missing entry renders as the text "null".
            return value.TryGetValue(variableName ?? "", out var fieldValue)
                ? fieldValue?.ToString() ?? "null"
                : "null";
        }

        //	Java dereferences the VO here without a null test; a null VO stays a NullReferenceException.
        var fieldVO = gridFieldVO!;
        if (fieldVO.TabNo == 0)
        {
            return Env.GetContext(fieldVO.ctx, fieldVO.WindowNo, variableName, true);
        }

        //	See the tab context gap in the type remarks.
        return Env.GetContext(fieldVO.ctx, fieldVO.WindowNo, variableName);
    } //	get_ValueAsString

    /// <summary>
    /// Process Condition for Style Definition.
    /// </summary>
    /// <returns><see langword="true"/> when the condition matches the current grid values.</returns>
    public bool IsValid()
    {
        if (gridFieldVO is null)
        {
            return false;
        }

        return Evaluator.EvaluateLogic(this, condition);
    }

    /// <summary>
    /// Process Condition for Style Definition.
    /// </summary>
    /// <param name="value">Values by variable name.</param>
    /// <returns><see langword="true"/> when the condition matches the supplied values.</returns>
    public bool IsValid(Dictionary<string, object?>? value)
    {
        SetValue(value);
        if (gridFieldVO is null)
        {
            return false;
        }

        return Evaluator.EvaluateLogic(this, condition);
    }

    /// <inheritdoc />
    public override string ToString()
        => "FieldCondition [styleSheet=" + styleSheet + ", condition=" + condition + "]";
}
