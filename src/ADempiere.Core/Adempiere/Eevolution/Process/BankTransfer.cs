using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Bank Transfer. Generate two Payments entries.
/// Port of <c>org.eevolution.process.BankTransfer</c> (168 Java lines).
/// </summary>
/// <remarks>
/// <para>Java's description: for a Bank Transfer from Bank Account "A" to Bank Account "B", generate the two payment
/// documents (withdrawal and deposit) and, when requested, add them to the current bank statements.</para>
/// <para>Substitutions and absorbed dependencies:</para>
/// <list type="bullet">
/// <item><c>MPayment.TENDERTYPE_DirectDeposit</c> is not declared by the ported <see cref="MPayment"/>
/// (<c>X_C_Payment</c> reference-list constants are not emitted by the C# generator), so the Java value <c>"A"</c> is kept
/// as a private constant. The same gap is documented by <see cref="MPayment"/> itself.</item>
/// <item><c>MPayment.DOCACTION_Complete</c> → <see cref="DocAction.ACTION_Complete"/> (Java's generated
/// <c>DOCACTION_*</c> constants are not emitted in this port).</item>
/// <item><c>Env.ZERO</c> is not exposed by the ported <see cref="Env"/>; the amount is passed as <c>0m</c> (the same
/// substitution <see cref="MPayment"/> uses at its own <c>Env.ZERO</c> sites).</item>
/// <item><c>Env.getContextAsDate(ctx, "#Date")</c>: the ported <see cref="Env"/> exposes no date accessor, so
/// <see cref="GetContextAsDate"/> reads the raw context entry and otherwise parses
/// <see cref="Env.GetContext(IDictionary{string, object}, string)"/> - the substitution established by the sibling ports
/// <c>Adempiere.Process.InvoiceGenerateFromShipment</c> and <c>Compiere.Process.SB_InOutGenerateFromOrderLine</c>.</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>.</item>
/// <item><c>payment.getC_BankAccount().getAccountNo()</c>: <see cref="MPayment"/> has no <c>getC_BankAccount()</c>;
/// <see cref="MBankAccount.Get(IDictionary{string, object}, int)"/> loads the same record from
/// <c>payment.getC_BankAccount_ID()</c>.</item>
/// <item><c>MBankStatement.addPayment(MPayment)</c> is not ported (the ported <see cref="MBankStatement"/> documents that
/// omission). This process is its first caller, so <see cref="AddPaymentToBankStatement"/> reproduces the Java body
/// line-for-line over the ported <see cref="MBankStatement"/>/<see cref="MBankStatementLine"/> members
/// (<c>setPayment</c>, <c>setStatementLineDate</c>, <c>setDateAcct</c>) and a generic <see cref="Query"/>. Java binds the
/// <c>Processed</c> parameter as the boolean <c>false</c>; the ADempiere <c>DB.setParameter</c> stores booleans as
/// <c>"Y"</c>/<c>"N"</c>, so <c>"N"</c> is bound here (this port keeps Y/N flags as strings). <c>getBankStatementLine()</c>
/// returns the generated <c>X_C_BankStatementLine</c> in this port, so the early-return branch reloads the row as
/// <see cref="MBankStatementLine"/>.</item>
/// <item><c>DisplayType.Amount</c> number formatting → <see cref="DisplayType.GetNumberFormat(int)"/>; Java's
/// <c>getAmount()</c> can be null there (NullPointerException), so the port formats <c>GetAmount() ?? 0m</c>.</item>
/// <item>Java's checked exceptions are not declared; the Java type of the <c>IllegalStateException</c> raised by the
/// neighbouring cash transfer has no counterpart here.</item>
/// </list>
/// </remarks>
public class BankTransfer : BankTransferAbstract
{
    /// <summary>Java <c>MPayment.TENDERTYPE_DirectDeposit</c> (not declared by the ported <see cref="MPayment"/>).</summary>
    private const string TENDERTYPE_DirectDeposit = "A";

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (global::Compiere.Util.Util.IsEmpty(GetTenderType()))
        {
            SetTenderType(TENDERTYPE_DirectDeposit);
        }
    }

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (translated text).</returns>
    protected override string? DoIt()
    {
        return GenerateBankTransfer();
    }	//	doIt

    /// <summary>
    /// Generate BankTransfer().
    /// </summary>
    /// <returns>Message (translated text).</returns>
    private string GenerateBankTransfer()
    {
        var statementDate = GetStatementDate();
        var dateAcct = GetDateAcct();
        var documentNoTo = GetDocumentNoTo();
        if (global::Compiere.Util.Util.IsEmpty(documentNoTo, true))
        {
            documentNoTo = GetDocumentNo();
        }
        //	Login Date
        if (statementDate is null)
        {
            statementDate = GetContextAsDate(GetCtx(), "#Date");
        }
        if (statementDate is null)
        {
            statementDate = DateTime.Now;
        }
        //
        if (dateAcct is null)
        {
            dateAcct = statementDate;
        }

        var mBankFrom = MBankAccount.Get(GetCtx(), GetCBankAccountId());
        var mBankTo = MBankAccount.Get(GetCtx(), GetBankAccountToId());

        var paymentBankFrom = new MPayment(GetCtx(), 0, Get_TrxName());
        paymentBankFrom.C_BankAccount_ID = mBankFrom.C_BankAccount_ID;
        paymentBankFrom.DocumentNo = GetDocumentNo();
        paymentBankFrom.DateAcct = dateAcct;
        paymentBankFrom.DateTrx = statementDate;
        paymentBankFrom.TenderType = GetTenderType();
        paymentBankFrom.Description = GetDescription();
        paymentBankFrom.C_BPartner_ID = GetBPartnerId();
        paymentBankFrom.C_Currency_ID = GetCurrencyId();
        if (GetConversionTypeId() > 0)
        {
            paymentBankFrom.C_ConversionType_ID = GetConversionTypeId();
        }
        paymentBankFrom.SetPayAmt(GetAmount());
        paymentBankFrom.SetOverUnderAmt(0m);
        if (GetWithdrawalDocumentTypeId() != 0)
        {
            paymentBankFrom.SetC_DocType_ID(GetWithdrawalDocumentTypeId());
        }
        else
        {
            paymentBankFrom.SetC_DocType_ID(false);
        }
        paymentBankFrom.C_Charge_ID = GetChargeId();
        paymentBankFrom.SaveEx();
        //
        var paymentBankTo = new MPayment(GetCtx(), 0, Get_TrxName());
        paymentBankTo.C_BankAccount_ID = mBankTo.C_BankAccount_ID;
        paymentBankTo.DocumentNo = documentNoTo;
        paymentBankTo.DateAcct = dateAcct;
        paymentBankTo.DateTrx = statementDate;
        paymentBankTo.TenderType = GetTenderType();
        paymentBankTo.Description = GetDescription();
        paymentBankTo.C_BPartner_ID = GetBPartnerId();
        paymentBankTo.C_Currency_ID = GetCurrencyId();
        if (GetConversionTypeId() > 0)
        {
            paymentBankTo.C_ConversionType_ID = GetConversionTypeId();
        }
        //	Support to cash opening
        if (GetParameterAsInt(I_C_POS.COLUMNNAME_C_POS_ID) > 0)
        {
            paymentBankFrom.C_POS_ID = GetParameterAsInt(I_C_POS.COLUMNNAME_C_POS_ID);
            paymentBankTo.C_POS_ID = GetParameterAsInt(I_C_POS.COLUMNNAME_C_POS_ID);
        }
        paymentBankTo.SetPayAmt(GetAmount());
        paymentBankTo.SetOverUnderAmt(0m);
        if (GetDepositDocumentTypeId() != 0)
        {
            paymentBankTo.SetC_DocType_ID(GetDepositDocumentTypeId());
        }
        else
        {
            paymentBankTo.SetC_DocType_ID(true);
        }
        paymentBankTo.C_Charge_ID = GetChargeId();
        paymentBankTo.SaveEx();

        paymentBankFrom.RelatedPayment_ID = paymentBankTo.C_Payment_ID;
        paymentBankFrom.SaveEx();
        paymentBankFrom.ProcessIt(DocAction.ACTION_Complete);
        paymentBankFrom.SaveEx();
        AddLog("@C_Payment_ID@ @IsReceipt@: ");
        //	Add to current bank statement for account
        if (IsAutoReconciled())
        {
            var bsl = AddPaymentToBankStatement(paymentBankFrom);
            if (bsl is not null)
            {
                AddLog("@C_Payment_ID@: " + paymentBankFrom.DocumentNo
                        + " @Added@ @to@ [@AccountNo@ "
                        + MBankAccount.Get(GetCtx(), paymentBankFrom.C_BankAccount_ID).AccountNo
                        + " @C_BankStatement_ID@ " + bsl.GetParent().Name + "]");
            }
        }
        paymentBankTo.RelatedPayment_ID = paymentBankFrom.C_Payment_ID;
        paymentBankTo.SaveEx();
        paymentBankTo.ProcessIt(DocAction.ACTION_Complete);
        paymentBankTo.SaveEx();
        //	Add to current bank statement for account
        if (IsAutoReconciled())
        {
            var bsl = AddPaymentToBankStatement(paymentBankTo);
            if (bsl is not null)
            {
                AddLog("@C_Payment_ID@: " + paymentBankTo.DocumentNo
                        + " @Added@ @to@ [@AccountNo@ "
                        + MBankAccount.Get(GetCtx(), paymentBankTo.C_BankAccount_ID).AccountNo
                        + " @C_BankStatement_ID@ " + bsl.GetParent().Name + "]");
            }
        }
        //	Return
        return "@Created@ (1) @From@ " + mBankFrom.AccountNo + " @To@ " + mBankTo.AccountNo
            + " @Amt@ " + DisplayType.GetNumberFormat(DisplayType.Amount).Format(GetAmount() ?? 0m);
    }  //  createCashLines

    /// <summary>
    /// Reproduction of <c>MBankStatement.addPayment(MPayment)</c>, which is not ported (see the type remarks).
    /// </summary>
    /// <param name="payment">Payment to add.</param>
    /// <returns>The statement line, or <see langword="null"/>.</returns>
    private MBankStatementLine? AddPaymentToBankStatement(MPayment payment)
    {
        //	Validate if exist on a bank statement
        var existingLine = payment.GetBankStatementLine();
        if (existingLine is not null
                && existingLine.C_BankStatement_ID > 0)
        {
            return new MBankStatementLine(payment.GetCtx(), existingLine.C_BankStatementLine_ID, payment.Get_TrxName());
        }
        //	Add
        var whereClause = new System.Text.StringBuilder();
        whereClause.Append(X_C_BankStatement.COLUMNNAME_C_BankAccount_ID).Append("=? AND ")
                .Append("TRUNC(").Append(X_C_BankStatement.COLUMNNAME_StatementDate).Append(",'DD')=? AND ")
                .Append(X_C_BankStatement.COLUMNNAME_Processed).Append("=?");
        var bankStatement = new Query(payment.GetCtx(), MBankStatement.Table_Name, whereClause.ToString(), payment.Get_TrxName())
                .SetClient_ID()
                .SetParameters(payment.C_BankAccount_ID, TimeUtil.GetDay(payment.DateTrx), "N")
                .First<MBankStatement>();
        if (bankStatement is null || bankStatement.GetID() <= 0)
        {
            var createdBankStatement = new MBankStatement(payment.GetCtx(), 0, payment.Get_TrxName());
            createdBankStatement.C_BankAccount_ID = payment.C_BankAccount_ID;
            createdBankStatement.StatementDate = payment.DateAcct;
            if (payment.Description is not null)
            {
                createdBankStatement.Name = payment.Description;
            }
            else
            {
                createdBankStatement.Name = Msg.ParseTranslation(payment.GetCtx(), "@Generate@: ")
                    + DisplayType.GetDateFormat(DisplayType.Date).Format(payment.DateAcct ?? DateTime.Today);
            }
            createdBankStatement.SaveEx();
            bankStatement = createdBankStatement;
        }

        var bankStatementLine = new MBankStatementLine(bankStatement);
        bankStatementLine.SetPayment(payment);
        bankStatementLine.SetStatementLineDate(payment.DateAcct);
        bankStatementLine.DateAcct = payment.DateAcct;
        bankStatementLine.SaveEx();
        return bankStatementLine;
    }

    /// <summary>
    /// Java's <c>Env.getContextAsDate(ctx, context)</c>: the ported <see cref="Env"/> has no date accessor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date, or <see langword="null"/>.</returns>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        if (ctx.TryGetValue(context, out var value) && value is DateTime contextDate)
        {
            return contextDate;
        }

        var stringValue = Env.GetContext(ctx, context);
        if (global::Compiere.Util.Util.IsEmpty(stringValue))
        {
            return null;
        }

        return DateTime.TryParse(stringValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }
}	//	ImmediateBankTransfer
