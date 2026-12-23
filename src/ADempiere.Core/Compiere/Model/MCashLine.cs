using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Cash Line Model.
/// Line-for-line port of <c>org.compiere.model.MCashLine</c> (420 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>DB.executeUpdate</c> -&gt; <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>;
/// <c>DB.getSQLValue</c> -&gt; <see cref="DB.GetSQLValue(string?, string, object?[])"/>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_C_CashLine"/> cannot be edited): its
/// reference-list constants are not emitted by the C# generator, so the <c>CASHTYPE_*</c> values this class compares are
/// declared here with the identical Java names and values (<c>"T"</c>, <c>"I"</c>, <c>"E"</c>, <c>"C"</c>) — the same
/// substitution <c>MInventoryLine</c>/<c>MCash</c> document. The generated <c>C_Cash_ID</c>, <c>C_Currency_ID</c>,
/// <c>C_Invoice_ID</c>, <c>CashType</c> and <c>IsGenerated</c> properties are getter-only in C#, so Java's generated
/// setters are written through the protected <see cref="PO.Set_Value(string, object?)"/> on this instance (or on the
/// reversal instance, which is the same class, where Java writes them too). Flags are <c>"Y"</c>/<c>"N"</c>
/// strings; <c>setIsActive(false)</c> is <see cref="PO.SetIsActive"/>.</para>
/// <para><b>Absent dependency — <c>MBankAccount</c>:</b> the bank-account model is not ported, so
/// <see cref="GetBankAccount"/> loads the <c>C_BankAccount</c> row through <see cref="Query"/> as the generated
/// <see cref="X_C_BankAccount"/> (the same table Java's <c>MBankAccount.get(ctx, id)</c> reads; the ported row exposes
/// the <c>C_Currency_ID</c>/<c>AD_Org_ID</c> columns this class needs). The model's cache is not reproduced.</para>
/// <para><b>Absent members of ported classes (documented GAPs, no invention):</b> <c>MOrder.processIt(...)</c> and
/// <c>MOrder.getInvoices()</c> are not ported (see the <c>MOrder</c> port remarks), so
/// <see cref="SetOrder"/> stops after Java's first <c>saveEx</c>/<c>setC_CashLine_ID</c> pair; the
/// <c>ACTION_WaitComplete</c> processing, the following <c>saveEx</c> and the "last invoice" lookup are omitted and
/// marked at the call site.</para>
/// <para><b>Callers that can now be rebased:</b> <see cref="MCash.GetLines"/> returns <see cref="X_C_CashLine"/>[] and
/// documents that this model is missing; it can now return <see cref="MCashLine"/>[] and drop the private
/// <c>MCash.AddLineDescription</c> helper (this class has <see cref="AddDescription"/>). The postings document that they
/// take the generated row instead of this class — <c>Compiere.Acct.Post.DocLine_Cash</c> ("Java takes <c>MCashLine</c>,
/// which is not ported"), <c>Doc_Cash</c> and <c>Doc_AllocationHdr</c> (which reads the cash-line organization with an SQL
/// scalar "instead of constructing an <c>MCashLine</c>") — and can now use the model. The persisted columns do not
/// change.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MCashLine : X_C_CashLine
{
    // ---------------------------------------------------------------- Java generated-constant mirror

    /// <summary>Cash type: bank account transfer.</summary>
    private const string CASHTYPE_BankAccountTransfer = "T";

    /// <summary>Cash type: invoice.</summary>
    private const string CASHTYPE_Invoice = "I";

    /// <summary>Cash type: general expense.</summary>
    private const string CASHTYPE_GeneralExpense = "E";

    /// <summary>Cash type: charge.</summary>
    private const string CASHTYPE_Charge = "C";

    // ---------------------------------------------------------------- state

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MCashLine));

    /// <summary>Parent.</summary>
    private MCash? m_parent;

    /// <summary>Cash Book.</summary>
    private MCashBook? m_cashBook;

    /// <summary>Bank Account (the absent <c>MBankAccount</c> model is replaced by the generated record).</summary>
    private X_C_BankAccount? m_bankAccount;

    /// <summary>Invoice.</summary>
    private MInvoice? m_invoice;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_CashLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MCashLine(IDictionary<string, object?> ctx, int C_CashLine_ID, string? trxName)
        : base(ctx, C_CashLine_ID, trxName)
    {
        if (C_CashLine_ID == 0)
        {
            //	SetLine (0);
            //	SetCashType (CASHTYPE_GeneralExpense);
            Amount = 0m; //	setAmount (Env.ZERO)
            DiscountAmt = 0m;
            WriteOffAmt = 0m;
            Set_Value(COLUMNNAME_IsGenerated, "N"); //	setIsGenerated(false)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MCashLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="cash">parent.</param>
    public MCashLine(MCash cash)
        : this(cash.GetCtx(), 0, cash.Get_TrxName())
    {
        SetClientOrg(cash);
        Set_Value(COLUMNNAME_C_Cash_ID, cash.C_Cash_ID); //	setC_Cash_ID (getter-only in the generated base)
        m_parent = cash;
        m_cashBook = cash.GetCashBook();
    }

    /// <summary>
    /// Add to Description.
    /// </summary>
    /// <param name="description">text.</param>
    public void AddDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            Description = desc + " | " + description;
        }
    }

    /// <summary>
    /// Set Invoice - no discount.
    /// </summary>
    /// <param name="invoice">invoice.</param>
    public void SetInvoice(MInvoice invoice)
    {
        Set_Value(COLUMNNAME_C_Invoice_ID, invoice.C_Invoice_ID);
        Set_Value(COLUMNNAME_CashType, CASHTYPE_Invoice);
        Set_Value(COLUMNNAME_C_Currency_ID, invoice.C_Currency_ID);
        //	Amount
        var dt = MDocType.Get(GetCtx(), invoice.C_DocType_ID);
        var amt = invoice.getGrandTotal(false); //	Java: getGrandTotal()
        if (MDocType.DOCBASETYPE_APInvoice.Equals(dt.DocBaseType)
            || MDocType.DOCBASETYPE_ARCreditMemo.Equals(dt.DocBaseType))
        {
            amt = -amt;
        }

        Amount = amt;
        //
        DiscountAmt = 0m;
        WriteOffAmt = 0m;
        Set_Value(COLUMNNAME_IsGenerated, "Y");
        m_invoice = invoice;
    }

    /// <summary>
    /// Set Order - no discount.
    /// </summary>
    /// <param name="order">order.</param>
    /// <param name="trxName">transaction.</param>
    /// <remarks>GAP: Java then calls <c>order.processIt(MOrder.ACTION_WaitComplete)</c>, saves the order again and copies
    /// the last invoice. The ported <c>MOrder</c> has neither <c>ProcessIt</c> nor <c>getInvoices</c> (see its remarks),
    /// so those statements are omitted instead of being invented; the order is left with the cash line reference set.</remarks>
    public void SetOrder(MOrder order, string? trxName)
    {
        Set_Value(COLUMNNAME_CashType, CASHTYPE_Invoice);
        Set_Value(COLUMNNAME_C_Currency_ID, order.C_Currency_ID);
        //	Amount
        var amt = order.GrandTotal;
        Amount = amt;
        DiscountAmt = 0m;
        WriteOffAmt = 0m;
        Set_Value(COLUMNNAME_IsGenerated, "Y");
        //
        if (Compiere.Process.DocAction.STATUS_WaitingPayment.Equals(order.DocStatus))
        {
            SaveEx(trxName);
            order.C_CashLine_ID = C_CashLine_ID; //	order.setC_CashLine_ID (getC_CashLine_ID())

            //	GAP: order.processIt (MOrder.ACTION_WaitComplete) - MOrder.ProcessIt is not ported.
            //	GAP: order.saveEx(trxName) after the processing step.
            //	GAP: MInvoice[] invoices = order.getInvoices() - MOrder.getInvoices is not ported, so the
            //	     "last invoice" lookup (m_invoice/setC_Invoice_ID) cannot be reproduced.
        }
    }

    /// <summary>
    /// Get Statement Date from header.
    /// </summary>
    /// <returns>date.</returns>
    public DateTime? GetStatementDate() => GetParent().StatementDate;

    /// <summary>
    /// Create Line Reversal or inactivate this line if is not processed.
    /// </summary>
    /// <returns>new reversed CashLine or this one if not processed.</returns>
    public MCashLine CreateReversal()
    {
        MCash? parent = GetParent();
        if (parent.Get_ValueAsBoolean(MCash.COLUMNNAME_Processed)) //	Java: parent.isProcessed()
        {
            //	saved
            parent = MCash.Get(GetCtx(), parent.AD_Org_ID,
                parent.StatementDate, parent.GetC_Currency_ID(), Get_TrxName());
        }
        // Inactivate not processed lines - teo_sarca BF [ 1918290 ]
        else
        {
            SetIsActive(false);
            return this;
        }

        //
        //	Java dereferences the re-loaded parent unconditionally (a NullPointerException when no cash journal can be
        //	created); the null-forgiving operator keeps that failure instead of hiding it.
        var reversal = new MCashLine(parent!);
        reversal.SetClientOrg(this);
        reversal.C_BankAccount_ID = C_BankAccount_ID;
        reversal.C_Charge_ID = C_Charge_ID;
        reversal.Set_Value(COLUMNNAME_C_Currency_ID, C_Currency_ID);
        reversal.Set_Value(COLUMNNAME_C_Invoice_ID, C_Invoice_ID);
        reversal.Set_Value(COLUMNNAME_CashType, CashType);
        reversal.Description = Description;
        reversal.Set_Value(COLUMNNAME_IsGenerated, "Y");
        //
        reversal.Amount = -(Amount ?? 0m); //	Java: getAmount().negate() (NPE on a null amount)
        if (DiscountAmt is null)
        {
            DiscountAmt = 0m;
        }
        else
        {
            reversal.DiscountAmt = -(DiscountAmt ?? 0m);
        }

        if (WriteOffAmt is null)
        {
            WriteOffAmt = 0m;
        }
        else
        {
            reversal.WriteOffAmt = -(WriteOffAmt ?? 0m);
        }

        reversal.AddDescription("(" + Line + ")");
        return reversal;
    }

    /// <summary>
    /// Get Cash (parent).
    /// </summary>
    /// <returns>cash.</returns>
    public MCash GetParent()
    {
        m_parent ??= new MCash(GetCtx(), C_Cash_ID, Get_TrxName());
        return m_parent;
    }

    /// <summary>
    /// Get CashBook.
    /// </summary>
    /// <returns>cash book.</returns>
    public MCashBook GetCashBook()
    {
        m_cashBook ??= MCashBook.Get(GetCtx(), GetParent().C_CashBook_ID);
        return m_cashBook;
    }

    /// <summary>
    /// Get Bank Account.
    /// </summary>
    /// <returns>bank account, or <see langword="null"/>.</returns>
    /// <remarks>Java returns <c>MBankAccount</c>; that model is absent, so the generated
    /// <see cref="X_C_BankAccount"/> record is returned from the same table (see the type remarks).</remarks>
    public X_C_BankAccount? GetBankAccount()
    {
        if (m_bankAccount is null && C_BankAccount_ID != 0)
        {
            //	Java: MBankAccount.get(getCtx(), getC_BankAccount_ID()) - no transaction name either.
            m_bankAccount = new Query(GetCtx(), X_C_BankAccount.Table_Name,
                    X_C_BankAccount.COLUMNNAME_C_BankAccount_ID + "=?", null)
                .SetParameters(C_BankAccount_ID)
                .First<X_C_BankAccount>();
        }

        return m_bankAccount;
    }

    /// <summary>
    /// Get Invoice.
    /// </summary>
    /// <returns>invoice, or <see langword="null"/>.</returns>
    public MInvoice? GetInvoice()
    {
        if (m_invoice is null && C_Invoice_ID != 0)
        {
            m_invoice = MInvoice.get(GetCtx(), C_Invoice_ID);
        }

        return m_invoice;
    }

    /// <summary>
    /// Before Delete.
    /// </summary>
    /// <returns>true/false.</returns>
    protected override bool BeforeDelete()
    {
        //	Cannot Delete generated Invoices
        var generated = Get_ValueOld("IsGenerated");
        if (generated is not null && IsYes(generated))
        {
            if (Get_ValueOld("C_Invoice_ID") is not null)
            {
                Log.SaveError("Error", Msg.GetMsg(GetCtx(), "CannotDeleteCashGenInvoice"));
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// After Delete.
    /// </summary>
    /// <param name="success">success.</param>
    /// <returns>true/false.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateHeader();
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true/false.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && GetParent().IsComplete())
        {
            Log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "C_CashLine"));
            return false;
        }

        //	Cannot change generated Invoices
        if (Is_ValueChanged(COLUMNNAME_C_Invoice_ID))
        {
            var generated = Get_ValueOld(COLUMNNAME_IsGenerated);
            if (generated is not null && IsYes(generated))
            {
                Log.SaveError("Error", Msg.GetMsg(GetCtx(), "CannotChangeCashGenInvoice"));
                return false;
            }
        }

        //	Verify CashType
        if (string.Equals(CASHTYPE_Invoice, CashType, StringComparison.Ordinal) && C_Invoice_ID == 0)
        {
            Set_Value(COLUMNNAME_CashType, CASHTYPE_GeneralExpense);
        }

        if (string.Equals(CASHTYPE_BankAccountTransfer, CashType, StringComparison.Ordinal) && C_BankAccount_ID == 0)
        {
            Set_Value(COLUMNNAME_CashType, CASHTYPE_GeneralExpense);
        }

        if (string.Equals(CASHTYPE_Charge, CashType, StringComparison.Ordinal) && C_Charge_ID == 0)
        {
            Set_Value(COLUMNNAME_CashType, CASHTYPE_GeneralExpense);
        }

        var verify = newRecord
                     || Is_ValueChanged("CashType")
                     || Is_ValueChanged("C_Invoice_ID")
                     || Is_ValueChanged("C_BankAccount_ID");
        if (verify)
        {
            //	Verify Currency
            if (string.Equals(CASHTYPE_BankAccountTransfer, CashType, StringComparison.Ordinal))
            {
                Set_Value(COLUMNNAME_C_Currency_ID, GetBankAccount()!.C_Currency_ID);
            }
            else if (string.Equals(CASHTYPE_Invoice, CashType, StringComparison.Ordinal))
            {
                Set_Value(COLUMNNAME_C_Currency_ID, GetInvoice()!.C_Currency_ID);
            }
            else //	Cash
            {
                Set_Value(COLUMNNAME_C_Currency_ID, GetCashBook().C_Currency_ID);
            }

            //	Set Organization
            if (string.Equals(CASHTYPE_BankAccountTransfer, CashType, StringComparison.Ordinal))
            {
                Set_Value(COLUMNNAME_AD_Org_ID, GetBankAccount()!.AD_Org_ID);
            }
            //	Cash Book
            else if (string.Equals(CASHTYPE_Invoice, CashType, StringComparison.Ordinal))
            {
                Set_Value(COLUMNNAME_AD_Org_ID, GetCashBook().AD_Org_ID);
            }

            //	otherwise (charge) - leave it
            //	Enforce Org
            if (AD_Org_ID == 0)
            {
                Set_Value(COLUMNNAME_AD_Org_ID, GetParent().AD_Org_ID);
            }
        }

        // If CashType is not Bank Account Transfer, set C_BankAccount_ID to null - teo_sarca BF [ 1760240 ]
        if (!string.Equals(CASHTYPE_BankAccountTransfer, CashType, StringComparison.Ordinal))
        {
            C_BankAccount_ID = 0; //	Java: setC_BankAccount_ID (I_ZERO)
        }

        /**	General fix of Currency
        UPDATE C_CashLine cl SET C_Currency_ID = (SELECT C_Currency_ID FROM C_Invoice i WHERE i.C_Invoice_ID=cl.C_Invoice_ID) WHERE C_Currency_ID IS NULL AND C_Invoice_ID IS NOT NULL;
        UPDATE C_CashLine cl SET C_Currency_ID = (SELECT C_Currency_ID FROM C_BankAccount b WHERE b.C_BankAccount_ID=cl.C_BankAccount_ID) WHERE C_Currency_ID IS NULL AND C_BankAccount_ID IS NOT NULL;
        UPDATE C_CashLine cl SET C_Currency_ID = (SELECT b.C_Currency_ID FROM C_Cash c, C_CashBook b WHERE c.C_Cash_ID=cl.C_Cash_ID AND c.C_CashBook_ID=b.C_CashBook_ID) WHERE C_Currency_ID IS NULL;
        **/

        //	Get Line No
        if (Line == 0)
        {
            const string LineSql = "SELECT COALESCE(MAX(Line),0)+10 FROM C_CashLine WHERE C_Cash_ID=?";
            var ii = DB.GetSQLValue(Get_TrxName(), LineSql, C_Cash_ID);
            Line = ii;
        }

        return true;
    }

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateHeader();
    }

    /// <summary>
    /// Update Cash Header. Statement Difference, Ending Balance.
    /// </summary>
    /// <returns>true if success.</returns>
    private bool UpdateHeader()
    {
        var sql = "UPDATE C_Cash c"
                  + " SET StatementDifference="
                  //replace null with 0 there is no difference with this
                  + "(SELECT COALESCE(SUM(currencyConvert(cl.Amount, cl.C_Currency_ID, cb.C_Currency_ID, c.DateAcct, 0, c.AD_Client_ID, c.AD_Org_ID)),0) "
                  + "FROM C_CashLine cl, C_CashBook cb "
                  + "WHERE cb.C_CashBook_ID=c.C_CashBook_ID"
                  + " AND cl.C_Cash_ID=c.C_Cash_ID"
                  + " AND cl.IsActive='Y'"
                  + ") "
                  + "WHERE C_Cash_ID=" + C_Cash_ID;
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        if (no != 1)
        {
            Log.Warning("Difference #" + no);
        }

        //	Ending Balance
        sql = "UPDATE C_Cash"
              + " SET EndingBalance = BeginningBalance + StatementDifference "
              + "WHERE C_Cash_ID=" + C_Cash_ID;
        no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        if (no != 1)
        {
            Log.Warning("Balance #" + no);
        }

        return no == 1;
    }

    /// <summary>
    /// Whether a stored flag value is <c>true</c>/<c>"Y"</c>.
    /// </summary>
    /// <param name="value">stored value.</param>
    /// <returns>true when the flag is set.</returns>
    /// <remarks>Java casts the old value to <c>Boolean</c>; the ported value layer keeps the dictionary's
    /// <c>"Y"</c>/<c>"N"</c> characters, so both representations are accepted.</remarks>
    private static bool IsYes(object? value) => value is bool flag ? flag : string.Equals(value?.ToString(), "Y",
        StringComparison.Ordinal);
}
