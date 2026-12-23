using Adempiere.Core.Domains.Models;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Acct.Core;

/// <summary>
/// Account combination (valid combination) with its value/description derivation.
/// Port of <c>org.compiere.model.MAccount</c>.
/// </summary>
public partial class MAccount : X_C_ValidCombination
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MAccount));
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAccount));

    private MElementValue? m_accountEV;

    /// <summary>Gets (or creates) the account combination for the given dimensions.</summary>
    [Obsolete("Use the overload with all dimensions")]
    public static MAccount? Get(IDictionary<string, object?> ctx,
        int adClientId, int adOrgId, int cAcctSchemaId,
        int accountId, int cSubAcctId,
        int mProductId, int cBPartnerId, int adOrgTrxId,
        int cLocFromId, int cLocToId, int cSalesRegionId,
        int cProjectId, int cCampaignId, int cActivityId,
        int user1Id, int user2Id, int userElement1Id, int userElement2Id)
        => Get(ctx, adClientId, adOrgId, cAcctSchemaId, accountId,
            cSubAcctId, mProductId, cBPartnerId, adOrgTrxId,
            cLocFromId, cLocToId, cSalesRegionId, cProjectId,
            cCampaignId, cActivityId, user1Id, user2Id, 0, 0,
            userElement1Id, userElement2Id, null);

    /// <summary>Gets (or creates) the account combination for the given dimensions.</summary>
    public static MAccount? Get(IDictionary<string, object?> ctx,
        int clientId, int orgId, int acctSchemaId,
        int accountId, int subAcctId,
        int productId, int partnerId, int orgTrxId,
        int locFromId, int locToId, int salesRegionId,
        int projectId, int campaignId, int activityId,
        int user1Id, int user2Id, int user3Id, int user4Id, int userElement1Id, int userElement2Id,
        string? trxName)
    {
        var whereClause = new System.Text.StringBuilder("AD_Client_ID=?" // #1
                                                       + " AND AD_Org_ID=?"
                                                       + " AND C_AcctSchema_ID=?"
                                                       + " AND Account_ID=?"); // #4
        var parameters = new List<object?> { clientId, orgId, acctSchemaId, accountId };

        void Optional(string column, int value)
        {
            if (value == 0)
            {
                whereClause.Append(" AND ").Append(column).Append(" IS NULL");
            }
            else
            {
                whereClause.Append(" AND ").Append(column).Append("=?");
                parameters.Add(value);
            }
        }

        // Optional fields.
        Optional("C_SubAcct_ID", subAcctId);
        Optional("M_Product_ID", productId);
        Optional("C_BPartner_ID", partnerId);
        Optional("AD_OrgTrx_ID", orgTrxId);
        Optional("C_LocFrom_ID", locFromId);
        Optional("C_LocTo_ID", locToId);
        Optional("C_SalesRegion_ID", salesRegionId);
        Optional("C_Project_ID", projectId);
        Optional("C_Campaign_ID", campaignId);
        Optional("C_Activity_ID", activityId);
        Optional("User1_ID", user1Id);
        Optional("User2_ID", user2Id);
        Optional("User3_ID", user3Id);
        Optional("User4_ID", user4Id);
        Optional("UserElement1_ID", userElement1Id);
        Optional("UserElement2_ID", userElement2Id);

        var existingAccount = new Query(ctx, Table_Name, whereClause.ToString(), trxName)
            .SetClient_ID()
            .SetParameters(parameters)
            .SetOnlyActiveRecords(true)
            .First<MAccount>();

        // Existing.
        if (existingAccount is not null)
        {
            return existingAccount;
        }

        // New.
        var newAccount = new MAccount(ctx, 0, trxName);
        newAccount.SetClientOrg(clientId, orgId);
        newAccount.Set_ValueNoCheck("C_AcctSchema_ID", acctSchemaId);
        newAccount.SetAccount_ID(accountId);
        // Optional accounting fields.
        newAccount.Set_ValueNoCheck("C_SubAcct_ID", subAcctId);
        newAccount.Set_ValueNoCheck("M_Product_ID", productId);
        newAccount.Set_ValueNoCheck("C_BPartner_ID", partnerId);
        newAccount.Set_ValueNoCheck("AD_OrgTrx_ID", orgTrxId);
        newAccount.Set_ValueNoCheck("C_LocFrom_ID", locFromId);
        newAccount.Set_ValueNoCheck("C_LocTo_ID", locToId);
        newAccount.Set_ValueNoCheck("C_SalesRegion_ID", salesRegionId);
        newAccount.Set_ValueNoCheck("C_Project_ID", projectId);
        newAccount.Set_ValueNoCheck("C_Campaign_ID", campaignId);
        newAccount.Set_ValueNoCheck("C_Activity_ID", activityId);
        newAccount.Set_ValueNoCheck("User1_ID", user1Id);
        newAccount.Set_ValueNoCheck("User2_ID", user2Id);
        newAccount.Set_ValueNoCheck("User3_ID", user3Id);
        newAccount.Set_ValueNoCheck("User4_ID", user4Id);
        newAccount.Set_ValueNoCheck("UserElement1_ID", userElement1Id);
        newAccount.Set_ValueNoCheck("UserElement2_ID", userElement2Id);

        if (!newAccount.Save())
        {
            s_log.Log(LogLevel.Severe, "Could not create new account - " + clientId + "/" + orgId);
            return null;
        }

        s_log.Fine("New: " + newAccount);
        return newAccount;
    }

    /// <summary>The account combination from a fact-acct record.</summary>
    public static MAccount? Get(X_Fact_Acct factAcct)
        => Get(factAcct.GetCtx(),
            factAcct.AD_Client_ID, factAcct.AD_Org_ID, factAcct.C_AcctSchema_ID,
            factAcct.Account_ID, factAcct.C_SubAcct_ID,
            factAcct.M_Product_ID, factAcct.C_BPartner_ID, factAcct.AD_OrgTrx_ID,
            factAcct.C_LocFrom_ID, factAcct.C_LocTo_ID, factAcct.C_SalesRegion_ID,
            factAcct.C_Project_ID, factAcct.C_Campaign_ID, factAcct.C_Activity_ID,
            factAcct.User1_ID, factAcct.User2_ID, factAcct.User3_ID, factAcct.User4_ID,
            factAcct.UserElement1_ID, factAcct.UserElement2_ID, factAcct.Get_TrxName());

    /// <summary>The default combination of a schema.</summary>
    public static MAccount GetDefault(IDictionary<string, object?> ctx, int acctSchemaId, bool optionalNull,
        string? trxName)
    {
        var acctSchema = new MAcctSchema(ctx, acctSchemaId, trxName);
        return GetDefault(acctSchema, optionalNull);
    }

    /// <summary>The default combination of a schema.</summary>
    public static MAccount GetDefault(MAcctSchema acctSchema, bool optionalNull)
    {
        var vc = new MAccount(acctSchema);
        // Active elements.
        var elements = acctSchema.GetAcctSchemaElements();
        foreach (var ase in elements)
        {
            var elementType = ase.ElementType;
            var defaultValue = ase.GetDefaultValue();
            var setValue = ase.IsMandatory == "Y" || (ase.IsMandatory != "Y" && !optionalNull);
            //
            if (elementType == MAcctSchemaElement.ELEMENTTYPE_Organization) vc.Set_ValueNoCheck("AD_Org_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Account) vc.SetAccount_ID(defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_SubAccount && setValue) vc.Set_ValueNoCheck("C_SubAcct_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_BPartner && setValue) vc.Set_ValueNoCheck("C_BPartner_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Product && setValue) vc.Set_ValueNoCheck("M_Product_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Activity && setValue) vc.Set_ValueNoCheck("C_Activity_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_LocationFrom && setValue) vc.Set_ValueNoCheck("C_LocFrom_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_LocationTo && setValue) vc.Set_ValueNoCheck("C_LocTo_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Campaign && setValue) vc.Set_ValueNoCheck("C_Campaign_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_OrgTrx && setValue) vc.Set_ValueNoCheck("AD_OrgTrx_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Project && setValue) vc.Set_ValueNoCheck("C_Project_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_SalesRegion && setValue) vc.Set_ValueNoCheck("C_SalesRegion_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserList1 && setValue) vc.Set_ValueNoCheck("User1_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserList2 && setValue) vc.Set_ValueNoCheck("User2_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserList3 && setValue) vc.Set_ValueNoCheck("User3_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserList4 && setValue) vc.Set_ValueNoCheck("User4_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserElement1 && setValue) vc.Set_ValueNoCheck("UserElement1_ID", defaultValue);
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserElement2 && setValue) vc.Set_ValueNoCheck("UserElement2_ID", defaultValue);
        }

        s_log.Fine("Client_ID=" + vc.AD_Client_ID + ", Org_ID=" + vc.AD_Org_ID
                   + " - AcctSchema_ID=" + vc.C_AcctSchema_ID + ", Account_ID=" + vc.Account_ID);
        return vc;
    }

    /// <summary>Loads a valid combination by id (Java's deprecated <c>get</c>).</summary>
    public static MAccount Get(IDictionary<string, object?> ctx, int cValidCombinationId)
        => new(ctx, cValidCombinationId, null);

    /// <summary>Loads a valid combination by id.</summary>
    public static MAccount GetValidCombination(IDictionary<string, object?> ctx, int validCombinationId,
        string? trxName) => new(ctx, validCombinationId, trxName);

    /// <summary>Recomputes the value description of all matching combinations.</summary>
    public static void UpdateValueDescription(IDictionary<string, object?> ctx, string where, string? trxName)
    {
        var accounts = new Query(ctx, Table_Name, where, trxName)
            .SetOrderBy(COLUMNNAME_C_ValidCombination_ID)
            .List<MAccount>();
        foreach (var account in accounts)
        {
            account.SetValueDescription();
            account.SaveEx();
        }
    }

    /// <summary>Loads a valid combination by ID.</summary>
    public MAccount(IDictionary<string, object?> ctx, int validCombinationId, string? trxName = null)
        : base(ctx, validCombinationId, trxName)
    {
        if (validCombinationId == 0)
        {
            Set_ValueNoCheck("IsFullyQualified", "N");
        }
    }

    /// <summary>Creates a valid combination from the current reader row.</summary>
    public MAccount(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a valid combination for a schema.</summary>
    public MAccount(MAcctSchema as_)
        : this(as_.GetCtx(), 0, as_.Get_TrxName())
    {
        SetClientOrg(as_);
        Set_ValueNoCheck("C_AcctSchema_ID", as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID")));
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MAccount=[");
        sb.Append(Get_ValueAsInt(GetColumnIndex("C_ValidCombination_ID")));
        if (Combination is not null)
        {
            sb.Append(',').Append(Combination);
        }
        else
        {
            sb.Append(",Schema=").Append(C_AcctSchema_ID)
                .Append(",Org=").Append(AD_Org_ID)
                .Append(",Acct=").Append(Account_ID)
                .Append(' ');
            if (C_SubAcct_ID != 0) sb.Append(",C_SubAcct_ID=").Append(C_SubAcct_ID);
            if (M_Product_ID != 0) sb.Append(",M_Product_ID=").Append(M_Product_ID);
            if (C_BPartner_ID != 0) sb.Append(",C_BPartner_ID=").Append(C_BPartner_ID);
            if (AD_OrgTrx_ID != 0) sb.Append(",AD_OrgTrx_ID=").Append(AD_OrgTrx_ID);
            if (C_LocFrom_ID != 0) sb.Append(",C_LocFrom_ID=").Append(C_LocFrom_ID);
            if (C_LocTo_ID != 0) sb.Append(",C_LocTo_ID=").Append(C_LocTo_ID);
            if (C_SalesRegion_ID != 0) sb.Append(",C_SalesRegion_ID=").Append(C_SalesRegion_ID);
            if (C_Project_ID != 0) sb.Append(",C_Project_ID=").Append(C_Project_ID);
            if (C_Campaign_ID != 0) sb.Append(",C_Campaign_ID=").Append(C_Campaign_ID);
            if (C_Activity_ID != 0) sb.Append(",C_Activity_ID=").Append(C_Activity_ID);
            if (User1_ID != 0) sb.Append(",User1_ID=").Append(User1_ID);
            if (User2_ID != 0) sb.Append(",User2_ID=").Append(User2_ID);
            if (User3_ID != 0) sb.Append(",User3_ID=").Append(User3_ID);
            if (User4_ID != 0) sb.Append(",User4_ID=").Append(User4_ID);
            if (UserElement1_ID != 0) sb.Append(",UserElement1_ID=").Append(UserElement1_ID);
            if (UserElement2_ID != 0) sb.Append(",UserElement2_ID=").Append(UserElement2_ID);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Sets the account id and resets the cached element value.</summary>
    public void SetAccount_ID(int accountId)
    {
        m_accountEV = null; // reset
        Set_ValueNoCheck("Account_ID", accountId);
    }

    /// <summary>The account element value, or <see langword="null"/>.</summary>
    public MElementValue? GetAccount()
    {
        if (m_accountEV is null && Account_ID != 0)
        {
            m_accountEV = new MElementValue(GetCtx(), Account_ID, Get_TrxName());
        }

        return m_accountEV;
    }

    /// <summary>The account type of the element value, or "".</summary>
    public string GetAccountType()
    {
        if (m_accountEV is null)
        {
            _ = GetAccount();
        }

        if (m_accountEV is null)
        {
            Log.Log(LogLevel.Severe, "No ElementValue for Account_ID=" + Account_ID);
            return "";
        }

        return m_accountEV.AccountType ?? "";
    }

    /// <summary>Whether the account is a balance-sheet account.</summary>
    public bool IsBalanceSheet()
    {
        var accountType = GetAccountType();
        return MElementValue.ACCOUNTTYPE_Asset.Equals(accountType)
               || MElementValue.ACCOUNTTYPE_Liability.Equals(accountType)
               || MElementValue.ACCOUNTTYPE_OwnerSEquity.Equals(accountType);
    }

    /// <summary>Whether the account is an asset.</summary>
    public bool IsActiva() => MElementValue.ACCOUNTTYPE_Asset.Equals(GetAccountType());

    /// <summary>Whether the account is a liability/equity.</summary>
    public bool IsPassiva()
    {
        var accountType = GetAccountType();
        return MElementValue.ACCOUNTTYPE_Liability.Equals(accountType)
               || MElementValue.ACCOUNTTYPE_OwnerSEquity.Equals(accountType);
    }
}

/// <summary>
/// Account combination — part B (value/description derivation and validation).
/// Port of <c>org.compiere.model.MAccount</c>.
/// </summary>
public partial class MAccount
{
    /// <summary>Recomputes the combination string, its description and the fully-qualified flag.</summary>
    public void SetValueDescription()
    {
        var combi = new System.Text.StringBuilder();
        var descr = new System.Text.StringBuilder();
        var fullyQualified = true;
        //
        var acctSchema = new MAcctSchema(GetCtx(), C_AcctSchema_ID, Get_TrxName()); // in trx!
        var elements = MAcctSchemaElement.GetAcctSchemaElements(acctSchema);
        var separator = acctSchema.Separator ?? "";
        foreach (var element in elements)
        {
            if (combi.Length > 0)
            {
                combi.Append(separator);
                descr.Append(separator);
            }

            var combiStr = "_"; // not defined
            var descrStr = "_";
            var et = element.ElementType;

            if (MAcctSchemaElement.ELEMENTTYPE_Organization.Equals(et))
            {
                if (AD_Org_ID != 0)
                {
                    var org = new MOrg(GetCtx(), AD_Org_ID, Get_TrxName()); // in trx!
                    combiStr = org.Value ?? "_";
                    descrStr = org.Name ?? "_";
                }
                else
                {
                    combiStr = "*";
                    descrStr = "*";
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_Account.Equals(et))
            {
                if (Account_ID != 0)
                {
                    m_accountEV ??= new MElementValue(GetCtx(), Account_ID, Get_TrxName());
                    combiStr = m_accountEV.Value ?? "_";
                    descrStr = m_accountEV.Name ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: Account");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_SubAccount.Equals(et))
            {
                if (C_SubAcct_ID != 0)
                {
                    var sa = new X_C_SubAcct(GetCtx(), C_SubAcct_ID, Get_TrxName());
                    combiStr = sa.Value ?? "_";
                    descrStr = sa.Name ?? "_";
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_Product.Equals(et))
            {
                if (M_Product_ID != 0)
                {
                    var product = new X_M_Product(GetCtx(), M_Product_ID, Get_TrxName());
                    combiStr = product.Value ?? "_";
                    descrStr = product.Name ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: Product");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_BPartner.Equals(et))
            {
                if (C_BPartner_ID != 0)
                {
                    var partner = new X_C_BPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
                    combiStr = partner.Value ?? "_";
                    descrStr = partner.Name ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: Business Partner");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_OrgTrx.Equals(et))
            {
                if (AD_OrgTrx_ID != 0)
                {
                    var org = new MOrg(GetCtx(), AD_OrgTrx_ID, Get_TrxName()); // in trx!
                    combiStr = org.Value ?? "_";
                    descrStr = org.Name ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: Trx Org");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_LocationFrom.Equals(et))
            {
                if (C_LocFrom_ID != 0)
                {
                    var loc = new MLocation(GetCtx(), C_LocFrom_ID, Get_TrxName()); // in trx!
                    combiStr = loc.Get_ValueAsString(loc.GetColumnIndex("Postal")) ?? "_";
                    descrStr = loc.Get_ValueAsString(loc.GetColumnIndex("City")) ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: Location From");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_LocationTo.Equals(et))
            {
                if (C_LocTo_ID != 0)
                {
                    // Java reads C_LocFrom_ID here (upstream bug preserved).
                    var loc = new MLocation(GetCtx(), C_LocFrom_ID, Get_TrxName()); // in trx!
                    combiStr = loc.Get_ValueAsString(loc.GetColumnIndex("Postal")) ?? "_";
                    descrStr = loc.Get_ValueAsString(loc.GetColumnIndex("City")) ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: Location To");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_SalesRegion.Equals(et))
            {
                if (C_SalesRegion_ID != 0)
                {
                    var sr = new MSalesRegion(GetCtx(), C_SalesRegion_ID, Get_TrxName());
                    combiStr = sr.Value ?? "_";
                    descrStr = sr.Name ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: SalesRegion");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_Project.Equals(et))
            {
                if (C_Project_ID != 0)
                {
                    var project = new X_C_Project(GetCtx(), C_Project_ID, Get_TrxName());
                    combiStr = project.Value ?? "_";
                    descrStr = project.Name ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: Project");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_Campaign.Equals(et))
            {
                if (C_Campaign_ID != 0)
                {
                    var campaign = new X_C_Campaign(GetCtx(), C_Campaign_ID, Get_TrxName());
                    combiStr = campaign.Value ?? "_";
                    descrStr = campaign.Name ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: Campaign");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_Activity.Equals(et))
            {
                if (C_Activity_ID != 0)
                {
                    var act = new X_C_Activity(GetCtx(), C_Activity_ID, Get_TrxName());
                    combiStr = act.Value ?? "_";
                    descrStr = act.Name ?? "_";
                }
                else if (element.IsMandatory == "Y")
                {
                    Log.Warning("Mandatory Element missing: Campaign");
                    fullyQualified = false;
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_UserList1.Equals(et))
            {
                if (User1_ID != 0)
                {
                    var ev = new MElementValue(GetCtx(), User1_ID, Get_TrxName());
                    combiStr = ev.Value ?? "_";
                    descrStr = ev.Name ?? "_";
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_UserList2.Equals(et))
            {
                if (User2_ID != 0)
                {
                    var ev = new MElementValue(GetCtx(), User2_ID, Get_TrxName());
                    combiStr = ev.Value ?? "_";
                    descrStr = ev.Name ?? "_";
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_UserList3.Equals(et))
            {
                if (User3_ID != 0)
                {
                    var ev = new MElementValue(GetCtx(), User3_ID, Get_TrxName());
                    combiStr = ev.Value ?? "_";
                    descrStr = ev.Name ?? "_";
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_UserList4.Equals(et))
            {
                if (User4_ID != 0)
                {
                    var ev = new MElementValue(GetCtx(), User4_ID, Get_TrxName());
                    combiStr = ev.Value ?? "_";
                    descrStr = ev.Name ?? "_";
                }
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_UserElement1.Equals(et) && UserElement1_ID != 0)
            {
                // Java leaves the user element unrepresented.
            }
            else if (MAcctSchemaElement.ELEMENTTYPE_UserElement2.Equals(et) && UserElement2_ID != 0)
            {
                // Java leaves the user element unrepresented.
            }

            combi.Append(combiStr);
            descr.Append(descrStr);
        }

        // Set values.
        Set_ValueNoCheck("Combination", combi.ToString());
        Set_ValueNoCheck("Description", descr.ToString());
        if (fullyQualified != (IsFullyQualified == "Y"))
        {
            Set_ValueNoCheck("IsFullyQualified", fullyQualified ? "Y" : "N");
        }

        Log.Fine("Combination=" + combi + " - " + descr + " - FullyQualified=" + fullyQualified);
    }

    /// <summary>Validates the sub-account against the account.</summary>
    public bool Validate()
    {
        var ok = true;
        // Validate sub-account.
        if (C_SubAcct_ID != 0)
        {
            var sa = new X_C_SubAcct(GetCtx(), C_SubAcct_ID, Get_TrxName());
            if (sa.C_ElementValue_ID != Account_ID)
            {
                Log.SaveError("Error", "C_SubAcct.C_ElementValue_ID=" + sa.C_ElementValue_ID
                                       + "<>Account_ID=" + Account_ID);
                ok = false;
            }
        }

        return ok;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        SetValueDescription();
        return Validate();
    }
}
