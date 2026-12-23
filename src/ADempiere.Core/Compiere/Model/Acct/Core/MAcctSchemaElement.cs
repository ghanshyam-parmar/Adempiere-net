using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Acct.Core;

/// <summary>
/// Element of an accounting schema (which dimension posts in which column and order).
/// Port of <c>org.compiere.model.MAcctSchemaElement</c>.
/// </summary>
/// <remarks>
/// The <c>ELEMENTTYPE_*</c> reference-list constants (<c>X_C_AcctSchema_Element</c>) are declared here with the Java values
/// because the generator does not emit them. The <c>MAccount.updateValueDescription</c> calls belong to this same staged
/// closure (<see cref="MAccount"/> is ported with it).
/// </remarks>
public sealed class MAcctSchemaElement : X_C_AcctSchema_Element
{
    /// <summary>Element type: organization.</summary>
    public const string ELEMENTTYPE_Organization = "OO";

    /// <summary>Element type: account.</summary>
    public const string ELEMENTTYPE_Account = "AC";

    /// <summary>Element type: sub-account.</summary>
    public const string ELEMENTTYPE_SubAccount = "SA";

    /// <summary>Element type: business partner.</summary>
    public const string ELEMENTTYPE_BPartner = "BP";

    /// <summary>Element type: product.</summary>
    public const string ELEMENTTYPE_Product = "PR";

    /// <summary>Element type: activity.</summary>
    public const string ELEMENTTYPE_Activity = "AY";

    /// <summary>Element type: location from.</summary>
    public const string ELEMENTTYPE_LocationFrom = "LF";

    /// <summary>Element type: location to.</summary>
    public const string ELEMENTTYPE_LocationTo = "LT";

    /// <summary>Element type: campaign.</summary>
    public const string ELEMENTTYPE_Campaign = "MC";

    /// <summary>Element type: organization transaction.</summary>
    public const string ELEMENTTYPE_OrgTrx = "OT";

    /// <summary>Element type: project.</summary>
    public const string ELEMENTTYPE_Project = "PJ";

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

    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MAcctSchemaElement));
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAcctSchemaElement));
    private static readonly CCache<int, MAcctSchemaElement[]> s_cache = new("C_AcctSchema_Element", 10);

    private string? m_ColumnName;

    /// <summary>The active elements of a schema, ordered by sequence.</summary>
    public static MAcctSchemaElement[] GetAcctSchemaElements(MAcctSchema as_)
    {
        var key = as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID"));
        var cached = s_cache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        s_log.Fine("C_AcctSchema_ID=" + key);
        const string WhereClause = "C_AcctSchema_ID=? AND IsActive=?";
        var elements = new Query(as_.GetCtx(), I_C_AcctSchema_Element.Table_Name, WhereClause, as_.Get_TrxName())
            .SetParameters(as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID")), "Y")
            .SetOrderBy("SeqNo")
            .List<MAcctSchemaElement>();

        foreach (var ase in elements)
        {
            s_log.Fine(" - " + ase);
            if (ase.IsMandatory == "Y" && ase.GetDefaultValue() == 0)
            {
                s_log.Log(LogLevel.Severe, "No default value for " + ase.Name);
            }
        }

        var retValue = elements.ToArray();
        s_cache.Put(key, retValue);
        return retValue;
    }

    /// <summary>The valid-combination column name of an element type.</summary>
    public static string GetColumnName(string? elementType)
    {
        if (elementType == ELEMENTTYPE_Organization) return "AD_Org_ID";
        if (elementType == ELEMENTTYPE_Account) return I_C_ValidCombination.COLUMNNAME_Account_ID;
        if (elementType == ELEMENTTYPE_BPartner) return I_C_ValidCombination.COLUMNNAME_C_BPartner_ID;
        if (elementType == ELEMENTTYPE_Product) return I_C_ValidCombination.COLUMNNAME_M_Product_ID;
        if (elementType == ELEMENTTYPE_Activity) return I_C_ValidCombination.COLUMNNAME_C_Activity_ID;
        if (elementType == ELEMENTTYPE_LocationFrom) return I_C_ValidCombination.COLUMNNAME_C_LocFrom_ID;
        if (elementType == ELEMENTTYPE_LocationTo) return I_C_ValidCombination.COLUMNNAME_C_LocTo_ID;
        if (elementType == ELEMENTTYPE_Campaign) return I_C_ValidCombination.COLUMNNAME_C_Campaign_ID;
        if (elementType == ELEMENTTYPE_OrgTrx) return I_C_ValidCombination.COLUMNNAME_AD_OrgTrx_ID;
        if (elementType == ELEMENTTYPE_Project) return I_C_ValidCombination.COLUMNNAME_C_Project_ID;
        if (elementType == ELEMENTTYPE_SalesRegion) return I_C_ValidCombination.COLUMNNAME_C_SalesRegion_ID;
        if (elementType == ELEMENTTYPE_UserList1) return I_C_ValidCombination.COLUMNNAME_User1_ID;
        if (elementType == ELEMENTTYPE_UserList2) return I_C_ValidCombination.COLUMNNAME_User2_ID;
        if (elementType == ELEMENTTYPE_UserList3) return I_C_ValidCombination.COLUMNNAME_User3_ID;
        if (elementType == ELEMENTTYPE_UserList4) return I_C_ValidCombination.COLUMNNAME_User4_ID;
        if (elementType == ELEMENTTYPE_UserElement1) return I_C_ValidCombination.COLUMNNAME_UserElement1_ID;
        if (elementType == ELEMENTTYPE_UserElement2) return I_C_ValidCombination.COLUMNNAME_UserElement2_ID;
        //
        return "";
    }

    /// <summary>The SQL prefix selecting value/name for an element type.</summary>
    public static string? GetValueQuery(string? elementType)
    {
        if (elementType == ELEMENTTYPE_Organization) return "SELECT Value,Name FROM AD_Org WHERE AD_Org_ID=";
        if (elementType == ELEMENTTYPE_Account) return "SELECT Value,Name FROM C_ElementValue WHERE C_ElementValue_ID=";
        if (elementType == ELEMENTTYPE_SubAccount) return "SELECT Value,Name FROM C_SubAccount WHERE C_SubAccount_ID=";
        if (elementType == ELEMENTTYPE_BPartner) return "SELECT Value,Name FROM C_BPartner WHERE C_BPartner_ID=";
        if (elementType == ELEMENTTYPE_Product) return "SELECT Value,Name FROM M_Product WHERE M_Product_ID=";
        if (elementType == ELEMENTTYPE_Activity) return "SELECT Value,Name FROM C_Activity WHERE C_Activity_ID=";
        if (elementType == ELEMENTTYPE_LocationFrom) return "SELECT City,Address1 FROM C_Location WHERE C_Location_ID=";
        if (elementType == ELEMENTTYPE_LocationTo) return "SELECT City,Address1 FROM C_Location WHERE C_Location_ID=";
        if (elementType == ELEMENTTYPE_Campaign) return "SELECT Value,Name FROM C_Campaign WHERE C_Campaign_ID=";
        if (elementType == ELEMENTTYPE_OrgTrx) return "SELECT Value,Name FROM AD_Org WHERE AD_Org_ID=";
        if (elementType == ELEMENTTYPE_Project) return "SELECT Value,Name FROM C_Project WHERE C_Project_ID=";
        if (elementType == ELEMENTTYPE_SalesRegion) return "SELECT Value,Name FROM C_SalesRegion WHERE C_SalesRegion_ID=";
        if (elementType == ELEMENTTYPE_UserList1) return "SELECT Value,Name FROM C_ElementValue WHERE C_ElementValue_ID=";
        if (elementType == ELEMENTTYPE_UserList2) return "SELECT Value,Name FROM C_ElementValue WHERE C_ElementValue_ID=";
        //
        if (elementType == ELEMENTTYPE_UserElement1) return null;
        if (elementType == ELEMENTTYPE_UserElement2) return null;
        //
        return "";
    }

    /// <summary>Loads an element by ID.</summary>
    public MAcctSchemaElement(IDictionary<string, object?> ctx, int cAcctSchemaElementId, string? trxName = null)
        : base(ctx, cAcctSchemaElementId, trxName)
    {
        if (cAcctSchemaElementId == 0)
        {
            IsBalanced = "N";
            IsMandatory = "N";
        }
    }

    /// <summary>Creates an element from the current reader row.</summary>
    public MAcctSchemaElement(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates an element for a schema.</summary>
    public MAcctSchemaElement(MAcctSchema as_)
        : this(as_.GetCtx(), 0, as_.Get_TrxName())
    {
        SetClientOrg(as_);
        Set_ValueNoCheck("C_AcctSchema_ID", as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID")));
    }

    /// <summary>Configures the element as the organization dimension.</summary>
    public void SetTypeOrg(int seqNo, string? name, int orgId)
    {
        Set_ValueNoCheck("ElementType", ELEMENTTYPE_Organization);
        SeqNo = seqNo;
        Name = name;
        Set_ValueNoCheck("Org_ID", orgId);
    }

    /// <summary>Configures the element as the account dimension.</summary>
    public void SetTypeAccount(int seqNo, string? name, int cElementId, int cElementValueId)
    {
        Set_ValueNoCheck("ElementType", ELEMENTTYPE_Account);
        SeqNo = seqNo;
        Name = name;
        Set_ValueNoCheck("C_Element_ID", cElementId);
        Set_ValueNoCheck("C_ElementValue_ID", cElementValueId);
    }

    /// <summary>Configures the element as the business-partner dimension.</summary>
    public void SetTypeBPartner(int seqNo, string? name, int cBPartnerId)
    {
        Set_ValueNoCheck("ElementType", ELEMENTTYPE_BPartner);
        SeqNo = seqNo;
        Name = name;
        Set_ValueNoCheck("C_BPartner_ID", cBPartnerId);
    }

    /// <summary>Configures the element as the product dimension.</summary>
    public void SetTypeProduct(int seqNo, string? name, int mProductId)
    {
        Set_ValueNoCheck("ElementType", ELEMENTTYPE_Product);
        SeqNo = seqNo;
        Name = name;
        Set_ValueNoCheck("M_Product_ID", mProductId);
    }

    /// <summary>Configures the element as the project dimension.</summary>
    public void SetTypeProject(int seqNo, string? name, int cProjectId)
    {
        Set_ValueNoCheck("ElementType", ELEMENTTYPE_Project);
        SeqNo = seqNo;
        Name = name;
        Set_ValueNoCheck("C_Project_ID", cProjectId);
    }

    /// <summary>Whether the element is of the given type.</summary>
    public bool IsElementType(string? elementType) => elementType is not null && elementType == ElementType;

    /// <summary>The configured default value for the element type.</summary>
    public int GetDefaultValue()
    {
        var elementType = ElementType;
        var defaultValue = 0;
        if (elementType == ELEMENTTYPE_Organization) defaultValue = Get_ValueAsInt(GetColumnIndex("Org_ID"));
        else if (elementType == ELEMENTTYPE_Account) defaultValue = Get_ValueAsInt(GetColumnIndex("C_ElementValue_ID"));
        else if (elementType == ELEMENTTYPE_BPartner) defaultValue = Get_ValueAsInt(GetColumnIndex("C_BPartner_ID"));
        else if (elementType == ELEMENTTYPE_Product) defaultValue = Get_ValueAsInt(GetColumnIndex("M_Product_ID"));
        else if (elementType == ELEMENTTYPE_Activity) defaultValue = Get_ValueAsInt(GetColumnIndex("C_Activity_ID"));
        else if (elementType == ELEMENTTYPE_LocationFrom) defaultValue = Get_ValueAsInt(GetColumnIndex("C_Location_ID"));
        else if (elementType == ELEMENTTYPE_LocationTo) defaultValue = Get_ValueAsInt(GetColumnIndex("C_Location_ID"));
        else if (elementType == ELEMENTTYPE_Campaign) defaultValue = Get_ValueAsInt(GetColumnIndex("C_Campaign_ID"));
        else if (elementType == ELEMENTTYPE_OrgTrx) defaultValue = Get_ValueAsInt(GetColumnIndex("Org_ID"));
        else if (elementType == ELEMENTTYPE_Project) defaultValue = Get_ValueAsInt(GetColumnIndex("C_Project_ID"));
        else if (elementType == ELEMENTTYPE_SalesRegion) defaultValue = Get_ValueAsInt(GetColumnIndex("C_SalesRegion_ID"));
        else if (elementType == ELEMENTTYPE_UserList1) defaultValue = Get_ValueAsInt(GetColumnIndex("C_ElementValue_ID"));
        else if (elementType == ELEMENTTYPE_UserList2) defaultValue = Get_ValueAsInt(GetColumnIndex("C_ElementValue_ID"));
        else if (elementType == ELEMENTTYPE_UserElement1) defaultValue = 0;
        else if (elementType == ELEMENTTYPE_UserElement2) defaultValue = 0;
        return defaultValue;
    }

    /// <summary>The valid-combination column name of this element.</summary>
    public string GetColumnName() => GetColumnName(ElementType);

    /// <summary>The display column name (user elements resolve their own column).</summary>
    public string GetDisplayColumnName()
    {
        var et = ElementType;
        if (ELEMENTTYPE_UserElement1.Equals(et) || ELEMENTTYPE_UserElement2.Equals(et))
        {
            m_ColumnName ??= MColumn.GetColumnName(GetCtx(), Get_ValueAsInt(GetColumnIndex("AD_Column_ID")));
            return m_ColumnName ?? "";
        }

        return GetColumnName(et);
    }

    /// <inheritdoc />
    public override string ToString()
        => "AcctSchemaElement[" + GetID()
           + "-" + Name
           + "(" + ElementType + ")=" + GetDefaultValue()
           + ",Pos=" + SeqNo + "]";

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Org_ID")) != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        var et = ElementType;
        if (IsMandatory == "Y"
            && (ELEMENTTYPE_UserList1.Equals(et) || ELEMENTTYPE_UserList2.Equals(et)
                || ELEMENTTYPE_UserElement1.Equals(et) || ELEMENTTYPE_UserElement2.Equals(et)))
        {
            Set_ValueNoCheck("IsMandatory", "N");
        }

        // Account and organization elements are always mandatory - teo_sarca BF [ 1795817 ].
        if (ELEMENTTYPE_Account.Equals(et) || ELEMENTTYPE_Organization.Equals(et))
        {
            if (IsMandatory != "Y")
            {
                Set_ValueNoCheck("IsMandatory", "Y");
            }

            if (IsActive != "Y")
            {
                Set_ValueNoCheck("IsActive", "Y");
            }
        }
        else if (IsMandatory == "Y")
        {
            string? errorField = null;
            if (ELEMENTTYPE_Account.Equals(et) && Get_ValueAsInt(GetColumnIndex("C_ElementValue_ID")) == 0)
                errorField = COLUMNNAME_C_ElementValue_ID;
            else if (ELEMENTTYPE_Activity.Equals(et) && Get_ValueAsInt(GetColumnIndex("C_Activity_ID")) == 0)
                errorField = COLUMNNAME_C_Activity_ID;
            else if (ELEMENTTYPE_BPartner.Equals(et) && Get_ValueAsInt(GetColumnIndex("C_BPartner_ID")) == 0)
                errorField = COLUMNNAME_C_BPartner_ID;
            else if (ELEMENTTYPE_Campaign.Equals(et) && Get_ValueAsInt(GetColumnIndex("C_Campaign_ID")) == 0)
                errorField = COLUMNNAME_C_Campaign_ID;
            else if (ELEMENTTYPE_LocationFrom.Equals(et) && Get_ValueAsInt(GetColumnIndex("C_Location_ID")) == 0)
                errorField = COLUMNNAME_C_Location_ID;
            else if (ELEMENTTYPE_LocationTo.Equals(et) && Get_ValueAsInt(GetColumnIndex("C_Location_ID")) == 0)
                errorField = COLUMNNAME_C_Location_ID;
            else if (ELEMENTTYPE_Organization.Equals(et) && Get_ValueAsInt(GetColumnIndex("Org_ID")) == 0)
                errorField = COLUMNNAME_Org_ID;
            else if (ELEMENTTYPE_OrgTrx.Equals(et) && Get_ValueAsInt(GetColumnIndex("Org_ID")) == 0)
                errorField = COLUMNNAME_Org_ID;
            else if (ELEMENTTYPE_Product.Equals(et) && Get_ValueAsInt(GetColumnIndex("M_Product_ID")) == 0)
                errorField = COLUMNNAME_M_Product_ID;
            else if (ELEMENTTYPE_Project.Equals(et) && Get_ValueAsInt(GetColumnIndex("C_Project_ID")) == 0)
                errorField = COLUMNNAME_C_Project_ID;
            else if (ELEMENTTYPE_SalesRegion.Equals(et) && Get_ValueAsInt(GetColumnIndex("C_SalesRegion_ID")) == 0)
                errorField = COLUMNNAME_C_SalesRegion_ID;
            if (errorField is not null)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@IsMandatory@: @" + errorField + "@"));
                return false;
            }
        }

        if (Get_ValueAsInt(GetColumnIndex("AD_Column_ID")) == 0
            && (ELEMENTTYPE_UserElement1.Equals(et) || ELEMENTTYPE_UserElement2.Equals(et)))
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@IsMandatory@: @AD_Column_ID@"));
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // Default value.
        if (IsMandatory == "Y" && Is_ValueChanged(COLUMNNAME_IsMandatory))
        {
            if (ELEMENTTYPE_Activity.Equals(ElementType))
                UpdateData(COLUMNNAME_C_Activity_ID, Get_ValueAsInt(GetColumnIndex("C_Activity_ID")));
            else if (ELEMENTTYPE_BPartner.Equals(ElementType))
                UpdateData(COLUMNNAME_C_BPartner_ID, Get_ValueAsInt(GetColumnIndex("C_BPartner_ID")));
            else if (ELEMENTTYPE_Product.Equals(ElementType))
                UpdateData(COLUMNNAME_M_Product_ID, Get_ValueAsInt(GetColumnIndex("M_Product_ID")));
            else if (ELEMENTTYPE_Project.Equals(ElementType))
                UpdateData(COLUMNNAME_C_Project_ID, Get_ValueAsInt(GetColumnIndex("C_Project_ID")));
        }

        // Clear cache.
        s_cache.Clear();

        // Resequence.
        if (newRecord || Is_ValueChanged(COLUMNNAME_SeqNo))
        {
            MAccount.UpdateValueDescription(GetCtx(), "AD_Client_ID=" + AD_Client_ID, Get_TrxName());
        }

        return success;
    }

    private void UpdateData(string element, int id)
    {
        MAccount.UpdateValueDescription(GetCtx(), element + "=" + id, Get_TrxName());
        //
        var sql = "UPDATE C_ValidCombination SET " + element + "=" + id
                  + " WHERE " + element + " IS NULL AND AD_Client_ID=" + AD_Client_ID;
        var noC = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        //
        sql = "UPDATE Fact_Acct SET " + element + "=" + id
              + " WHERE " + element + " IS NULL AND C_AcctSchema_ID=" + Get_ValueAsInt(GetColumnIndex("C_AcctSchema_ID"));
        var noF = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        //
        Log.Fine("ValidCombination=" + noC + ", Fact=" + noF);
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        var et = ElementType;
        // Account and organization elements are mandatory - teo_sarca BF [ 1795817 ].
        if (ELEMENTTYPE_Account.Equals(et) || ELEMENTTYPE_Organization.Equals(et))
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@DeleteError@ @IsMandatory@"));
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        // Update account info.
        MAccount.UpdateValueDescription(GetCtx(), "AD_Client_ID=" + AD_Client_ID, Get_TrxName());
        //
        s_cache.Clear();
        return success;
    }
}
