using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Report source: the dimension restriction of a report line.
/// Port of <c>org.compiere.model.MReportSource</c>.
/// </summary>
/// <remarks>
/// The <c>ELEMENTTYPE_*</c> reference-list constants (<c>X_PA_ReportSource</c>) are declared here with the Java values.
/// The generated <c>IsIncludeNulls*</c> columns are Y/N strings where Java has boolean getters, so the port compares
/// them to <c>"Y"</c>.
/// </remarks>
public class MReportSource : X_PA_ReportSource
{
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

    /// <summary>Loads a report source by ID.</summary>
    public MReportSource(IDictionary<string, object?> ctx, int reportSourceId, string? trxName = null)
        : base(ctx, reportSourceId, trxName)
    {
    }

    /// <summary>Creates a report source from the current reader row.</summary>
    public MReportSource(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The SQL restriction of this source for a hierarchy.</summary>
    public string GetWhereClause(int hierarchyId)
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
        else if (ELEMENTTYPE_OrgTrx.Equals(elementType)) dimensionId = AD_OrgTrx_ID; // (re)uses Org_ID
        else if (ELEMENTTYPE_UserList1.Equals(elementType)) dimensionId = Get_ValueAsInt(GetColumnIndex("User1_ID"));
        else if (ELEMENTTYPE_UserList2.Equals(elementType)) dimensionId = Get_ValueAsInt(GetColumnIndex("User2_ID"));
        else if (ELEMENTTYPE_UserList3.Equals(elementType)) dimensionId = Get_ValueAsInt(GetColumnIndex("User3_ID"));
        else if (ELEMENTTYPE_UserList4.Equals(elementType)) dimensionId = Get_ValueAsInt(GetColumnIndex("User4_ID"));
        else if (ELEMENTTYPE_UserElement1.Equals(elementType))
            return "UserElement1_ID=" + Get_ValueAsInt(GetColumnIndex("UserElement1_ID")); // not tree
        else if (ELEMENTTYPE_UserElement2.Equals(elementType))
            return "UserElement2_ID=" + Get_ValueAsInt(GetColumnIndex("UserElement2_ID")); // not tree
        // Financial report source with type combination.
        else if (ELEMENTTYPE_Combination.Equals(elementType))
            return GetWhereCombination(hierarchyId);

        //
        return MReportTree.GetWhereClause(GetCtx(), hierarchyId, elementType, dimensionId);
    }

    private string GetWhereCombination(int hierarchyId)
    {
        var whcomb = new System.Text.StringBuilder();

        void Add(string column, int id, string treeElementType, bool includeNulls)
        {
            if (id > 0)
            {
                var whtree = MReportTree.GetWhereClause(GetCtx(), hierarchyId, treeElementType, id);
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

        // Drop the leading " AND ".
        var result = whcomb.ToString();
        if (result.Length > 5 && result.StartsWith(" AND ", StringComparison.Ordinal))
        {
            result = result[5..];
        }

        return result;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MReportSource[" + GetID() + " - " + Description + " - " + ElementType + "]";

    /// <summary>Copies a report source to a line.</summary>
    public static MReportSource Copy(IDictionary<string, object?> ctx, int clientId, int orgId, int reportLineId,
        MReportSource source, string? trxName)
    {
        var retValue = new MReportSource(ctx, 0, trxName);
        CopyValues(source, retValue);
        retValue.SetClientOrg(clientId, orgId);
        retValue.Set_ValueNoCheck("PA_ReportLine_ID", reportLineId);
        return retValue;
    }

    /// <summary>The combination key of the source (its dimension flag signature).</summary>
    public string GetCombinationKey()
    {
        var sb = new System.Text.StringBuilder();
        if (IsIncludeNullsElementValue == "Y") sb.Append('A');
        if (Org_ID != 0) sb.Append('B');
        if (IsIncludeNullsOrg == "Y") sb.Append('C');
        if (AD_OrgTrx_ID != 0) sb.Append('D');
        if (IsIncludeNullsOrgTrx == "Y") sb.Append('E');
        if (C_BPartner_ID != 0) sb.Append('F');
        if (IsIncludeNullsBPartner == "Y") sb.Append('G');
        if (M_Product_ID != 0) sb.Append('H');
        if (IsIncludeNullsProduct == "Y") sb.Append('I');
        if (C_Location_ID != 0) sb.Append('J');
        if (IsIncludeNullsLocation == "Y") sb.Append('K');
        if (C_Project_ID != 0) sb.Append('L');
        if (IsIncludeNullsProject == "Y") sb.Append('M');
        if (C_SalesRegion_ID != 0) sb.Append('N');
        if (IsIncludeNullsSalesRegion == "Y") sb.Append('O');
        if (C_Activity_ID != 0) sb.Append('P');
        if (IsIncludeNullsActivity == "Y") sb.Append('Q');
        if (C_Campaign_ID != 0) sb.Append('R');
        if (IsIncludeNullsCampaign == "Y") sb.Append('S');
        if (Get_ValueAsInt(GetColumnIndex("UserElement1_ID")) != 0) sb.Append('T');
        if (IsIncludeNullsUserElement1 == "Y") sb.Append('U');
        if (Get_ValueAsInt(GetColumnIndex("User1_ID")) != 0) sb.Append('V');
        if (Get_ValueAsBool(GetColumnIndex("IsIncludeNullsUserList1"))) sb.Append('W');
        if (Get_ValueAsInt(GetColumnIndex("User2_ID")) != 0) sb.Append('X');
        if (Get_ValueAsBool(GetColumnIndex("IsIncludeNullsUserList2"))) sb.Append('Y');
        if (C_ElementValue_ID != 0) sb.Append('Z');
        return sb.ToString();
    }
}
