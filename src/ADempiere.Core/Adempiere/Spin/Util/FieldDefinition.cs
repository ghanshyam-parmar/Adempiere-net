using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Per-grid-field cache of the field condition definitions used to pick the style of a field.
/// Port of <c>org.spin.util.FieldDefinition</c> (132 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>HashMap&lt;GridFieldVO, FieldDefinition&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> keyed by
/// <see cref="GridFieldVO"/>. <c>GridFieldVO</c> does not override <c>Equals</c>/<c>GetHashCode</c>, so the dictionary
/// keeps Java's default <c>HashMap</c> identity semantics.</item>
/// <item><c>java.util.ArrayList</c> → <see cref="List{T}"/>; <c>Query.list()</c> → the typed
/// <see cref="Query.List{T}()"/> (Java infers the type from the assignment, C# needs the explicit type argument).</item>
/// <item><b>Stream termination</b>: both Java <c>forEach</c> loops contain a <c>return</c> that only ends the current
/// iteration (it is not a <c>break</c>), so the last matching condition wins. The port keeps that with a plain
/// <c>foreach</c> that does not break.</item>
/// <item>The static <c>fieldDefinition</c> field is the scratch variable Java uses to return the cached/new instance;
/// it is kept for line-for-line parity.</item>
/// </list>
/// </remarks>
public class FieldDefinition
{
    /// <summary>Field Definition.</summary>
    private static FieldDefinition? fieldDefinition;

    /// <summary>Field Definition Map.</summary>
    private static readonly Dictionary<GridFieldVO, FieldDefinition> fieldDefinitionMap = [];

    /// <summary>Field Condition Valid.</summary>
    private FieldCondition? fieldConditionValid;

    /// <summary>Grid FieldVO.</summary>
    private readonly GridFieldVO gridFielVO;

    /// <summary>Field Condition List.</summary>
    private readonly List<FieldCondition> fieldConditionList = [];

    private FieldDefinition(GridFieldVO gridFielVO)
    {
        this.gridFielVO = gridFielVO;
        fieldDefinitionMap[gridFielVO] = this;
        AddFieldCondition(gridFielVO.AD_FieldDefinition_ID);
    }

    /// <summary>
    /// Get the definition of a grid field (creating and caching it on first use).
    /// </summary>
    /// <param name="gridFielVO">Grid field VO.</param>
    /// <returns>The cached or new definition.</returns>
    public static FieldDefinition GetInstance(GridFieldVO gridFielVO)
    {
        if (fieldDefinitionMap.TryGetValue(gridFielVO, out var cachedDefinition))
        {
            fieldDefinition = cachedDefinition;
        }
        else
        {
            fieldDefinition = new FieldDefinition(gridFielVO);
        }

        return fieldDefinition;
    }

    /// <summary>
    /// Add new Field Condition to list for availability.
    /// </summary>
    /// <param name="fieldCondition">Field condition (Java accepts <see langword="null"/>).</param>
    private void AddFieldCondition(FieldCondition? fieldCondition)
    {
        if (fieldCondition is null)
        {
            return;
        }

        fieldConditionList.Add(fieldCondition);
    }

    /// <summary>
    /// Add new Field Condition to list for availability.
    /// </summary>
    /// <param name="fieldConditionId">Field condition id.</param>
    public void AddFieldCondition(int fieldConditionId)
    {
        if (fieldConditionId == 0)
        {
            return;
        }

        var fieldConditionLists = new Query(Env.GetCtx(), I_AD_FieldCondition.Table_Name,
                "AD_FieldDefinition_ID = ?", null)
            .SetParameters(fieldConditionId)
            .List<MADFieldCondition>();

        foreach (var fieldCondition in fieldConditionLists)
        {
            var condition = new FieldCondition(fieldCondition, gridFielVO);
            AddFieldCondition(condition);
        }

        //
    }

    /// <summary>
    /// Get Condition List.
    /// </summary>
    /// <returns>List FieldCondtion.</returns>
    public List<FieldCondition> GetConditionList()
        => fieldConditionList;

    /// <summary>
    /// Process Condition.
    /// </summary>
    /// <returns>FieldCondition.</returns>
    public FieldCondition? ProcessCondition()
    {
        foreach (var condition in fieldConditionList)
        {
            if (condition.IsValid())
            {
                fieldConditionValid = condition;
            }
        }

        return fieldConditionValid;
    }

    /// <summary>
    /// Get Field Condition Valid.
    /// </summary>
    /// <param name="columnvalue">Values by column name.</param>
    /// <returns>FieldCondition.</returns>
    public FieldCondition? GetConditionValid(Dictionary<string, object?>? columnvalue)
    {
        foreach (var condition in fieldConditionList)
        {
            if (condition.IsValid(columnvalue))
            {
                fieldConditionValid = condition;
            }
        }

        return fieldConditionValid;
    }
}
