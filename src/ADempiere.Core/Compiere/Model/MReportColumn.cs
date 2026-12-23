using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Report column definition (amount type, period type, sources and calculations).
/// Port of <c>org.compiere.model.MReportColumn</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item>The <c>PAAMOUNTTYPE_*</c>, <c>PAPERIODTYPE_*</c>, <c>COLUMNTYPE_*</c>, <c>CALCULATIONTYPE_*</c> and
/// <c>ELEMENTTYPE_*</c> reference-list constants are declared here with the Java values.</item>
/// <item>Java overrides <c>getElementType()</c>, <c>getCalculationType()</c> and <c>getRelativePeriod()</c> to return
/// <see langword="null"/> outside their column type; C# properties cannot express that override, so the conditional
/// variants are exposed as <see cref="GetElementTypeLogical"/>, <see cref="GetCalculationTypeLogical"/> and
/// <see cref="GetRelativePeriodLogical"/> (used by the report line).</item>
/// </list>
/// </remarks>
public class MReportColumn : X_PA_ReportColumn
{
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

    /// <summary>Column type: relative period.</summary>
    public const string COLUMNTYPE_RelativePeriod = "R";

    /// <summary>Column type: calculation.</summary>
    public const string COLUMNTYPE_Calculation = "C";

    /// <summary>Column type: segment value.</summary>
    public const string COLUMNTYPE_SegmentValue = "S";

    /// <summary>Calculation type: add.</summary>
    public const string CALCULATIONTYPE_AddOp1PlusOp2 = "A";

    /// <summary>Calculation type: subtract.</summary>
    public const string CALCULATIONTYPE_SubtractOp1_Op2 = "S";

    /// <summary>Calculation type: percentage.</summary>
    public const string CALCULATIONTYPE_PercentageOp1OfOp2 = "P";

    /// <summary>Calculation type: add range.</summary>
    public const string CALCULATIONTYPE_AddRangeOp1ToOp2 = "R";

    /// <summary>Element type: account.</summary>
    public const string ELEMENTTYPE_Account = "AC";

    /// <summary>Element type: activity.</summary>
    public const string ELEMENTTYPE_Activity = "AY";

    /// <summary>Element type: business partner.</summary>
    public const string ELEMENTTYPE_BPartner = "BP";

    /// <summary>Element type: location from.</summary>
    public const string ELEMENTTYPE_LocationFrom = "LF";

    /// <summary>Element type: location to.</summary>
    public const string ELEMENTTYPE_LocationTo = "LT";

    /// <summary>Element type: campaign.</summary>
    public const string ELEMENTTYPE_Campaign = "MC";

    /// <summary>Element type: organization.</summary>
    public const string ELEMENTTYPE_Organization = "OO";

    /// <summary>Element type: organization transaction.</summary>
    public const string ELEMENTTYPE_OrgTrx = "OT";

    /// <summary>Element type: project.</summary>
    public const string ELEMENTTYPE_Project = "PJ";

    /// <summary>Element type: product.</summary>
    public const string ELEMENTTYPE_Product = "PR";

    /// <summary>Element type: sub-account.</summary>
    public const string ELEMENTTYPE_SubAccount = "SA";

    /// <summary>Element type: sales region.</summary>
    public const string ELEMENTTYPE_SalesRegion = "SR";

    /// <summary>Element type: user list 1.</summary>
    public const string ELEMENTTYPE_UserList1 = "U1";

    /// <summary>Element type: user list 2.</summary>
    public const string ELEMENTTYPE_UserList2 = "U2";

    /// <summary>Element type: user list 3.</summary>
    public const string ELEMENTTYPE_UserList3 = "U3";

    /// <summary>Element type: user list 4.</summary>
    public const string ELEMENTTYPE_UserList4 = "U4";

    /// <summary>Element type: user element 1.</summary>
    public const string ELEMENTTYPE_UserElement1 = "X1";

    /// <summary>Element type: user element 2.</summary>
    public const string ELEMENTTYPE_UserElement2 = "X2";

    /// <summary>Element type: combination.</summary>
    public const string ELEMENTTYPE_Combination = "CO";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MReportColumn));

    private MReportSource[]? m_sources;
    private string? m_whereClause;

    /// <summary>Loads a report column by ID.</summary>
    public MReportColumn(IDictionary<string, object?> ctx, int paReportColumnId, string? trxName = null)
        : base(ctx, paReportColumnId, trxName)
    {
        if (paReportColumnId == 0)
        {
            IsPrinted = "Y";
            SeqNo = 0;
        }
        else
        {
            LoadSources();
        }
    }

    /// <summary>Creates a report column from the current reader row.</summary>
    public MReportColumn(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
        LoadSources();
    }

    private void LoadSources()
    {
        var list = new Query(GetCtx(), I_PA_ReportSource.Table_Name, "PA_ReportColumn_ID = ?", Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("PA_ReportColumn_ID")))
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .List<MReportSource>();
        //
        m_sources = [.. list];
        Log.Finest("ID=" + Get_ValueAsInt(GetColumnIndex("PA_ReportColumn_ID")) + " - Size=" + list.Count);
    }

    /// <summary>The sources of the column.</summary>
    public MReportSource[] GetSources() => m_sources ?? [];

    /// <summary>Whether the column has sources.</summary>
    public bool IsWithSources() => GetSources().Length > 0;

    /// <summary>Prints the column and its sources to the console.</summary>
    public void List()
    {
        Console.WriteLine("- " + ToString());
        if (m_sources is null)
        {
            return;
        }

        foreach (var source in m_sources)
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
            var col = MAcctSchemaElement.GetColumnName(source.ElementType);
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
        var sources = GetSources();
        return sources.Length > 0 ? MAcctSchemaElement.GetValueQuery(sources[0].ElementType) : null;
    }

    /// <summary>The select clause of the column.</summary>
    public string GetSelectClause(bool withSum)
    {
        var amountType = PAAmountType; // first character
        var sb = new System.Text.StringBuilder();
        if (withSum)
        {
            sb.Append("SUM(");
        }

        if (PAAMOUNTTYPE_BalanceExpectedSign.Equals(amountType))
        {
            sb.Append("acctBalance(Account_ID,AmtAcctDr,AmtAcctCr)");
        }
        else if (PAAMOUNTTYPE_BalanceAccountedSign.Equals(amountType))
        {
            sb.Append("AmtAcctDr-AmtAcctCr");
        }
        else if (PAAMOUNTTYPE_CreditOnly.Equals(amountType))
        {
            sb.Append("AmtAcctCr");
        }
        else if (PAAMOUNTTYPE_DebitOnly.Equals(amountType))
        {
            sb.Append("AmtAcctDr");
        }
        else if (PAAMOUNTTYPE_QuantityAccountedSign.Equals(amountType))
        {
            sb.Append("Qty");
        }
        else if (PAAMOUNTTYPE_QuantityExpectedSign.Equals(amountType))
        {
            sb.Append("acctBalance(Account_ID,Qty,0)");
        }
        else
        {
            Log.Log(LogLevel.Severe, "AmountType=" + PAAmountType + ", at=" + amountType);
            return "NULL";
        }

        if (withSum)
        {
            sb.Append(')');
        }

        return sb.ToString();
    }

    /// <summary>Whether the column is a period column.</summary>
    public bool IsPeriod() => PAPERIODTYPE_Period.Equals(PAPeriodType);

    /// <summary>Whether the column is a year column.</summary>
    public bool IsYear() => PAPERIODTYPE_Year.Equals(PAPeriodType);

    /// <summary>Whether the column is a total column.</summary>
    public bool IsTotal() => PAPERIODTYPE_Total.Equals(PAPeriodType);

    /// <summary>Whether the column is a natural-balance column.</summary>
    public bool IsNatural() => PAPERIODTYPE_Natural.Equals(PAPeriodType);

    /// <summary>The where clause of the column.</summary>
    public string GetWhereClause(int paHierarchyId)
    {
        var sources = GetSources();
        if (m_sources is null && !IsColumnTypeSegmentValue())
        {
            return "";
        }

        if (m_whereClause is null)
        {
            // Only one.
            if (sources.Length == 0)
            {
                m_whereClause = "";
            }
            else if (sources.Length == 1)
            {
                m_whereClause = " AND " + sources[0].GetWhereClause(paHierarchyId);
            }
            else
            {
                // Multiple.
                var sb = new System.Text.StringBuilder(" AND (");
                for (var i = 0; i < sources.Length; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(" OR ");
                    }

                    sb.Append(sources[i].GetWhereClause(paHierarchyId));
                }

                sb.Append(')');
                m_whereClause = sb.ToString();
            }
        }

        if (IsColumnTypeSegmentValue())
        {
            var elementType = ElementType;
            // ID for tree leaf value.
            var dimensionId = 0;
            //
            if (ELEMENTTYPE_Account.Equals(elementType)) dimensionId = C_ElementValue_ID;
            else if (ELEMENTTYPE_Activity.Equals(elementType)) dimensionId = C_Activity_ID;
            else if (ELEMENTTYPE_BPartner.Equals(elementType)) dimensionId = C_BPartner_ID;
            else if (ELEMENTTYPE_Campaign.Equals(elementType)) dimensionId = C_Campaign_ID;
            else if (ELEMENTTYPE_LocationFrom.Equals(elementType)) dimensionId = C_Location_ID;
            else if (ELEMENTTYPE_LocationTo.Equals(elementType)) dimensionId = C_Location_ID;
            else if (ELEMENTTYPE_Organization.Equals(elementType)) dimensionId = Org_ID;
            else if (ELEMENTTYPE_Product.Equals(elementType)) dimensionId = M_Product_ID;
            else if (ELEMENTTYPE_Project.Equals(elementType)) dimensionId = C_Project_ID;
            else if (ELEMENTTYPE_SalesRegion.Equals(elementType)) dimensionId = C_SalesRegion_ID;
            else if (ELEMENTTYPE_OrgTrx.Equals(elementType)) dimensionId = Org_ID; // (re)uses Org_ID
            else if (ELEMENTTYPE_UserList1.Equals(elementType)) dimensionId = Get_ValueAsInt(GetColumnIndex("User1_ID"));
            else if (ELEMENTTYPE_UserList2.Equals(elementType)) dimensionId = Get_ValueAsInt(GetColumnIndex("User2_ID"));
            else if (ELEMENTTYPE_UserList3.Equals(elementType)) dimensionId = Get_ValueAsInt(GetColumnIndex("User3_ID"));
            else if (ELEMENTTYPE_UserList4.Equals(elementType)) dimensionId = Get_ValueAsInt(GetColumnIndex("User4_ID"));
            else if (ELEMENTTYPE_UserElement1.Equals(elementType))
                return " AND UserElement1_ID=" + Get_ValueAsInt(GetColumnIndex("UserElement1_ID")); // not tree
            else if (ELEMENTTYPE_UserElement2.Equals(elementType))
                return " AND UserElement2_ID=" + Get_ValueAsInt(GetColumnIndex("UserElement2_ID")); // not tree
            else if (ELEMENTTYPE_Combination.Equals(elementType))
                return GetWhereCombination(paHierarchyId);
            else
                Log.Warning("Unsupported Element Type=" + elementType);

            if (dimensionId == 0)
            {
                Log.Fine("No Restrictions - No ID for EntityType=" + elementType);
                return m_whereClause;
            }

            m_whereClause += " AND " + MReportTree.GetWhereClause(GetCtx(), paHierarchyId, elementType, dimensionId);
        }

        return m_whereClause;
    }

    private string GetWhereCombination(int paHierarchyId)
    {
        var whcomb = new System.Text.StringBuilder();

        void Add(string column, int id, string treeElementType, bool includeNulls)
        {
            if (id > 0)
            {
                var whtree = MReportTree.GetWhereClause(GetCtx(), paHierarchyId, treeElementType, id);
                if (includeNulls) whcomb.Append(" AND (").Append(column).Append(" IS NULL OR ").Append(whtree).Append(')');
                else whcomb.Append(" AND ").Append(whtree);
            }
            else if (includeNulls)
            {
                whcomb.Append(" AND ").Append(column).Append(" IS NULL");
            }
        }

        Add("Account_ID", C_ElementValue_ID, ELEMENTTYPE_Account, IsIncludeNullsElementValue == "Y");
        Add("C_Activity_ID", C_Activity_ID, ELEMENTTYPE_Activity, IsIncludeNullsActivity == "Y");
        Add("C_BPartner_ID", C_BPartner_ID, ELEMENTTYPE_BPartner, IsIncludeNullsBPartner == "Y");
        Add("C_Campaign_ID", C_Campaign_ID, ELEMENTTYPE_Campaign, IsIncludeNullsCampaign == "Y");
        Add("C_LocFrom_ID", C_Location_ID, ELEMENTTYPE_LocationFrom, IsIncludeNullsLocation == "Y");
        Add("AD_Org_ID", Org_ID, ELEMENTTYPE_Organization, IsIncludeNullsOrg == "Y");
        Add("AD_OrgTrx_ID", AD_OrgTrx_ID, ELEMENTTYPE_OrgTrx, IsIncludeNullsOrgTrx == "Y");
        Add("M_Product_ID", M_Product_ID, ELEMENTTYPE_Product, IsIncludeNullsProduct == "Y");
        Add("C_Project_ID", C_Project_ID, ELEMENTTYPE_Project, IsIncludeNullsProject == "Y");
        Add("C_SalesRegion_ID", C_SalesRegion_ID, ELEMENTTYPE_SalesRegion, IsIncludeNullsSalesRegion == "Y");
        Add("UserElement1_ID", Get_ValueAsInt(GetColumnIndex("UserElement1_ID")), ELEMENTTYPE_UserElement1,
            IsIncludeNullsUserElement1 == "Y");
        Add("UserElement2_ID", Get_ValueAsInt(GetColumnIndex("UserElement2_ID")), ELEMENTTYPE_UserElement2,
            IsIncludeNullsUserElement2 == "Y");
        Add("User1_ID", Get_ValueAsInt(GetColumnIndex("User1_ID")), ELEMENTTYPE_UserList1,
            Get_ValueAsString(GetColumnIndex("IsIncludeNullsUserList1")) == "Y");
        Add("User2_ID", Get_ValueAsInt(GetColumnIndex("User2_ID")), ELEMENTTYPE_UserList2,
            Get_ValueAsString(GetColumnIndex("IsIncludeNullsUserList2")) == "Y");
        Add("User3_ID", Get_ValueAsInt(GetColumnIndex("User3_ID")), ELEMENTTYPE_UserList3,
            Get_ValueAsString(GetColumnIndex("IsIncludeNullsUserList3")) == "Y");
        Add("User4_ID", Get_ValueAsInt(GetColumnIndex("User4_ID")), ELEMENTTYPE_UserList4,
            Get_ValueAsString(GetColumnIndex("IsIncludeNullsUserList4")) == "Y");

        return whcomb.ToString();
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MReportColumn[")
            .Append(GetID()).Append(" - ").Append(Name).Append(" - ").Append(Description)
            .Append(", SeqNo=").Append(SeqNo).Append(", AmountType=").Append(PAAmountType)
            .Append(", PeriodType=").Append(PAPeriodType)
            .Append(", CurrencyType=").Append(CurrencyType).Append('/').Append(C_Currency_ID)
            .Append(" - ColumnType=").Append(ColumnType);
        if (IsColumnTypeCalculation())
        {
            sb.Append(" - Calculation=").Append(CalculationType)
                .Append(" - ").Append(Get_ValueAsInt(GetColumnIndex("Oper_1_ID")))
                .Append(" - ").Append(Get_ValueAsInt(GetColumnIndex("Oper_2_ID")));
        }
        else if (IsColumnTypeRelativePeriod())
        {
            sb.Append(" - Period=").Append(Get_ValueAsDecimal(GetColumnIndex("RelativePeriod")));
        }
        else
        {
            sb.Append(" - SegmentValue ElementType=").Append(ElementType);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Whether the calculation type is a range.</summary>
    public bool IsCalculationTypeRange() => CALCULATIONTYPE_AddRangeOp1ToOp2.Equals(CalculationType);

    /// <summary>Whether the calculation type is addition.</summary>
    public bool IsCalculationTypeAdd() => CALCULATIONTYPE_AddOp1PlusOp2.Equals(CalculationType);

    /// <summary>Whether the calculation type is subtraction.</summary>
    public bool IsCalculationTypeSubtract() => CALCULATIONTYPE_SubtractOp1_Op2.Equals(CalculationType);

    /// <summary>Whether the calculation type is a percentage.</summary>
    public bool IsCalculationTypePercent() => CALCULATIONTYPE_PercentageOp1OfOp2.Equals(CalculationType);

    /// <summary>Whether the column type is calculation.</summary>
    public bool IsColumnTypeCalculation() => COLUMNTYPE_Calculation.Equals(ColumnType);

    /// <summary>Whether the column type is a relative period.</summary>
    public bool IsColumnTypeRelativePeriod() => COLUMNTYPE_RelativePeriod.Equals(ColumnType);

    /// <summary>Whether the column type is a segment value.</summary>
    public bool IsColumnTypeSegmentValue() => COLUMNTYPE_SegmentValue.Equals(ColumnType);

    /// <summary>The relative period as an integer.</summary>
    public int GetRelativePeriodAsInt()
        => (int)(Get_ValueAsDecimal(GetColumnIndex("RelativePeriod")) ?? 0m);

    /// <summary>The relative period (only for relative-period and segment-value columns).</summary>
    public decimal? GetRelativePeriodLogical()
        => IsColumnTypeRelativePeriod() || IsColumnTypeSegmentValue()
            ? Get_ValueAsDecimal(GetColumnIndex("RelativePeriod"))
            : null;

    /// <summary>The element type (only for segment-value columns).</summary>
    public string? GetElementTypeLogical()
        => IsColumnTypeSegmentValue() ? ElementType : null;

    /// <summary>The calculation type (only for calculation columns).</summary>
    public string? GetCalculationTypeLogical()
        => IsColumnTypeCalculation() ? CalculationType : null;

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Validate type.
        var ct = ColumnType;
        if (ct == COLUMNTYPE_RelativePeriod)
        {
            Set_ValueNoCheck("ElementType", null);
            Set_ValueNoCheck("CalculationType", null);
        }
        else if (ct == COLUMNTYPE_Calculation)
        {
            Set_ValueNoCheck("ElementType", null);
            Set_ValueNoCheck("RelativePeriod", null);
        }
        else if (ct == COLUMNTYPE_SegmentValue)
        {
            Set_ValueNoCheck("CalculationType", null);
        }

        return true;
    }

    /// <summary>Copies the column into a column set.</summary>
    public static MReportColumn Copy(IDictionary<string, object?> ctx, int adClientId, int adOrgId,
        int paReportColumnSetId, MReportColumn source, string? trxName)
    {
        var retValue = new MReportColumn(ctx, 0, trxName);
        CopyValues(source, retValue);
        retValue.SetClientOrg(adClientId, adOrgId);
        //
        retValue.Set_ValueNoCheck("PA_ReportColumnSet_ID", paReportColumnSetId); // parent
        retValue.Set_ValueNoCheck("Oper_1_ID", 0);
        retValue.Set_ValueNoCheck("Oper_2_ID", 0);
        return retValue;
    }
}
