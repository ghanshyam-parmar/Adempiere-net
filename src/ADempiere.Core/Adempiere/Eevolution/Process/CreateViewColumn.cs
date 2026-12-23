using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Create Column View.
/// Line-for-line port of <c>org.eevolution.process.CreateViewColumn</c> (83 Java lines); Java package
/// <c>org.eevolution.process</c> → C# namespace <c>Adempiere.Eevolution.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Stage5</c> (the build-isolated staging folder);
/// <c>ADempiere.Core.csproj</c> excludes that folder from compilation, so this file is staged rather than built.</para>
/// <para>Line-for-line port: same <c>p_Record_ID</c> field, the same parameter loop (including the empty
/// <c>if (para.getParameter() == null) ;</c> statement and the "Unknown Parameter" log), and the same per-column
/// create logic with the same SQL/column-name/entity-type values and the same <c>addLog(columnName)</c>.</para>
/// <para><b>Absent classes - <c>org.adempiere.model.MViewDefinition</c> and <c>MViewColumn</c></b> (not part of the
/// port; <c>MView</c> is ported and its type remarks already substitute the generated rows for them). The Java code
/// uses three model operations; each is expressed with the generated <see cref="X_AD_View_Definition"/> /
/// <see cref="X_AD_View_Column"/> row of the same table plus a generic <see cref="Query"/>, mirroring the Java model
/// source exactly (no behaviour is invented):</para>
/// <list type="bullet">
/// <item><c>new MViewDefinition(ctx, id, trxName)</c> is the generated-row constructor of <c>X_AD_View_Definition</c>
/// (<c>MViewDefinition</c> adds only reference loaders/caches, which this process never calls), so it becomes
/// <see cref="X_AD_View_Definition"/>.</item>
/// <item><c>MViewDefinition.getEntityAttributes()</c> is one query: <c>AD_Column.AD_Table_ID=?</c> (the definition's
/// table) <i>and</i> <c>NOT EXISTS</c> a row of <c>AD_View_Column</c> for the definition -
/// <see cref="GetEntityAttributes"/> carries the Java SQL text byte-for-byte.</item>
/// <item><c>MViewDefinition.getTableAlias()/getAD_View_Definition_ID()/getAD_View_ID()/getAD_View()</c> are the
/// generated row's properties; <c>getAD_View()</c> (an <c>MView</c> loaded by <c>AD_View_ID</c>) becomes
/// <c>new MView(ctx, AD_View_ID, trxName)</c> for its <c>EntityType</c>.</item>
/// <item><c>MViewColumn.get(viewDefinition, column)</c> is one active-record query by
/// <c>AD_View_Definition_ID</c> + <c>AD_Column_ID</c> - <see cref="Get"/> reproduces its where-clause and the
/// <c>column.getCtx()/get_TrxName()</c> arguments.</item>
/// <item><c>new MViewColumn(MColumn column)</c> initialises the row from the <c>AD_Column</c> metadata; the port
/// performs the same six assignments on the new generated row (the constructor body is quoted in the remarks of
/// <c>MViewColumn</c>: <c>setAD_Column_ID</c>, <c>setName</c>, <c>setDescription</c>, <c>setHelp</c>,
/// <c>setIsActive(true)</c>, <c>setEntityType</c>). The <c>AD_Column</c> values are read through the ported
/// PO-based <see cref="MColumn"/> accessors (<c>GetName</c>, and <c>Get_ValueAsInt</c>/<c>Get_ValueAsString</c> for
/// the columns MColumn does not surface as methods).</item>
/// <item>Foreign-key setters with no generated property (<c>setAD_Column_ID</c>, <c>setAD_View_Definition_ID</c>) are
/// written with the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/>; <c>setColumnSQL</c>,
/// <c>setColumnName</c>, <c>setEntityType</c>, <c>setAD_View_ID</c> are the generated settable properties of
/// <see cref="X_AD_View_Column"/>.</item>
/// </list>
/// <para>Other substitutions: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>SvrProcess.getCtx/get_TrxName/getRecord_ID/getParameter</c> → the
/// matching <c>SvrProcess</c> members; <c>java.util.logging.Level.SEVERE</c> + <c>log.log</c> →
/// <see cref="LogLevel.Severe"/> + <see cref="CLogger.Log(LogLevel, string)"/>; <c>addLog</c> →
/// <see cref="SvrProcess.AddLog(string?)"/>; <c>saveEx()</c> → <c>PO.SaveEx()</c>; <c>doIt()</c> →
/// <see cref="SvrProcess.DoIt"/>; <c>String.toUpperCase()</c> → <c>string.ToUpper()</c>; Java's
/// <c>@SuppressWarnings("unchecked")</c> has no C# counterpart.</para>
/// </remarks>
public class CreateViewColumn : SvrProcess
{
    /// <summary>Record ID.</summary>
    protected int p_Record_ID;

    /// <summary>
    /// Get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        p_Record_ID = GetRecord_ID();
        ProcessInfoParameter[] parameters = GetParameter();
        foreach (ProcessInfoParameter para in parameters)
        {
            string? name = para.GetParameterName();
            if (para.GetParameter() is null)
            {
                //	Java keeps an empty statement here.
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <summary>
    /// Process - Generate Export Format.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        X_AD_View_Definition join = new X_AD_View_Definition(GetCtx(), p_Record_ID, Get_TrxName());

        foreach (MColumn attr in GetEntityAttributes(join))
        {
            X_AD_View_Column? column = Get(join, attr);
            if (column is not null)
            {
                continue;
            }

            column = new X_AD_View_Column(attr.GetCtx(), 0, attr.Get_TrxName());
            column.Set_ValueOfColumn(X_AD_View_Column.COLUMNNAME_AD_Column_ID,
                attr.Get_ValueAsInt(attr.GetColumnIndex("AD_Column_ID")));
            column.Name = attr.GetName();
            column.Description = attr.Get_ValueAsString(attr.GetColumnIndex("Description"));
            column.Help = attr.Get_ValueAsString(attr.GetColumnIndex("Help"));
            column.IsActive = "Y";
            column.EntityType = attr.Get_ValueAsString(attr.GetColumnIndex("EntityType"));
            column.Set_ValueOfColumn(X_AD_View_Column.COLUMNNAME_AD_View_Definition_ID, join.AD_View_Definition_ID);
            column.ColumnSQL = join.TableAlias + "." + attr.GetColumnName();
            column.ColumnName = join.TableAlias!.ToUpper() + "_" + attr.GetColumnName();
            column.EntityType = new MView(GetCtx(), join.AD_View_ID, Get_TrxName()).EntityType;
            column.AD_View_ID = join.AD_View_ID;
            column.SaveEx();
            AddLog(attr.GetColumnName());
        }

        return "@Ok@";
    }

    /// <summary>
    /// Gets the columns of the definition's table that do not have a view column yet.
    /// </summary>
    /// <param name="join">View definition.</param>
    /// <returns>The entity attributes (active <c>AD_Column</c> rows).</returns>
    /// <remarks>
    /// Inlined <c>MViewDefinition.getEntityAttributes()</c> (absent model): same where-clause text, same parameters,
    /// same <c>setOnlyActiveRecords(true)</c>, same <c>list()</c>.
    /// </remarks>
    private static List<MColumn> GetEntityAttributes(X_AD_View_Definition join)
    {
        const string whereClause = MColumn.COLUMNNAME_AD_Table_ID
                                   + "=? AND NOT EXISTS(SELECT 1 FROM AD_View_Column "
                                   + "WHERE AD_View_Column.AD_Column_ID=AD_Column.AD_Column_ID AND AD_View_Column.AD_View_Definition_ID=?)";

        return new Query(join.GetCtx(), MColumn.Table_Name, whereClause, join.Get_TrxName())
            .SetParameters(join.AD_Table_ID, join.AD_View_Definition_ID)
            .SetOnlyActiveRecords(true)
            .List<MColumn>();
    }

    /// <summary>
    /// Gets the view column of a definition for a table column.
    /// </summary>
    /// <param name="viewDefinition">View definition.</param>
    /// <param name="column">Table column.</param>
    /// <returns>The view column, or <see langword="null"/> when the column is not in the view yet.</returns>
    /// <remarks>
    /// Inlined <c>MViewColumn.get(MViewDefinition, MColumn)</c> (absent model): same where-clause text, same
    /// <c>setOnlyActiveRecords(true)</c>, same <c>first()</c>, same <c>getCtx()/get_TrxName()</c> arguments.
    /// </remarks>
    private static X_AD_View_Column? Get(X_AD_View_Definition viewDefinition, MColumn column)
    {
        const string whereClause = X_AD_View_Column.COLUMNNAME_AD_View_Definition_ID + "=? AND "
                                   + X_AD_View_Column.COLUMNNAME_AD_Column_ID + "=?";

        return new Query(column.GetCtx(), X_AD_View_Column.Table_Name, whereClause,
                column.Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(viewDefinition.AD_View_Definition_ID,
                column.Get_ValueAsInt(column.GetColumnIndex("AD_Column_ID")))
            .First<X_AD_View_Column>();
    }
}
