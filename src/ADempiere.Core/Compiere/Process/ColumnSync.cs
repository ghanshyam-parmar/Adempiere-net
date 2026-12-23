using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Synchronize Column with Database.
/// Port of <c>org.compiere.process.ColumnSync</c> (75 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b> (house rules): the Java parameter loop that only logs unknown parameters becomes
/// <see cref="SvrProcess.GetRecord_ID"/>; <c>AdempiereUserError</c> →
/// <see cref="global::Adempiere.Exceptions.AdempiereException"/> with the same messages; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>.</para>
/// <para>The engine behind <see cref="MColumn.SyncDatabase()"/> is the ported <see cref="TableSync"/>; its remarks
/// document the one substitution it makes (<c>DatabaseMetaData</c> → <c>information_schema</c> queries). The DDL the
/// port generates is Java's verbatim.</para>
/// </remarks>
public class ColumnSync : SvrProcess
{
    /// <summary>The column id (Java <c>p_AD_Column_ID</c>).</summary>
    private int adColumnId;

    /// <summary>Logger (Java inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ColumnSync));

    /// <inheritdoc />
    protected override void Prepare()
    {
        adColumnId = GetRecord_ID();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        Log.Info("C_Column_ID=" + adColumnId);
        if (adColumnId == 0)
        {
            throw new global::Adempiere.Exceptions.AdempiereException("@No@ @AD_Column_ID@");
        }

        var column = new MColumn(GetCtx(), adColumnId, Get_TrxName());
        if (column.GetID() == 0)
        {
            throw new global::Adempiere.Exceptions.AdempiereException("@NotFound@ @AD_Column_ID@ " + adColumnId);
        }

        var sql = column.SyncDatabase();
        AddLog(sql);
        return sql;
    }
}
