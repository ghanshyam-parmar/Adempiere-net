using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Set of report lines.
/// Port of <c>org.compiere.model.MReportLineSet</c>.
/// </summary>
public class MReportLineSet : X_PA_ReportLineSet
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MReportLineSet));

    private MReportLine[]? m_lines;

    /// <summary>Loads a line set by ID.</summary>
    public MReportLineSet(IDictionary<string, object?> ctx, int paReportLineSetId, string? trxName = null)
        : base(ctx, paReportLineSetId, trxName)
    {
        if (paReportLineSetId != 0)
        {
            LoadLines();
        }
    }

    /// <summary>Creates a line set from the current reader row.</summary>
    public MReportLineSet(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    private void LoadLines()
    {
        var list = new List<MReportLine>();
        const string Sql = "SELECT * FROM PA_ReportLine "
                           + "WHERE PA_ReportLineSet_ID=? AND IsActive='Y' "
                           + "ORDER BY SeqNo";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [Get_ValueAsInt(GetColumnIndex("PA_ReportLineSet_ID"))], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MReportLine(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        //
        m_lines = [.. list];
        Log.Finest("ID=" + Get_ValueAsInt(GetColumnIndex("PA_ReportLineSet_ID")) + " - Size=" + list.Count);
    }

    /// <summary>The lines of the set.</summary>
    public MReportLine[] GetLines() => m_lines ?? [];

    /// <summary>Prints the set and its lines to the console.</summary>
    public void List()
    {
        Console.WriteLine(ToString());
        if (m_lines is null)
        {
            return;
        }

        foreach (var line in m_lines)
        {
            line.List();
        }
    }

    /// <inheritdoc />
    public override string ToString() => "MReportLineSet[" + GetID() + " - " + Name + "]";
}
