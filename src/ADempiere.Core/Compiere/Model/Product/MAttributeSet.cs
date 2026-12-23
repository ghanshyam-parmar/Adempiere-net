using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Attribute set (which attributes apply, lot/serial/guarantee settings, exclusions).
/// Port of <c>org.compiere.model.MAttributeSet</c>.
/// </summary>
/// <remarks>
/// The <c>MANDATORYTYPE_*</c> reference-list constants are declared here with the Java values.
/// </remarks>
public class MAttributeSet : X_M_AttributeSet
{
    /// <summary>Mandatory type: not mandatory.</summary>
    public const string MANDATORYTYPE_NotMandatory = "N";

    /// <summary>Mandatory type: always mandatory.</summary>
    public const string MANDATORYTYPE_AlwaysMandatory = "Y";

    /// <summary>Mandatory type: when shipping.</summary>
    public const string MANDATORYTYPE_WhenShipping = "S";

    private static readonly CCache<int, MAttributeSet> s_cache = new("M_AttributeSet", 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAttributeSet));

    private MAttribute[]? m_instanceAttributes;
    private MAttribute[]? m_productAttributes;
    private X_M_AttributeSetExclude[]? m_excludes;
    private X_M_LotCtlExclude[]? m_excludeLots;
    private X_M_SerNoCtlExclude[]? m_excludeSerNos;

    /// <summary>Validates that the attribute-set instance is present when required.</summary>
    public static void ValidateAttributeSetInstanceMandatory(MProduct product, int tableId, bool isSoTrx,
        int attributeSetInstanceId)
    {
        // If costing level is batch/lot the ASI is always mandatory - check all client accounting schemas.
        foreach (var as_ in MAcctSchema.GetClientAcctSchema(product.GetCtx(), product.AD_Client_ID,
                     product.Get_TrxName()))
        {
            var costingLevel = product.GetCostingLevel(as_);
            if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel) && attributeSetInstanceId == 0)
            {
                throw new AdempiereException("@LinesWithoutProductAttribute@ " + product.Name);
            }
        }

        // Check attribute-set settings.
        var attributeSet = Get(product.GetCtx(),
            product.Get_ValueAsInt(product.GetColumnIndex("M_AttributeSet_ID")));
        if (attributeSet is null || attributeSet.IsInstanceAttribute != "Y")
        {
            return;
        }

        var isExcludeEntry = attributeSet.ExcludeEntry(tableId, isSoTrx);
        if (!isExcludeEntry && attributeSet.IsMandatoryAlways() && attributeSetInstanceId == 0)
        {
            throw new AdempiereException("@LinesWithoutProductAttribute@ " + product.Name);
        }

        if (!isExcludeEntry && attributeSet.IsMandatory() && attributeSetInstanceId == 0)
        {
            throw new AdempiereException("@LinesWithoutProductAttribute@ " + product.Name);
        }

        if (!isExcludeEntry && attributeSet.IsMandatoryShipping() && attributeSetInstanceId == 0 && isSoTrx)
        {
            throw new AdempiereException("@LinesWithoutProductAttribute@ " + product.Name);
        }
    }

    /// <summary>The cached attribute set, or <see langword="null"/>.</summary>
    public static MAttributeSet? Get(IDictionary<string, object?> ctx, int mAttributeSetId)
        => Get(ctx, mAttributeSetId, null);

    /// <summary>The cached attribute set, or <see langword="null"/>.</summary>
    public static MAttributeSet? Get(IDictionary<string, object?> ctx, int mAttributeSetId, string? trxName)
    {
        var cached = s_cache.Get(mAttributeSetId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MAttributeSet(ctx, mAttributeSetId, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(mAttributeSetId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads an attribute set by ID.</summary>
    public MAttributeSet(IDictionary<string, object?> ctx, int mAttributeSetId, string? trxName = null)
        : base(ctx, mAttributeSetId, trxName)
    {
        if (mAttributeSetId == 0)
        {
            IsGuaranteeDate = "N";
            IsGuaranteeDateMandatory = "N";
            IsLot = "N";
            IsLotMandatory = "N";
            IsSerNo = "N";
            IsSerNoMandatory = "N";
            IsInstanceAttribute = "N";
            MandatoryType = MANDATORYTYPE_NotMandatory;
        }
    }

    /// <summary>Creates an attribute set from the current reader row.</summary>
    public MAttributeSet(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The attributes of the set (instance or product attributes), ordered by sequence.</summary>
    public MAttribute[] GetMAttributes(bool instanceAttributes)
    {
        if (instanceAttributes && m_instanceAttributes is null
            || !instanceAttributes && m_productAttributes is null)
        {
            const string Sql = "SELECT mau.M_Attribute_ID "
                               + "FROM M_AttributeUse mau"
                               + " INNER JOIN M_Attribute ma ON (mau.M_Attribute_ID=ma.M_Attribute_ID) "
                               + "WHERE mau.IsActive='Y' AND ma.IsActive='Y'"
                               + " AND mau.M_AttributeSet_ID=? AND ma.IsInstanceAttribute=?" // #1,2
                               + "ORDER BY mau.SeqNo";
            var list = new List<MAttribute>();
            try
            {
                using var statement = DB.PrepareStatement(Sql,
                    [Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID")), instanceAttributes ? "Y" : "N"],
                    Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new MAttribute(GetCtx(), reader.GetInt32(0), Get_TrxName()));
                }
            }
            catch (Exception ex)
            {
                throw new DBException(ex, Sql);
            }

            // Differentiate attributes.
            if (instanceAttributes)
            {
                m_instanceAttributes = [.. list];
            }
            else
            {
                m_productAttributes = [.. list];
            }
        }

        //
        if (instanceAttributes)
        {
            if ((IsInstanceAttribute == "Y") != m_instanceAttributes!.Length > 0)
            {
                IsInstanceAttribute = m_instanceAttributes!.Length > 0 ? "Y" : "N";
            }
        }

        // Return.
        return instanceAttributes ? m_instanceAttributes! : m_productAttributes!;
    }

    /// <summary>Whether any attribute is mandatory.</summary>
    public bool IsMandatory()
        => !MANDATORYTYPE_NotMandatory.Equals(MandatoryType)
           || IsLotMandatory == "Y"
           || IsSerNoMandatory == "Y"
           || IsGuaranteeDateMandatory == "Y";

    /// <summary>Whether the attribute set is always mandatory.</summary>
    public bool IsMandatoryAlways() => MANDATORYTYPE_AlwaysMandatory.Equals(MandatoryType);

    /// <summary>Whether the attribute set is mandatory when shipping.</summary>
    public bool IsMandatoryShipping() => MANDATORYTYPE_WhenShipping.Equals(MandatoryType);

    /// <summary>Whether the table is excluded from the attribute set.</summary>
    public bool ExcludeEntry(int tableId, bool isSoTrx)
    {
        var whereClause = X_M_AttributeSetExclude.COLUMNNAME_M_AttributeSet_ID + "=? AND "
                          + X_M_AttributeSetExclude.COLUMNNAME_AD_Table_ID + "=? AND "
                          + X_M_AttributeSetExclude.COLUMNNAME_IsSOTrx + "=?";
        return new Query(GetCtx(), X_M_AttributeSetExclude.Table_Name, whereClause, null)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID")), tableId, isSoTrx ? "Y" : "N")
            .SetOnlyActiveRecords(true)
            .Match();
    }

    /// <summary>Whether the column's table is excluded from the attribute set.</summary>
    public bool ExcludeEntryByColumn(int adColumnId, bool isSoTrx)
    {
        if (m_excludes is null)
        {
            var whereClause = X_M_AttributeSetExclude.COLUMNNAME_M_AttributeSet_ID + "=?";
            var list = new Query(GetCtx(), X_M_AttributeSetExclude.Table_Name, whereClause, null)
                .SetParameters(GetID())
                .SetOnlyActiveRecords(true)
                .List<X_M_AttributeSetExclude>();
            m_excludes = [.. list];
        }

        // Find it.
        if (m_excludes.Length > 0)
        {
            var column = MColumn.Get(GetCtx(), adColumnId);
            foreach (var exclude in m_excludes)
            {
                if (exclude.Get_ValueAsInt(exclude.GetColumnIndex("AD_Table_ID"))
                    == column.Get_ValueAsInt(column.GetColumnIndex("AD_Table_ID"))
                    && (exclude.IsSOTrx == "Y") == isSoTrx)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether lots are excluded for the column's table.</summary>
    public bool IsExcludeLot(int adColumnId, bool isSoTrx)
    {
        if (Get_ValueAsInt(GetColumnIndex("M_LotCtl_ID")) == 0)
        {
            return true;
        }

        if (m_excludeLots is null)
        {
            var whereClause = X_M_LotCtlExclude.COLUMNNAME_M_LotCtl_ID + "=?";
            var list = new Query(GetCtx(), X_M_LotCtlExclude.Table_Name, whereClause, null)
                .SetParameters(Get_ValueAsInt(GetColumnIndex("M_LotCtl_ID")))
                .SetOnlyActiveRecords(true)
                .List<X_M_LotCtlExclude>();
            m_excludeLots = [.. list];
        }

        // Find it.
        if (m_excludeLots.Length > 0)
        {
            var column = MColumn.Get(GetCtx(), adColumnId);
            foreach (var exclude in m_excludeLots)
            {
                if (exclude.Get_ValueAsInt(exclude.GetColumnIndex("AD_Table_ID"))
                    == column.Get_ValueAsInt(column.GetColumnIndex("AD_Table_ID"))
                    && (exclude.IsSOTrx == "Y") == isSoTrx)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether serial numbers are excluded for the column's table.</summary>
    public bool IsExcludeSerNo(int adColumnId, bool isSoTrx)
    {
        if (Get_ValueAsInt(GetColumnIndex("M_SerNoCtl_ID")) == 0)
        {
            return true;
        }

        if (m_excludeSerNos is null)
        {
            var whereClause = X_M_SerNoCtlExclude.COLUMNNAME_M_SerNoCtl_ID + "=?";
            var list = new Query(GetCtx(), X_M_SerNoCtlExclude.Table_Name, whereClause, null)
                .SetParameters(Get_ValueAsInt(GetColumnIndex("M_SerNoCtl_ID")))
                .SetOnlyActiveRecords(true)
                .List<X_M_SerNoCtlExclude>();
            m_excludeSerNos = [.. list];
        }

        // Find it.
        if (m_excludeSerNos.Length > 0)
        {
            var column = MColumn.Get(GetCtx(), adColumnId);
            foreach (var exclude in m_excludeSerNos)
            {
                if (exclude.Get_ValueAsInt(exclude.GetColumnIndex("AD_Table_ID"))
                    == column.Get_ValueAsInt(column.GetColumnIndex("AD_Table_ID"))
                    && (exclude.IsSOTrx == "Y") == isSoTrx)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The start delimiter of a lot name.</summary>
    public string GetLotCharStart()
    {
        var s = LotCharSOverwrite;
        if (s is not null && s.Length == 1 && s != " ")
        {
            return s;
        }

        return "\u00ab";
    }

    /// <summary>The end delimiter of a lot name.</summary>
    public string GetLotCharEnd()
    {
        var s = LotCharEOverwrite;
        if (s is not null && s.Length == 1 && s != " ")
        {
            return s;
        }

        return "\u00bb";
    }

    /// <summary>The start delimiter of a serial number.</summary>
    public string GetSerNoCharStart()
    {
        var s = SerNoCharSOverwrite;
        if (s is not null && s.Length == 1 && s != " ")
        {
            return s;
        }

        return "#";
    }

    /// <summary>The end delimiter of a serial number.</summary>
    public string GetSerNoCharEnd()
    {
        var s = SerNoCharEOverwrite;
        if (s is not null && s.Length == 1 && s != " ")
        {
            return s;
        }

        return "";
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (IsInstanceAttribute != "Y"
            && (IsSerNo == "Y" || IsLot == "Y" || IsGuaranteeDate == "Y"))
        {
            IsInstanceAttribute = "Y";
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // Set instance attribute.
        if (IsInstanceAttribute != "Y")
        {
            var sql = "UPDATE M_AttributeSet mas"
                      + " SET IsInstanceAttribute='Y' "
                      + "WHERE M_AttributeSet_ID=" + Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID"))
                      + " AND IsInstanceAttribute='N'"
                      + " AND (IsSerNo='Y' OR IsLot='Y' OR IsGuaranteeDate='Y'"
                      + " OR EXISTS (SELECT * FROM M_AttributeUse mau"
                      + " INNER JOIN M_Attribute ma ON (mau.M_Attribute_ID=ma.M_Attribute_ID) "
                      + "WHERE mau.M_AttributeSet_ID=mas.M_AttributeSet_ID"
                      + " AND mau.IsActive='Y' AND ma.IsActive='Y'"
                      + " AND ma.IsInstanceAttribute='Y')"
                      + ")";
            var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            if (no != 0)
            {
                Log.Warning("Set Instance Attribute");
                IsInstanceAttribute = "Y";
            }
        }

        // Reset instance attribute.
        if (IsInstanceAttribute == "Y" && IsSerNo != "Y" && IsLot != "Y" && IsGuaranteeDate != "Y")
        {
            var sql = "UPDATE M_AttributeSet mas"
                      + " SET IsInstanceAttribute='N' "
                      + "WHERE M_AttributeSet_ID=" + Get_ValueAsInt(GetColumnIndex("M_AttributeSet_ID"))
                      + " AND IsInstanceAttribute='Y'"
                      + "	AND IsSerNo='N' AND IsLot='N' AND IsGuaranteeDate='N'"
                      + " AND NOT EXISTS (SELECT * FROM M_AttributeUse mau"
                      + " INNER JOIN M_Attribute ma ON (mau.M_Attribute_ID=ma.M_Attribute_ID) "
                      + "WHERE mau.M_AttributeSet_ID=mas.M_AttributeSet_ID"
                      + " AND mau.IsActive='Y' AND ma.IsActive='Y'"
                      + " AND ma.IsInstanceAttribute='Y')";
            var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            if (no != 0)
            {
                Log.Warning("Reset Instance Attribute");
                IsInstanceAttribute = "N";
            }
        }

        return success;
    }
}
