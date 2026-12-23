using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Ship Confirmation Line Model.
/// Line-for-line port of <c>org.compiere.model.MInOutLineConfirm</c> (199 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c>; <c>setProcessed(false)</c> →
/// <c>Processed = "N"</c> (flag columns are <c>"Y"</c>/<c>"N"</c> strings).</para>
/// <para>Generated-base surrogates: <see cref="X_M_InOutLineConfirm"/> exposes <c>M_InOutConfirm_ID</c>,
/// <c>M_InOutLine_ID</c> and <c>TargetQty</c> as getter-only properties, so the Java generated setters are written
/// through the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.</para>
/// <para>Parent class: the Java class extends the generated <c>X_M_InOutLineConfirm</c>; the C# generated base
/// <see cref="X_M_InOutLineConfirm"/> is the same table, so the inheritance is identical. The sibling
/// <see cref="MInOutConfirm"/> port currently reproduces the members of this class inline (see its remarks,
/// "Absent class — MInOutLineConfirm"); it can now be rebased onto this class
/// (<see cref="MInOutConfirm.GetLines"/> → <see cref="MInOutLineConfirm"/>[], its private
/// <c>CreateConfirmLine</c>/<c>GetConfirmLine</c>/<c>IsFullyConfirmed</c>/<c>RecalculateDifference</c>/<c>ProcessLine</c>
/// helpers → the members here). The persisted columns do not change.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and the inherited <c>log</c> field
/// (replaced by the private <see cref="Log"/> logger, as in the other model ports).</para>
/// </remarks>
public class MInOutLineConfirm : X_M_InOutLineConfirm
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInOutLineConfirm));

    /// <summary>Ship Line.</summary>
    private MInOutLine? m_line;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_InOutLineConfirm_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MInOutLineConfirm(IDictionary<string, object?> ctx, int M_InOutLineConfirm_ID, string? trxName)
        : base(ctx, M_InOutLineConfirm_ID, trxName)
    {
        if (M_InOutLineConfirm_ID == 0)
        {
            //	setM_InOutConfirm_ID (0);
            //	setM_InOutLine_ID (0);
            //	setTargetQty (Env.ZERO);
            //	setConfirmedQty (Env.ZERO);
            DifferenceQty = 0m;
            ScrappedQty = 0m;
            Processed = "N"; //	setProcessed (false)
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MInOutLineConfirm(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="header">parent.</param>
    public MInOutLineConfirm(MInOutConfirm header)
        : this(header.GetCtx(), 0, header.Get_TrxName())
    {
        SetClientOrg(header);
        Set_ValueOfColumn(COLUMNNAME_M_InOutConfirm_ID, header.M_InOutConfirm_ID); //	setM_InOutConfirm_ID
    }

    /// <summary>Set Shipment Line.</summary>
    /// <param name="line">shipment line.</param>
    public void SetInOutLine(MInOutLine line)
    {
        Set_ValueOfColumn(COLUMNNAME_M_InOutLine_ID, line.GetM_InOutLine_ID()); //	setM_InOutLine_ID
        Set_ValueOfColumn(COLUMNNAME_TargetQty, line.GetMovementQty()); //	setTargetQty - Confirmations in Storage UOM
        ConfirmedQty = TargetQty; //	setConfirmedQty (getTargetQty()) - suggestion
        m_line = line;
    }

    /// <summary>Get Shipment Line.</summary>
    /// <returns>line.</returns>
    public MInOutLine GetLine()
    {
        m_line ??= new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());
        return m_line;
    }

    /// <summary>
    /// Process Confirmation Line.
    /// - Update InOut Line.
    /// </summary>
    /// <param name="isSOTrx">sales order.</param>
    /// <param name="confirmType">type.</param>
    /// <returns>success.</returns>
    public bool ProcessLine(bool isSOTrx, string? confirmType)
    {
        var line = GetLine();

        //	Customer
        if (MInOutConfirm.CONFIRMTYPE_CustomerConfirmation == confirmType)
        {
            line.ConfirmedQty = ConfirmedQty;
        }

        //	Drop Ship
        else if (MInOutConfirm.CONFIRMTYPE_DropShipConfirm == confirmType)
        {
        }

        //	Pick or QA
        else if (MInOutConfirm.CONFIRMTYPE_PickQAConfirm == confirmType)
        {
            line.TargetQty = TargetQty;
            line.SetMovementQty(ConfirmedQty); //	setMovementQty - Entered NOT changed
            line.PickedQty = ConfirmedQty;
            //
            line.ScrappedQty = ScrappedQty;
        }

        //	Ship or Receipt
        else if (MInOutConfirm.CONFIRMTYPE_ShipReceiptConfirm == confirmType)
        {
            line.TargetQty = TargetQty;
            var qty = ConfirmedQty ?? 0m;
            if (!isSOTrx) //	In PO, we have the responsibility for scapped
            {
                qty += ScrappedQty ?? 0m;
            }

            line.SetMovementQty(qty); //	Entered NOT changed
            //
            line.ScrappedQty = ScrappedQty;
        }
        //	Vendor
        else if (MInOutConfirm.CONFIRMTYPE_VendorConfirmation == confirmType)
        {
            line.ConfirmedQty = ConfirmedQty;
        }

        return line.Save(Get_TrxName());
    }

    /// <summary>Is Fully Confirmed.</summary>
    /// <returns><see langword="true"/> if Target = Confirmed qty.</returns>
    public bool IsFullyConfirmed()
        => (TargetQty ?? 0m).CompareTo(ConfirmedQty ?? 0m) == 0; //	isFullyConfirmed

    /// <summary>Before Delete - do not delete.</summary>
    /// <returns><see langword="false"/>.</returns>
    protected override bool BeforeDelete()
    {
        Log.SaveError("Error", Msg.GetMsg(GetCtx(), "CannotDelete"));
        return false;
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">new.</param>
    /// <returns><see langword="true"/>.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Calculate Difference = Target - Confirmed - Scrapped
        var difference = TargetQty ?? 0m;
        difference -= ConfirmedQty ?? 0m;
        difference -= ScrappedQty ?? 0m;
        DifferenceQty = difference;
        //
        return true;
    }
}
