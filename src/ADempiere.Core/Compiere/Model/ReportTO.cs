namespace Compiere.Model;

/// <summary>
/// Report line transfer object (financial report row with 21 amount columns).
/// Port of <c>org.compiere.model.ReportTO</c>.
/// </summary>
public class ReportTO
{
    private int? seqno;
    private string? name;
    private string? description;
    private decimal? col_0;
    private decimal? col_1;
    private decimal? col_2;
    private decimal? col_3;
    private decimal? col_4;
    private decimal? col_5;
    private decimal? col_6;
    private decimal? col_7;
    private decimal? col_8;
    private decimal? col_9;
    private decimal? col_10;
    private decimal? col_11;
    private decimal? col_12;
    private decimal? col_13;
    private decimal? col_14;
    private decimal? col_15;
    private decimal? col_16;
    private decimal? col_17;
    private decimal? col_18;
    private decimal? col_19;
    private decimal? col_20;
    private int? tablevel;
    private string? reportlinestyle;
    private int? fixedPercentage;
    private string? AccountType;
    private string? Ax_Case;

    /// <summary>The sequence number.</summary>
    public int? GetSeqno() => seqno;
    /// <summary>Sets the sequence number.</summary>
    public void SetSeqno(int? value) => seqno = value;

    /// <summary>The name.</summary>
    public string? GetName() => name;
    /// <summary>Sets the name.</summary>
    public void SetName(string? value) => name = value;

    /// <summary>The description.</summary>
    public string? GetDescription() => description;
    /// <summary>Sets the description.</summary>
    public void SetDescription(string? value) => description = value;

    /// <summary>The amount of column 0.</summary>
    public decimal? GetCol_0() => col_0;
    /// <summary>Sets the amount of column 0.</summary>
    public void SetCol_0(decimal? value) => col_0 = value;

    /// <summary>The amount of column 1.</summary>
    public decimal? GetCol_1() => col_1;
    /// <summary>Sets the amount of column 1.</summary>
    public void SetCol_1(decimal? value) => col_1 = value;

    /// <summary>The amount of column 2.</summary>
    public decimal? GetCol_2() => col_2;
    /// <summary>Sets the amount of column 2.</summary>
    public void SetCol_2(decimal? value) => col_2 = value;

    /// <summary>The amount of column 3.</summary>
    public decimal? GetCol_3() => col_3;
    /// <summary>Sets the amount of column 3.</summary>
    public void SetCol_3(decimal? value) => col_3 = value;

    /// <summary>The amount of column 4.</summary>
    public decimal? GetCol_4() => col_4;
    /// <summary>Sets the amount of column 4.</summary>
    public void SetCol_4(decimal? value) => col_4 = value;

    /// <summary>The amount of column 5.</summary>
    public decimal? GetCol_5() => col_5;
    /// <summary>Sets the amount of column 5.</summary>
    public void SetCol_5(decimal? value) => col_5 = value;

    /// <summary>The amount of column 6.</summary>
    public decimal? GetCol_6() => col_6;
    /// <summary>Sets the amount of column 6.</summary>
    public void SetCol_6(decimal? value) => col_6 = value;

    /// <summary>The amount of column 7.</summary>
    public decimal? GetCol_7() => col_7;
    /// <summary>Sets the amount of column 7.</summary>
    public void SetCol_7(decimal? value) => col_7 = value;

    /// <summary>The amount of column 8.</summary>
    public decimal? GetCol_8() => col_8;
    /// <summary>Sets the amount of column 8.</summary>
    public void SetCol_8(decimal? value) => col_8 = value;

    /// <summary>The amount of column 9.</summary>
    public decimal? GetCol_9() => col_9;
    /// <summary>Sets the amount of column 9.</summary>
    public void SetCol_9(decimal? value) => col_9 = value;

    /// <summary>The amount of column 10.</summary>
    public decimal? GetCol_10() => col_10;
    /// <summary>Sets the amount of column 10.</summary>
    public void SetCol_10(decimal? value) => col_10 = value;

    /// <summary>The amount of column 11.</summary>
    public decimal? GetCol_11() => col_11;
    /// <summary>Sets the amount of column 11.</summary>
    public void SetCol_11(decimal? value) => col_11 = value;

    /// <summary>The amount of column 12.</summary>
    public decimal? GetCol_12() => col_12;
    /// <summary>Sets the amount of column 12.</summary>
    public void SetCol_12(decimal? value) => col_12 = value;

    /// <summary>The amount of column 13.</summary>
    public decimal? GetCol_13() => col_13;
    /// <summary>Sets the amount of column 13.</summary>
    public void SetCol_13(decimal? value) => col_13 = value;

    /// <summary>The amount of column 14.</summary>
    public decimal? GetCol_14() => col_14;
    /// <summary>Sets the amount of column 14.</summary>
    public void SetCol_14(decimal? value) => col_14 = value;

    /// <summary>The amount of column 15.</summary>
    public decimal? GetCol_15() => col_15;
    /// <summary>Sets the amount of column 15.</summary>
    public void SetCol_15(decimal? value) => col_15 = value;

    /// <summary>The amount of column 16.</summary>
    public decimal? GetCol_16() => col_16;
    /// <summary>Sets the amount of column 16.</summary>
    public void SetCol_16(decimal? value) => col_16 = value;

    /// <summary>The amount of column 17.</summary>
    public decimal? GetCol_17() => col_17;
    /// <summary>Sets the amount of column 17.</summary>
    public void SetCol_17(decimal? value) => col_17 = value;

    /// <summary>The amount of column 18.</summary>
    public decimal? GetCol_18() => col_18;
    /// <summary>Sets the amount of column 18.</summary>
    public void SetCol_18(decimal? value) => col_18 = value;

    /// <summary>The amount of column 19.</summary>
    public decimal? GetCol_19() => col_19;
    /// <summary>Sets the amount of column 19.</summary>
    public void SetCol_19(decimal? value) => col_19 = value;

    /// <summary>The amount of column 20.</summary>
    public decimal? GetCol_20() => col_20;
    /// <summary>Sets the amount of column 20.</summary>
    public void SetCol_20(decimal? value) => col_20 = value;

    /// <summary>The table level.</summary>
    public int? GetTablevel() => tablevel;
    /// <summary>Sets the table level.</summary>
    public void SetTablevel(int? value) => tablevel = value;

    /// <summary>The report line style.</summary>
    public string? GetReportlinestyle() => reportlinestyle;
    /// <summary>Sets the report line style.</summary>
    public void SetReportlinestyle(string? value) => reportlinestyle = value;

    /// <summary>The fixed percentage.</summary>
    public int? GetFixedPercentage() => fixedPercentage;
    /// <summary>Sets the fixed percentage.</summary>
    public void SetFixedPercentage(int? value) => fixedPercentage = value;

    /// <summary>The account type.</summary>
    public string? GetAccountType() => AccountType;
    /// <summary>Sets the account type.</summary>
    public void SetAccountType(string? value) => AccountType = value;

    /// <summary>The account sign indicator.</summary>
    public string? GetAx_Case() => Ax_Case;
    /// <summary>Sets the account sign indicator.</summary>
    public void SetAx_Case(string? value) => Ax_Case = value;
}