using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Set of report columns.
/// Port of <c>org.compiere.model.MReportColumnSet</c>.
/// </summary>
public class MReportColumnSet : X_PA_ReportColumnSet
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MReportColumnSet));

    private MReportColumn[]? m_columns;

    /// <summary>Loads a column set by ID.</summary>
    public MReportColumnSet(IDictionary<string, object?> ctx, int paReportColumnSetId, string? trxName = null)
        : base(ctx, paReportColumnSetId, trxName)
    {
        if (paReportColumnSetId != 0)
        {
            LoadColumns();
        }
    }

    /// <summary>Creates a column set from the current reader row.</summary>
    public MReportColumnSet(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    private void LoadColumns()
    {
        var list = new List<MReportColumn>();
        const string Sql = "SELECT * FROM PA_ReportColumn WHERE PA_ReportColumnSet_ID=? AND IsActive='Y' ORDER BY SeqNo";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [Get_ValueAsInt(GetColumnIndex("PA_ReportColumnSet_ID"))], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                // Java passes null as the transaction for the loaded columns (upstream quirk preserved).
                list.Add(new MReportColumn(GetCtx(), reader, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        //
        m_columns = [.. list];
        Log.Finest("ID=" + Get_ValueAsInt(GetColumnIndex("PA_ReportColumnSet_ID")) + " - Size=" + list.Count);
    }

    /// <summary>The columns of the set.</summary>
    public MReportColumn[] GetColumns() => m_columns ?? [];

    /// <summary>Prints the set and its columns to the console.</summary>
    public void List()
    {
        Console.WriteLine(ToString());
        if (m_columns is null)
        {
            return;
        }

        foreach (var column in m_columns)
        {
            Console.WriteLine("- " + column);
        }
    }

    /// <inheritdoc />
    public override string ToString() => "MReportColumnSet[" + GetID() + " - " + Name + "]";
}
