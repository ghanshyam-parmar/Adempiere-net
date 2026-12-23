using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Package Line Model.
/// Line-for-line port of <c>org.compiere.model.MPackageLine</c> (187 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>java.math.BigDecimal</c> →
/// <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c>; <c>java.util.concurrent.atomic.AtomicReference&lt;BigDecimal&gt;</c>
/// → plain <see cref="decimal"/> accumulators; <c>java.util.List.forEach</c> → <c>foreach</c>;
/// <c>BigDecimal.max</c> → <see cref="Math.Max(decimal, decimal)"/>; flags are <c>"Y"</c>/<c>"N"</c> strings.</para>
/// <para>Generated-base surrogates: <see cref="X_M_PackageLine"/> exposes <c>M_InOutLine_ID</c>,
/// <c>M_MovementLine_ID</c> and <c>M_Package_ID</c> as getter-only properties, so Java's generated setters are written
/// through the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/>. The generated <c>Qty</c>, <c>Weight</c>,
/// <c>Volume</c>, <c>Width</c>, <c>Height</c>, <c>Depth</c> and <c>Processed</c> properties are settable.</para>
/// <para>Parent: <see cref="MPackage"/> is ported in Stage6 and its <c>GetLines(bool)</c> returns the generated
/// <see cref="X_M_PackageLine"/> rows (the intermediate <c>List&lt;MPackageLine&gt;</c> the absent model forced);
/// <see cref="UpdateHeader"/> sums their <c>Weight</c>/<c>Volume</c> and takes the maximum
/// <c>Width</c>/<c>Height</c>/<c>Depth</c>, exactly as Java. Java's
/// <c>getParent().isProcessed()</c> (generated boolean) is <c>Processed == "Y"</c>. Once this class is integrated,
/// <see cref="MPackage.GetLines"/> can return <see cref="MPackageLine"/> rows and the documented
/// "MPackageLine.afterSave is not ported" gap in <see cref="MPackage"/> disappears; the persisted columns do not
/// change.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the <c>DB.executeUpdateEx</c> block is
/// commented out in Java and stays a comment here; the inherited <c>log</c> field is replaced by the private
/// <see cref="Log"/> logger.</para>
/// </remarks>
public class MPackageLine : X_M_PackageLine
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPackageLine));

    /// <summary>Parent.</summary>
    private MPackage? parent;

    /// <summary>Get Parent.</summary>
    /// <returns>parent.</returns>
    public MPackage GetParent()
    {
        parent ??= new MPackage(GetCtx(), M_Package_ID, Get_TrxName());
        return parent;
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_PackageLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MPackageLine(IDictionary<string, object?> ctx, int M_PackageLine_ID, string? trxName)
        : base(ctx, M_PackageLine_ID, trxName)
    {
        if (M_PackageLine_ID == 0)
        {
            //	setM_Package_ID (0);
            //	setM_InOutLine_ID (0);
            Qty = 0m; //	setQty (Env.ZERO)
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MPackageLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">header.</param>
    public MPackageLine(MPackage parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueOfColumn(COLUMNNAME_M_Package_ID, parent.GetM_Package_ID()); //	setM_Package_ID
    }

    /// <summary>Set Shipment Line.</summary>
    /// <param name="shipmentLine">line.</param>
    public void SetInOutLine(MInOutLine shipmentLine)
    {
        Set_ValueOfColumn(COLUMNNAME_M_InOutLine_ID, shipmentLine.GetM_InOutLine_ID()); //	setM_InOutLine_ID
        Qty = shipmentLine.GetMovementQty(); //	setQty (getMovementQty())
    }

    /// <summary>Set Movement Line.</summary>
    /// <param name="movementLine">line.</param>
    public void SetMovementLine(MMovementLine movementLine)
    {
        Set_ValueOfColumn(COLUMNNAME_M_MovementLine_ID, movementLine.M_MovementLine_ID); //	setM_MovementLine_ID
        Qty = movementLine.MovementQty; //	setQty (getMovementQty())
    }

    /// <summary>After Save.</summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        if (newRecord
            || Is_ValueChanged(COLUMNNAME_Width)
            || Is_ValueChanged(COLUMNNAME_Height)
            || Is_ValueChanged(COLUMNNAME_Depth)
            || Is_ValueChanged(COLUMNNAME_Weight)
            || Is_ValueChanged(COLUMNNAME_Volume))
        {
            return UpdateHeader();
        }

        return success;
    }

    /// <summary>After Delete.</summary>
    /// <param name="success">success.</param>
    /// <returns>deleted.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateHeader();
    }

    /// <summary>Update Tax &amp; Header.</summary>
    /// <returns><see langword="true"/> if header updated.</returns>
    private bool UpdateHeader()
    {
        //	Recalculate Tax for this Tax
        var package = GetParent();
        if (package.Processed == "Y") //	isProcessed()
        {
            return false;
        }

        //	Update header values
        var weight = 0m;
        var volume = 0m;
        var width = 0m;
        var heigh = 0m;
        var depth = 0m;
        //
        foreach (var packageLine in package.GetLines(true))
        {
            weight += packageLine.Weight ?? 0m;
            volume += packageLine.Volume ?? 0m;
            //	Package
            width = Math.Max(width, packageLine.Width ?? 0m);
            heigh = Math.Max(heigh, packageLine.Height ?? 0m);
            depth = Math.Max(depth, packageLine.Depth ?? 0m);
        }

        package.Weight = weight;
        package.Volume = volume;
        package.Width = width;
        package.Height = heigh;
        package.Depth = depth;
        package.SaveEx();
        //	Update Head without
//		int updated = DB.executeUpdateEx("UPDATE " + I_M_Package.Table_Name 
//				+ " SET " 
//				+ I_M_Package.COLUMNNAME_Weight + " = ?, "
//				+ I_M_Package.COLUMNNAME_Volume + " = ?, "
//				+ I_M_Package.COLUMNNAME_Width + " = ?, "
//				+ I_M_Package.COLUMNNAME_Height + " = ?, "
//				+ I_M_Package.COLUMNNAME_Depth + " = ? ",
//				new Object[]{weight.get(), volume.get(), width.get(), heigh.get(), depth.get()}, get_TrxName());
        parent = null;
        Log.Fine("Header updated");
        return true;
    }
}
