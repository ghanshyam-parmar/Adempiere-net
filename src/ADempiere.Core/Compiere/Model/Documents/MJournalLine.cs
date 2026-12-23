using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Journal Line Model.
/// Port of <c>org.compiere.model.MJournalLine</c>.
/// </summary>
/// <remarks>
/// Java to C# substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/>?; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>ResultSet</c> → <see cref="DbDataReader"/>.</item>
/// <item><c>Env.ZERO</c>/<c>Env.ONE</c> are written as <c>0m</c>/<c>1m</c> (the ported <see cref="Env"/> declares no
/// arithmetic constants).</item>
/// <item>Java overrides <c>setC_Currency_ID(int)</c>, <c>setCurrencyRate(BigDecimal)</c> and
/// <c>setC_ValidCombination_ID(...)</c>; generated C# properties cannot be overridden, so the same behavior is provided by
/// the <see cref="SetC_Currency_ID"/>, <see cref="SetCurrencyRate"/> and <see cref="SetC_ValidCombination_ID(int)"/>
/// methods. The generated C# base exposes <c>AmtAcctCr</c>, <c>AmtAcctDr</c>, <c>CurrencyRate</c>,
/// <c>GL_Journal_ID</c> and <c>IsGenerated</c> as getter-only, so the Java generated setters' column writes are done with
/// protected <c>Set_ValueNoCheck</c>/<c>Set_Value</c> on this instance; the cross-instance writes from
/// <see cref="MJournal"/> use <see cref="SetGL_Journal_ID"/>/<see cref="SetIsGenerated"/>.</item>
/// <item><c>BigDecimal.doubleValue()</c> arithmetic in <see cref="SetAmtAcct"/> is kept as <see cref="double"/> so the
/// infinity/NaN guards behave exactly as in Java. The nullable amount/rate columns fall back to zero with <c>?? 0m</c>
/// where Java would throw a <see cref="NullReferenceException"/> (the generated setters guarantee non-null values in the
/// normal path); this applies to <see cref="SetAmtAcct"/> and to <see cref="BeforeSave"/>.
/// <c>new BigDecimal(double)</c> becomes a <see cref="decimal"/> cast.</item>
/// <item><c>BigDecimal.scale()</c> is reproduced by <see cref="DecimalScale"/> and
/// <c>setScale(precision, RoundingMode.HALF_UP)</c> by <see cref="Math.Round(decimal, int, MidpointRounding)"/> with
/// <see cref="MidpointRounding.AwayFromZero"/>; both are applied only when the scale exceeds the currency precision,
/// as in Java.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> are not used directly in this class; <c>DB.getSQLValue</c> has no
/// "NULL as 0" JDBC behavior in the port (it returns -1 for SQL NULL), so <see cref="UpdateJournalTotal"/> wraps the
/// batch id lookup in <c>COALESCE</c> to keep Java's 0 ("no batch") branch.</item>
/// <item>Java's <c>serialVersionUID</c> has no C# counterpart.</item>
/// </list>
/// The interfaces and models referenced by the Java class exist in the port: <see cref="MJournal"/>,
/// <see cref="MAccount"/>, <see cref="MElementValue"/>, <see cref="MAcctSchemaElement"/> and
/// <see cref="MCurrency"/>. <c>DocumentReversalLineEnable</c> is the ported <see cref="DocumentReversalLineEnable"/>.
/// </remarks>
public class MJournalLine : X_GL_JournalLine, DocumentReversalLineEnable
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MJournalLine));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="journalLineId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MJournalLine(IDictionary<string, object?> ctx, int journalLineId, string? trxName = null)
        : base(ctx, journalLineId, trxName)
    {
        if (journalLineId == 0)
        {
            //	setGL_JournalLine_ID (0);		//	PK
            //	setGL_Journal_ID (0);			//	Parent
            //	setC_Currency_ID (0);
            //	setC_ValidCombination_ID (0);
            Line = 0;
            Set_ValueNoCheck(COLUMNNAME_AmtAcctCr, 0m); //	Env.ZERO
            Set_ValueNoCheck(COLUMNNAME_AmtAcctDr, 0m); //	Env.ZERO
            AmtSourceCr = 0m; //	Env.ZERO
            AmtSourceDr = 0m; //	Env.ZERO
            SetCurrencyRate(1m); //	Env.ONE
            //	setC_ConversionType_ID (0);
            DateAcct = DateTime.Now;
            SetIsGenerated(true);
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MJournalLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">Journal.</param>
    public MJournalLine(MJournal parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        SetGL_Journal_ID(parent.GL_Journal_ID);
        SetC_Currency_ID(parent.C_Currency_ID);
        C_ConversionType_ID = parent.C_ConversionType_ID;
        DateAcct = parent.DateAcct;
    }

    /// <summary>Parent.</summary>
    private MJournal? m_parentJournal;

    /// <summary>Get Parent.</summary>
    /// <returns>Parent.</returns>
    public MJournal GetParent()
    {
        var parent = m_parentJournal;
        if (parent is null)
        {
            parent = new MJournal(GetCtx(), GL_Journal_ID, Get_TrxName());
            m_parentJournal = parent;
        }

        return parent;
    }

    /// <summary>Currency Precision.</summary>
    private int m_currencyPrecision = 2;

    /// <summary>Account Combination.</summary>
    private MAccount? m_account;

    /// <summary>Account Element.</summary>
    private MElementValue? m_accountElement;

    /// <summary>Set Currency Info.</summary>
    /// <param name="currencyId">Currency.</param>
    /// <param name="conversionTypeId">Type.</param>
    /// <param name="currencyRate">Rate.</param>
    public void SetCurrency(int currencyId, int conversionTypeId, decimal? currencyRate)
    {
        SetC_Currency_ID(currencyId);
        if (conversionTypeId != 0)
        {
            C_ConversionType_ID = conversionTypeId;
        }

        if (currencyRate is { } rate && rate == 0m)
        {
            SetCurrencyRate(currencyRate);
        }
    }

    /// <summary>
    /// Set C_Currency_ID and precision.
    /// </summary>
    /// <param name="currencyId">Currency.</param>
    public void SetC_Currency_ID(int currencyId)
    {
        if (currencyId == 0)
        {
            return;
        }

        C_Currency_ID = currencyId;
        m_currencyPrecision = MCurrency.GetStdPrecision(GetCtx(), currencyId);
    }

    /// <summary>Get Currency Precision.</summary>
    /// <returns>Precision.</returns>
    public int GetPrecision()
    {
        return m_currencyPrecision;
    }

    /// <summary>Set Currency Rate.</summary>
    /// <param name="currencyRate">Check for null (-> one).</param>
    public void SetCurrencyRate(decimal? currencyRate)
    {
        if (currencyRate is null)
        {
            Log.Warning("was NULL - set to 1");
            Set_ValueNoCheck(COLUMNNAME_CurrencyRate, 1m);
        }
        else if (currencyRate < 0m)
        {
            Log.Warning("negative - " + currencyRate + " - set to 1");
            Set_ValueNoCheck(COLUMNNAME_CurrencyRate, 1m);
        }
        else
        {
            Set_ValueNoCheck(COLUMNNAME_CurrencyRate, currencyRate);
        }
    }

    /// <summary>
    /// Set Accounted Amounts only if not 0.
    /// Amounts overwritten in beforeSave - set conversion rate.
    /// </summary>
    /// <param name="amountAccountDebit">Dr.</param>
    /// <param name="amountAccountCredit">Cr.</param>
    public void SetAmtAcct(decimal? amountAccountDebit, decimal? amountAccountCredit)
    {
        //	setConversion
        var rateDebit = 0d;
        if (amountAccountDebit is { } debit && debit != 0m)
        {
            rateDebit = (double)debit / (double)(AmtSourceDr ?? 0m);
            Set_ValueNoCheck(COLUMNNAME_AmtAcctDr, debit);
        }

        var rateCredit = 0d;
        if (amountAccountCredit is { } credit && credit != 0m)
        {
            rateCredit = (double)credit / (double)(AmtSourceCr ?? 0m);
            Set_ValueNoCheck(COLUMNNAME_AmtAcctCr, credit);
        }

        if (rateDebit != 0 && rateCredit != 0 && rateDebit != rateCredit)
        {
            Log.Warning("Rates Different DR=" + rateDebit + "(used) <> CR=" + rateCredit + "(ignored)");
            rateCredit = 0;
        }

        if (rateDebit < 0 || double.IsInfinity(rateDebit) || double.IsNaN(rateDebit))
        {
            Log.Warning("DR Rate ignored - " + rateDebit);
            return;
        }

        if (rateCredit < 0 || double.IsInfinity(rateCredit) || double.IsNaN(rateCredit))
        {
            Log.Warning("CR Rate ignored - " + rateCredit);
            return;
        }

        if (rateDebit != 0)
        {
            SetCurrencyRate((decimal)rateDebit);
        }

        if (rateCredit != 0)
        {
            SetCurrencyRate((decimal)rateCredit);
        }
    }

    /// <summary>Set C_ValidCombination_ID.</summary>
    /// <param name="validCombinationId">Id.</param>
    public void SetC_ValidCombination_ID(int validCombinationId)
    {
        Set_Value(COLUMNNAME_C_ValidCombination_ID, validCombinationId < 1 ? null : validCombinationId);
        m_account = null;
        m_accountElement = null;
    }

    /// <summary>Set C_ValidCombination_ID.</summary>
    /// <param name="account">Account.</param>
    public void SetC_ValidCombination_ID(MAccount account)
    {
        if (account is null)
        {
            throw new ArgumentException("Account is null");
        }

        Set_Value(COLUMNNAME_C_ValidCombination_ID,
            account.C_ValidCombination_ID < 1 ? null : account.C_ValidCombination_ID);
        m_account = account;
        m_accountElement = null;
    }

    /// <summary>Get Account (Valid Combination).</summary>
    /// <returns>Combination or null.</returns>
    public MAccount? GetAccount_Combi()
    {
        if (m_account is null && C_ValidCombination_ID != 0)
        {
            m_account = new MAccount(GetCtx(), C_ValidCombination_ID, Get_TrxName());
        }

        return m_account;
    }

    /// <summary>Get Natural Account Element Value.</summary>
    /// <returns>Account.</returns>
    public MElementValue? GetAccountElementValue()
    {
        if (m_accountElement is null)
        {
            var account = GetAccount_Combi();
            if (account is not null && account.Account_ID != 0)
            {
                m_accountElement = new MElementValue(GetCtx(), account.Account_ID, Get_TrxName());
            }
        }

        return m_accountElement;
    }

    /// <summary>Is it posting to a Control Acct.</summary>
    /// <returns>True if control acct.</returns>
    public bool IsDocControlled()
    {
        var accountElementValue = GetAccountElementValue();
        if (accountElementValue is null)
        {
            Log.Warning("Account not found for C_ValidCombination_ID=" + C_ValidCombination_ID);
            return false;
        }

        return accountElementValue.IsDocControlled == "Y";
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">New.</param>
    /// <returns>True.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && GetParent().IsComplete())
        {
            Log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "GL_JournalLine"));
            return false;
        }

        // idempiere 344 - nmicoud
        if (!GetOrCreateCombination())
        {
            return false;
        }

        if (C_ValidCombination_ID <= 0)
        {
            Log.SaveError("SaveError", Msg.ParseTranslation(GetCtx(),
                "@FillMandatory@" + "@C_ValidCombination_ID@"));
            return false;
        }

        FillDimensionsFromCombination();
        //	Acct Amts
        var currencyRate = CurrencyRate ?? 0m;
        var amountDebit = currencyRate * (AmtSourceDr ?? 0m);
        if (DecimalScale(amountDebit) > GetPrecision())
        {
            amountDebit = Math.Round(amountDebit, GetPrecision(), MidpointRounding.AwayFromZero);
        }

        Set_ValueNoCheck(COLUMNNAME_AmtAcctDr, amountDebit);
        amountDebit = currencyRate * (AmtSourceCr ?? 0m);
        if (DecimalScale(amountDebit) > GetPrecision())
        {
            amountDebit = Math.Round(amountDebit, GetPrecision(), MidpointRounding.AwayFromZero);
        }

        Set_ValueNoCheck(COLUMNNAME_AmtAcctCr, amountDebit);
        //	Set Line Org to Acct Org (Java's block is commented out).

        // Set Line Org to Doc Org if still not set
        if (AD_Org_ID <= 0)
        {
            Set_ValueNoCheck(COLUMNNAME_AD_Org_ID, GetParent().AD_Org_ID);
        }

        return true;
    }

    /// <summary>
    /// After Save.
    /// Update Journal/Batch Total.
    /// </summary>
    /// <param name="newRecord">True if new record.</param>
    /// <param name="success">True if success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateJournalTotal();
    }

    /// <summary>After Delete.</summary>
    /// <param name="success">True if deleted.</param>
    /// <returns>True if success.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateJournalTotal();
    }

    /// <summary>Update Journal and Batch Total.</summary>
    /// <returns>True if success.</returns>
    private bool UpdateJournalTotal()
    {
        //	Update Journal Total
        var sql = "UPDATE GL_Journal j"
                  + " SET (TotalDr, TotalCr) = (SELECT COALESCE(SUM(AmtAcctDr),0), COALESCE(SUM(AmtAcctCr),0)" // croo Bug# 1789935
                  + " FROM GL_JournalLine jl WHERE jl.IsActive='Y' AND j.GL_Journal_ID=jl.GL_Journal_ID) "
                  + "WHERE GL_Journal_ID=" + GL_Journal_ID;
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        if (no != 1)
        {
            Log.Warning("afterSave - Update Journal #" + no);
        }

        //	Update Batch Total
        var glJournalBatchId = DB.GetSQLValue(Get_TrxName(),
            "SELECT COALESCE(GL_JournalBatch_ID,0) FROM GL_Journal WHERE GL_Journal_ID=?",
            GL_Journal_ID);
        if (glJournalBatchId != 0) // idempiere 344 - nmicoud
        {
            var sql2 = new StringBuilder("UPDATE GL_JournalBatch jb")
                .Append(" SET (TotalDr, TotalCr) = (SELECT COALESCE(SUM(TotalDr),0), COALESCE(SUM(TotalCr),0)")
                .Append(" FROM GL_Journal j WHERE jb.GL_JournalBatch_ID=j.GL_JournalBatch_ID) ")
                .Append("WHERE GL_JournalBatch_ID=")
                .Append("(SELECT DISTINCT GL_JournalBatch_ID FROM GL_Journal WHERE GL_Journal_ID=")
                .Append(GL_Journal_ID).Append(')');

            no = DB.ExecuteUpdate(sql2.ToString(), parameters: null, Get_TrxName());
            if (no != 1)
            {
                Log.Warning("Update Batch #" + no);
            }
        }

        return no == 1;
    }

    /// <summary>Update combination and optionally.</summary>
    /// <returns>True if ok.</returns>
    private bool GetOrCreateCombination()
    {
        if (C_ValidCombination_ID == 0
            || (!Is_New() && (Is_ValueChanged(COLUMNNAME_Account_ID)
                             || Is_ValueChanged(COLUMNNAME_C_SubAcct_ID)
                             || Is_ValueChanged(COLUMNNAME_M_Product_ID)
                             || Is_ValueChanged(COLUMNNAME_C_BPartner_ID)
                             || Is_ValueChanged(COLUMNNAME_AD_OrgTrx_ID)
                             || Is_ValueChanged(COLUMNNAME_AD_Org_ID)
                             || Is_ValueChanged(COLUMNNAME_C_LocFrom_ID)
                             || Is_ValueChanged(COLUMNNAME_C_LocTo_ID)
                             || Is_ValueChanged(COLUMNNAME_C_SalesRegion_ID)
                             || Is_ValueChanged(COLUMNNAME_C_Project_ID)
                             || Is_ValueChanged(COLUMNNAME_C_Campaign_ID)
                             || Is_ValueChanged(COLUMNNAME_C_Activity_ID)
                             || Is_ValueChanged(COLUMNNAME_User1_ID)
                             || Is_ValueChanged(COLUMNNAME_User2_ID)
                             || Is_ValueChanged(COLUMNNAME_User3_ID)
                             || Is_ValueChanged(COLUMNNAME_User4_ID)))
            || Is_ValueChanged(COLUMNNAME_UserElement1_ID)
            || Is_ValueChanged(COLUMNNAME_UserElement2_ID))
        {
            var gl = new MJournal(GetCtx(), GL_Journal_ID, Get_TrxName());

            // Validate all mandatory combinations are set
            var as_ = GetParent().GetC_AcctSchema()!;
            var errorFields = "";
            foreach (var elem in MAcctSchemaElement.GetAcctSchemaElements(as_))
            {
                if (elem.IsMandatory != "Y")
                {
                    continue;
                }

                var et = elem.ElementType;
                if (MAcctSchemaElement.ELEMENTTYPE_Account.Equals(et) && Account_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_Account_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_Activity.Equals(et) && C_Activity_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_C_Activity_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_BPartner.Equals(et) && C_BPartner_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_C_BPartner_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_Campaign.Equals(et) && C_Campaign_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_C_Campaign_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_Organization.Equals(et) && AD_Org_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_AD_Org_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_OrgTrx.Equals(et) && AD_OrgTrx_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_AD_OrgTrx_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_Product.Equals(et) && M_Product_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_M_Product_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_Project.Equals(et) && C_Project_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_C_Project_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_SalesRegion.Equals(et) && C_SalesRegion_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_C_SalesRegion_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_UserList1.Equals(et) && User1_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_User1_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_UserList2.Equals(et) && User2_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_User2_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_UserList3.Equals(et) && User3_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_User3_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_UserList4.Equals(et) && User4_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_User4_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_UserElement1.Equals(et) && UserElement1_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_UserElement1_ID + "@, ";
                }

                if (MAcctSchemaElement.ELEMENTTYPE_UserElement2.Equals(et) && UserElement2_ID == 0)
                {
                    errorFields += "@" + COLUMNNAME_UserElement2_ID + "@, ";
                }
            }

            if (errorFields.Length > 0)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(),
                    "@IsMandatory@: " + errorFields.Substring(0, errorFields.Length - 2)));
                return false;
            }

            var account = MAccount.Get(GetCtx(),
                AD_Client_ID,
                AD_Org_ID,
                gl.C_AcctSchema_ID,
                Account_ID,
                C_SubAcct_ID,
                M_Product_ID,
                C_BPartner_ID,
                AD_OrgTrx_ID,
                C_LocFrom_ID,
                C_LocTo_ID,
                C_SalesRegion_ID,
                C_Project_ID,
                C_Campaign_ID,
                C_Activity_ID,
                User1_ID,
                User2_ID,
                User3_ID,
                User4_ID,
                UserElement1_ID,
                UserElement2_ID,
                Get_TrxName());

            if (account is not null)
            {
                account.SaveEx(Get_TrxName()); // get ID from transaction
                SetC_ValidCombination_ID(account.GetID());
                if (!global::Compiere.Util.Util.IsEmpty(account.Alias))
                {
                    Alias_ValidCombination_ID = account.GetID();
                }
                else
                {
                    Alias_ValidCombination_ID = -1;
                }
            }
        }

        return true;
    }

    /// <summary>Fill Accounting Dimensions from line combination.</summary>
    private void FillDimensionsFromCombination()
    {
        if (C_ValidCombination_ID > 0)
        {
            var account = new MAccount(GetCtx(), C_ValidCombination_ID, Get_TrxName());
            Set_ValueNoCheck(COLUMNNAME_AD_Org_ID, account.AD_Org_ID);
            Account_ID = account.Account_ID;
            C_SubAcct_ID = account.C_SubAcct_ID;
            M_Product_ID = account.M_Product_ID;
            C_BPartner_ID = account.C_BPartner_ID;
            AD_OrgTrx_ID = account.AD_OrgTrx_ID;
            C_LocFrom_ID = account.C_LocFrom_ID;
            C_LocTo_ID = account.C_LocTo_ID;
            C_SalesRegion_ID = account.C_SalesRegion_ID;
            C_Project_ID = account.C_Project_ID;
            C_Campaign_ID = account.C_Campaign_ID;
            C_Activity_ID = account.C_Activity_ID;
            User1_ID = account.User1_ID;
            User2_ID = account.User2_ID;
            User3_ID = account.User3_ID;
            User4_ID = account.User4_ID;
            UserElement1_ID = account.UserElement1_ID;
            UserElement2_ID = account.UserElement2_ID;
        }
    }

    // ---------------------------------------------------------------- generated-setter equivalents / interface members

    /// <summary>Sets the journal (Java generated <c>setGL_Journal_ID</c>); values below 1 store NULL.</summary>
    /// <param name="glJournalId">Journal id.</param>
    public void SetGL_Journal_ID(int glJournalId)
        => Set_ValueNoCheck(COLUMNNAME_GL_Journal_ID, glJournalId < 1 ? null : glJournalId);

    /// <summary>Sets the generated flag (Java generated <c>setIsGenerated</c>), storing Y/N.</summary>
    /// <param name="isGenerated">Generated.</param>
    public void SetIsGenerated(bool isGenerated)
        => Set_ValueNoCheck(COLUMNNAME_IsGenerated, isGenerated ? "Y" : "N");

    /// <summary>Sets the reversal line id (Java generated <c>setReversalLine_ID</c>); values below 1 store NULL.</summary>
    /// <param name="reversalLineId">Reversal line id.</param>
    public void SetReversalLine_ID(int reversalLineId)
        => Set_Value(COLUMNNAME_ReversalLine_ID, reversalLineId < 1 ? null : reversalLineId);

    /// <summary>The reversal line id.</summary>
    public int GetReversalLine_ID() => ReversalLine_ID;

    /// <summary>
    /// Returns the scale (number of decimal places) of a value, like <c>BigDecimal.scale()</c>.
    /// </summary>
    /// <param name="value">Value whose scale is returned.</param>
    /// <returns>The scale, 0 through 28.</returns>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
}
