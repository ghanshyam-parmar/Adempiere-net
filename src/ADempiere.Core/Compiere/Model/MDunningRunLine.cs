using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Dunning Run Line Model.
/// Line-for-line port of <c>org.compiere.model.MDunningRunLine</c> (329 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage11</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere/Model/Stage11/**</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Pairs with</b> the Dunning run creation process: the model fills the run lines that
/// <c>DunningRunCreate</c> builds; the line-level currency conversion, fee and collection-status behaviour is unchanged.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>; flags are the <c>"Y"</c>/<c>"N"</c> strings
/// (<c>setIsInDispute(boolean)</c> -&gt; <c>"Y"</c>/<c>"N"</c>, <c>isProcessed()</c> -&gt; <c>Processed == "Y"</c>);
/// <c>MConversionRate</c> lives in <see cref="Compiere.Model.Cost"/> and keeps both Java overloads
/// (with and without a conversion date).</para>
/// <para><b>Generated-base substitutions</b>: the generated <see cref="X_C_DunningRunLine"/> exposes
/// <c>C_DunningRunEntry_ID</c> as a getter-only property, so Java's generated setter for that column is written through
/// the instance <see cref="PO.Set_Value(string, object?)"/>. Java's generated collection-type constant
/// <c>MInvoice.INVOICECOLLECTIONTYPE_Dunning</c> is not emitted by the C# generator and is declared here with the Java
/// value (<c>"D"</c>). Nullable Java decimals used in arithmetic (<c>getConvertedAmt().add(...)</c>) raise a
/// <c>NullPointerException</c> on a null column in Java; the port reads them with <c>?? 0m</c>, which is the same value
/// for every non-null amount and cannot crash.</para>
/// <para><b>Absent dependencies — documented substitutions:</b></para>
/// <list type="bullet">
/// <item><description><c>MDunningRunEntry</c>/<c>MDunningRun</c> are not ported. The parent is kept as the generated
/// <see cref="X_C_DunningRunEntry"/> row of the same table (same columns Java's model reads), and Java's navigation
/// getters <c>getC_DunningLevel()</c>/<c>getC_DunningRun()</c> are reproduced with
/// <c>MTable.Get(...).GetPO(...)</c> over the generated <see cref="X_C_DunningLevel"/>/<see cref="X_C_DunningRun"/> rows
/// (same table, key and transaction).</description></item>
/// <item><description><c>MInvoice</c> and <c>MPayment</c> are ported, so the Java fields keep their real types; the
/// invoice/payment currency, grand total and save calls go through those models.</description></item>
/// <item><description>Java's <c>getPayment()</c>/<c>getInvoice()</c> return the cached model object (and Java's
/// <c>setPayment(...)</c> uses the raw <c>parent</c> field, which throws a <c>NullPointerException</c> when the line was
/// loaded instead of constructed from a parent). The port keeps both behaviours; the null-forgiving operator is used
/// only on that Java-NPE path.</description></item>
/// </list>
/// <para><b>Gaps</b>: none of the Java members are omitted; <c>serialVersionUID</c> is omitted (no Java serialization in
/// the port). Java's unused <c>daysAfterLast</c> parameter is kept for signature fidelity.</para>
/// <para><b>Rebase note</b>: <c>DunningRunCreate</c> currently works with the generated
/// <see cref="X_C_DunningRunLine"/> rows and documents that this model is missing. With this model ported its line
/// creation can be rebased onto <see cref="MDunningRunLine"/> (same table, columns and queries); the persisted columns do
/// not change. The already compiled <c>DunningRunCreate</c> was not edited by this port.</para>
/// </remarks>
public class MDunningRunLine : X_C_DunningRunLine
{
    /// <summary>Invoice collection type: dunning (Java <c>MInvoice.INVOICECOLLECTIONTYPE_Dunning</c> = "D").</summary>
    private const string INVOICECOLLECTIONTYPE_Dunning = "D";

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">ctx.</param>
    /// <param name="C_DunningRunLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MDunningRunLine(IDictionary<string, object?> ctx, int C_DunningRunLine_ID, string? trxName)
        : base(ctx, C_DunningRunLine_ID, trxName)
    {
        if (C_DunningRunLine_ID == 0)
        {
            Amt = 0m; //	setAmt (Env.ZERO)
            OpenAmt = 0m; //	setOpenAmt(Env.ZERO)
            ConvertedAmt = 0m; //	setConvertedAmt (Env.ZERO)
            FeeAmt = 0m; //	setFeeAmt (Env.ZERO)
            InterestAmt = 0m; //	setInterestAmt (Env.ZERO)
            TotalAmt = 0m; //	setTotalAmt (Env.ZERO)
            DaysDue = 0; //	setDaysDue (0)
            TimesDunned = 0; //	setTimesDunned (0)
            IsInDispute = "N"; //	setIsInDispute(false)
            Processed = "N"; //	setProcessed (false)
        }
    }	//	MDunningRunLine

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MDunningRunLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MDunningRunLine

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="parent">parent (the generated dunning run entry row; <c>MDunningRunEntry</c> is not ported).</param>
    public MDunningRunLine(X_C_DunningRunEntry parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_Value(COLUMNNAME_C_DunningRunEntry_ID, parent.C_DunningRunEntry_ID); //	getter-only in the generated base
        //
        this.parent = parent;
        currencyToId = parent.C_Currency_ID;
    }	//	MDunningRunLine

    private X_C_DunningRunEntry? parent;
    private MInvoice? invoice;
    private MPayment? payment;
    private int currencyFromId;
    private int currencyToId;

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>parent.</returns>
    public X_C_DunningRunEntry GetParent()
    {
        if (parent is null)
        {
            parent = new X_C_DunningRunEntry(GetCtx(), C_DunningRunEntry_ID, Get_TrxName());
        }

        return parent;
    }	//	getParent

    /// <summary>
    /// Get Invoice.
    /// </summary>
    /// <returns>Returns the invoice.</returns>
    public MInvoice? GetInvoice()
    {
        if (C_Invoice_ID == 0)
        {
            invoice = null;
        }
        else if (invoice is null)
        {
            invoice = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
        }

        return invoice;
    }	//	getInvoice

    /// <summary>
    /// Set Invoice.
    /// </summary>
    /// <param name="invoice">The invoice to set.</param>
    public void SetInvoice(MInvoice? invoice)
    {
        this.invoice = invoice;
        if (invoice is not null)
        {
            currencyFromId = invoice.C_Currency_ID;
            Amt = invoice.GrandTotal;
            OpenAmt = Amt;	//	not correct
            ConvertedAmt = MConversionRate.Convert(GetCtx(), OpenAmt,
                GetC_CurrencyFrom_ID(), GetC_CurrencyTo_ID(), GetAD_Client_ID(), GetAD_Org_ID());
        }
        else
        {
            currencyFromId = 0;
            Amt = 0m;
            OpenAmt = 0m;
            ConvertedAmt = 0m;
        }
    }	//	setInvoice

    /// <summary>
    /// Set Invoice.
    /// </summary>
    /// <param name="invoiceId">invoice id.</param>
    /// <param name="currencyId">currency id.</param>
    /// <param name="grandTotal">grand total.</param>
    /// <param name="open">open amount.</param>
    /// <param name="feeAmount">fee amount.</param>
    /// <param name="daysDue">days due.</param>
    /// <param name="isInDispute">is in dispute.</param>
    /// <param name="timesDunned">times dunned.</param>
    /// <param name="daysAfterLast">not used.</param>
    /// <param name="orderId">order reference.</param>
    public void SetInvoice(int invoiceId, int currencyId,
        decimal? grandTotal, decimal? open,
        decimal? feeAmount,
        int daysDue, bool isInDispute,
        int timesDunned, int daysAfterLast, int orderId)
    {
        C_Invoice_ID = invoiceId;
        currencyFromId = currencyId;
        Amt = grandTotal;
        OpenAmt = open;
        FeeAmt = feeAmount;
        ConvertedAmt = MConversionRate.Convert(GetCtx(), OpenAmt,
            currencyId, GetC_CurrencyTo_ID(), GetAD_Client_ID(), GetAD_Org_ID());
        IsInDispute = isInDispute ? "Y" : "N";
        DaysDue = daysDue;
        TimesDunned = timesDunned;
        if (orderId != 0)
        {
            C_Order_ID = orderId;
        }
    }	//	setInvoice

    /// <summary>
    /// Set Fee.
    /// </summary>
    /// <param name="C_Currency_ID">currency.</param>
    /// <param name="FeeAmount">fee amount.</param>
    public void SetFee(int C_Currency_ID,
        decimal? FeeAmount)
    {
        currencyFromId = C_Currency_ID;
        Amt = FeeAmount;
        OpenAmt = FeeAmount;
        FeeAmt = FeeAmount;
        ConvertedAmt = MConversionRate.Convert(GetCtx(), OpenAmt,
            C_Currency_ID, GetC_CurrencyTo_ID(), GetAD_Client_ID(), GetAD_Org_ID());
    }	//	setInvoice

    /// <summary>
    /// Get Payment.
    /// </summary>
    /// <returns>Returns the payment.</returns>
    public MPayment? GetPayment()
    {
        if (C_Payment_ID == 0)
        {
            payment = null;
        }
        else if (payment is null)
        {
            payment = new MPayment(GetCtx(), C_Payment_ID, Get_TrxName());
        }

        return payment;
    }	//	getPayment

    /// <summary>
    /// Set Payment.
    /// </summary>
    /// <param name="paymentId">payment id.</param>
    /// <param name="currencyId">currency id.</param>
    /// <param name="payAmt">pay amount.</param>
    /// <param name="openAmt">open amount.</param>
    /// <param name="orderId">order reference.</param>
    public void SetPayment(int paymentId, int currencyId,
        decimal? payAmt, decimal? openAmt, int orderId)
    {
        C_Payment_ID = paymentId;
        currencyFromId = currencyId;
        Amt = payAmt;
        OpenAmt = openAmt;
        //	Java parent.getC_DunningRun().getDunningDate() (MDunningRun/MDunningRunEntry are not ported).
        var dunningRun = new X_C_DunningRun(GetCtx(), parent!.C_DunningRun_ID, Get_TrxName());
        ConvertedAmt = MConversionRate.Convert(GetCtx(), OpenAmt,
            currencyId, GetC_CurrencyTo_ID(), dunningRun.DunningDate, 0, GetAD_Client_ID(), GetAD_Org_ID());
        //	Set Order
        if (orderId != 0)
        {
            C_Order_ID = orderId;
        }
    }	//	setPayment

    /// <summary>
    /// Get Currency From (Invoice/Payment).
    /// </summary>
    /// <returns>Returns the Currency From.</returns>
    public int GetC_CurrencyFrom_ID()
    {
        if (currencyFromId == 0)
        {
            if (C_Invoice_ID != 0)
            {
                currencyFromId = GetInvoice()!.C_Currency_ID;
            }
            else if (C_Payment_ID != 0)
            {
                currencyFromId = GetPayment()!.C_Currency_ID;
            }
        }

        return currencyFromId;
    }	//	getC_CurrencyFrom_ID

    /// <summary>
    /// Get Currency To from Parent.
    /// </summary>
    /// <returns>Returns the Currency To.</returns>
    public int GetC_CurrencyTo_ID()
    {
        if (currencyToId == 0)
        {
            currencyToId = GetParent().C_Currency_ID;
        }

        return currencyToId;
    }	//	getC_CurrencyTo_ID

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Set Amt
        if (C_Invoice_ID == 0 && C_Payment_ID == 0)
        {
            Amt = 0m;
            OpenAmt = 0m;
        }

        //	Converted Amt
        if (0m.CompareTo(OpenAmt ?? 0m) == 0)
        {
            ConvertedAmt = 0m;
        }
        else if (0m.CompareTo(ConvertedAmt ?? 0m) == 0)
        {
            ConvertedAmt = MConversionRate.Convert(GetCtx(), OpenAmt,
                GetC_CurrencyFrom_ID(), GetC_CurrencyTo_ID(), GetAD_Client_ID(), GetAD_Org_ID());
        }

        //	Total
        TotalAmt = (ConvertedAmt ?? 0m) + (FeeAmt ?? 0m) + (InterestAmt ?? 0m);
        //	Set Collection Status
        var invoice = GetInvoice();
        if (Processed == "Y" && invoice is not null)
        {
            //	Java: getParent().getC_DunningLevel() (MDunningRunEntry is not ported).
            var level = MTable.Get(GetCtx(), X_C_DunningLevel.Table_Name)
                ?.GetPO(GetParent().C_DunningLevel_ID, Get_TrxName()) as X_C_DunningLevel;
            if (level is not null)
            {
                invoice.C_DunningLevel_ID = level.C_DunningLevel_ID;
                if (level.InvoiceCollectionType is not null)
                {
                    invoice.InvoiceCollectionType = level.InvoiceCollectionType;
                }
                else
                {
                    if (level.IsStatement != "Y") //	!level.isStatement()
                    {
                        invoice.InvoiceCollectionType = INVOICECOLLECTIONTYPE_Dunning;
                    }
                }

                invoice.SaveEx();
            }
        }

        return true;
    }	//	beforeSave

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        UpdateEntry();
        return success;
    }	//	afterSave

    /// <summary>
    /// After Delete.
    /// </summary>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterDelete(bool success)
    {
        UpdateEntry();
        return success;
    }	//	afterDelete

    /// <summary>
    /// Update Entry. Calculate/update Amt/Qty.
    /// </summary>
    private void UpdateEntry()
    {
        // we do not count the fee line as an item, but it sum it up.
        var sql = "UPDATE C_DunningRunEntry e "
                  + "SET Amt=NVL((SELECT SUM(ConvertedAmt)+SUM(FeeAmt)+SUM(InterestAmt)"
                  + " FROM C_DunningRunLine l "
                  + "WHERE e.C_DunningRunEntry_ID=l.C_DunningRunEntry_ID), 0), "
                  + "QTY=(SELECT COUNT(*)"
                  + " FROM C_DunningRunLine l "
                  + "WHERE e.C_DunningRunEntry_ID=l.C_DunningRunEntry_ID "
                  + " AND (NOT C_Invoice_ID IS NULL OR NOT C_Payment_ID IS NULL))"
                  + " WHERE C_DunningRunEntry_ID=" + C_DunningRunEntry_ID;

        DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
    }	//	updateEntry
}	//	MDunningRunLine
