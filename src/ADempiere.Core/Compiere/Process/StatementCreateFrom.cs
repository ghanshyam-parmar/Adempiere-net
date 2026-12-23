using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create From Statement (Process).
/// Port of <c>org.compiere.process.StatementCreateFrom</c> (97 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>StatementCreateFromAbstract</c>, which is owned by the abstract-shells batch;
/// the port keeps the real inheritance, including the Java <c>super.prepare()</c> call inside <see cref="Prepare"/>.
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>getSelectionKeys().stream().forEach(key -&gt; ...)</c> → a <c>foreach</c> over
/// <see cref="SvrProcess.GetSelectionKeys()"/>; <c>AtomicInteger</c>/<c>AtomicReference&lt;BigDecimal&gt;</c> →
/// plain <see cref="int"/>/<see cref="decimal"/> locals (there is no concurrency in the Java body, so the
/// <c>updateAndGet</c> result is the same as <c>counter++</c>/<c>+=</c>).</item>
/// <item><c>new MBankStatement(Env.getCtx(), ...)</c> → <see cref="MBankStatement"/>;
/// <c>bankStatement.getBankAccount()</c> → <see cref="MBankStatement.GetBankAccount"/> (the port returns the generated
/// <c>X_C_BankAccount</c> row); <c>getStatementDate()</c> → the generated <c>StatementDate</c> property;
/// <c>bankStatement.toString()</c> → the <see cref="PO"/>-based <see cref="object.ToString"/>.</item>
/// <item><c>new MBankStatementLine(bankStatement)</c> → <see cref="MBankStatementLine(MBankStatement)"/>;
/// <c>setDateAcct</c>/<c>setValutaDate</c>/<c>setTrxAmt</c>/<c>setStmtAmt</c>/<c>setC_Currency_ID</c> → the generated
/// properties of <c>X_C_BankStatementLine</c>; <c>setStatementLineDate</c> → the ported
/// <see cref="MBankStatementLine.SetStatementLineDate"/> (the Java override of the generated setter);
/// <c>setPayment</c> → <see cref="MBankStatementLine.SetPayment(MPayment)"/>.</item>
/// <item><c>new MPayment(Env.getCtx(), paymentId, get_TrxName())</c> → <see cref="MPayment"/>;
/// <c>payment.getPayAmt(true)</c> → <see cref="MPayment.GetPayAmt(bool)"/>; <c>payment.getPayAmt()</c> →
/// the generated <c>PayAmt</c> property; <c>payment.isReceipt()</c> → the generated <c>IsReceipt</c> flag compared with
/// <c>"Y"</c> (house Y/N rule); <c>getDateTrx</c>/<c>getC_ConversionType_ID</c> → the generated properties;
/// <c>getC_Currency_ID</c>/<c>getAD_Client_ID</c>/<c>getAD_Org_ID</c> → the ported accessors.</item>
/// <item><c>payment.getC_BankAccount().getC_Currency_ID()</c>: the ported <see cref="MPayment"/> has no
/// <c>GetC_BankAccount()</c>, so the same <c>C_BankAccount</c> row is loaded through the ported
/// <see cref="MBankAccount"/> from <c>payment.C_BankAccount_ID</c> and its generated <c>C_Currency_ID</c> is read —
/// exactly the value Java's <c>MBankAccount.getC_Currency_ID()</c> returns.</item>
/// <item><c>MConversionRate.convert(...)</c> → <see cref="MConversionRate.Convert(IDictionary{string,object?},decimal?,int,int,DateTime?,int,int,int)"/>
/// (Compiere.Model.Cost); the nullable <see cref="decimal"/> result is kept.</item>
/// <item><c>DisplayType.getNumberFormat(DisplayType.Amount).format(...)</c> →
/// <see cref="DisplayType.GetNumberFormat(int)"/> returning the ported <c>DecimalFormat</c> with
/// <see cref="DecimalFormat.Format(decimal)"/>.</item>
/// <item><c>AdempiereException</c> → the ported <see cref="AdempiereException"/> with the same message; the Java
/// <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only <c>prepare()</c> and <c>doIt()</c>; the commented-out
/// <c>transactionAmount</c> line stays a comment).</para>
/// </remarks>
public class StatementCreateFrom : StatementCreateFromAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Copied from CreateFromStatement old class
        //  fixed values
        if (GetRecord_ID() <= 0)
            throw new AdempiereException("@C_BankStatement_ID@ @NotFound@");

        var bankStatement = new MBankStatement(Env.GetCtx(), GetRecord_ID(), Get_TrxName());
        //	Get Bank Account
        var bankAccount = bankStatement.GetBankAccount();
        //	Created
        var created = 0;
        //	Total Amount
        var totalAmt = 0m;
        log.Config(bankStatement.ToString());
        //  Lines
        foreach (var key in GetSelectionKeys()!)
        {
            var dateTransaction = GetSelectionAsTimestamp(key, "P_DateTrx");  			//  1-DateTrx
            var paymentId = GetSelectionAsInt(key, "P_C_Payment_ID");				//	2-Payment
            var currencyId = GetSelectionAsInt(key, "P_C_Currency_ID");			//  3-Currency
            //BigDecimal transactionAmount = getSelectionAsBigDecimal(key, "P_ConvertedAmount");	//  5- Converted Amount

            var bankStatementLine = new MBankStatementLine(bankStatement);
            // BF3439695 - Create from for Statement Line picks wrong date
            bankStatementLine.DateAcct = bankStatement.StatementDate;
            bankStatementLine.SetStatementLineDate(bankStatement.StatementDate);
            bankStatementLine.ValutaDate = dateTransaction;
            var payment = new MPayment(Env.GetCtx(), paymentId, Get_TrxName());
            //	Set Payment
            bankStatementLine.SetPayment(payment);
            //get Transaction Amount
            var transactionAmount = MConversionRate.Convert(GetCtx(), payment.GetPayAmt(true),
                payment.GetC_Currency_ID(), new MBankAccount(GetCtx(), payment.C_BankAccount_ID, Get_TrxName()).C_Currency_ID,
                payment.DateTrx, payment.C_ConversionType_ID,
                payment.GetAD_Client_ID(), payment.GetAD_Org_ID());
            // Log
            log.Fine("Line Date=" + dateTransaction + ", Payment=" + paymentId + ", Currency=" + currencyId + ", Amt=" + transactionAmount);
            //	Set Reference
            bankStatementLine.TrxAmt = transactionAmount;
            bankStatementLine.StmtAmt = transactionAmount;
            bankStatementLine.C_Currency_ID = bankAccount.C_Currency_ID;
            //	Save Line with exception
            bankStatementLine.SaveEx();
            //	Add to created
            created++;
            //	Add Amount
            totalAmt += payment.IsReceipt == "Y" ? payment.PayAmt ?? 0m : -(payment.PayAmt ?? 0m);
        }   //  for all rows
        //	Return Created
        return "@Created@ = " + created + " - @PayAmt@ = " + DisplayType.GetNumberFormat(DisplayType.Amount).Format(totalAmt);
    }
}
