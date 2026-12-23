using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// BOM product line (component of a bill of materials).
/// Port of <c>org.compiere.model.MBOMProduct</c>.
/// </summary>
public class MBOMProduct : X_M_BOMProduct
{
    /// <summary>Product type: standard product.</summary>
    public const string BOMPRODUCTTYPE_StandardProduct = "S";

    /// <summary>Product type: outside processing.</summary>
    public const string BOMPRODUCTTYPE_OutsideProcessing = "X";

    /// <summary>Product type: alternative.</summary>
    public const string BOMPRODUCTTYPE_Alternative = "A";

    /// <summary>Product type: alternative default.</summary>
    public const string BOMPRODUCTTYPE_AlternativeDefault = "D";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MBOMProduct));

    private MBOM? m_bom;

    /// <summary>The products of a BOM, ordered by sequence.</summary>
    public static MBOMProduct[] GetOfBOM(MBOM bom)
    {
        const string WhereClause = "M_BOM_ID=?";
        return [.. new Query(bom.GetCtx(), I_M_BOMProduct.Table_Name, WhereClause, bom.Get_TrxName())
            .SetParameters(bom.Get_ValueAsInt(bom.GetColumnIndex("M_BOM_ID")))
            .SetOrderBy("SeqNo")
            .List<MBOMProduct>()];
    }

    /// <summary>Loads a BOM product by ID.</summary>
    public MBOMProduct(IDictionary<string, object?> ctx, int mBomProductId, string? trxName = null)
        : base(ctx, mBomProductId, trxName)
    {
        if (mBomProductId == 0)
        {
            Set_ValueNoCheck("BOMProductType", BOMPRODUCTTYPE_StandardProduct); // S
            BOMQty = 1m;
            IsPhantom = "N";
            LeadTimeOffset = 0;
        }
    }

    /// <summary>Creates a BOM product for a BOM.</summary>
    public MBOMProduct(MBOM bom)
        : this(bom.GetCtx(), 0, bom.Get_TrxName())
    {
        m_bom = bom;
    }

    /// <summary>Creates a BOM product from the current reader row.</summary>
    public MBOMProduct(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    private MBOM? GetBOM()
    {
        var bomId = Get_ValueAsInt(GetColumnIndex("M_BOM_ID"));
        if (m_bom is null && bomId != 0)
        {
            m_bom = MBOM.Get(GetCtx(), bomId);
        }

        return m_bom;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Product.
        if (BOMProductType == BOMPRODUCTTYPE_OutsideProcessing)
        {
            if (Get_ValueAsInt(GetColumnIndex("M_ProductBOM_ID")) != 0)
            {
                Set_ValueNoCheck("M_ProductBOM_ID", 0);
            }
        }
        else if (Get_ValueAsInt(GetColumnIndex("M_ProductBOM_ID")) == 0)
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@NotFound@ @M_ProductBOM_ID@"));
            return false;
        }

        // Operation.
        if (Get_ValueAsInt(GetColumnIndex("M_ProductOperation_ID")) == 0)
        {
            if (Get_ValueAsInt(GetColumnIndex("SeqNo")) != 0)
            {
                Set_ValueNoCheck("SeqNo", 0);
            }
        }
        else if (Get_ValueAsInt(GetColumnIndex("SeqNo")) == 0)
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@NotFound@ @SeqNo@"));
            return false;
        }

        // Product attribute instance.
        if (Get_ValueAsInt(GetColumnIndex("M_AttributeSetInstance_ID")) != 0)
        {
            GetBOM();
            if (m_bom is null || m_bom.BOMType != MBOM.BOMTYPE_Make_To_Order)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(),
                    "Reset @M_AttributeSetInstance_ID@: Not Make-to-Order"));
                Set_ValueNoCheck("M_AttributeSetInstance_ID", 0);
                return false;
            }
        }

        // Alternate.
        if (BOMProductType is BOMPRODUCTTYPE_Alternative or BOMPRODUCTTYPE_AlternativeDefault
            && Get_ValueAsInt(GetColumnIndex("M_BOMAlternative_ID")) == 0)
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@NotFound@ @M_BOMAlternative_ID@"));
            return false;
        }

        // Operation.
        if (Get_ValueAsInt(GetColumnIndex("M_ProductOperation_ID")) != 0)
        {
            if (Get_ValueAsInt(GetColumnIndex("SeqNo")) == 0)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@NotFound@ @SeqNo@"));
                return false;
            }
        }
        else
        {
            if (Get_ValueAsInt(GetColumnIndex("SeqNo")) != 0)
            {
                Set_ValueNoCheck("SeqNo", 0);
            }

            if (Get_ValueAsInt(GetColumnIndex("LeadTimeOffset")) != 0)
            {
                Set_ValueNoCheck("LeadTimeOffset", 0);
            }
        }

        // Set line number.
        if (Get_ValueAsInt(GetColumnIndex("Line")) == 0)
        {
            const string Sql = "SELECT COALESCE(MAX(Line),0)+10 FROM M_BOMProduct WHERE M_BOM_ID=?";
            var line = DB.GetSQLValue(Get_TrxName(), Sql,
                Get_ValueAsInt(GetColumnIndex("M_BOM_ID")));
            Set_ValueNoCheck("Line", line);
        }

        return true;
    }
}
