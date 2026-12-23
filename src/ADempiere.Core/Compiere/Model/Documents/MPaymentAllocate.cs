using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Payment Allocate Model.
/// Port of <c>org.compiere.model.MPaymentAllocate</c> (165 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -> C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -> <see cref="decimal"/>?; <c>Env.ZERO</c> -> <c>0m</c> (the ported <see cref="Env"/>
/// declares no arithmetic constants).</description></item>
/// <item><description><c>MTable.get(ctx, Table_ID).createQuery(...)</c> is written as the equivalent
/// <see cref="Query"/> over the table name (the ported <see cref="MTable"/> exposes the same
/// <c>CreateQuery</c>).</description></item>
/// <item><description>The generated C# base exposes the flag columns as <c>"Y"</c>/<c>"N"</c> strings and the amount
/// columns as <see cref="decimal"/>?; <c>setC_Invoice_ID</c> cannot override a property, so it becomes
/// <see cref="SetC_Invoice_ID"/> (same convention as the MBPartner port) and the internal callers use it.</description></item>
/// <item><description><c>MInvoice</c> is being ported in parallel: this file assumes the constructor
/// <c>MInvoice(IDictionary&lt;string, object?&gt;, int, string?)</c> and the generated
/// <see cref="X_C_Invoice"/> columns/properties it inherits (<c>C_BPartner_ID</c>, <c>AD_Org_ID</c>).</description></item>
/// <item><description><c>serialVersionUID</c> is omitted (no Java serialization in .NET).</description></item>
/// </list>
/// </remarks>
public class MPaymentAllocate : X_C_PaymentAllocate
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPaymentAllocate));

    /// <summary>
    /// Get active Payment Allocation of Payment.
    /// </summary>
    /// <param name="parent">Payment.</param>
    /// <returns>Array of allocations.</returns>
    public static MPaymentAllocate[] Get(MPayment parent)
    {
        const string whereClause = "C_Payment_ID=?";
        var query = new Query(parent.GetCtx(), Table_Name, whereClause, parent.Get_TrxName());
        query.SetParameters(parent.C_Payment_ID).SetOnlyActiveRecords(true);
        var list = query.List<MPaymentAllocate>();
        return [.. list];
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cPaymentAllocateId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MPaymentAllocate(IDictionary<string, object?> ctx, int cPaymentAllocateId, string? trxName)
        : base(ctx, cPaymentAllocateId, trxName)
    {
        if (cPaymentAllocateId == 0)
        {
            //	setC_Payment_ID (0);	//	Parent
            //	setC_Invoice_ID (0);
            Amount = 0m; //	Env.ZERO
            DiscountAmt = 0m; //	Env.ZERO
            OverUnderAmt = 0m; //	Env.ZERO
            WriteOffAmt = 0m; //	Env.ZERO
            InvoiceAmt = 0m; //	Env.ZERO
        }
    }

    /// <summary>The Invoice.</summary>
    private MInvoice? m_invoice;

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MPaymentAllocate(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Set C_Invoice_ID.
    /// </summary>
    /// <param name="cInvoiceId">Id.</param>
    public void SetC_Invoice_ID(int cInvoiceId)
    {
        C_Invoice_ID = cInvoiceId;
        m_invoice = null;
    }

    /// <summary>
    /// Get Invoice.
    /// </summary>
    /// <returns>Invoice, or <see langword="null"/>.</returns>
    public MInvoice? GetInvoice()
    {
        if (m_invoice is null && C_Invoice_ID != 0)
        {
            m_invoice = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
        }

        return m_invoice;
    }

    /// <summary>
    /// Get BPartner of Invoice.
    /// </summary>
    /// <returns>Business partner, or 0.</returns>
    public int GetC_BPartner_ID()
    {
        if (m_invoice is null)
        {
            GetInvoice();
        }

        if (m_invoice is null)
        {
            return 0;
        }

        return m_invoice.C_BPartner_ID;
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>Whether the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        var payment = new MPayment(GetCtx(), C_Payment_ID, Get_TrxName());
        if ((newRecord || Is_ValueChanged(COLUMNNAME_C_Invoice_ID))
            && (payment.C_Charge_ID != 0
                || payment.C_Invoice_ID != 0
                || payment.C_Order_ID != 0))
        {
            Log.SaveError("PaymentIsAllocated", "");
            return false;
        }

        var check = (Amount ?? 0m)
                    + (DiscountAmt ?? 0m)
                    + (WriteOffAmt ?? 0m)
                    + (OverUnderAmt ?? 0m);
        if (check != (InvoiceAmt ?? 0m))
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(),
                "@InvoiceAmt@(" + InvoiceAmt
                + ") <> @Totals@(" + check + ")"));
            return false;
        }

        //	Org
        if (newRecord || Is_ValueChanged(COLUMNNAME_C_Invoice_ID))
        {
            GetInvoice();
            if (m_invoice is not null)
            {
                //	Java writes the organization of the invoice on this instance; AD_Org_ID has no setter on the
                //	generated base, so the column is written directly (set_ValueNoCheck semantics).
                Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, m_invoice.AD_Org_ID);
            }
        }

        return true;
    }
}
