using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Package from Shipment for Shipper.
/// Port of <c>org.compiere.process.PackageCreate</c> (55 Java lines) together with the parameter handling of its
/// generated parent <c>org.compiere.process.PackageCreateAbstract</c> (82 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>PackageCreateAbstract</c>. That parent has no separate port, so its two
/// parameter-name constants (<c>M_INOUT_ID</c>, <c>M_SHIPPER_ID</c>), its two parameter-value fields and its
/// <c>prepare()</c> body are folded into this class, and the concrete Java class's extra <c>prepare()</c> override is
/// not reproduced (it did not exist: the concrete class only supplies <c>doIt()</c>). The parent's unused
/// <c>getInOutId()</c>/<c>getShipperId()</c> accessors and process-id/value/name accessors are omitted because nothing
/// calls them (no unused members).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/>/<see cref="SvrProcess.Get_TrxName"/>;
/// <c>log.info</c> → <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>getInOutId()</c>/<c>getShipperId()</c> → the folded <c>inOutId</c>/<c>shipperId</c> fields; the Java
/// generated getters/setters are inlined (the port keeps the parameter values as fields read by <c>DoIt</c>).</item>
/// <item><c>new MInOut(ctx, id, trxName)</c>/<c>new MShipper(ctx, id, trxName)</c> and <c>get_ID()</c> are kept;
/// <c>get_ID()</c> → <see cref="PO.GetID"/> (the port's generated rows cannot be re-loaded with the Java
/// semantics of <c>get_ID()</c>, the id is read from the key column).</item>
/// <item><c>shipment.getMovementDate()</c> → the generated <see cref="X_M_InOut.MovementDate"/> property;
/// <c>MPackage.create(shipment, shipper, date)</c> → <see cref="MPackage.Create(MInOut, MShipper, DateTime?)"/>;
/// <c>pack.processIt(MPackage.ACTION_Complete)</c> → <see cref="MPackage.ProcessIt(string)"/> with
/// <see cref="DocAction.ACTION_Complete"/> (the generated <c>ACTION_Complete</c> constant has the same value,
/// "CO"); <c>pack.getProcessMsg()</c> → <see cref="MPackage.GetProcessMsg"/>; <c>pack.saveEx()</c> →
/// <see cref="PO.SaveEx()"/>; <c>pack.getDocumentNo()</c> → <see cref="MPackage.GetDocumentNo"/>.</item>
/// <item><c>IllegalArgumentException</c> is thrown by Java for the two "not found" checks; the project convention is
/// <see cref="AdempiereException"/> with the same message (see the sibling ports). <c>AdempiereException</c> and the
/// Java <c>doIt() throws Exception</c> declaration need no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: the folded parent's unused getters/setters and process identity accessors, and Java
/// serialization identifiers.</para>
/// </remarks>
public class PackageCreate : SvrProcess
{
    /// <summary>Parameter Name for Shipment/Receipt.</summary>
    private const string M_INOUT_ID = "M_InOut_ID";

    /// <summary>Parameter Name for Shipper.</summary>
    private const string M_SHIPPER_ID = "M_Shipper_ID";

    /// <summary>Parameter Value for Shipment/Receipt.</summary>
    private int inOutId;

    /// <summary>Parameter Value for Shipper.</summary>
    private int shipperId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// The body of <c>PackageCreateAbstract.prepare()</c> (folding of the un-ported generated parent).
    /// </summary>
    protected override void Prepare()
    {
        inOutId = GetParameterAsInt(M_INOUT_ID);
        shipperId = GetParameterAsInt(M_SHIPPER_ID);
    }

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message (the created package's document number).</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - M_InOut_ID=" + inOutId + ", M_Shipper_ID=" + shipperId);
        var shipment = new MInOut(GetCtx(), inOutId, Get_TrxName());
        if (shipment.GetID() != inOutId)
            throw new AdempiereException("@M_InOut_ID@ @NotFound@");
        var shipper = new MShipper(GetCtx(), shipperId, Get_TrxName());
        if (shipper.GetID() != shipperId)
            throw new AdempiereException("@M_Shipper_ID@ @NotFound@");
        //
        var pack = MPackage.Create(shipment, shipper, shipment.MovementDate);
        if (!pack.ProcessIt(DocAction.ACTION_Complete))
        {
            throw new AdempiereException(pack.GetProcessMsg());
        }
        //	Save
        pack.SaveEx();
        return pack.GetDocumentNo();
    }   //	doIt
}   //	PackageCreate
