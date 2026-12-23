using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Acct.Core;

/// <summary>
/// Accounting schema (currency, elements, GL and default accounts, costing rules).
/// Port of <c>org.compiere.model.MAcctSchema</c>.
/// </summary>
/// <remarks>
/// Documented gaps (both need unported classes):
/// <list type="bullet">
/// <item><c>getOnlyOrgs()</c> needs <c>MReportTree.getChildIDs</c>; the port returns the only-org id list as a single entry.</item>
/// <item><c>checkCosting()</c> needs <c>MCostType</c>/<c>MCostElement</c>; the port only applies the defaulting rules it can
/// perform locally.</item>
/// </list>
/// The reference-list constants (<c>COSTINGMETHOD_*</c>, <c>COSTINGLEVEL_*</c>, <c>GAAP_*</c>, <c>COMMITMENTTYPE_*</c>,
/// <c>TAXCORRECTIONTYPE_*</c>) are declared here with their Java values.
/// </remarks>
public class MAcctSchema : X_C_AcctSchema
{
    /// <summary>Costing method: standard costing.</summary>
    public const string COSTINGMETHOD_StandardCosting = "S";

    /// <summary>Costing method: average PO.</summary>
    public const string COSTINGMETHOD_AveragePO = "A";

    /// <summary>Costing method: LIFO.</summary>
    public const string COSTINGMETHOD_Lifo = "L";

    /// <summary>Costing method: FIFO.</summary>
    public const string COSTINGMETHOD_Fifo = "F";

    /// <summary>Costing method: last PO price.</summary>
    public const string COSTINGMETHOD_LastPOPrice = "p";

    /// <summary>Costing method: average invoice.</summary>
    public const string COSTINGMETHOD_AverageInvoice = "I";

    /// <summary>Costing method: last invoice.</summary>
    public const string COSTINGMETHOD_LastInvoice = "i";

    /// <summary>Costing method: user defined.</summary>
    public const string COSTINGMETHOD_UserDefined = "U";

    /// <summary>Costing method: undefined.</summary>
    public const string COSTINGMETHOD__ = "x";

    /// <summary>The costing-method reference id.</summary>
    public const int COSTINGMETHOD_AD_Reference_ID = 122;

    /// <summary>Costing level: client.</summary>
    public const string COSTINGLEVEL_Client = "C";

    /// <summary>Costing level: organization.</summary>
    public const string COSTINGLEVEL_Organization = "O";

    /// <summary>Costing level: batch/lot.</summary>
    public const string COSTINGLEVEL_BatchLot = "B";

    /// <summary>Costing level: warehouse.</summary>
    public const string COSTINGLEVEL_Warehouse = "W";

    /// <summary>GAAP: international.</summary>
    public const string GAAP_InternationalGAAP = "UN";

    /// <summary>GAAP: US.</summary>
    public const string GAAP_USGAAP = "US";

    /// <summary>GAAP: German HGB.</summary>
    public const string GAAP_GermanHGB = "DE";

    /// <summary>GAAP: French standard.</summary>
    public const string GAAP_FrenchAccountingStandard = "FR";

    /// <summary>GAAP: custom.</summary>
    public const string GAAP_CustomAccountingRules = "XX";

    /// <summary>Commitment type: none.</summary>
    public const string COMMITMENTTYPE_None = "N";

    /// <summary>Commitment type: PO commitment only.</summary>
    public const string COMMITMENTTYPE_POCommitmentOnly = "C";

    /// <summary>Commitment type: PO commitment and reservation.</summary>
    public const string COMMITMENTTYPE_POCommitmentReservation = "B";

    /// <summary>Commitment type: PO/SO commitment and reservation.</summary>
    public const string COMMITMENTTYPE_POSOCommitmentReservation = "A";

    /// <summary>Commitment type: SO commitment only.</summary>
    public const string COMMITMENTTYPE_SOCommitmentOnly = "S";

    /// <summary>Commitment type: PO/SO commitment.</summary>
    public const string COMMITMENTTYPE_POSOCommitment = "O";

    /// <summary>Tax correction: none.</summary>
    public const string TAXCORRECTIONTYPE_None = "N";

    /// <summary>Tax correction: write-off only.</summary>
    public const string TAXCORRECTIONTYPE_Write_OffOnly = "W";

    /// <summary>Tax correction: discount only.</summary>
    public const string TAXCORRECTIONTYPE_DiscountOnly = "D";

    /// <summary>Tax correction: write-off and discount.</summary>
    public const string TAXCORRECTIONTYPE_Write_OffAndDiscount = "B";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAcctSchema));
    private static readonly CCache<int, MAcctSchema[]> s_schema = new("AD_ClientInfo", 3); // 3 clients
    private static readonly CCache<int, MAcctSchema> s_cache = new("C_AcctSchema", 3); // 3 accounting schemas

    private MAcctSchemaElement[]? m_elements;
    private MAcctSchemaGL? m_gl;
    private MAcctSchemaDefault? m_default;
    private MAccount? m_SuspenseError_Acct;
    private MAccount? m_CurrencyBalancing_Acct;
    private MAccount? m_DueTo_Acct;
    private MAccount? m_DueFrom_Acct;
    private int m_stdPrecision = -1;
    private int m_costPrecision = -1;
    private MOrg? m_onlyOrg;
    private int[]? m_onlyOrgs;

    /// <summary>The cached schema.</summary>
    public static MAcctSchema Get(IDictionary<string, object?> ctx, int cAcctSchemaId)
        => Get(ctx, cAcctSchemaId, null);

    /// <summary>The cached schema, optionally in a transaction (not cached then).</summary>
    public static MAcctSchema Get(IDictionary<string, object?> ctx, int cAcctSchemaId, string? trxName)
    {
        var cached = s_cache.Get(cAcctSchemaId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MAcctSchema(ctx, cAcctSchemaId, trxName);
        if (trxName is null)
        {
            s_cache.Put(cAcctSchemaId, retValue);
        }

        return retValue;
    }

    /// <summary>The accounting schemas of a client.</summary>
    public static MAcctSchema[] GetClientAcctSchema(IDictionary<string, object?> ctx, int adClientId)
        => GetClientAcctSchema(ctx, adClientId, null);

    /// <summary>The accounting schemas of a client, optionally in a transaction.</summary>
    public static MAcctSchema[] GetClientAcctSchema(IDictionary<string, object?> ctx, int clientId, string? trxName)
    {
        if (s_schema.ContainsKey(clientId))
        {
            return s_schema.Get(clientId)!;
        }

        // Create new.
        var list = new List<MAcctSchema>();
        var info = MClientInfo.Get(ctx, clientId, trxName);
        var as_ = Get(ctx, info.Get_ValueAsInt(info.GetColumnIndex("C_AcctSchema1_ID")), trxName);
        if (as_.GetID() != 0)
        {
            list.Add(as_);
        }

        var parameters = new List<object?> { "Y" };
        var whereClause = "IsActive=? "
                          + " AND EXISTS (SELECT * FROM C_AcctSchema_GL gl WHERE C_AcctSchema.C_AcctSchema_ID=gl.C_AcctSchema_ID)"
                          + " AND EXISTS (SELECT * FROM C_AcctSchema_Default d WHERE C_AcctSchema.C_AcctSchema_ID=d.C_AcctSchema_ID)";
        if (clientId != 0)
        {
            whereClause += " AND AD_Client_ID=?";
            parameters.Add(clientId);
        }

        var list2 = new Query(ctx, I_C_AcctSchema.Table_Name, whereClause, trxName)
            .SetParameters(parameters)
            .SetOrderBy(COLUMNNAME_C_AcctSchema_ID)
            .List<MAcctSchema>();

        foreach (var acctschema in list2)
        {
            if (acctschema.GetID() != info.Get_ValueAsInt(info.GetColumnIndex("C_AcctSchema1_ID")))
            {
                if (acctschema.GetID() != 0)
                {
                    list.Add(acctschema);
                }
            }
        }

        var retValue = list.ToArray();
        s_schema.Put(clientId, retValue);
        return retValue;
    }

    /// <summary>The schemas of the context client (or a specific one by id).</summary>
    public static MAcctSchema[] GetAcctSchema(IDictionary<string, object?> ctx, int schemaId, string? trxName)
        => GetAcctSchema(ctx, 0, schemaId, trxName);

    /// <summary>The schemas of a client (or a specific one by id).</summary>
    public static MAcctSchema[] GetAcctSchema(IDictionary<string, object?> ctx, int specificClientId, int schemaId,
        string? trxName)
    {
        var clientId = specificClientId;
        if (clientId == 0)
        {
            clientId = Env.GetAD_Client_ID(ctx);
        }

        if (schemaId == 0)
        {
            return GetClientAcctSchema(ctx, clientId, trxName);
        }

        return schemaId > 0 ? [Get(ctx, schemaId, trxName)] : [];
    }

    /// <summary>Clears the client-schema cache (test hook in Java).</summary>
    internal static void ClearSchemaCache() => s_schema.Clear();

    /// <summary>Loads an accounting schema by ID.</summary>
    public MAcctSchema(IDictionary<string, object?> ctx, int cAcctSchemaId, string? trxName = null)
        : base(ctx, cAcctSchemaId, trxName)
    {
        if (cAcctSchemaId == 0)
        {
            AutoPeriodControl = "Y";
            Period_OpenFuture = 2;
            Period_OpenHistory = 2;
            CostingMethod = COSTINGMETHOD_StandardCosting;
            CostingLevel = COSTINGLEVEL_Client;
            IsAdjustCOGS = "N";
            GAAP = GAAP_InternationalGAAP;
            HasAlias = "Y";
            HasCombination = "N";
            IsAccrual = "Y";
            CommitmentType = COMMITMENTTYPE_None;
            IsDiscountCorrectsTax = "N";
            TaxCorrectionType = TAXCORRECTIONTYPE_None;
            IsTradeDiscountPosted = "N";
            IsPostServices = "N";
            IsExplicitCostAdjustment = "N";
            Separator = "-";
        }
    }

    /// <summary>Creates an accounting schema from the current reader row.</summary>
    public MAcctSchema(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates an accounting schema for a client and currency.</summary>
    public MAcctSchema(MClient client, KeyNamePair currency)
        : this(client.GetCtx(), 0, client.Get_TrxName())
    {
        SetClientOrg(client);
        Set_ValueNoCheck("C_Currency_ID", currency.Key);
        Name = client.Name + " " + GAAP + "/" + GetColumnCount() + " " + currency.Name;
    }

    /// <summary>The elements of the schema (cached).</summary>
    public MAcctSchemaElement[] GetAcctSchemaElements()
        => m_elements ??= MAcctSchemaElement.GetAcctSchemaElements(this);

    /// <summary>The element of a type, or <see langword="null"/>.</summary>
    public MAcctSchemaElement? GetAcctSchemaElement(string? elementType)
    {
        if (m_elements is null)
        {
            GetAcctSchemaElements();
        }

        foreach (var ase in m_elements!)
        {
            if (ase.ElementType == elementType)
            {
                return ase;
            }
        }

        return null;
    }

    /// <summary>Whether the schema has an element of a type.</summary>
    public bool IsAcctSchemaElement(string? segmentType) => GetAcctSchemaElement(segmentType) is not null;

    /// <summary>The GL definition of the schema.</summary>
    public MAcctSchemaGL GetAcctSchemaGL()
    {
        m_gl ??= MAcctSchemaGL.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("C_AcctSchema_ID")));
        if (m_gl is null)
        {
            throw new InvalidOperationException("No GL Definition for C_AcctSchema_ID="
                                                + Get_ValueAsInt(GetColumnIndex("C_AcctSchema_ID")));
        }

        return m_gl;
    }

    /// <summary>The default accounts of the schema.</summary>
    public MAcctSchemaDefault GetAcctSchemaDefault()
    {
        m_default ??= MAcctSchemaDefault.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("C_AcctSchema_ID")));
        if (m_default is null)
        {
            throw new InvalidOperationException("No Default Definition for C_AcctSchema_ID="
                                                + Get_ValueAsInt(GetColumnIndex("C_AcctSchema_ID")));
        }

        return m_default;
    }

    /// <inheritdoc />
    public override string ToString()
        => "AcctSchema[" + GetID() + "-" + Name + "]";

    /// <summary>Whether suspense balancing is enabled and configured.</summary>
    public bool IsSuspenseBalancing()
    {
        if (m_gl is null)
        {
            GetAcctSchemaGL();
        }

        return m_gl!.UseSuspenseBalancing == "Y" && m_gl.SuspenseBalancing_Acct != 0;
    }

    /// <summary>The suspense balancing account.</summary>
    public MAccount GetSuspenseBalancing_Acct()
    {
        if (m_SuspenseError_Acct is not null)
        {
            return m_SuspenseError_Acct;
        }

        if (m_gl is null)
        {
            GetAcctSchemaGL();
        }

        var validCombinationId = m_gl!.SuspenseBalancing_Acct;
        m_SuspenseError_Acct = MAccount.GetValidCombination(GetCtx(), validCombinationId, Get_TrxName());
        return m_SuspenseError_Acct;
    }

    /// <summary>Whether currency balancing is enabled.</summary>
    public bool IsCurrencyBalancing()
    {
        if (m_gl is null)
        {
            GetAcctSchemaGL();
        }

        return m_gl!.UseCurrencyBalancing == "Y";
    }

    /// <summary>The currency balancing account.</summary>
    public MAccount GetCurrencyBalancing_Acct()
    {
        if (m_CurrencyBalancing_Acct is not null)
        {
            return m_CurrencyBalancing_Acct;
        }

        if (m_gl is null)
        {
            GetAcctSchemaGL();
        }

        var validCombinationId = m_gl!.CurrencyBalancing_Acct;
        m_CurrencyBalancing_Acct = MAccount.GetValidCombination(GetCtx(), validCombinationId, Get_TrxName());
        return m_CurrencyBalancing_Acct;
    }

    /// <summary>The intercompany due-to account.</summary>
    public MAccount GetDueTo_Acct(string? segment)
    {
        if (m_DueTo_Acct is not null)
        {
            return m_DueTo_Acct;
        }

        if (m_gl is null)
        {
            GetAcctSchemaGL();
        }

        var validCombinationId = m_gl!.IntercompanyDueTo_Acct;
        m_DueTo_Acct = MAccount.GetValidCombination(GetCtx(), validCombinationId, Get_TrxName());
        return m_DueTo_Acct;
    }

    /// <summary>The intercompany due-from account.</summary>
    public MAccount GetDueFrom_Acct(string? segment)
    {
        if (m_DueFrom_Acct is not null)
        {
            return m_DueFrom_Acct;
        }

        if (m_gl is null)
        {
            GetAcctSchemaGL();
        }

        var validCombinationId = m_gl!.IntercompanyDueFrom_Acct;
        m_DueFrom_Acct = MAccount.GetValidCombination(GetCtx(), validCombinationId, Get_TrxName());
        return m_DueFrom_Acct;
    }

    /// <summary>Always throws (only orgs are fetched automatically in Java).</summary>
    public void SetOnlyOrgs(int[]? orgs)
        => throw new InvalidOperationException("The OnlyOrgs are now fetched automatically");

    /// <summary>The dependent organizations of the only-org (documented gap: MReportTree is not ported).</summary>
    public int[]? GetOnlyOrgs()
    {
        var onlyOrgId = Get_ValueAsInt(GetColumnIndex("AD_OrgOnly_ID"));
        if (onlyOrgId == 0)
        {
            return null;
        }

        // Documented gap: Java expands through MReportTree.getChildIDs.
        m_onlyOrgs ??= [onlyOrgId];
        return m_onlyOrgs;
    }

    /// <summary>Whether an organization is skipped by the only-org restriction.</summary>
    public bool IsSkipOrg(int adOrgId)
    {
        var onlyOrgId = Get_ValueAsInt(GetColumnIndex("AD_OrgOnly_ID"));
        if (onlyOrgId == 0)
        {
            return false;
        }

        if (onlyOrgId == adOrgId)
        {
            return false;
        }

        m_onlyOrg ??= MOrg.Get(GetCtx(), onlyOrgId);
        // Not summary only - i.e. skip it.
        if (m_onlyOrg.IsSummary != "Y")
        {
            return true;
        }

        var onlyOrgs = GetOnlyOrgs();
        if (onlyOrgs is null)
        {
            return false;
        }

        foreach (var org in onlyOrgs)
        {
            if (adOrgId == org)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The standard precision of the schema currency.</summary>
    public int GetStdPrecision()
    {
        if (m_stdPrecision < 0)
        {
            var currencyId = Get_ValueAsInt(GetColumnIndex("C_Currency_ID"));
            m_stdPrecision = MCurrency.GetStdPrecision(GetCtx(), currencyId);
            m_costPrecision = MCurrency.GetStdPrecision(GetCtx(), currencyId); // Java's MCurrency has no separate costing precision accessor here
        }

        return m_stdPrecision;
    }

    /// <summary>The costing precision of the schema currency.</summary>
    public int GetCostingPrecision()
    {
        if (m_costPrecision < 0)
        {
            _ = GetStdPrecision();
        }

        return m_costPrecision;
    }

    /// <summary>Applies the costing defaults (cost-type creation is a documented gap).</summary>
    public void CheckCosting()
    {
        Log.Info(ToString());
        // Documented gap: Java creates the MCostType and material cost elements here.
        if (CostingLevel is null)
        {
            CostingLevel = COSTINGLEVEL_Client;
        }

        if (CostingMethod is null)
        {
            CostingMethod = COSTINGMETHOD_StandardCosting;
        }

        if (GAAP is null)
        {
            GAAP = GAAP_InternationalGAAP;
        }
    }

    /// <summary>Whether costing is at client level.</summary>
    public bool IsCostingLevelClient()
    {
        var s = CostingLevel;
        return s is null || COSTINGLEVEL_Client.Equals(s);
    }

    /// <summary>Whether costing is at organization level.</summary>
    public bool IsCostingLevelOrg() => COSTINGLEVEL_Organization.Equals(CostingLevel);

    /// <summary>Whether costing is at batch/lot level.</summary>
    public bool IsCostingLevelBatch() => COSTINGLEVEL_BatchLot.Equals(CostingLevel);

    /// <summary>Whether PO commitments are created.</summary>
    public bool IsCreatePOCommitment()
    {
        var s = CommitmentType;
        return s is not null
               && (COMMITMENTTYPE_POCommitmentOnly.Equals(s)
                   || COMMITMENTTYPE_POCommitmentReservation.Equals(s)
                   || COMMITMENTTYPE_POSOCommitmentReservation.Equals(s)
                   || COMMITMENTTYPE_POSOCommitment.Equals(s));
    }

    /// <summary>Whether SO commitments are created.</summary>
    public bool IsCreateSOCommitment()
    {
        var s = CommitmentType;
        return s is not null
               && (COMMITMENTTYPE_SOCommitmentOnly.Equals(s)
                   || COMMITMENTTYPE_POSOCommitmentReservation.Equals(s)
                   || COMMITMENTTYPE_POSOCommitment.Equals(s));
    }

    /// <summary>Whether reservations are created.</summary>
    public bool IsCreateReservation()
    {
        var s = CommitmentType;
        return s is not null
               && (COMMITMENTTYPE_POCommitmentReservation.Equals(s)
                   || COMMITMENTTYPE_POSOCommitmentReservation.Equals(s));
    }

    /// <summary>The tax correction type (defaulted from the discount flag).</summary>
    public string? GetTaxCorrectionType()
    {
        if (TaxCorrectionType is null) // created 07/23/06 2.5.3d
        {
            TaxCorrectionType = IsDiscountCorrectsTax == "Y"
                ? TAXCORRECTIONTYPE_Write_OffAndDiscount
                : TAXCORRECTIONTYPE_None;
        }

        return TaxCorrectionType;
    }

    /// <summary>Whether tax correction is enabled.</summary>
    public bool IsTaxCorrection() => !TAXCORRECTIONTYPE_None.Equals(GetTaxCorrectionType());

    /// <summary>Whether the discount is tax-corrected.</summary>
    public bool IsTaxCorrectionDiscount()
        => TAXCORRECTIONTYPE_DiscountOnly.Equals(GetTaxCorrectionType())
           || TAXCORRECTIONTYPE_Write_OffAndDiscount.Equals(GetTaxCorrectionType());

    /// <summary>Whether the write-off is tax-corrected.</summary>
    public bool IsTaxCorrectionWriteOff()
        => TAXCORRECTIONTYPE_Write_OffOnly.Equals(GetTaxCorrectionType())
           || TAXCORRECTIONTYPE_Write_OffAndDiscount.Equals(GetTaxCorrectionType());

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (AD_Org_ID != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        if (TaxCorrectionType is null)
        {
            TaxCorrectionType = IsDiscountCorrectsTax == "Y"
                ? TAXCORRECTIONTYPE_Write_OffAndDiscount
                : TAXCORRECTIONTYPE_None;
        }

        CheckCosting();

        // Check primary.
        var onlyOrgId = Get_ValueAsInt(GetColumnIndex("AD_OrgOnly_ID"));
        if (onlyOrgId != 0)
        {
            var info = MClientInfo.Get(GetCtx(), AD_Client_ID, Get_TrxName());
            if (info.Get_ValueAsInt(info.GetColumnIndex("C_AcctSchema1_ID"))
                == Get_ValueAsInt(GetColumnIndex("C_AcctSchema_ID")))
            {
                Set_ValueNoCheck("AD_OrgOnly_ID", 0);
            }
        }

        return true;
    }
}
