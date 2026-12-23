using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Bank Transfer. Generate a CashJournal entry with 2 lines (Bank Transfer).
/// Port of <c>org.adempiere.process.ImmediateBankTransfer</c> (274 Java lines).
/// </summary>
/// <remarks>
/// <para>Java's description: for a transfer from Bank Account "A" to Bank Account "B", generate a Cash Journal entry with
/// 2 lines (Cash Type = Transfer) - from Bank Account "A" to Cash Journal, and from Cash Journal to Bank Account
/// "B".</para>
/// <para>Language mappings: <c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>ArrayList&lt;MCashLine&gt;</c> →
/// <see cref="System.Collections.Generic.List{T}"/>; <c>log.info</c>/<c>log.warning</c>/<c>log.log(Level.SEVERE, ...)</c>
/// → <see cref="CLogger.Info"/>/<see cref="CLogger.Warning"/>/<see cref="CLogger.Severe"/>.</para>
/// <para>Substitutions and absorbed types:</para>
/// <list type="bullet">
/// <item><c>prepare()</c> keeps the Java parameter loop; the Java casts
/// (<c>((BigDecimal)para[i].getParameter()).intValue()</c>, <c>(String)</c>, <c>(Timestamp)</c>) are the ported
/// <see cref="ProcessInfoParameter.GetParameterAsInt"/>, <see cref="ProcessInfoParameter.GetParameterAsBigDecimal"/>,
/// <see cref="ProcessInfoParameter.GetParameterAsString"/> and
/// <see cref="ProcessInfoParameter.GetParameterAsTimestamp"/> accessors, which perform the same conversion. The
/// <c>Amount</c> parameter keeps a non-null <see cref="decimal"/> (<c>?? 0m</c>), as Java's
/// <c>new BigDecimal(0)</c> field initializer does.</item>
/// <item><c>Env.getContextAsDate(ctx, "#Date")</c>: the ported <see cref="Env"/> exposes no date accessor, so
/// <see cref="GetContextAsDate"/> reads the raw context entry (Java's <c>Timestamp</c> branch) and otherwise parses
/// <see cref="Env.GetContext(IDictionary{string, object}, string)"/> with the invariant culture - the substitution the
/// sibling ports <c>Adempiere.Process.InvoiceGenerateFromShipment</c> and
/// <c>Compiere.Process.SB_InOutGenerateFromOrderLine</c> established.</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>.</item>
/// <item>The generated setters of the Y/N-style reference columns are not emitted for getter-only generated properties
/// (<c>MCash.setC_CashBook_ID</c>, <c>MCashLine.setC_Currency_ID</c>, <c>MCashLine.setCashType</c>), so those values are
/// written with <see cref="PO.Set_ValueOfColumn(string, object?)"/> on the instances this process creates. The
/// <c>CashType</c> transfer flag stays the string <c>"T"</c>.</item>
/// <item><c>MCash.setDocAction(String)</c> is the generated <c>DocAction</c> property of <see cref="MCash"/>;
/// <c>MCash.processIt(String)</c> is <see cref="MCash.ProcessIt(string)"/>, <c>getProcessMsg()</c> is
/// <see cref="MCash.GetProcessMsg"/>, <c>getDocumentNo()</c> is <see cref="MCash.GetDocumentNo"/> and the record id read by
/// <c>addLog(cash.getC_Cash_ID(), ...)</c> is <see cref="X_C_Cash.C_Cash_ID"/>.</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/>; <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/>; <c>AdempiereUserError</c> → <see cref="AdempiereUserError"/>. Java's checked
/// exceptions are not declared.</item>
/// <item><c>para[i].getParameterName()</c> → <see cref="ProcessInfoParameter.GetParameterName"/> and the string
/// comparisons use the ordinal overload.</item>
/// </list>
/// </remarks>
public class ImmediateBankTransfer : SvrProcess
{
    /// <summary>DocAction.</summary>
    private string p_docAction = DocAction.ACTION_Complete;

    /// <summary>Created #.</summary>
    private int m_created;

    /// <summary>Currency.</summary>
    private int m_C_Currency_ID;

    /// <summary>Name.</summary>
    private string? p_Name = "";

    /// <summary>Description.</summary>
    private string? p_Description = "";

    /// <summary>CashBook to be used as bridge.</summary>
    private int p_C_CashBook_ID;

    /// <summary>Amount to be transferred between the accounts.</summary>
    private decimal p_Amount;

    /// <summary>Bank Account From.</summary>
    private int p_From_C_BankAccount_ID;

    /// <summary>Bank Account To.</summary>
    private int p_To_C_BankAccount_ID;

    /// <summary>Date Statement.</summary>
    private DateTime? p_StatementDate;

    /// <summary>Date Account.</summary>
    private DateTime? p_DateAcct;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        foreach (var parameter in para)
        {
            var name = parameter.GetParameterName() ?? "";
            if (name.Equals("From_C_BankAccount_ID", StringComparison.Ordinal))
            {
                p_From_C_BankAccount_ID = parameter.GetParameterAsInt();
            }
            else if (name.Equals("To_C_BankAccount_ID", StringComparison.Ordinal))
            {
                p_To_C_BankAccount_ID = parameter.GetParameterAsInt();
            }
            else if (name.Equals("C_CashBook_ID", StringComparison.Ordinal))
            {
                p_C_CashBook_ID = parameter.GetParameterAsInt();
            }
            else if (name.Equals("Amount", StringComparison.Ordinal))
            {
                p_Amount = parameter.GetParameterAsBigDecimal() ?? 0m;
            }
            else if (name.Equals("Name", StringComparison.Ordinal))
            {
                p_Name = parameter.GetParameterAsString();
            }
            else if (name.Equals("Description", StringComparison.Ordinal))
            {
                p_Description = parameter.GetParameterAsString();
            }
            else if (name.Equals("StatementDate", StringComparison.Ordinal))
            {
                p_StatementDate = parameter.GetParameterAsTimestamp();
            }
            else if (name.Equals("DateAcct", StringComparison.Ordinal))
            {
                p_DateAcct = parameter.GetParameterAsTimestamp();
            }
            else
            {
                log.Severe("prepare - Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (translated text).</returns>
    protected override string? DoIt()
    {
        log.Info("From Bank=" + p_From_C_BankAccount_ID + " - To Bank=" + p_To_C_BankAccount_ID
                + " - C_CashBook_ID=" + p_C_CashBook_ID + " - Amount=" + p_Amount + " - Name=" + p_Name
                + " - Description=" + p_Description + " - Statement Date=" + p_StatementDate
                + " - Date Account=" + p_DateAcct);

        if (p_To_C_BankAccount_ID == 0 || p_From_C_BankAccount_ID == 0)
        {
            throw new ArgumentException("Banks required");
        }

        if (global::Compiere.Util.Util.IsEmpty(p_Name))
        {
            throw new ArgumentException("Name required");
        }

        // To_C_BankAccount_ID MUST be different than From_C_BankAccount_ID
        if (p_To_C_BankAccount_ID == p_From_C_BankAccount_ID)
        {
            throw new AdempiereUserError("Banks From and To must be different");
        }

        // Banks and CashBook must have same currency
        if (!IsSameCurrency())
        {
            throw new AdempiereUserError("Banks and CashBook must have same currency");
        }

        if (p_Amount.CompareTo(0m) == 0)
        {
            throw new AdempiereUserError("Amount required");
        }

        //	Login Date
        if (p_StatementDate is null)
        {
            p_StatementDate = GetContextAsDate(GetCtx(), "#Date");
        }
        if (p_StatementDate is null)
        {
            p_StatementDate = DateTime.Now;
        }

        if (p_DateAcct is null)
        {
            p_DateAcct = p_StatementDate;
        }

        GenerateBankTransfer();

        return "@Created@ = " + m_created;
    }	//	doIt

    /// <summary>
    /// To check CashBook and Banks have the same currency.
    /// </summary>
    /// <returns>Whether the three records share one currency.</returns>
    private bool IsSameCurrency()
    {
        var mcash = new MCashBook(GetCtx(), p_C_CashBook_ID, Get_TrxName());
        var mBankFrom = new MBankAccount(GetCtx(), p_From_C_BankAccount_ID, Get_TrxName());
        var mBankTo = new MBankAccount(GetCtx(), p_To_C_BankAccount_ID, Get_TrxName());

        if ((mcash.C_Currency_ID != mBankFrom.C_Currency_ID) ||
                (mcash.C_Currency_ID != mBankTo.C_Currency_ID))
        {
            return false;
        }

        m_C_Currency_ID = mcash.C_Currency_ID;

        return true;
    }  // isSameCurrency

    /// <summary>
    /// Create the cash journal.
    /// </summary>
    /// <returns>The saved cash journal.</returns>
    private MCash CreateCash()
    {
        var cash = new MCash(GetCtx(), 0, Get_TrxName());

        cash.Name = p_Name;
        cash.Description = p_Description;
        cash.DateAcct = p_DateAcct;
        cash.StatementDate = p_StatementDate;
        //	Java: cash.setC_CashBook_ID - getter-only in the generated base, written on this new instance.
        cash.Set_ValueOfColumn(X_C_Cash.COLUMNNAME_C_CashBook_ID, p_C_CashBook_ID);
        if (!cash.Save())
        {
            throw new InvalidOperationException("Could not create Cash");
        }
        return cash;
    }  //  createCash

    /// <summary>
    /// Create the two transfer lines.
    /// </summary>
    /// <param name="cash">Parent cash journal.</param>
    /// <returns>The saved lines.</returns>
    private MCashLine[] CreateCashLines(MCash cash)
    {
        var cashLineList = new List<MCashLine>();

        // From Bank (From) to CashLine
        var cashLine = new MCashLine(cash);
        cashLine.Amount = p_Amount;
        cashLine.C_BankAccount_ID = p_From_C_BankAccount_ID;
        //	Java: cashLine.setC_Currency_ID - getter-only in the generated base, written on this new instance.
        cashLine.Set_ValueOfColumn(X_C_CashLine.COLUMNNAME_C_Currency_ID, m_C_Currency_ID);

        if (p_Description is not null)
        {
            cashLine.Description = p_Description;
        }
        else
        {
            cashLine.Description = p_Name;
        }

        //	Transfer
        cashLine.Set_ValueOfColumn(X_C_CashLine.COLUMNNAME_CashType, "T");

        if (!cashLine.Save())
        {
            throw new InvalidOperationException("Could not create Cash line (From Bank)");
        }
        cashLineList.Add(cashLine);

        // From CashLine to Bank (To)
        cashLine = new MCashLine(cash);
        cashLine.Amount = -p_Amount;
        cashLine.C_BankAccount_ID = p_To_C_BankAccount_ID;
        //	Java: cashLine.setC_Currency_ID - getter-only in the generated base, written on this new instance.
        cashLine.Set_ValueOfColumn(X_C_CashLine.COLUMNNAME_C_Currency_ID, m_C_Currency_ID);
        if (p_Description is not null)
        {
            cashLine.Description = p_Description;
        }
        else
        {
            cashLine.Description = p_Name;
        }

        //	Transfer
        cashLine.Set_ValueOfColumn(X_C_CashLine.COLUMNNAME_CashType, "T");

        if (!cashLine.Save())
        {
            throw new InvalidOperationException("Could not create Cash line (To Bank)");
        }
        cashLineList.Add(cashLine);

        return cashLineList.ToArray();
    }  //  createCashLines

    /// <summary>
    /// Generate CashJournal.
    /// </summary>
    private void GenerateBankTransfer()
    {
        //	Create Cash &amp; CashLines
        var cash = CreateCash();
        CreateCashLines(cash);

        var processMsg = new System.Text.StringBuilder(cash.GetDocumentNo() ?? "");

        cash.DocAction = p_docAction;
        if (!cash.ProcessIt(p_docAction))
        {
            processMsg.Append(" (NOT Processed)");
            log.Warning("Cash Processing failed: " + cash + " - " + cash.GetProcessMsg());
            AddLog(cash.C_Cash_ID, cash.StatementDate, null,
                        "Cash Processing failed: " + cash + " - "
                                + cash.GetProcessMsg()
                                + " / please complete it manually");
        }
        if (!cash.Save())
        {
            throw new InvalidOperationException("Could not create Cash");
        }

        // Add processing information to process log
        AddLog(cash.C_Cash_ID, cash.StatementDate, null, processMsg.ToString());
        m_created++;
    }  //  generateBankTransfer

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
