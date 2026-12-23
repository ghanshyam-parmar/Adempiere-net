using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Shipment Material Allocation.
/// Line-for-line port of <c>org.compiere.model.MInOutLineMA</c> (154 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions: <c>Properties</c> → <c>IDictionary&lt;string, object?&gt;</c>;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>DB.prepareStatement</c> → the parameterized
/// <c>DB.ExecuteUpdate</c> overload. Java's commented-out logger is not ported (there is no logging left in the Java
/// class either).</para>
/// <para>Substitutions for absent classes: <c>MProduct</c> is loaded through <c>MInOutLine.GetProduct()</c> and the
/// Java X getters <c>getM_InOutLine()</c>/<c>getM_Product()</c> are replaced by generic loads of
/// <see cref="X_M_InOutLine"/> and the ported <c>MProduct</c>; <c>MAttributeSet.validateAttributeSetInstanceMandatory</c>
/// exists and is used unchanged. Java writes the two key columns through the generated
/// <c>setM_InOutLine_ID</c>/<c>setM_AttributeSetInstance_ID</c> setters; in the ported <c>X_M_InOutLineMA</c> both
/// properties are getter-only, so the writes go through the public <c>PO.Set_ValueOfColumn</c>.</para>
/// <para>Known infrastructure gap (not introduced here): <c>M_InOutLineMA</c> is a composite-key table
/// (<c>M_InOutLine_ID</c> + <c>M_AttributeSetInstance_ID</c>). The ported <c>PO</c> supports only the single-key
/// insert path (its <c>SetKeyInfo</c> does not derive the key array from a composite key and <c>SaveNew</c> tries to
/// assign a generated id), so saving a new allocation row is expected to fail at the <c>PO</c> layer; the model logic
/// (queries, deletes, validation and representation) is ported as in Java.</para>
/// </remarks>
public class MInOutLineMA : X_M_InOutLineMA
{
    /// <summary>Get Material Allocations for Line.</summary>
    public static List<MInOutLineMA> Get(IDictionary<string, object?> ctx, int M_InOutLine_ID, string? trxName)
    {
        return new Query(ctx, Table_Name, COLUMNNAME_M_InOutLine_ID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(M_InOutLine_ID)
            .List<MInOutLineMA>();
    }

    /// <summary>Delete all Material Allocation for InOut.</summary>
    /// <returns>Number of rows deleted or -1 for error.</returns>
    public static int DeleteInOutMA(int M_InOut_ID, string? trxName)
    {
        var sql = "DELETE FROM M_InOutLineMA ma WHERE EXISTS "
                  + "(SELECT * FROM M_InOutLine l WHERE l.M_InOutLine_ID=ma.M_InOutLine_ID"
                  + " AND M_InOut_ID=" + M_InOut_ID + ")";
        return DB.ExecuteUpdate(sql, parameters: null, trxName);
    }

    /// <summary>Delete all Material Allocation for InOutLine.</summary>
    /// <returns>Number of rows deleted or -1 for error.</returns>
    public static int DeleteInOutLineMA(int M_InOutLine_ID, string? trxName)
    {
        const string Sql = "DELETE FROM M_InOutLineMA ma WHERE ma.M_InOutLine_ID=?";
        return DB.ExecuteUpdate(Sql, new object?[] { M_InOutLine_ID }, trxName);
    }

    /// <summary>Standard Constructor.</summary>
    public MInOutLineMA(IDictionary<string, object?> ctx, int M_InOutLineMA_ID, string? trxName)
        : base(ctx, M_InOutLineMA_ID, trxName)
    {
        if (M_InOutLineMA_ID != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Load Constructor.</summary>
    public MInOutLineMA(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    public MInOutLineMA(MInOutLine parent, int M_AttributeSetInstance_ID, decimal? MovementQty)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueOfColumn(COLUMNNAME_M_InOutLine_ID, parent.M_InOutLine_ID);
        //
        Set_ValueOfColumn(COLUMNNAME_M_AttributeSetInstance_ID, M_AttributeSetInstance_ID);
        this.MovementQty = MovementQty;
    }

    /// <summary>Before Save.</summary>
    protected override bool BeforeSave(bool newRecord)
    {
        var inOutLine = new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());
        var product = inOutLine.GetProduct();
        // Java's getM_Product() is a generic MTable load; GetProduct() loads the same M_Product row.
        MAttributeSet.ValidateAttributeSetInstanceMandatory(product!, MInOutLine.Table_ID, inOutLine.IsSOTrx(),
            M_AttributeSetInstance_ID);
        return true;
    }

    /// <summary>String Representation.</summary>
    public override string ToString()
        => "MInOutLineMA[" + "M_InOutLine_ID=" + M_InOutLine_ID
           + ",M_AttributeSetInstance_ID=" + M_AttributeSetInstance_ID
           + ", Qty=" + MovementQty
           + "]";
}
