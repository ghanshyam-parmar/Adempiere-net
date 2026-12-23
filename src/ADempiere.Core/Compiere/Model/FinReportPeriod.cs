using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Financial-report period: the date window used by report SQL (period / year / total).
/// Port of <c>org.compiere.model.FinReportPeriod</c>.
/// </summary>
public class FinReportPeriod
{
    private readonly int periodId;
    private readonly string? name;
    private readonly DateTime startDate;
    private readonly DateTime endDate;
    private readonly DateTime yearStartDate;
    private readonly string? periodType;

    /// <summary>Creates a report period.</summary>
    public FinReportPeriod(int periodId, string? name, DateTime startDate, DateTime endDate,
        DateTime yearStartDate, string? periodType)
    {
        this.periodId = periodId;
        this.name = name;
        this.startDate = startDate;
        this.endDate = endDate;
        this.yearStartDate = yearStartDate;
        this.periodType = periodType;
    }

    /// <summary>The SQL fragment restricting on standard/adjustment period types.</summary>
    public string GetPeriodTypeWhere(string? alias, bool includeAdjustmentPeriod)
    {
        var periodTypeWhere = includeAdjustmentPeriod ? "IN ('S','A')" : "IN ('S')";
        return " EXISTS (SELECT 1 FROM C_Period WHERE C_Period.C_Period_ID = " + alias
               + ".C_Period_ID AND C_Period.PeriodType " + periodTypeWhere + ") ";
    }

    /// <summary>The SQL fragment for the period window.</summary>
    public string GetPeriodWhere()
        => "BETWEEN " + DB.To_Date(startDate) + " AND " + DB.To_Date(endDate);

    /// <summary>The SQL fragment for the year-to-date window.</summary>
    public string GetYearWhere()
        => "BETWEEN " + DB.To_Date(yearStartDate) + " AND " + DB.To_Date(endDate);

    /// <summary>The SQL fragment for the total window.</summary>
    public string GetTotalWhere() => "<= " + DB.To_Date(endDate);

    /// <summary>Whether a date falls inside the period.</summary>
    public bool InPeriod(DateTime? date)
    {
        if (date is null)
        {
            return false;
        }

        return date.Value >= startDate && date.Value <= endDate;
    }

    /// <summary>The name.</summary>
    public string? GetName() => name;

    /// <summary>The period id.</summary>
    public int GetC_Period_ID() => periodId;

    /// <summary>The end date.</summary>
    public DateTime GetEndDate() => endDate;

    /// <summary>The start date.</summary>
    public DateTime GetStartDate() => startDate;

    /// <summary>The start of the fiscal year.</summary>
    public DateTime GetYearStartDate() => yearStartDate;

    /// <summary>The SQL fragment for natural accounts (total + balance-sheet or year window).</summary>
    public string GetNaturalWhere(string? alias)
    {
        var yearWhere = GetYearWhere();
        var totalWhere = GetTotalWhere();
        var bs = " EXISTS (SELECT C_ElementValue_ID FROM C_ElementValue WHERE C_ElementValue_ID = "
                 + alias + ".Account_ID AND AccountType NOT IN ('R', 'E'))";
        return totalWhere + " AND ( " + bs + " OR " + alias + ".DateAcct " + yearWhere + " ) ";
    }
}
