using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process to create migrations from selected records.
/// Port of <c>org.compiere.process.MigrationCreate</c> (100 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getTable_ID()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> →
/// <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.GetTable_ID"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the enhanced <c>for</c> loop becomes a
/// <c>foreach</c>; <c>getParameterAsInt()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>;
/// Java's textual <c>String.equals</c> → <see cref="StringComparison.Ordinal"/>.</item>
/// <item><c>MTable.get(ctx, tableId)</c> → <c>MTable.Get(IDictionary&lt;string, object?&gt;, int)</c>, which is
/// nullable; the Java code would throw a <c>NullPointerException</c> on a missing table, so the null-forgiving
/// operator is used at the same point.</item>
/// <item><c>table.getPO(recordId, trxName)</c> → <c>MTable.GetPO(int, string?)</c> (nullable; the Java list would
/// hold <see langword="null"/> in that case and the following loop would fail, which the null-forgiving operator
/// reproduces as the same early failure).</item>
/// <item><c>table.createQuery(w, trxName).list()</c> → the ported <c>Query.List&lt;T&gt;()</c> requires a public
/// <c>(ctx, DbDataReader, trxName)</c> constructor, which the base <c>PO</c> does not expose, so the same statement is
/// executed directly and each row is materialised through <c>MTable.GetPO(DbDataReader, string?)</c>. The unbound
/// <c>?</c> in the Java where clause is kept unchanged (Java never binds it either: <c>entityId</c> is write-only).</item>
/// <item><c>POInfo.getPOInfo(...)</c> → <c>POInfo.GetPOInfo(IDictionary&lt;string, object?&gt;, int, string?)</c>;
/// <c>new MMigrationStep(migration, po, info, ACTION_Insert)</c> → the ported four-argument constructor and the
/// <c>MMigrationStep.ACTION_Insert</c> constant. Java's unused local <c>step</c> is assigned to a discard.</item>
/// </list>
/// <para>Omitted Java members: the write-only fields <c>entityId</c> (assigned from the <c>EntityType</c> parameter and
/// never read) and <c>migrationFrom</c>/<c>migrationTo</c> (declared, never assigned or read); the local
/// <c>String whereClause;</c> (declared, never assigned or read). All are omitted under the no-unused-members rule
/// (CS0414 would be an error under <c>-warnaserror</c>); the corresponding Java statements are kept as documented
/// discards so the calls still happen. <c>serialVersionUID</c> and the <c>throws Exception</c> declaration are also
/// omitted.</para>
/// </remarks>
public class MigrationCreate : SvrProcess
{
    /// <summary>Table.</summary>
    private int tableId = 0;

    /// <summary>Record.</summary>
    private int recordId = 0;

    /// <summary>
    /// Process to create migration from selected records.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        var migration = new MMigration(GetCtx(), 0, Get_TrxName());

        var table = MTable.Get(GetCtx(), tableId)!;

        List<PO> pos;

        if (recordId > 0)
        {
            pos = new List<PO>(1) { table.GetPO(recordId, Get_TrxName())! };
        }
        else
        {
            //	Java: pos = table.createQuery("EntityType = ?", get_TrxName()).list();
            var where = "EntityType = ?";
            pos = new List<PO>();
            using var statement = DB.PrepareStatement(
                "SELECT * FROM " + table.GetTableName() + " WHERE (" + where + ")", null, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var po = table.GetPO(reader, Get_TrxName());
                if (po is not null)
                {
                    pos.Add(po);
                }
            }
        }

        foreach (var po in pos)
        {
            var info = POInfo.GetPOInfo(GetCtx(), tableId, Get_TrxName());
            _ = new MMigrationStep(migration, po, info, MMigrationStep.ACTION_Insert);
        }

        return "@OK@";
    }   //	doIt

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        foreach (var p in parameters)
        {
            var para = p.GetParameterName();
            if ("AD_Table_ID".Equals(para, StringComparison.Ordinal))
            {
                tableId = p.GetParameterAsInt();
            }
            else if ("Record_ID".Equals(para, StringComparison.Ordinal))
            {
                recordId = p.GetParameterAsInt();
            }
            else if ("EntityType".Equals(para, StringComparison.Ordinal))
            {
                //	Java: entityId = (String) p.getParameter(); — the field is write-only and omitted.
                _ = p.GetParameter();
            }
        }

        if (tableId == 0)
        {
            tableId = GetTable_ID();
        }

        if (recordId == 0)
        {
            recordId = GetRecord_ID();
        }
    }   //	prepare
}   //	MigrationCreate
