using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Print;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Report line definition (segment-value or calculation line).
/// Port of <c>org.compiere.model.MReportLine</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item>The <c>LINETYPE_*</c>, <c>CALCULATIONTYPE_*</c>, <c>PAAMOUNTTYPE_*</c>, <c>PAPERIODTYPE_*</c>,
/// <c>POSTINGTYPE_*</c>, <c>UNDERLINESTROKETYPE_*</c> and <c>OVERLINESTROKETYPE_*</c> reference-list constants are declared
/// here with the Java values.</item>
/// <item><c>java.awt.BasicStroke</c> → <see cref="StrokeSpec"/> (the port's print-line substitute).</item>
/// </list>
/// </remarks>
public class MReportLine : X_PA_ReportLine
{
    /// <summary>Line type: segment value.</summary>
    public const string LINETYPE_SegmentValue = "S";

    /// <summary>Line type: calculation.</summary>
    public const string LINETYPE_Calculation = "C";

    /// <summary>Line type: tabbed text.</summary>
    public const string LINETYPE_TabbedText = "T";

    /// <summary>Line type: customized line.</summary>
    public const string LINETYPE_CustomizedLine = "L";

    /// <summary>Line type: blank line.</summary>
    public const string LINETYPE_BlankLine = "B";

    /// <summary>Calculation type: add.</summary>
    public const string CALCULATIONTYPE_AddOp1PlusOp2 = "A";

    /// <summary>Calculation type: subtract.</summary>
    public const string CALCULATIONTYPE_SubtractOp1_Op2 = "S";

    /// <summary>Calculation type: percentage.</summary>
    public const string CALCULATIONTYPE_PercentageOp1OfOp2 = "P";

    /// <summary>Calculation type: add range.</summary>
    public const string CALCULATIONTYPE_AddRangeOp1ToOp2 = "R";

    /// <summary>Amount type: balance, expected sign.</summary>
    public const string PAAMOUNTTYPE_BalanceExpectedSign = "B";

    /// <summary>Amount type: credit only.</summary>
    public const string PAAMOUNTTYPE_CreditOnly = "C";

    /// <summary>Amount type: debit only.</summary>
    public const string PAAMOUNTTYPE_DebitOnly = "D";

    /// <summary>Amount type: quantity, expected sign.</summary>
    public const string PAAMOUNTTYPE_QuantityExpectedSign = "Q";

    /// <summary>Amount type: balance, accounted sign.</summary>
    public const string PAAMOUNTTYPE_BalanceAccountedSign = "S";

    /// <summary>Amount type: quantity, accounted sign.</summary>
    public const string PAAMOUNTTYPE_QuantityAccountedSign = "R";

    /// <summary>Period type: total.</summary>
    public const string PAPERIODTYPE_Total = "T";

    /// <summary>Period type: year.</summary>
    public const string PAPERIODTYPE_Year = "Y";

    /// <summary>Period type: period.</summary>
    public const string PAPERIODTYPE_Period = "P";

    /// <summary>Period type: natural.</summary>
    public const string PAPERIODTYPE_Natural = "N";

    /// <summary>Posting type: actual.</summary>
    public const string POSTINGTYPE_Actual = "A";

    /// <summary>Posting type: budget.</summary>
    public const string POSTINGTYPE_Budget = "B";

    /// <summary>Posting type: commitment.</summary>
    public const string POSTINGTYPE_Commitment = "E";

    /// <summary>Posting type: statistical.</summary>
    public const string POSTINGTYPE_Statistical = "S";

    /// <summary>Posting type: reservation.</summary>
    public const string POSTINGTYPE_Reservation = "R";

    /// <summary>Underline stroke: solid.</summary>
    public const string UNDERLINESTROKETYPE_Solid = "s";

    /// <summary>Underline stroke: double solid.</summary>
    public const string UNDERLINESTROKETYPE_DoubleSolid = "d_s";

    /// <summary>Underline stroke: dotted.</summary>
    public const string UNDERLINESTROKETYPE_Dotted = "d";

    /// <summary>Underline stroke: double dotted.</summary>
    public const string UNDERLINESTROKETYPE_DoubleDotted = "d_d";

    /// <summary>Underline stroke: dashed.</summary>
    public const string UNDERLINESTROKETYPE_Dashed = "D";

    /// <summary>Underline stroke: double dashed.</summary>
    public const string UNDERLINESTROKETYPE_DoubleDashed = "d_D";

    /// <summary>Overline stroke: solid.</summary>
    public const string OVERLINESTROKETYPE_Solid = "s";

    /// <summary>Overline stroke: double solid.</summary>
    public const string OVERLINESTROKETYPE_DoubleSolid = "d_s";

    /// <summary>Overline stroke: dotted.</summary>
    public const string OVERLINESTROKETYPE_Dotted = "d";

    /// <summary>Overline stroke: double dotted.</summary>
    public const string OVERLINESTROKETYPE_DoubleDotted = "d_d";

    /// <summary>Overline stroke: dashed.</summary>
    public const string OVERLINESTROKETYPE_Dashed = "D";

    /// <summary>Overline stroke: double dashed.</summary>
    public const string OVERLINESTROKETYPE_DoubleDashed = "d_D";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MReportLine));

    private MReportSource[]? sources;
    private string? whereClause;
    private string? m_selectClauseCombination;
    private readonly List<string> combinationGroupBy = [];
    private StrokeSpec? underline_Stroke;
    private StrokeSpec? overline_Stroke;

    /// <summary>Loads a report line by ID.</summary>
    public MReportLine(IDictionary<string, object?> ctx, int paReportLineId, string? trxName = null)
        : base(ctx, paReportLineId, trxName)
    {
        if (paReportLineId == 0)
        {
            SeqNo = 0;
            IsPrinted = "N";
        }
        else
        {
            LoadSources();
        }
    }

    /// <summary>Creates a report line from the current reader row.</summary>
    public MReportLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        LoadSources();
    }

    private void LoadSources()
    {
        var list = new Query(GetCtx(), I_PA_ReportSource.Table_Name, "PA_ReportLine_ID = ?", Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("PA_ReportLine_ID")))
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .List<MReportSource>();
        //
        sources = [.. list];
        Log.Finest("ID=" + Get_ValueAsInt(GetColumnIndex("PA_ReportLine_ID")) + " - Size=" + list.Count);
    }

    /// <summary>The sources of the line.</summary>
    public MReportSource[] GetSources() => sources ?? [];

    /// <summary>Prints the line and its sources to the console.</summary>
    public void List()
    {
        Console.WriteLine("- " + ToString());
        if (sources is null)
        {
            return;
        }

        foreach (var source in sources)
        {
            Console.WriteLine("  - " + source);
        }
    }

    /// <summary>The single source column name, or <see langword="null"/> when ambiguous.</summary>
    public string? GetSourceColumnName()
    {
        string? columnName = null;
        foreach (var source in GetSources())
        {
            var col = "CO".Equals(source.ElementType)
                ? source.GetCombinationKey()
                : MAcctSchemaElement.GetColumnName(source.ElementType);
            if (string.IsNullOrEmpty(columnName))
            {
                columnName = col;
            }
            else if (!columnName.Equals(col))
            {
                Log.Config("More than one: " + columnName + " - " + col);
                return null;
            }
        }

        return columnName;
    }

    /// <summary>The value query of the first source.</summary>
    public string? GetSourceValueQuery()
    {
        var s = GetSources();
        return s.Length > 0 ? MAcctSchemaElement.GetValueQuery(s[0].ElementType) : null;
    }

    /// <summary>The select clause of the line.</summary>
    public string GetSelectClause(bool withSum)
    {
        var at = PAAmountType is { Length: > 0 } amountType ? amountType[..1] : ""; // first letter
        var sb = new System.Text.StringBuilder();
        if (withSum)
        {
            sb.Append("SUM(");
        }

        if (PAAMOUNTTYPE_BalanceExpectedSign.Equals(at))
        {
            sb.Append("acctBalance(Account_ID,AmtAcctDr,AmtAcctCr)");
        }
        else if (PAAMOUNTTYPE_BalanceAccountedSign.Equals(at))
        {
            sb.Append("AmtAcctDr-AmtAcctCr");
        }
        else if (PAAMOUNTTYPE_CreditOnly.Equals(at))
        {
            sb.Append("AmtAcctCr");
        }
        else if (PAAMOUNTTYPE_DebitOnly.Equals(at))
        {
            sb.Append("AmtAcctDr");
        }
        else if (PAAMOUNTTYPE_QuantityAccountedSign.Equals(at))
        {
            sb.Append("Qty");
        }
        else if (PAAMOUNTTYPE_QuantityExpectedSign.Equals(at))
        {
            sb.Append("acctBalance(Account_ID,Qty,0)");
        }
        else
        {
            Log.Log(LogLevel.Severe, "AmountType=" + PAAmountType + ", at=" + at);
            return "NULL";
        }

        if (withSum)
        {
            sb.Append(')');
        }

        return sb.ToString();
    }

    /// <summary>Whether the line is a period line.</summary>
    public bool IsPeriod() => PAPERIODTYPE_Period.Equals(PAPeriodType);

    /// <summary>Whether the line is a year line.</summary>
    public bool IsYear() => PAPERIODTYPE_Year.Equals(PAPeriodType);

    /// <summary>Whether the line is a total line.</summary>
    public bool IsTotal() => PAPERIODTYPE_Total.Equals(PAPeriodType);

    /// <summary>Whether the line is a natural-balance line.</summary>
    public bool IsNatural() => PAPERIODTYPE_Natural.Equals(PAPeriodType);

    /// <summary>The where clause of the line.</summary>
    public string GetWhereClause(int paHierarchyId, string? optionalPostingType)
    {
        if (sources is null)
        {
            return "";
        }

        if (whereClause is null)
        {
            // Only one.
            if (sources.Length == 0)
            {
                whereClause = "";
            }
            else if (sources.Length == 1)
            {
                whereClause = sources[0].GetWhereClause(paHierarchyId);
            }
            else
            {
                // Multiple.
                var sb = new System.Text.StringBuilder("(");
                for (var i = 0; i < sources.Length; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(" OR ");
                    }

                    sb.Append(sources[i].GetWhereClause(paHierarchyId));
                }

                sb.Append(')');
                whereClause = sb.ToString();
            }

            if (!Compiere.Util.Util.IsEmpty(optionalPostingType))
            {
                if (whereClause.Length > 0)
                {
                    whereClause += " AND ";
                }

                whereClause += optionalPostingType;
            }
            else
            {
                // Posting type.
                if (!Compiere.Util.Util.IsEmpty(PostingType))
                {
                    if (whereClause.Length > 0)
                    {
                        whereClause += " AND ";
                    }

                    whereClause += "PostingType='" + PostingType + "'";
                    // globalqss - CarlosRuiz
                    if (POSTINGTYPE_Budget.Equals(PostingType))
                    {
                        if (Get_ValueAsInt(GetColumnIndex("GL_Budget_ID")) > 0)
                        {
                            whereClause += " AND GL_Budget_ID=" + Get_ValueAsInt(GetColumnIndex("GL_Budget_ID"));
                        }
                    }
                    // end globalqss
                }
            }

            Log.Fine(whereClause);
        }

        return whereClause;
    }

    /// <summary>Whether the line has a posting type.</summary>
    public bool IsPostingType() => !Compiere.Util.Util.IsEmpty(PostingType);

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MReportLine[")
            .Append(GetID()).Append(" - ").Append(Name).Append(" - ").Append(Description)
            .Append(", SeqNo=").Append(SeqNo).Append(", AmountType=").Append(PAAmountType)
            .Append(", PeriodType=").Append(PAPeriodType)
            .Append(" - LineType=").Append(LineType);
        if (IsLineTypeCalculation())
        {
            sb.Append(" - Calculation=").Append(CalculationType)
                .Append(" - ").Append(Get_ValueAsInt(GetColumnIndex("Oper_1_ID")))
                .Append(" - ").Append(Get_ValueAsInt(GetColumnIndex("Oper_2_ID")));
        }
        else // SegmentValue
        {
            sb.Append(" - SegmentValue - PostingType=").Append(PostingType)
                .Append(", AmountType=").Append(PAAmountType)
                .Append(", PeriodType=").Append(PAPeriodType);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Whether the line type is calculation.</summary>
    public bool IsLineTypeCalculation() => LINETYPE_Calculation.Equals(LineType);

    /// <summary>Whether the line type is segment value.</summary>
    public bool IsLineTypeSegmentValue() => LINETYPE_SegmentValue.Equals(LineType);

    /// <summary>Whether the calculation type is a range.</summary>
    public bool IsCalculationTypeRange() => CALCULATIONTYPE_AddRangeOp1ToOp2.Equals(CalculationType);

    /// <summary>Whether the calculation type is addition.</summary>
    public bool IsCalculationTypeAdd() => CALCULATIONTYPE_AddOp1PlusOp2.Equals(CalculationType);

    /// <summary>Whether the calculation type is subtraction.</summary>
    public bool IsCalculationTypeSubtract() => CALCULATIONTYPE_SubtractOp1_Op2.Equals(CalculationType);

    /// <summary>Whether the calculation type is a percentage.</summary>
    public bool IsCalculationTypePercent() => CALCULATIONTYPE_PercentageOp1OfOp2.Equals(CalculationType);

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (LINETYPE_SegmentValue.Equals(LineType))
        {
            if (CalculationType is not null)
            {
                Set_ValueNoCheck("CalculationType", null);
            }

            if (Get_ValueAsInt(GetColumnIndex("Oper_1_ID")) != 0)
            {
                Set_ValueNoCheck("Oper_1_ID", 0);
            }

            if (Get_ValueAsInt(GetColumnIndex("Oper_2_ID")) != 0)
            {
                Set_ValueNoCheck("Oper_2_ID", 0);
            }
        }

        return true;
    }

    /// <summary>Copies the line into a line set.</summary>
    public static MReportLine Copy(IDictionary<string, object?> ctx, int adClientId, int adOrgId,
        int paReportLineSetId, MReportLine source, string? trxName)
    {
        var retValue = new MReportLine(ctx, 0, trxName);
        CopyValues(source, retValue);
        retValue.SetClientOrg(adClientId, adOrgId);
        //
        retValue.Set_ValueNoCheck("PA_ReportLineSet_ID", paReportLineSetId);
        retValue.Set_ValueNoCheck("Oper_1_ID", 0);
        retValue.Set_ValueNoCheck("Oper_2_ID", 0);
        return retValue;
    }

    /// <summary>The combination select clause (`fb.…=x.…` joins).</summary>
    public string GetSelectClauseCombination()
    {
        if (sources is null)
        {
            return "";
        }

        if (m_selectClauseCombination is null)
        {
            if (sources.Length == 0)
            {
                m_selectClauseCombination = "";
            }
            else
            {
                var source = sources[0];
                var select = new System.Text.StringBuilder();
                void Add(string column, bool condition)
                {
                    if (!condition)
                    {
                        return;
                    }

                    select.Append(" AND fb.").Append(column).Append("=x.").Append(column);
                    combinationGroupBy.Add(column);
                }

                Add("AD_Org_ID", source.Org_ID != 0 || source.IsIncludeNullsOrg == "Y");
                Add(MReportSource.COLUMNNAME_AD_OrgTrx_ID,
                    source.AD_OrgTrx_ID != 0 || source.IsIncludeNullsOrgTrx == "Y");
                Add("Account_ID", source.C_ElementValue_ID != 0 || source.IsIncludeNullsElementValue == "Y");
                Add(MReportSource.COLUMNNAME_C_BPartner_ID,
                    source.C_BPartner_ID != 0 || source.IsIncludeNullsBPartner == "Y");
                Add(MReportSource.COLUMNNAME_M_Product_ID,
                    source.M_Product_ID != 0 || source.IsIncludeNullsProduct == "Y");
                Add("C_LocFrom_ID", source.C_Location_ID != 0 || source.IsIncludeNullsLocation == "Y");
                Add(MReportSource.COLUMNNAME_C_Project_ID,
                    source.C_Project_ID != 0 || source.IsIncludeNullsProject == "Y");
                Add(MReportSource.COLUMNNAME_C_SalesRegion_ID,
                    source.C_SalesRegion_ID != 0 || source.IsIncludeNullsSalesRegion == "Y");
                Add(MReportSource.COLUMNNAME_C_Activity_ID,
                    source.C_Activity_ID != 0 || source.IsIncludeNullsActivity == "Y");
                Add(MReportSource.COLUMNNAME_C_Campaign_ID,
                    source.C_Campaign_ID != 0 || source.IsIncludeNullsCampaign == "Y");
                Add(MReportSource.COLUMNNAME_UserElement1_ID,
                    source.Get_ValueAsInt(source.GetColumnIndex("UserElement1_ID")) != 0
                    || source.IsIncludeNullsUserElement1 == "Y");
                Add("User1_ID", source.Get_ValueAsInt(source.GetColumnIndex("User1_ID")) != 0
                                || source.Get_ValueAsBool(source.GetColumnIndex("IsIncludeNullsUserList1")));
                Add("User2_ID", source.Get_ValueAsInt(source.GetColumnIndex("User2_ID")) != 0
                                || source.Get_ValueAsBool(source.GetColumnIndex("IsIncludeNullsUserList2")));
                Add("User3_ID", source.Get_ValueAsInt(source.GetColumnIndex("User3_ID")) != 0
                                || source.Get_ValueAsBool(source.GetColumnIndex("IsIncludeNullsUserList3")));
                Add("User4_ID", source.Get_ValueAsInt(source.GetColumnIndex("User4_ID")) != 0
                                || source.Get_ValueAsBool(source.GetColumnIndex("IsIncludeNullsUserList4")));
                m_selectClauseCombination = select.ToString();
            }

            Log.Fine(m_selectClauseCombination);
        }

        return m_selectClauseCombination;
    }

    /// <summary>The group-by columns collected by the combination select clause.</summary>
    public List<string> GetCombinationGroupByColumns() => combinationGroupBy;

    private static float[] GetPatternDotted(float width) => [2 * width, 2 * width];

    private static float[] GetPatternDashed(float width) => [10 * width, 4 * width];

    /// <summary>The underline thickness (0, 1 or 2).</summary>
    public int GetUnderline()
    {
        var s = UnderlineStrokeType;
        if (UNDERLINESTROKETYPE_Dotted.Equals(s) || UNDERLINESTROKETYPE_Solid.Equals(s)
                                               || UNDERLINESTROKETYPE_Dashed.Equals(s))
        {
            return 1;
        }

        if (UNDERLINESTROKETYPE_DoubleDotted.Equals(s) || UNDERLINESTROKETYPE_DoubleSolid.Equals(s)
                                                       || UNDERLINESTROKETYPE_DoubleDashed.Equals(s))
        {
            return 2;
        }

        return 0;
    }

    /// <summary>The overline thickness (0, 1 or 2).</summary>
    public int GetOverline()
    {
        var s = OverlineStrokeType;
        if (OVERLINESTROKETYPE_Dotted.Equals(s) || OVERLINESTROKETYPE_Solid.Equals(s)
                                               || OVERLINESTROKETYPE_Dashed.Equals(s))
        {
            return 1;
        }

        if (OVERLINESTROKETYPE_DoubleDotted.Equals(s) || OVERLINESTROKETYPE_DoubleSolid.Equals(s)
                                                       || OVERLINESTROKETYPE_DoubleDashed.Equals(s))
        {
            return 2;
        }

        return 0;
    }

    /// <summary>The underline stroke.</summary>
    public StrokeSpec GetUnderlineStroke(decimal stroke)
    {
        if (underline_Stroke is not null)
        {
            return underline_Stroke;
        }

        var width = (float)stroke / 2;
        var t = UnderlineStrokeType;
        if (UNDERLINESTROKETYPE_Dotted.Equals(t) || UNDERLINESTROKETYPE_DoubleDotted.Equals(t))
        {
            underline_Stroke = new StrokeSpec(width, GetPatternDotted(width)); // . . .
        }
        else if (UNDERLINESTROKETYPE_Solid.Equals(t) || UNDERLINESTROKETYPE_DoubleSolid.Equals(t))
        {
            underline_Stroke = new StrokeSpec(width); // -
        }
        else if (UNDERLINESTROKETYPE_Dashed.Equals(t) || UNDERLINESTROKETYPE_DoubleDashed.Equals(t))
        {
            underline_Stroke = new StrokeSpec(width, GetPatternDashed(width)); // - -
        }

        return underline_Stroke ?? new StrokeSpec(width);
    }

    /// <summary>The overline stroke.</summary>
    public StrokeSpec GetOverlineStroke(decimal stroke)
    {
        if (overline_Stroke is not null)
        {
            return overline_Stroke;
        }

        var width = (float)stroke / 2;
        var t = OverlineStrokeType;
        // Java tests the UNDERLINE constants here (upstream bug preserved).
        if (UNDERLINESTROKETYPE_Dotted.Equals(t) || UNDERLINESTROKETYPE_DoubleDotted.Equals(t))
        {
            overline_Stroke = new StrokeSpec(width, GetPatternDotted(width)); // . . .
        }
        else if (UNDERLINESTROKETYPE_Solid.Equals(t) || UNDERLINESTROKETYPE_DoubleSolid.Equals(t))
        {
            overline_Stroke = new StrokeSpec(width); // -
        }
        else if (UNDERLINESTROKETYPE_Dashed.Equals(t) || UNDERLINESTROKETYPE_DoubleDashed.Equals(t))
        {
            overline_Stroke = new StrokeSpec(width, GetPatternDashed(width)); // - -
        }

        return overline_Stroke ?? new StrokeSpec(width);
    }
}
