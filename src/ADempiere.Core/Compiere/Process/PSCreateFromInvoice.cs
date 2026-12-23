using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Payment Selection Create From Invoice, used for Smart Browse (Create From Invoice).
/// Port of <c>org.compiere.process.PSCreateFromInvoice</c> (112 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>PSCreateFromInvoiceAbstract</c>, which is ported by the abstract-shells batch;
/// the port keeps the real inheritance and the Java <c>super.prepare()</c> call, so <c>getBankAccountId()</c>,
/// <c>getDocTypeTargetId()</c>, <c>getDateDoc()</c> and <c>getPayDate()</c> are the generated parent accessors
/// (<see cref="GetBankAccountId"/>, <see cref="GetDocTypeTargetId"/>, <see cref="GetDateDoc"/>,
/// <see cref="GetPayDate"/>).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>MPaySelection.DOCACTION_Complete</c>: the Java generated <c>DOCACTION_*</c> constants are not emitted by the
/// C# generator, so <see cref="DocAction.ACTION_Complete"/> is used (the same <c>"CO"</c> value, the substitution the
/// ported <see cref="MPaySelection"/> documents).</item>
/// <item><c>new MPaySelection(ctx, id, trxName)</c> → <see cref="MPaySelection"/>; <c>getLastLineNo()</c> →
/// <see cref="MPaySelection.GetLastLineNo"/>; <c>setC_BankAccount_ID</c>/<c>setDateDoc</c>/<c>setPayDate</c>/
/// <c>setC_DocType_ID</c>/<c>setDescription</c> → the generated <c>X_C_PaySelection</c> properties
/// (<c>C_BankAccount_ID</c>, <c>DateDoc</c>, <c>PayDate</c>, <c>C_DocType_ID</c>, <c>Description</c>);
/// <c>saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>load(get_TrxName())</c> → <see cref="PO.Load"/>.</item>
/// <item><c>MUser.get(getCtx(), getAD_User_ID())</c> → <see cref="MUser.Get(IDictionary{string,object?}, int)"/> and
/// <c>getAD_User_ID()</c> → <see cref="SvrProcess.GetAD_User_ID"/>; <c>user.getName()</c> → the generated <c>Name</c>
/// property (the ported <see cref="MUser"/> has no <c>getName</c>). Java's explicit null check is kept (the ported
/// <see cref="MUser.Get(IDictionary{string,object?}, int)"/> returns the cached user, which is never null); the local is
/// <see cref="string"/>? because <c>Name</c> is nullable, matching Java's possible null assignment.</item>
/// <item><c>Msg.getMsg(Env.getCtx(), "VPaySelect")</c> → <see cref="Msg.GetMsg(IDictionary{string,object?}, string?)"/>.</item>
/// <item><c>DisplayType.getDateFormat(DisplayType.Date).format(getPayDate())</c> →
/// <see cref="DisplayType.GetDateFormat(int)"/> plus <see cref="SimpleDateFormat.Format"/>; Java throws a
/// <c>NullPointerException</c> when the pay date is missing (only reachable when the bank account id is set while the
/// record id is not), the port formats <see cref="DateTime"/>'s default value instead — the substitution the sibling
/// port <c>Adempiere.Spin.Process.PaymentCreateFromInvoice</c> documents.</item>
/// <item><c>new MPaySelectionLine(paymentSelection, seqNo, PaymentRule)</c> → <see cref="MPaySelectionLine(MPaySelection, int, string?)"/>;
/// <c>line.setInvoice(C_Invoice_ID, C_InvoicePaySchedule_ID, AmtSource, OpenAmt, PayAmt, DiscountAmt)</c> →
/// <see cref="MPaySelectionLine.SetInvoice(int, int, decimal?, decimal?, decimal?, decimal?)"/> (the <c>BigDecimal</c>
/// selection values stay nullable decimals); <c>line.saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>getSelectionKeys()</c> enhanced <c>for</c> → a <c>foreach</c> over the ported nullable list; the Java
/// <c>BigDecimal</c> selections map to <see cref="decimal"/>?; <c>paymentSelection.processIt</c>/<c>getProcessMsg</c>/
/// <c>getDescription</c> → <see cref="MPaySelection.ProcessIt"/>, <see cref="MPaySelection.GetProcessMsg"/> and the
/// generated <c>Description</c> property.</item>
/// <item><c>AdempiereException</c> → the ported <see cref="AdempiereException"/> with the same messages; the Java
/// <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization; the Java class declares none in this
/// file) — none else: the sequence/is-new/payment-selection fields, <c>prepare()</c> and <c>doIt()</c> are all ported.</para>
/// </remarks>
public class PSCreateFromInvoice : PSCreateFromInvoiceAbstract
{
    /// <summary>Sequence.</summary>
    private int seqNo = 10;

    /// <summary>Is New.</summary>
    private bool isNew = false;

    /// <summary>Payment Selection.</summary>
    /// <remarks>Java initializes the field with <see langword="null"/> and assigns it in <see cref="DoIt"/>.</remarks>
    private MPaySelection paymentSelection = null!;

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        //	Valid Record Identifier
        if (GetRecord_ID() <= 0
                && GetBankAccountId() == 0
                && GetPayDate() is null)
            throw new AdempiereException("@C_PaySelection_ID@ @NotFound@");
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Instance current Payment Selection
        if (GetRecord_ID() > 0)
        {	//	Already exists
            paymentSelection = new MPaySelection(GetCtx(), GetRecord_ID(), Get_TrxName());
            seqNo = paymentSelection.GetLastLineNo();
        }
        else
        {	//	Is a new Payment Selection
            paymentSelection = new MPaySelection(GetCtx(), 0, Get_TrxName());
            paymentSelection.C_BankAccount_ID = GetBankAccountId();
            paymentSelection.DateDoc = GetDateDoc();
            paymentSelection.PayDate = GetPayDate();
            if (GetDocTypeTargetId() > 0)
                paymentSelection.C_DocType_ID = GetDocTypeTargetId();
            var user = MUser.Get(GetCtx(), GetAD_User_ID());
            string? userName = "";
            if (user is not null)
                userName = user.Name;
            //	Set description
            paymentSelection.Description = Msg.GetMsg(Env.GetCtx(), "VPaySelect")
                    + " - " + userName
                    + " - " + DisplayType.GetDateFormat(DisplayType.Date).Format(GetPayDate() ?? default);
            //	Save
            paymentSelection.SaveEx();
            isNew = true;
        }
        //	Loop for keys
        foreach (var key in GetSelectionKeys()!)
        {
            //	get values from result set
            var C_Invoice_ID = key;
            var C_InvoicePaySchedule_ID = GetSelectionAsInt(key, "INV_C_InvoicePaySchedule_ID");
            var PaymentRule = GetSelectionAsString(key, "INV_PaymentRule");
            var AmtSource = GetSelectionAsBigDecimal(key, "INV_AmtSource");
            var OpenAmt = GetSelectionAsBigDecimal(key, "INV_OpenAmt");
            var PayAmt = GetSelectionAsBigDecimal(key, "INV_PayAmt");
            var DiscountAmt = GetSelectionAsBigDecimal(key, "INV_DiscountAmt");
            seqNo += 10;
            var line = new MPaySelectionLine(paymentSelection, seqNo, PaymentRule);
            //	Add Order
            line.SetInvoice(C_Invoice_ID, C_InvoicePaySchedule_ID, AmtSource, OpenAmt, PayAmt, DiscountAmt);
            //	Save
            line.SaveEx();
        }
        //	For new
        if (isNew)
        {
            //	Load Record
            paymentSelection.Load(Get_TrxName());
            //	Process Selection
            if (!paymentSelection.ProcessIt(DocAction.ACTION_Complete))
            {
                throw new AdempiereException("@Error@ " + paymentSelection.GetProcessMsg());
            }
            //
            paymentSelection.SaveEx();
            //	Notify
            return paymentSelection.Description;
        }
        //	Default Ok
        return "@OK@";
    }
}
