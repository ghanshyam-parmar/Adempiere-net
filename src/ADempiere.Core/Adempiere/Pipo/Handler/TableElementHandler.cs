using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_Table</c> record with its columns, the references/processes of the columns, its sequence and the
/// processes assigned to it.
/// Port of <c>org.adempiere.pipo.handler.TableElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>table.getAD_Table_ID()</c> → <see cref="MTable.GetTable_ID"/> (the port's <c>MTable</c> does not repeat
/// the generated key getter).</item>
/// <item><c>MColumn.getAD_Process_ID()</c> is not exposed by the port's <see cref="MColumn"/>; the column value is
/// read with <see cref="PO.Get_ValueAsInt"/> on the <c>AD_Process_ID</c> column.</item>
/// <item><c>MSequence.get(ctx, tableName)</c> is not ported (<see cref="MSequence"/> is the static id allocator only);
/// <see cref="GetSequence"/> runs the same <c>AD_Sequence</c> SELECT and returns the generated row.</item>
/// <item><c>MTable.getColumns(true)</c> → <see cref="MTable.GetColumns"/>; <c>X_AD_Table_Process</c> rows are read
/// through <see cref="Query.List{T}"/>.</item>
/// </list>
/// </remarks>
public class TableElementHandler : GenericPOHandler
{
    /// <summary>Create the table element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var tableId = Env.GetContextAsInt(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_Table_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Table
        packOut.CreateGenericPO(document, I_AD_Table.Table_ID, tableId, true, null);
        var table = MTable.Get(ctx, tableId)!;
        foreach (var column in table.GetColumns(true))
        {
            if (column.GetAD_Reference_Value_ID() > 0)
            {
                packOut.CreateReference(column.GetAD_Reference_Value_ID(), document);
            }

            //	Create Process
            var processId = column.Get_ValueAsInt(column.GetColumnIndex("AD_Process_ID"));
            if (processId > 0)
            {
                packOut.CreateProcess(processId, document);
            }

            packOut.CreateGenericPO(document, column, true, null);
        }

        //	Create Sequence
        var sequence = GetSequence(ctx, table.GetTableName());
        if (sequence is not null)
        {
            packOut.CreateGenericPO(document, I_AD_Sequence.Table_ID, sequence.GetID(), true, null);
        }

        //	Process
        var assignedProcessList = new Query(ctx, I_AD_Table_Process.Table_Name,
                I_AD_Table_Process.COLUMNNAME_AD_Table_ID + " = ?", null)
            .SetParameters(table.GetTable_ID())
            .SetOnlyActiveRecords(true)
            .List<X_AD_Table_Process>();
        //	Create
        foreach (var assignedProcess in assignedProcessList)
        {
            packOut.CreateProcess(assignedProcess.AD_Process_ID, document);
            packOut.CreateGenericPO(document, assignedProcess, true, null);
        }
    }

    /// <summary>
    /// Read the <c>AD_Sequence</c> row of a table (the port of <c>MSequence.get(ctx, tableName)</c>; the port's
    /// <see cref="MSequence"/> only allocates ids).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <returns>The sequence row, or <see langword="null"/> when the table has none.</returns>
    private static PO? GetSequence(IDictionary<string, object?> ctx, string? tableName)
    {
        if (tableName is null)
        {
            return null;
        }

        return MTable.Get(ctx, I_AD_Sequence.Table_Name)
            ?.GetPO("UPPER(Name) = ? AND IsTableID = 'Y'", [tableName.ToUpperInvariant()], null);
    }
}
