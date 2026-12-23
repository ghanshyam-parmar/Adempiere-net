using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Payment Batch Model.
/// Line-for-line port of <c>org.compiere.model.MPaymentBatch</c> (100 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Properties</c> ->
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>; <c>getCtx()</c>/<c>get_TrxName()</c> ->
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>Msg.parseTranslation</c> ->
/// <see cref="Msg.ParseTranslation"/>; <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Y/N flags</b>: <c>setProcessed(false)</c>/<c>setProcessing(false)</c> are the generated
/// <c>"Y"</c>/<c>"N"</c> string properties (house rule), i.e. <c>Processed = "N"</c> and <c>Processing = "N"</c>.</para>
/// <para><b>Moved model</b>: <c>org.compiere.model.MPaySelection</c> is ported in namespace
/// <see cref="Compiere.Model.Documents"/>, hence the <c>using</c> above; its Java accessors
/// <c>getDocumentNo()</c>/<c>get_TrxName()</c> are <see cref="MPaySelection.GetDocumentNo"/> and
/// <see cref="PO.Get_TrxName"/>.</para>
/// </remarks>
public class MPaymentBatch : X_C_PaymentBatch
{
    /// <summary>Get Payment Batch for PaySelection.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_PaySelection_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>payment batch.</returns>
    public static MPaymentBatch GetForPaySelection(IDictionary<string, object?> ctx, int C_PaySelection_ID,
        string? trxName)
    {
        var ps = new MPaySelection(ctx, C_PaySelection_ID, trxName);
        return new MPaymentBatch(ps);
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_PaymentBatch_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MPaymentBatch(IDictionary<string, object?> ctx, int C_PaymentBatch_ID, string? trxName)
        : base(ctx, C_PaymentBatch_ID, trxName)
    {
        if (C_PaymentBatch_ID == 0)
        {
            //	setName (null);
            Processed = "N"; //	setProcessed (false)
            Processing = "N"; //	setProcessing (false)
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MPaymentBatch(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>New Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="name">name.</param>
    /// <param name="trxName">transaction.</param>
    public MPaymentBatch(IDictionary<string, object?> ctx, string? name, string? trxName)
        : this(ctx, 0, trxName)
    {
        Name = name; //	setName (Name)
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="ps">pay selection.</param>
    public MPaymentBatch(MPaySelection ps)
        : this(ps.GetCtx(), 0, ps.Get_TrxName())
    {
        SetClientOrg(ps);
        //	FR [ 297 ]
        Name = Msg.ParseTranslation(GetCtx(),
            "@CreateFrom@ @C_PaySelection_ID@ " + ps.GetDocumentNo());
    }
}
