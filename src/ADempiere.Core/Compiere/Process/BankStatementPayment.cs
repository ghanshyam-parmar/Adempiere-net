using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Payment from Bank Statement Info.
/// Line-for-line port of <c>org.compiere.process.BankStatementPayment</c> (288 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>getCtx()</c>/<c>getTable_ID()</c>/<c>getRecord_ID()</c>/
/// <c>isSelection()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetTable_ID"/> / <see cref="SvrProcess.GetRecord_ID"/> /
/// <see cref="SvrProcess.IsSelection"/> / <see cref="SvrProcess.Get_TrxName"/>; the parameter and selection
/// accessors (<c>getParameterAsString</c>, <c>getParameterAsInt</c>, <c>getSelectionKeys</c>,
/// <c>getSelectionAsInt</c>) keep their ported <c>Get…</c> names; <c>log.info</c>/<c>log.fine</c> →
/// <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Fine(string)"/>; <c>java.math.BigDecimal</c> →
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>Env.ZERO</c> → <c>0m</c>;
/// <c>Util.isEmpty</c> → <see cref="Compiere.Util.Util.IsEmpty"/> (fully qualified: the bare name would bind to the
/// <c>Compiere.Util</c> namespace); <c>Msg.parseTranslation</c> → <see cref="Msg.ParseTranslation"/>.</para>
/// <para><b>Exception mapping</b>: <c>AdempiereException</c> → <see cref="AdempiereException"/>,
/// <c>AdempiereUserError</c> → <see cref="AdempiereUserError"/> (both ported), <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/> (the port's house rule for that Java type).</para>
/// <para><b>Generated-base substitutions</b> (the generated rows cannot be edited): Java's camel-case model getters are
/// the generated <c>PascalCase</c> properties (<c>getC_BPartner_ID()</c> → <see cref="X_C_BankStatementLine.C_BPartner_ID"/>,
/// <c>getStmtAmt()</c> → <c>StmtAmt</c>, …) and Java's generated setters are the same properties' setters
/// (<c>setC_BPartner_ID</c>, <c>setC_Charge_ID</c>, <c>setC_Payment_ID</c>, <c>setC_Currency_ID</c>,
/// <c>setTrxAmt</c>, <c>setDocumentNo</c>, <c>setCheckNo</c>, <c>setIsUnidentifiedPayment</c>). The
/// <c>getOverUnderAmt()</c>/<c>signum()</c> pair becomes the nullable <c>OverUnderAmt</c> property tested with
/// <see cref="Nullable{T}.GetValueOrDefault()"/> (Java's amount is set by <c>setOverUnderAmt</c> before it is read).</para>
/// <para><b>Payment model</b>: <see cref="MPayment"/> is ported with Java's signatures, so <c>setAD_Org_ID</c> →
/// <see cref="MPayment.SetAD_Org_ID"/>, <c>setC_BankAccount_ID</c> → <see cref="MPayment.SetC_BankAccount_ID"/>,
/// <c>setPayAmt</c> → <see cref="MPayment.SetPayAmt"/>, <c>setOverUnderAmt</c> →
/// <see cref="MPayment.SetOverUnderAmt"/>, <c>addDescription</c> → <see cref="MPayment.AddDescription"/>,
/// <c>getPayAmt(true)</c> → <see cref="MPayment.GetPayAmt"/>, <c>getDocumentNo()</c> →
/// <see cref="MPayment.GetDocumentNo"/>, <c>setC_DocType_ID(boolean)</c> → <see cref="MPayment.SetC_DocType_ID(bool)"/>;
/// <c>processIt(MPayment.DOCACTION_Complete)</c> → <see cref="MPayment.ProcessIt"/> with
/// <see cref="DocAction.ACTION_Complete"/> (the generated <c>DOCACTION_*</c> constants are not emitted by the C#
/// generator; the <see cref="DocAction"/> interface carries the identical Java values); <c>saveEx()</c> →
/// <see cref="PO.SaveEx()"/>.</para>
/// <para><b>Invoice model</b>: <c>new MInvoice(ctx, id, trxName)</c> and <c>isSOTrx()</c>/<c>isCreditMemo()</c>/
/// <c>getGrandTotal(true)</c> keep their Java names in the port; the generated columns are the properties
/// <c>C_Invoice_ID</c>, <c>C_BPartner_ID</c>, <c>C_Currency_ID</c>.</para>
/// <para><b>Absent dependencies — documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MOrgInfo.get(ctx, orgId, trxName)</c> → <see cref="MOrgInfo.Get(IDictionary{string,object?},int,string?)"/>,
/// which returns <see langword="null"/> when the row does not exist (Java would raise a <c>NullPointerException</c> on
/// the following dereference; the port keeps the same dereference through the null-forgiving operator). The generated
/// <c>getUnidentifiedBPartner_ID()</c> is <see cref="X_AD_OrgInfo.UnidentifiedBPartner_ID"/> and
/// <c>getUnidentifiedDocumentType(boolean)</c> is <see cref="MOrgInfo.GetUnidentifiedDocumentType"/>.</item>
/// <item><c>MBank.get(ctx, id)</c> → <see cref="MBank.Get"/> (the ported accessor returns the model instance; its cache
/// is not reproduced) and <c>getC_BPartner_ID()</c> → the generated <c>C_BPartner_ID</c> property.</item>
/// <item><c>MBankStatementLine.getParent().getBankAccount().getC_Bank_ID()</c> →
/// <see cref="MBankStatementLine.GetParent"/> / <see cref="MBankStatement.GetBankAccount"/> / the generated
/// <c>C_Bank_ID</c> column of <see cref="X_C_BankAccount"/> (the ported <c>MBankStatement</c> returns the generated
/// bank-account row).</item>
/// </list>
/// <para><b>Parent class</b>: Java extends the generated <c>BankStatementPaymentAbstract</c>. That parent is available
/// in the port (same namespace, empty <c>prepare()</c>), so this class extends it instead of folding it.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class BankStatementPayment : BankStatementPaymentAbstract
{
    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    /// <remarks>Java declares <c>throws Exception</c>; C# has no checked exceptions.</remarks>
    protected override string? DoIt()
    {
        var tableId = GetTable_ID();
        var recordId = GetRecord_ID();
        log.Info("Table_ID=" + tableId + ", Record_ID=" + recordId);
        if (IsSelection())
        {
            var transactionType = GetParameterAsString("TrxType");
            if (global::Compiere.Util.Util.IsEmpty(transactionType))
            {
                throw new AdempiereException("@TrxType@ @NotFound@");
            }

            //
            var chargeId = GetParameterAsInt("C_Charge_ID");
            var bPartnerId = GetParameterAsInt("C_BPartner_ID");
            var created = 0;
            foreach (var key in GetSelectionKeys()!)
            {
                var bankStatementLineId = GetSelectionAsInt(key, "BSL_C_BankStatementLine_ID");
                var bankStatementLine =
                    new MBankStatementLine(GetCtx(), bankStatementLineId, Get_TrxName());
                if (transactionType == "B")
                {
                    var bank = MBank.Get(GetCtx(),
                        bankStatementLine.GetParent().GetBankAccount().C_Bank_ID);
                    if (bank.C_BPartner_ID == 0)
                    {
                        throw new AdempiereException("@C_Bank_ID@ @C_BPartner_ID@ @NotFound@");
                    }

                    bPartnerId = bank.C_BPartner_ID;
                }
                else if (transactionType == "U")
                {
                    bPartnerId = MOrgInfo.Get(GetCtx(), bankStatementLine.AD_Org_ID, Get_TrxName())!
                        .UnidentifiedBPartner_ID;
                    if (bPartnerId == 0)
                    {
                        throw new AdempiereException("@AD_Org_ID@ @UnidentifiedBPartner_ID@ @NotFound@");
                    }
                }

                if (bPartnerId != 0)
                {
                    bankStatementLine.C_BPartner_ID = bPartnerId;
                }

                if (chargeId != 0)
                {
                    bankStatementLine.C_Charge_ID = chargeId;
                }

                CreatePayment(bankStatementLine);
                created++;
            }

            return "@Created@: " + created;
        }

        if (tableId == X_I_BankStatement.Table_ID)
        {
            return CreatePayment(new X_I_BankStatement(GetCtx(), recordId, Get_TrxName()));
        }

        if (tableId == MBankStatementLine.Table_ID)
        {
            return CreatePayment(new MBankStatementLine(GetCtx(), recordId, Get_TrxName()));
        }

        return "Ok";
    } //	doIt

    /// <summary>
    /// Create Payment for Import.
    /// </summary>
    /// <param name="importBankStatement">import bank statement.</param>
    /// <returns>Message.</returns>
    private string CreatePayment(X_I_BankStatement importBankStatement)
    {
        if (importBankStatement is null || importBankStatement.C_Payment_ID != 0)
        {
            return "--";
        }

        log.Fine(importBankStatement.ToString());
        if (importBankStatement.C_Invoice_ID == 0 && importBankStatement.C_BPartner_ID == 0)
        {
            throw new AdempiereUserError("@NotFound@ @C_Invoice_ID@ / @C_BPartner_ID@");
        }

        if (importBankStatement.C_BankAccount_ID == 0)
        {
            throw new AdempiereUserError("@NotFound@ @C_BankAccount_ID@");
        }

        //
        var documentNo = importBankStatement.ReferenceNo;
        if (global::Compiere.Util.Util.IsEmpty(documentNo))
        {
            documentNo = importBankStatement.EftReference;
        }

        var checkNo = importBankStatement.EftCheckNo;
        var payment = CreatePayment(importBankStatement.C_Invoice_ID, importBankStatement.C_BPartner_ID,
            importBankStatement.C_Currency_ID, importBankStatement.StmtAmt, importBankStatement.TrxAmt,
            importBankStatement.C_BankAccount_ID,
            importBankStatement.StatementLineDate ?? importBankStatement.StatementDate,
            importBankStatement.DateAcct, importBankStatement.Description, importBankStatement.AD_Org_ID,
            importBankStatement.C_Charge_ID, false, documentNo, checkNo);

        importBankStatement.C_Payment_ID = payment.C_Payment_ID;
        importBankStatement.C_Currency_ID = payment.C_Currency_ID;
        importBankStatement.TrxAmt = payment.GetPayAmt(true);
        importBankStatement.SaveEx();
        //
        var retString = "@C_Payment_ID@ = " + payment.GetDocumentNo();
        if (payment.OverUnderAmt.GetValueOrDefault() != 0m)
        {
            retString += " - @OverUnderAmt@=" + payment.OverUnderAmt;
        }

        return retString;
    } //	createPayment - Import

    /// <summary>
    /// Create Payment for BankStatement.
    /// </summary>
    /// <param name="bankStatementLine">bank statement line.</param>
    /// <returns>Message.</returns>
    private string CreatePayment(MBankStatementLine bankStatementLine)
    {
        if (bankStatementLine is null || bankStatementLine.C_Payment_ID != 0)
        {
            return "--";
        }

        log.Fine(bankStatementLine.ToString());
        if (bankStatementLine.C_Invoice_ID == 0 && bankStatementLine.C_BPartner_ID == 0)
        {
            throw new AdempiereUserError("@NotFound@ @C_Invoice_ID@ / @C_BPartner_ID@");
        }

        //
        var bankStatement =
            new MBankStatement(GetCtx(), bankStatementLine.C_BankStatement_ID, Get_TrxName());
        var documentNo = bankStatementLine.ReferenceNo;
        if (global::Compiere.Util.Util.IsEmpty(documentNo))
        {
            documentNo = bankStatementLine.EftReference;
        }

        var checkNo = bankStatementLine.EftCheckNo;
        var isUnidentified = false;
        if (!global::Compiere.Util.Util.IsEmpty(GetParameterAsString("TrxType"))
            && GetParameterAsString("TrxType") == "U")
        {
            isUnidentified = true;
        }

        //
        var payment = CreatePayment(bankStatementLine.C_Invoice_ID, bankStatementLine.C_BPartner_ID,
            bankStatementLine.C_Currency_ID, bankStatementLine.StmtAmt, bankStatementLine.TrxAmt,
            bankStatement.C_BankAccount_ID, bankStatementLine.StatementLineDate, bankStatementLine.DateAcct,
            bankStatementLine.Description, bankStatementLine.AD_Org_ID, bankStatementLine.C_Charge_ID,
            isUnidentified, documentNo, checkNo);
        //	update statement
        bankStatementLine.SetPayment(payment);
        if (isUnidentified)
        {
            bankStatementLine.C_Charge_ID = -1;
        }

        bankStatementLine.SaveEx();
        //
        var retString = "@C_Payment_ID@ = " + payment.GetDocumentNo();
        if (payment.OverUnderAmt.GetValueOrDefault() != 0m)
        {
            retString += " - @OverUnderAmt@=" + payment.OverUnderAmt;
        }

        return retString;
    } //	createPayment

    /// <summary>
    /// Create actual Payment.
    /// </summary>
    /// <param name="invoiceId">invoice.</param>
    /// <param name="bPartnerId">partner ignored when invoice exists.</param>
    /// <param name="currencyId">currency.</param>
    /// <param name="statementAmount">statement amount.</param>
    /// <param name="transactionAmount">transaction amt.</param>
    /// <param name="bankAccountId">bank account.</param>
    /// <param name="transactionDate">transaction date.</param>
    /// <param name="accountingDate">accounting date.</param>
    /// <param name="description">description.</param>
    /// <param name="organizationId">org.</param>
    /// <param name="chargeId">charge.</param>
    /// <param name="isUnidentified">unidentified payment.</param>
    /// <param name="documentNo">document number.</param>
    /// <param name="checkNo">check number.</param>
    /// <returns>payment.</returns>
    private MPayment CreatePayment(int invoiceId, int bPartnerId,
        int currencyId, decimal? statementAmount, decimal? transactionAmount,
        int bankAccountId, DateTime? transactionDate, DateTime? accountingDate,
        string? description, int organizationId, int chargeId, bool isUnidentified, string? documentNo,
        string? checkNo)
    {
        //	Trx Amount = Payment overwrites Statement Amount if defined
        var paymentAmount = transactionAmount;
        if (paymentAmount is null || paymentAmount == 0m)
        {
            paymentAmount = statementAmount;
        }

        if (invoiceId == 0
            && (paymentAmount is null || paymentAmount == 0m))
        {
            throw new InvalidOperationException("@PayAmt@ = 0");
        }

        if (paymentAmount is null)
        {
            paymentAmount = 0m;
        }

        var organizationInfo = MOrgInfo.Get(GetCtx(), organizationId, Get_TrxName());
        //
        var payment = new MPayment(GetCtx(), 0, Get_TrxName());
        payment.SetAD_Org_ID(organizationId);
        payment.SetC_BankAccount_ID(bankAccountId);
        payment.TenderType = MPayment.TENDERTYPE_Check;
        if (transactionDate is not null)
        {
            payment.DateTrx = transactionDate;
        }
        else if (accountingDate is not null)
        {
            payment.DateTrx = accountingDate;
        }

        if (accountingDate is not null)
        {
            payment.DateAcct = accountingDate;
        }
        else
        {
            payment.DateAcct = payment.DateTrx;
        }

        payment.Description = description;
        //
        if (invoiceId != 0)
        {
            var invoice = new MInvoice(GetCtx(), invoiceId, Get_TrxName());
            payment.SetC_DocType_ID(invoice.isSOTrx()); //	Receipt
            payment.C_Invoice_ID = invoice.C_Invoice_ID;
            payment.C_BPartner_ID = invoice.C_BPartner_ID;
            if (paymentAmount.GetValueOrDefault() != 0m)
            {
                //	explicit Amount
                payment.C_Currency_ID = currencyId;
                if (invoice.isSOTrx())
                {
                    payment.SetPayAmt(paymentAmount);
                }
                else //	payment is likely to be negative
                {
                    payment.SetPayAmt(-paymentAmount);
                }

                payment.SetOverUnderAmt(invoice.getGrandTotal(true) - payment.GetPayAmt(true));
            }
            else
            {
                //	set Pay Amount from Invoice
                payment.C_Currency_ID = invoice.C_Currency_ID;
                payment.SetPayAmt(invoice.getGrandTotal(true));
            }
        }
        else if (bPartnerId != 0)
        {
            payment.C_BPartner_ID = bPartnerId;
            payment.C_Currency_ID = currencyId;
            if (chargeId != 0
                && !isUnidentified)
            {
                payment.C_Charge_ID = chargeId;
            }

            var isReceipt = paymentAmount.GetValueOrDefault() > 0m;
            payment.SetPayAmt(Math.Abs(paymentAmount.GetValueOrDefault()));
            //	Get from organization
            if (organizationInfo!.GetUnidentifiedDocumentType(isReceipt) != 0)
            {
                payment.SetC_DocType_ID(organizationInfo!.GetUnidentifiedDocumentType(isReceipt));
            }
            else
            {
                payment.SetC_DocType_ID(isReceipt);
            }
        }
        else
        {
            throw new AdempiereException("@C_Invoice_ID@ / @C_BPartner_ID@ @NotFound@");
        }

        if (!global::Compiere.Util.Util.IsEmpty(documentNo))
        {
            payment.DocumentNo = documentNo;
        }

        if (!global::Compiere.Util.Util.IsEmpty(checkNo))
        {
            payment.SetCheckNo(checkNo);
        }

        payment.IsUnidentifiedPayment = isUnidentified ? "Y" : "N";
        if (isUnidentified)
        {
            payment.AddDescription(Msg.ParseTranslation(GetCtx(), "@UnidentifiedPayment@"));
        }

        payment.SaveEx();
        //
        payment.ProcessIt(DocAction.ACTION_Complete);
        payment.SaveEx();
        return payment;
    } //	createPayment
} //	BankStatementPayment
