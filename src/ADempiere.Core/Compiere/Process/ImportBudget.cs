using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Budget.
/// Port of <c>org.compiere.process.ImportBudget</c> (695 lines).
/// </summary>
/// <remarks>
/// The Java class extends the generated <c>ImportBudgetAbstract</c>. That abstract class is not on disk as a separate
/// type: its parameter fields and getters are folded into this class and its <c>prepare()</c> becomes
/// <see cref="Prepare"/>, which reads the same parameters with the ported
/// <c>GetParameterAs*</c> accessors of <see cref="SvrProcess"/>.
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>BigDecimal</c> →
/// <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>PreparedStatement</c> →
/// <see cref="Compiere.Util.SqlStatement"/> from <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>.
/// </item>
/// <item><c>ArrayList</c> → <see cref="List{T}"/>; <c>int[]</c> query results → <see cref="List{T}"/> materialized with
/// <c>ToArray()</c>; <c>DateFormat</c>/<c>SimpleDateFormat("yyyy-MM")</c> →
/// <see cref="DateTime.ToString(string, IFormatProvider)"/> with <see cref="CultureInfo.InvariantCulture"/>.</item>
/// <item>Java's <c>Calendar</c> arithmetic in <see cref="DefinePeriods"/> becomes the equivalent
/// <see cref="DateTime"/> members (<c>add(Calendar.DATE, 1)</c> → <see cref="DateTime.AddDays(double)"/>,
/// <c>add(Calendar.MONTH, offset)</c> → <see cref="DateTime.AddMonths(int)"/>, <c>get(Calendar.MONTH)</c> →
/// <see cref="DateTime.Month"/>); the no-op line <c>cal.setTimeInMillis(nextDate.getTime())</c> is kept as an
/// assignment so the Java line sequence stays visible.</item>
/// <item>Java's thread-safe <c>AtomicReference&lt;BigDecimal&gt;</c> accumulators in <see cref="ValidateBudget"/> and
/// <c>AtomicInteger</c> line counter in <see cref="CreateJournalLine"/> are plain locals: the Java code only uses them
/// from the single-threaded <c>stream().forEach</c>, which becomes a <c>foreach</c> here, so no atomics are needed.</item>
/// <item><c>Env.ZERO</c> → <c>0m</c>; <c>BigDecimal.ONE</c> → <c>1m</c>; <c>BigDecimal.abs()</c> →
/// <see cref="Math.Abs(decimal)"/>; <c>BigDecimal.signum()</c> → <see cref="Math.Sign(decimal)"/>.</item>
/// <item>Java's generated <c>setProcessed(true)</c>/<c>setI_IsImported(true)</c> write <c>"Y"</c>/<c>"N"</c>; the ported
/// generated properties are plain strings, so the flags are written as <c>"Y"</c> and <c>Processed</c> is written through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> because the generated property is read-only (Java writes it with
/// the protected <c>set_ValueNoCheck</c>).</item>
/// <item>Query flag parameters: Java's <c>DB.setParameter</c> converts <c>Boolean</c> to <c>"Y"</c>/<c>"N"</c> when it
/// binds a parameter. The ported binder keeps a <see cref="bool"/> as a boolean, which would not compare against the
/// <c>char</c> flags, so the two flag parameters of <see cref="GetBudget"/> are passed as <c>"Y"</c>/<c>"N"</c> like Java
/// does on the wire.</item>
/// <item><c>AdempiereException</c> is the ported <see cref="AdempiereException"/>; <c>Msg.parseTranslation</c> →
/// <see cref="Msg.ParseTranslation(IDictionary{string, object}, string)"/>.</item>
/// </list>
/// <para>Omitted members:</para>
/// <list type="bullet">
/// <item>The generated <c>DocAction</c> parameter of <c>ImportBudgetAbstract</c> is read but never used by the Java class
/// itself; it is not stored here (storing an unused field would raise CS0414).</item>
/// <item>The generated setters of the abstract class (<c>setNoOfPeriods</c>, <c>setOrganizationId</c>, …) have no caller
/// in the Java class and are not reproduced; the generated getters that the Java class uses are kept.</item>
/// </list>
/// <para>Substitutions for model classes that are not on disk:</para>
/// <list type="bullet">
/// <item><c>MProject.Table_Name</c>/<c>MProject.COLUMNNAME_Value</c> (the project model is not ported) →
/// <see cref="X_C_Project.Table_Name"/>/<see cref="X_C_Project.COLUMNNAME_Value"/>, which are the values the Java model
/// inherits.</item>
/// <item><c>MAcctSchemaElement.getAD_Column()</c> returns an <c>I_AD_Column</c> model in Java; the ported generated
/// column only exposes <c>AD_Column_ID</c>, so the column is loaded with <see cref="MColumn.Get"/> and its table with
/// <see cref="MTable.Get(IDictionary{string, object}, int)"/> — exactly the two lookups Java performs.</item>
/// <item><c>BMatch</c>/<c>MCampaign</c> etc. that are on disk are used directly; <c>MAcctSchema.getAcctSchemaElements</c>
/// is the static <see cref="MAcctSchemaElement.GetAcctSchemaElements"/>.</item>
/// </list>
/// </remarks>
public class ImportBudget : SvrProcess
{
    /// <summary>Parameter Value for accountDate.</summary>
    private DateTime? accountDate;

    /// <summary>Parameter Value for noOfPeriods.</summary>
    private int noOfPeriods;

    /// <summary>Parameter Value for organizationId.</summary>
    private int organizationId;

    /// <summary>Parameter Value for batchDescription.</summary>
    private string? batchDescription;

    /// <summary>Parameter Value for accountingSchemaId.</summary>
    private int accountingSchemaId;

    /// <summary>Parameter Value for isDeleteoldimportedrecords.</summary>
    private bool isDeleteoldimportedrecords;

    /// <summary>GL periods used by the journal batch.</summary>
    private readonly List<MPeriod> glPeriods = [];

    /// <summary>Accounting dates of the GL periods.</summary>
    private readonly List<DateTime> glPeriodsDates = [];

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        accountDate = GetParameterAsTimestamp("DateAcct");
        noOfPeriods = GetParameterAsInt("No_Of_Periods");
        organizationId = GetParameterAsInt("AD_Org_ID");
        batchDescription = GetParameterAsString("BatchDescription");
        accountingSchemaId = GetParameterAsInt("C_AcctSchema_ID");
        isDeleteoldimportedrecords = GetParameterAsBoolean("DeleteOldImported");
        //  The "DocAction" parameter is read by the Java generated abstract class but the process never uses it;
        //  see the omitted members in the type remarks.
    }

    /// <summary>Parameter Value for accountDate.</summary>
    private DateTime? GetAccountDate() => accountDate;

    /// <summary>Parameter Value for noOfPeriods.</summary>
    private int GetNoOfPeriods() => noOfPeriods;

    /// <summary>Parameter Value for organizationId.</summary>
    private int GetOrganizationId() => organizationId;

    /// <summary>Parameter Value for batchDescription.</summary>
    private string? GetBatchDescription() => batchDescription;

    /// <summary>Parameter Value for accountingSchemaId.</summary>
    private int GetAccountingSchemaId() => accountingSchemaId;

    /// <summary>Parameter Value for isDeleteoldimportedrecords.</summary>
    private bool IsDeleteoldimportedrecords() => isDeleteoldimportedrecords;

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        //  Validate Budget
        var importBudgetCurrent = new X_I_Budget(GetCtx(), GetRecord_ID(), null);
        var budgetId = importBudgetCurrent.GL_Budget_ID;
        if (budgetId <= 0)
        {
            budgetId = GetId(X_GL_Budget.Table_Name, X_GL_Budget.COLUMNNAME_Name + "=?", Get_TrxName(),
                importBudgetCurrent.BudgetCode);
        }

        if (budgetId <= 0)
        {
            throw new AdempiereException("@GL_Budget_ID@ @NotFound@");
        }
        else
        {
            importBudgetCurrent.GL_Budget_ID = budgetId;
            importBudgetCurrent.SaveEx();
        }

        var acctSchema = MAcctSchema.Get(GetCtx(), GetAccountingSchemaId());
        if (acctSchema.C_AcctSchema_ID == 0)
        {
            throw new AdempiereException("@C_AcctSchema_ID@ @NotFound@");
        }

        var period = MPeriod.Get(GetCtx(), acctSchema.C_Period_ID);
        if (period is null)
        {
            throw new AdempiereException("@C_Period_ID@ @NotFound@");
        }

        var acctSchemaElements = MAcctSchemaElement.GetAcctSchemaElements(acctSchema);

        var glCategoryId = DB.GetSQLValue(Get_TrxName(),
            "SELECT GL_Category_ID FROM GL_Category WHERE Name = 'Manual'  AND AD_Client_ID =? ",
            Env.GetAD_Client_ID(GetCtx()));
        var currencyId = acctSchema.C_Currency_ID;
        var docTypeId = DB.GetSQLValue(Get_TrxName(),
            "SELECT C_DocType_ID FROM C_DocType WHERE Name = 'GL Journal' AND AD_Client_ID=?",
            Env.GetAD_Client_ID(GetCtx()));
        var conversionTypeId = DB.GetSQLValue(Get_TrxName(),
            "SELECT C_ConversionType_ID FROM C_ConversionType WHERE Value =? ", "S");

        var documentNo = importBudgetCurrent.BatchDocumentNo;
        var calendarId = period.GetC_Calendar_ID();

        if (IsDeleteoldimportedrecords())
        {
            foreach (var importBudgetId in GetBudget(documentNo, true, true))
            {
                var importBudget = new X_I_Budget(GetCtx(), importBudgetId, null);
                importBudget.DeleteEx(true, null);
            }
        }

        //Validation document
        var budgetLinesIds = GetBudget(documentNo, false, false);
        ValidateBudget(budgetLinesIds);

        foreach (var importBudgetId in budgetLinesIds)
        {
            Trx.Run(trxName =>
                {
                    var importBudget = new X_I_Budget(GetCtx(), importBudgetId, trxName);
                    importBudget.I_ErrorMsg = null;
                    FillIdValues(importBudget, acctSchemaElements, trxName);
                }
            );
        }

        // Validate  have not Error
        foreach (var importBudgetId in budgetLinesIds)
        {
            var importBudget = new X_I_Budget(GetCtx(), importBudgetId, null);
            if (importBudget.I_ErrorMsg is not null)
            {
                throw new AdempiereException("@GL_Budget_ID@ @ProcessFailed@");
            }
        }

        Trx.Run(trxName => GenerateJournalBatch(trxName, documentNo, glCategoryId, docTypeId, currencyId,
            conversionTypeId, calendarId, importBudgetCurrent.GL_Budget_ID));
        return "@Ok@";
    }

    /// <summary>
    /// Fill Id Values.
    /// </summary>
    /// <param name="importBudget">Import budget line.</param>
    /// <param name="acctSchemaElements">Accounting schema elements.</param>
    /// <param name="trxName">Transaction name.</param>
    private void FillIdValues(X_I_Budget importBudget, MAcctSchemaElement[] acctSchemaElements, string? trxName)
    {
        var stringError = new StringBuilder("");
        //  Set Organization
        var orgId = 0;
        if (importBudget.AD_Org_ID > 0)
        {
            orgId = importBudget.AD_Org_ID;
        }

        if (orgId <= 0 && importBudget.OrgValue is not null)
        {
            orgId = GetId(MOrg.Table_Name, MOrg.COLUMNNAME_Value + "=?", trxName, importBudget.OrgValue);
        }

        if (orgId > 0 && importBudget.AD_Org_ID <= 0)
        {
            importBudget.AD_Org_ID = orgId;
        }

        if (importBudget.AD_Org_ID <= 0 && importBudget.OrgValue is not null)
        {
            stringError.Append("@AD_Org_ID@ @NotFound@ ");
        }

        //  Set Organization Trx
        var orgTrxId = 0;
        if (importBudget.AD_OrgTrx_ID > 0)
        {
            orgTrxId = importBudget.AD_OrgTrx_ID;
        }

        if (orgTrxId <= 0 && importBudget.OrgTrxValue is not null)
        {
            orgTrxId = GetId(MOrg.Table_Name, MOrg.COLUMNNAME_Value + "=?", trxName, importBudget.OrgTrxValue);
        }

        if (orgTrxId > 0 && importBudget.AD_OrgTrx_ID <= 0)
        {
            importBudget.AD_OrgTrx_ID = orgTrxId;
        }

        if (importBudget.AD_OrgTrx_ID <= 0 && importBudget.OrgTrxValue is not null)
        {
            stringError.Append("@AD_OrgTrx_ID@ @NotFound@ ");
        }

        //  Set Account Schema
        var accountSchemaId = 0;
        if (importBudget.C_AcctSchema_ID > 0)
        {
            accountSchemaId = importBudget.C_AcctSchema_ID;
        }

        if (accountSchemaId <= 0 && importBudget.AcctSchemaName is not null)
        {
            accountSchemaId = GetId(MAcctSchema.Table_Name, MAcctSchema.COLUMNNAME_Name + "=?", trxName,
                importBudget.AcctSchemaName);
        }

        if (accountSchemaId > 0 && importBudget.C_AcctSchema_ID <= 0)
        {
            importBudget.C_AcctSchema_ID = accountSchemaId;
        }
        else
        {
            accountSchemaId = GetAccountingSchemaId();
            importBudget.C_AcctSchema_ID = accountSchemaId;
        }

        //  Set Budget
        var budgetId = 0;
        if (importBudget.GL_Budget_ID > 0)
        {
            budgetId = importBudget.GL_Budget_ID;
        }

        if (budgetId <= 0 && importBudget.BudgetCode is not null)
        {
            budgetId = GetId(X_GL_Budget.Table_Name, X_GL_Budget.COLUMNNAME_Name + "=?", trxName,
                importBudget.BudgetCode);
        }

        if (budgetId > 0 && importBudget.GL_Budget_ID <= 0)
        {
            importBudget.GL_Budget_ID = budgetId;
        }

        if (importBudget.GL_Budget_ID <= 0 && importBudget.BudgetCode is not null)
        {
            stringError.Append("@GL_Budget_ID@ @NotFound@ ");
        }

        //  Set Asset
        var assetId = 0;
        if (importBudget.A_Asset_ID > 0)
        {
            assetId = importBudget.A_Asset_ID;
        }

        if (assetId <= 0 && importBudget.AssetValue is not null)
        {
            assetId = GetId(I_A_Asset.Table_Name, "Value = ?", trxName, importBudget.AssetValue);
        }

        if (assetId > 0 && importBudget.A_Asset_ID <= 0)
        {
            importBudget.A_Asset_ID = assetId;
        }

        if (importBudget.A_Asset_ID <= 0 && importBudget.AssetValue is not null)
        {
            stringError.Append("@A_Asset_ID@ @NotFound@ ");
        }

        //  Set Account
        var accountId = 0;
        if (importBudget.Account_ID > 0)
        {
            accountId = importBudget.Account_ID;
        }

        if (accountId <= 0 && importBudget.AccountValue is not null)
        {
            foreach (var acctSchemaElement in acctSchemaElements)
            {
                if (MAcctSchemaElement.ELEMENTTYPE_Account != acctSchemaElement.ElementType)
                {
                    continue;
                }

                var where = MElementValue.COLUMNNAME_C_Element_ID + "=? AND " + MElementValue.COLUMNNAME_Value + "=?";
                importBudget.Account_ID = GetId(MElementValue.Table_Name, where, trxName,
                    acctSchemaElement.C_Element_ID, importBudget.AccountValue);
            }
        }

        if (importBudget.Account_ID <= 0 && importBudget.AccountValue is not null)
        {
            stringError.Append("@Account_ID@ @NotFound@ ");
        }

        var partnerId = 0;
        if (importBudget.C_BPartner_ID > 0)
        {
            partnerId = importBudget.C_BPartner_ID;
        }

        if (partnerId <= 0 && importBudget.BPartnerValue is not null)
        {
            var partner = MBPartner.Get(GetCtx(), importBudget.BPartnerValue);
            if (partner is not null)
            {
                partnerId = partner.C_BPartner_ID;
            }
        }

        if (partnerId > 0 && importBudget.C_BPartner_ID <= 0)
        {
            importBudget.C_BPartner_ID = partnerId;
        }

        if (importBudget.C_BPartner_ID <= 0 && importBudget.BPartnerValue is not null)
        {
            stringError.Append("@C_BPartner_ID@ @NotFound@ ");
        }

        //  Set Product
        var productId = 0;
        if (importBudget.M_Product_ID > 0)
        {
            productId = importBudget.M_Product_ID;
        }

        if (productId <= 0 && importBudget.ProductValue is not null)
        {
            productId = GetId(MProduct.Table_Name, MProduct.COLUMNNAME_Value + "=?", trxName,
                importBudget.ProductValue);
        }

        if (productId > 0 && importBudget.M_Product_ID <= 0)
        {
            importBudget.M_Product_ID = productId;
        }

        if (importBudget.M_Product_ID <= 0 && importBudget.ProductValue is not null)
        {
            stringError.Append("@M_Product_ID@ @NotFound@ ");
        }

        //  Set Project
        var projectId = 0;
        if (importBudget.C_Project_ID > 0)
        {
            projectId = importBudget.C_Project_ID;
        }

        if (projectId <= 0 && importBudget.ProjectValue is not null)
        {
            projectId = GetId(X_C_Project.Table_Name, X_C_Project.COLUMNNAME_Value + "=?", trxName,
                importBudget.ProjectValue);
        }

        if (projectId > 0 && importBudget.C_Project_ID <= 0)
        {
            importBudget.C_Project_ID = projectId;
        }

        if (importBudget.C_Project_ID <= 0 && importBudget.ProjectValue is not null)
        {
            stringError.Append("@C_Project_ID@ @NotFound@ ");
        }

        //  Set Campaign
        var campaignId = 0;
        if (importBudget.C_Campaign_ID > 0)
        {
            campaignId = importBudget.C_Campaign_ID;
        }

        if (campaignId <= 0 && importBudget.CampaignValue is not null)
        {
            campaignId = GetId(MCampaign.Table_Name, MCampaign.COLUMNNAME_Value + "=?", trxName,
                importBudget.CampaignValue);
        }

        if (campaignId > 0 && importBudget.C_Campaign_ID <= 0)
        {
            importBudget.C_Campaign_ID = campaignId;
        }

        if (importBudget.C_Campaign_ID <= 0 && importBudget.CampaignValue is not null)
        {
            stringError.Append("@C_Campaign_ID@ @NotFound@ ");
        }

        //  Set Sales Region
        var salesRegionId = 0;
        if (importBudget.C_SalesRegion_ID > 0)
        {
            salesRegionId = importBudget.C_SalesRegion_ID;
        }

        if (salesRegionId <= 0 && importBudget.SalesRegionValue is not null)
        {
            salesRegionId = GetId(MSalesRegion.Table_Name, MSalesRegion.COLUMNNAME_Value + "=?", trxName,
                importBudget.SalesRegionValue);
        }

        if (salesRegionId > 0 && importBudget.C_SalesRegion_ID <= 0)
        {
            importBudget.C_SalesRegion_ID = salesRegionId;
        }

        if (importBudget.C_SalesRegion_ID <= 0 && importBudget.SalesRegionValue is not null)
        {
            stringError.Append("@C_SalesRegion_ID@ @NotFound@");
        }

        //  Set Activity Id
        var activityId = 0;
        if (importBudget.C_Activity_ID > 0)
        {
            activityId = importBudget.C_Activity_ID;
        }

        if (activityId <= 0 && importBudget.ActivityValue is not null)
        {
            activityId = GetId(MActivity.Table_Name, MActivity.COLUMNNAME_Value + "=?", trxName,
                importBudget.ActivityValue);
        }

        if (accountId > 0 && importBudget.C_Activity_ID <= 0)
        {
            importBudget.C_Activity_ID = activityId;
        }

        if (importBudget.C_Activity_ID <= 0 && importBudget.ActivityValue is not null)
        {
            stringError.Append("@C_SalesRegion_ID@ @NotFound@ ");
        }

        //  Set Sub Acct Id
        var subAcctountId = 0;
        if (importBudget.C_SubAcct_ID > 0)
        {
            subAcctountId = importBudget.C_SubAcct_ID;
        }

        if (subAcctountId <= 0 && importBudget.SubAcctValue is not null)
        {
            subAcctountId = GetId(X_C_SubAcct.Table_Name, X_C_SubAcct.COLUMNNAME_Value + "=?", trxName,
                importBudget.SubAcctValue);
        }

        if (subAcctountId > 0 && importBudget.C_SubAcct_ID <= 0)
        {
            importBudget.C_SubAcct_ID = subAcctountId;
        }

        if (importBudget.C_SubAcct_ID <= 0 && importBudget.SubAcctValue is not null)
        {
            stringError.Append("@C_SubAcct_ID@ @NotFound@ ");
        }

        //  Set User 1
        var user1Id = 0;
        if (importBudget.User1_ID > 0)
        {
            user1Id = importBudget.User1_ID;
        }

        if (user1Id <= 0 && importBudget.User1_ID <= 0 && importBudget.UserValue1 is not null)
        {
            foreach (var acctSchemaElement in acctSchemaElements)
            {
                if (MAcctSchemaElement.ELEMENTTYPE_UserList1 != acctSchemaElement.ElementType)
                {
                    continue;
                }

                var where = MElementValue.COLUMNNAME_C_Element_ID + "=? AND " + MElementValue.COLUMNNAME_Value + "=?";
                importBudget.User1_ID = GetId(MElementValue.Table_Name, where, trxName,
                    acctSchemaElement.C_Element_ID, importBudget.UserValue1);
            }
        }

        if (importBudget.User1_ID <= 0 && importBudget.UserValue1 is not null)
        {
            stringError.Append("@User1_ID@ @NotFound@ ");
        }

        //  User 2
        var user2Id = 0;
        if (importBudget.User2_ID > 0)
        {
            user2Id = importBudget.User2_ID;
        }

        if (user2Id <= 0 && importBudget.User2_ID <= 0 && importBudget.UserValue2 is not null)
        {
            foreach (var acctSchemaElement in acctSchemaElements)
            {
                if (MAcctSchemaElement.ELEMENTTYPE_UserList2 != acctSchemaElement.ElementType)
                {
                    continue;
                }

                var where = MElementValue.COLUMNNAME_C_Element_ID + "=? AND " + MElementValue.COLUMNNAME_Value + "=?";
                importBudget.User2_ID = GetId(MElementValue.Table_Name, where, trxName,
                    acctSchemaElement.C_Element_ID, importBudget.UserValue2);
            }
        }

        if (importBudget.User2_ID <= 0 && importBudget.UserValue2 is not null)
        {
            stringError.Append("@User2_ID@ @NotFound@ ");
        }

        var user3Id = 0;
        if (importBudget.User3_ID > 0)
        {
            user3Id = importBudget.User3_ID;
        }

        if (user3Id <= 0 && importBudget.User3_ID <= 0 && importBudget.UserValue3 is not null)
        {
            foreach (var acctSchemaElement in acctSchemaElements)
            {
                if (MAcctSchemaElement.ELEMENTTYPE_UserList3 != acctSchemaElement.ElementType)
                {
                    continue;
                }

                var where = MElementValue.COLUMNNAME_C_Element_ID + "=? AND " + MElementValue.COLUMNNAME_Value + "=?";
                importBudget.User3_ID = GetId(MElementValue.Table_Name, where, trxName,
                    acctSchemaElement.C_Element_ID, importBudget.UserValue3);
            }
        }

        if (importBudget.User3_ID <= 0 && importBudget.UserValue3 is not null)
        {
            stringError.Append("@User3_ID@ @NotFound@ ");
        }

        var user4Id = 0;
        if (importBudget.User4_ID > 0)
        {
            user4Id = importBudget.User4_ID;
        }

        if (user4Id <= 0 && importBudget.User4_ID <= 0 && importBudget.UserValue4 is not null)
        {
            foreach (var acctSchemaElement in acctSchemaElements)
            {
                if (MAcctSchemaElement.ELEMENTTYPE_UserList4 != acctSchemaElement.ElementType)
                {
                    continue;
                }

                var where = MElementValue.COLUMNNAME_C_Element_ID + "=? AND " + MElementValue.COLUMNNAME_Value + "=?";
                importBudget.User4_ID = GetId(MElementValue.Table_Name, where, trxName,
                    acctSchemaElement.C_Element_ID, importBudget.UserValue4);
            }
        }

        if (importBudget.User4_ID <= 0 && importBudget.UserValue4 is not null)
        {
            stringError.Append("@User4_ID@ @NotFound@ ");
        }

        var userElement1Id = 0;
        if (importBudget.UserElement1_ID > 0)
        {
            userElement1Id = importBudget.UserElement1_ID;
        }

        if (userElement1Id <= 0 && importBudget.UserElement1_ID <= 0 && importBudget.UserElementValue1 is not null)
        {
            foreach (var acctSchemaElement in acctSchemaElements)
            {
                if (MAcctSchemaElement.ELEMENTTYPE_UserElement1 != acctSchemaElement.ElementType)
                {
                    continue;
                }

                var column = MColumn.Get(GetCtx(), acctSchemaElement.AD_Column_ID);
                var table = MTable.Get(GetCtx(), column.GetAD_Table_ID())
                            ?? throw new AdempiereException("@AD_Table_ID@ @NotFound@");
                var columnName = table.GetColumn("Value") ?? table.GetColumn("Name");
                if (columnName is not null)
                {
                    importBudget.UserElement1_ID = GetId(table.GetTableName() ?? "", columnName.GetColumnName() + "=?",
                        trxName, importBudget.UserElementValue1);
                }
            }
        }

        if (importBudget.UserElement1_ID <= 0 && importBudget.UserElementValue1 is not null)
        {
            stringError.Append("@UserElement1_ID@ @NotFound@ ");
        }

        var userElement2Id = 0;
        if (importBudget.UserElement2_ID > 0)
        {
            userElement2Id = importBudget.UserElement2_ID;
        }

        if (userElement2Id <= 0 && importBudget.UserElement2_ID <= 0 && importBudget.UserElementValue2 is not null)
        {
            foreach (var acctSchemaElement in acctSchemaElements)
            {
                if (MAcctSchemaElement.ELEMENTTYPE_UserElement2 != acctSchemaElement.ElementType)
                {
                    continue;
                }

                var column = MColumn.Get(GetCtx(), acctSchemaElement.AD_Column_ID);
                var table = MTable.Get(GetCtx(), column.GetAD_Table_ID())
                            ?? throw new AdempiereException("@AD_Table_ID@ @NotFound@");
                var columnName = table.GetColumn("Value") ?? table.GetColumn("Name");
                if (columnName is not null)
                {
                    importBudget.UserElement2_ID = GetId(table.GetTableName() ?? "", columnName.GetColumnName() + "=?",
                        trxName, importBudget.UserElementValue2);
                }
            }
        }

        if (importBudget.UserElement2_ID <= 0 && importBudget.UserElementValue2 is not null)
        {
            stringError.Append("@UserElement2_ID@ @NotFound@ ");
        }

        if (accountSchemaId <= 0)
        {
            stringError.Append("@C_AcctSchema_ID@ @NotFound@ ");
        }

        if (budgetId <= 0)
        {
            stringError.Append("@GL_Budget_ID@ @NotFound@ ");
        }

        if (accountId <= 0)
        {
            stringError.Append("@Account_ID@ @NotFound@ ");
        }

        var errorMessage = stringError.ToString();
        if (errorMessage.Length > 0)
        {
            importBudget.I_ErrorMsg = Msg.ParseTranslation(GetCtx(), errorMessage);
            importBudget.SaveEx();
        }

        importBudget.SaveEx();
    }

    /// <summary>
    /// Validate Quantity Check.
    /// </summary>
    /// <param name="budgetLinesIds">Import budget line IDs.</param>
    private void ValidateBudget(int[] budgetLinesIds)
    {
        //  Java accumulates the 12 monthly balances in AtomicReference instances because the accumulation runs in a
        //  stream().forEach lambda; the ported single-threaded foreach needs plain decimals.
        var balance0 = 0m;
        var balance1 = 0m;
        var balance2 = 0m;
        var balance3 = 0m;
        var balance4 = 0m;
        var balance5 = 0m;
        var balance6 = 0m;
        var balance7 = 0m;
        var balance8 = 0m;
        var balance9 = 0m;
        var balance10 = 0m;
        var balance11 = 0m;

        foreach (var importBudgetId in budgetLinesIds)
        {
            var importBudget = new X_I_Budget(GetCtx(), importBudgetId, null);
            var month0Amt = importBudget.Month_0_Amt ?? 0m;
            var month0Qty = importBudget.Month_0_Qty ?? 0m;
            var month1Amt = importBudget.Month_1_Amt ?? 0m;
            var month1Qty = importBudget.Month_1_Qty ?? 0m;
            var month2Amt = importBudget.Month_2_Amt ?? 0m;
            var month2Qty = importBudget.Month_2_Qty ?? 0m;
            var month3Amt = importBudget.Month_3_Amt ?? 0m;
            var month3Qty = importBudget.Month_3_Qty ?? 0m;
            var month4Amt = importBudget.Month_4_Amt ?? 0m;
            var month4Qty = importBudget.Month_4_Qty ?? 0m;
            var month5Amt = importBudget.Month_5_Amt ?? 0m;
            var month5Qty = importBudget.Month_5_Qty ?? 0m;
            var month6Amt = importBudget.Month_6_Amt ?? 0m;
            var month6Qty = importBudget.Month_6_Qty ?? 0m;
            var month7Amt = importBudget.Month_7_Amt ?? 0m;
            var month7Qty = importBudget.Month_7_Qty ?? 0m;
            var month8Amt = importBudget.Month_8_Amt ?? 0m;
            var month8Qty = importBudget.Month_8_Qty ?? 0m;
            var month9Amt = importBudget.Month_9_Amt ?? 0m;
            var month9Qty = importBudget.Month_9_Qty ?? 0m;
            var month10Amt = importBudget.Month_10_Amt ?? 0m;
            var month10Qty = importBudget.Month_10_Qty ?? 0m;
            var month11Amt = importBudget.Month_11_Amt ?? 0m;
            var month11Qty = importBudget.Month_11_Qty ?? 0m;
            if ((Math.Sign(month0Amt) != 0 && Math.Sign(month0Qty) != 0
                 && Math.Sign(month0Amt) != Math.Sign(month0Qty))
                || (Math.Sign(month1Amt) != 0 && Math.Sign(month1Qty) != 0
                    && Math.Sign(month1Amt) != Math.Sign(month1Qty))
                || (Math.Sign(month2Amt) != 0 && Math.Sign(month2Qty) != 0
                    && Math.Sign(month2Amt) != Math.Sign(month2Qty))
                || (Math.Sign(month3Amt) != 0 && Math.Sign(month3Qty) != 0
                    && Math.Sign(month3Amt) != Math.Sign(month3Qty))
                || (Math.Sign(month4Amt) != 0 && Math.Sign(month4Qty) != 0
                    && Math.Sign(month4Amt) != Math.Sign(month4Qty))
                || (Math.Sign(month5Amt) != 0 && Math.Sign(month5Qty) != 0
                    && Math.Sign(month5Amt) != Math.Sign(month5Qty))
                || (Math.Sign(month6Amt) != 0 && Math.Sign(month6Qty) != 0
                    && Math.Sign(month6Amt) != Math.Sign(month6Qty))
                || (Math.Sign(month7Amt) != 0 && Math.Sign(month7Qty) != 0
                    && Math.Sign(month7Amt) != Math.Sign(month7Qty))
                || (Math.Sign(month8Amt) != 0 && Math.Sign(month8Qty) != 0
                    && Math.Sign(month8Amt) != Math.Sign(month8Qty))
                || (Math.Sign(month9Amt) != 0 && Math.Sign(month9Qty) != 0
                    && Math.Sign(month9Amt) != Math.Sign(month9Qty))
                || (Math.Sign(month10Amt) != 0 && Math.Sign(month10Qty) != 0
                    && Math.Sign(month10Amt) != Math.Sign(month10Qty))
                || (Math.Sign(month11Amt) != 0 && Math.Sign(month11Qty) != 0
                    && Math.Sign(month11Amt) != Math.Sign(month11Qty))
               )
            {
                throw new AdempiereException("@X_I_Budget_ID@ " + importBudgetId
                                                                + " ERR=Qty Mismatch. Credit Line must have negative qty and Debit line must have positive qty.");
            }

            balance0 += month0Amt;
            balance1 += month1Amt;
            balance2 += month2Amt;
            balance3 += month3Amt;
            balance4 += month4Amt;
            balance5 += month5Amt;
            balance6 += month6Amt;
            balance7 += month7Amt;
            balance8 += month8Amt;
            balance9 += month9Amt;
            balance10 += month10Amt;
            balance11 += month11Amt;
        }

        if (balance0 != 0m
            || balance1 != 0m
            || balance2 != 0m
            || balance3 != 0m
            || balance4 != 0m
            || balance5 != 0m
            || balance6 != 0m
            || balance7 != 0m
            || balance8 != 0m
            || balance9 != 0m
            || balance10 != 0m
            || balance11 != 0m)
        {
            throw new AdempiereException("Amount balance(DR-CR) of all journals are not zero");
        }
    }

    /// <summary>
    /// Generate Journal Batch.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    /// <param name="documentNo">Batch document number.</param>
    /// <param name="glCategoryId">GL category.</param>
    /// <param name="documentTypeId">Document type.</param>
    /// <param name="currencyId">Currency.</param>
    /// <param name="conversionTypeId">Conversion type.</param>
    /// <param name="calendarId">Calendar.</param>
    /// <param name="budgetId">Budget.</param>
    private void GenerateJournalBatch(string? trxName, string? documentNo, int glCategoryId, int documentTypeId,
        int currencyId, int conversionTypeId, int calendarId, int budgetId)
    {
        var journalBatch = new MJournalBatch(GetCtx(), 0, trxName);
        journalBatch.Set_ValueOfColumn(X_GL_JournalBatch.COLUMNNAME_DocumentNo, documentNo);
        journalBatch.Description = GetBatchDescription();
        journalBatch.PostingType = MJournal.POSTINGTYPE_Budget;
        journalBatch.DateAcct = GetAccountDate();
        journalBatch.DateDoc = GetAccountDate();
        journalBatch.GL_Category_ID = glCategoryId;
        journalBatch.C_Currency_ID = currencyId;
        journalBatch.C_DocType_ID = documentTypeId;
        //  Java generated setAD_Org_ID writes a read-only column through set_ValueNoCheck.
        journalBatch.Set_ValueOfColumn(X_GL_JournalBatch.COLUMNNAME_AD_Org_ID, GetOrganizationId());
        //Current Period
        var periodId = MPeriod.GetC_Period_ID(GetCtx(), GetAccountDate(), Env.GetAD_Org_ID(GetCtx()));
        journalBatch.C_Period_ID = periodId;
        journalBatch.SaveEx();
        //Create Journal
        CreateJournal(journalBatch, conversionTypeId, calendarId, budgetId);
    }

    /// <summary>
    /// Create Journal.
    /// </summary>
    /// <param name="journalBatch">Journal batch.</param>
    /// <param name="conversionTypeId">Conversion type.</param>
    /// <param name="calendarId">Calendar.</param>
    /// <param name="budgetId">Budget.</param>
    private void CreateJournal(MJournalBatch journalBatch, int conversionTypeId, int calendarId, int budgetId)
    {
        int noPeriods;
        if (GetNoOfPeriods() == 0 || GetNoOfPeriods() > 12)
        {
            noPeriods = 12;
        }
        else
        {
            noPeriods = GetNoOfPeriods();
        }

        DefinePeriods(calendarId);
        if (noPeriods > glPeriods.Count)
        {
            noPeriods = glPeriods.Count;
        }

        for (var periodNo = 0; periodNo < noPeriods; periodNo++)
        {
            var journal = new MJournal(GetCtx(), 0, journalBatch.Get_TrxName());
            journal.SetGL_JournalBatch_ID(journalBatch.GL_JournalBatch_ID);
            //  DateFormat dateFormat = new SimpleDateFormat("yyyy-MM");
            var periodStartDate = glPeriods[periodNo].StartDate
                                  ?? throw new AdempiereException("@C_Period_ID@ @NotFound@");
            var formattedDate = periodStartDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_DocumentNo,
                journalBatch.GetDocumentNo() + "-" + formattedDate);
            journal.Description = GetBatchDescription();
            journal.SetDateAcct(glPeriodsDates[periodNo]);
            journal.DateDoc = glPeriodsDates[periodNo];
            journal.C_Period_ID = glPeriods[periodNo].C_Period_ID;
            journal.SetClientOrg(journalBatch.AD_Client_ID, journalBatch.AD_Org_ID);
            journal.PostingType = MJournal.POSTINGTYPE_Budget;
            journal.GL_Category_ID = journalBatch.GL_Category_ID;
            journal.C_Currency_ID = journalBatch.C_Currency_ID;
            journal.C_DocType_ID = journalBatch.C_DocType_ID;
            journal.CurrencyRate = 1m;
            journal.C_ConversionType_ID = conversionTypeId;
            journal.GL_Budget_ID = budgetId;
            //  Java generated setC_AcctSchema_ID writes a read-only column.
            journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_C_AcctSchema_ID, GetAccountingSchemaId());
            journal.SaveEx();

            CreateJournalLine(journal, journalBatch.GetDocumentNo(), periodNo);
        }
    }

    /// <summary>
    /// Create Journal Line.
    /// </summary>
    /// <param name="journal">Journal.</param>
    /// <param name="documentNo">Document number.</param>
    /// <param name="noOfMonth">Month index.</param>
    private void CreateJournalLine(MJournal journal, string? documentNo, int noOfMonth)
    {
        var lines = 0;
        foreach (var importBudgetId in GetBudget(documentNo, false, false))
        {
            var importBudget = new X_I_Budget(GetCtx(), importBudgetId, journal.Get_TrxName());
            var amount = importBudget.Get_Value("Month_" + noOfMonth + "_Amt") as decimal?;
            var quantity = importBudget.Get_Value("Month_" + noOfMonth + "_Qty") as decimal?;
            if (amount is { } amountValue && amountValue != 0m)
            {
                var journalLine = new MJournalLine(GetCtx(), 0, journal.Get_TrxName());
                journalLine.SetGL_Journal_ID(journal.GL_Journal_ID);
                if (amountValue < 0m)
                {
                    journalLine.AmtSourceCr = Math.Abs(amountValue);
                }
                else
                {
                    journalLine.AmtSourceDr = amountValue;
                }

                if (quantity is { } quantityValue)
                {
                    journalLine.Qty = quantityValue;
                }

                //  Java generated setAD_Org_ID writes a read-only column through set_ValueNoCheck.
                journalLine.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AD_Org_ID,
                    journalLine.GetParent().AD_Org_ID);
                journalLine.SetC_Currency_ID(journal.C_Currency_ID);
                journalLine.DateAcct = journalLine.GetParent().DateAcct;
                journalLine.C_ConversionType_ID = journal.C_ConversionType_ID;
                journalLine.SetCurrencyRate(1m);
                journalLine.Line = lines;
                journalLine.Description = importBudget.Jnl_Line_Description;
                lines++;
                if (importBudget.A_Asset_ID > 0)
                {
                    journalLine.A_Asset_ID = importBudget.A_Asset_ID;
                    journalLine.A_CreateAsset = "Y";
                }

                var account = MAccount.Get(GetCtx(),
                                    importBudget.AD_Client_ID,
                                    importBudget.AD_Org_ID,
                                    importBudget.C_AcctSchema_ID,
                                    importBudget.Account_ID,
                                    importBudget.C_SubAcct_ID,
                                    importBudget.M_Product_ID,
                                    importBudget.C_BPartner_ID,
                                    importBudget.AD_OrgTrx_ID,
                                    importBudget.C_LocFrom_ID,
                                    importBudget.C_LocTo_ID,
                                    importBudget.C_SalesRegion_ID,
                                    importBudget.C_Project_ID,
                                    importBudget.C_Campaign_ID,
                                    importBudget.C_Activity_ID,
                                    importBudget.User1_ID,
                                    importBudget.User2_ID,
                                    importBudget.User3_ID,
                                    importBudget.User4_ID,
                                    importBudget.UserElement1_ID,
                                    importBudget.UserElement2_ID,
                                    journal.Get_TrxName())
                                ?? throw new AdempiereException("@C_ValidCombination_ID@ @NotFound@");
                account.SaveEx();
                journalLine.Alias_ValidCombination_ID = account.C_ValidCombination_ID;
                journalLine.SetC_ValidCombination_ID(account.C_ValidCombination_ID);
                journalLine.SaveEx();

                importBudget.I_IsImported = "Y";
                importBudget.C_ValidCombination_ID = account.C_ValidCombination_ID;
                importBudget.GL_JournalBatch_ID = journal.GL_JournalBatch_ID;
                importBudget.GL_Journal_ID = journal.GL_Journal_ID;
                importBudget.GL_JournalLine_ID = journalLine.GL_JournalLine_ID;
                //  Java generated setProcessed writes "Y"/"N" through set_ValueNoCheck.
                importBudget.Set_ValueOfColumn(X_I_Budget.COLUMNNAME_Processed, "Y");
                importBudget.SaveEx();
            }
        }
    }

    /// <summary>
    /// Defines the periods of the journal batch.
    /// </summary>
    /// <param name="calendarId">Calendar.</param>
    /// <returns>The GL periods.</returns>
    private List<MPeriod> DefinePeriods(int calendarId)
    {
        var period = MPeriod.FindByCalendar(GetCtx(), GetAccountDate(), calendarId, null)
                     ?? throw new AdempiereException("@C_Period_ID@ @NotFound@");
        var periodEndDate = period.EndDate ?? throw new AdempiereException("@C_Period_ID@ @NotFound@");
        var periodStartDate = period.StartDate ?? throw new AdempiereException("@C_Period_ID@ @NotFound@");
        var accountDate = GetAccountDate() ?? throw new AdempiereException("@DateAcct@ @NotFound@");
        //  Calendar calendar = Calendar.getInstance(); calendar.setTimeInMillis(period.getEndDate().getTime());
        //  calendar.add(Calendar.DATE, 1);
        var endDatePlusOne = periodEndDate.AddDays(1);
        var offset = endDatePlusOne.Month - periodStartDate.Month;
        glPeriods.Add(period);
        glPeriodsDates.Add(accountDate);
        var cal = accountDate;

        for (var i = 1; i < 12; i++)
        {
            cal = cal.AddMonths(offset);
            var nextDate = cal;
            glPeriodsDates.Add(nextDate);
            var acctPeriod = MPeriod.FindByCalendar(GetCtx(), nextDate, calendarId, null);
            cal = nextDate; //  Java: cal.setTimeInMillis(nextDate.getTime()) - a no-op after the line above.
            if (acctPeriod is not null)
            {
                glPeriods.Add(acctPeriod);
            }
        }

        return glPeriods;
    }

    /// <summary>
    /// Gets the first id based on table name.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <param name="parameters">Parameters.</param>
    /// <returns>The first id, or 0.</returns>
    /// <remarks><c>Query.firstId()</c> → the first element of <see cref="Query.GetIDsAsList()"/>.</remarks>
    private int GetId(string tableName, string whereClause, string? trxName, params object?[] parameters)
    {
        var ids = new Query(GetCtx(), tableName, whereClause, trxName)
            .SetParameters(parameters)
            .SetClient_ID()
            .GetIDsAsList();
        return ids.Count > 0 ? ids[0] : 0;
    }

    /// <summary>
    /// Get budget lines by document no.
    /// </summary>
    /// <param name="documentNo">Batch document number.</param>
    /// <param name="isImported">Imported flag.</param>
    /// <param name="isProcessed">Processed flag.</param>
    /// <returns>The import budget line IDs.</returns>
    /// <remarks>
    /// Java binds the two flags as <c>Boolean</c>; <c>DB.setParameter</c> turns them into <c>"Y"</c>/<c>"N"</c> before the
    /// comparison, so the same strings are bound here.
    /// </remarks>
    private int[] GetBudget(string? documentNo, bool isImported, bool isProcessed)
    {
        var whereClause = new StringBuilder();
        whereClause
            .Append(I_I_Budget.COLUMNNAME_BatchDocumentNo).Append("=? AND ")
            .Append(I_I_Budget.COLUMNNAME_I_IsImported).Append("=? AND ")
            .Append(I_I_Budget.COLUMNNAME_Processed).Append("=?");

        return new Query(GetCtx(), X_I_Budget.Table_Name, whereClause.ToString(), null)
            .SetOnlyActiveRecords(true)
            .SetParameters(documentNo, isImported ? "Y" : "N", isProcessed ? "Y" : "N")
            .SetClient_ID()
            .GetIDsAsList()
            .ToArray();
    }
}
