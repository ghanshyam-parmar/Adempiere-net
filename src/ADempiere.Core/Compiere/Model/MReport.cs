using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Financial report definition (column set + line set + schema).
/// Port of <c>org.compiere.model.MReport</c>.
/// </summary>
public class MReport : X_PA_Report
{
    private readonly MReportColumnSet? m_columnSet;
    private readonly MReportLineSet? m_lineSet;

    /// <summary>Loads a report by ID.</summary>
    public MReport(IDictionary<string, object?> ctx, int paReportId, string? trxName = null)
        : base(ctx, paReportId, trxName)
    {
        if (paReportId == 0)
        {
            ListSources = "N";
            ListTrx = "N";
        }
        else
        {
            m_columnSet = new MReportColumnSet(ctx, PA_ReportColumnSet_ID, trxName);
            m_lineSet = new MReportLineSet(ctx, PA_ReportLineSet_ID, trxName);
        }
    }

    /// <summary>Creates a report from the current reader row.</summary>
    public MReport(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        m_columnSet = new MReportColumnSet(ctx, PA_ReportColumnSet_ID, trxName);
        m_lineSet = new MReportLineSet(ctx, PA_ReportLineSet_ID, trxName);
    }

    /// <summary>Prints the report structure to the console.</summary>
    public void List()
    {
        Console.WriteLine(ToString());
        m_columnSet?.List();
        Console.WriteLine();
        m_lineSet?.List();
    }

    /// <summary>The mandatory where clause of the report (accounting schema).</summary>
    public string GetWhereClause()
    {
        // AD_Client indirectly via AcctSchema.
        return "C_AcctSchema_ID=" + C_AcctSchema_ID;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MReport[")
            .Append(GetID()).Append(" - ").Append(Name);
        if (Description is not null)
        {
            sb.Append('(').Append(Description).Append(')');
        }

        sb.Append(" - C_AcctSchema_ID=").Append(C_AcctSchema_ID)
            .Append(", C_Calendar_ID=").Append(C_Calendar_ID);
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>The column set.</summary>
    public MReportColumnSet? GetColumnSet() => m_columnSet;

    /// <summary>The line set.</summary>
    public MReportLineSet? GetLineSet() => m_lineSet;
}
