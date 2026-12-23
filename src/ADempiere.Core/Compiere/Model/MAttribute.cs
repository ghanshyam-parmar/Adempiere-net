using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Product attribute definition.
/// Port of <c>org.compiere.model.MAttribute</c>.
/// </summary>
/// <remarks>
/// The attribute-value-type constants are declared here because the generator does not emit reference-list constants
/// for <c>M_Attribute.AttributeValueType</c>; the values match Java's <c>X_M_Attribute</c>.
/// </remarks>
public class MAttribute : X_M_Attribute
{
    /// <summary>Attribute value type: list.</summary>
    public const string ATTRIBUTEVALUETYPE_List = "L";

    /// <summary>Attribute value type: string (max 40).</summary>
    public const string ATTRIBUTEVALUETYPE_StringMax40 = "S";

    /// <summary>Attribute value type: number.</summary>
    public const string ATTRIBUTEVALUETYPE_Number = "N";

    /// <summary>Attribute value type: date.</summary>
    public const string ATTRIBUTEVALUETYPE_Date = "D";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAttribute));

    private MAttributeValue?[]? m_values;

    /// <summary>The attributes of the current client.</summary>
    public static MAttribute[] GetOfClient(IDictionary<string, object?> ctx, bool onlyProductAttributes,
        bool onlyListAttributes)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        var sql = "";
        var parameters = new List<object?> { adClientId };

        if (onlyProductAttributes)
        {
            sql += " AND IsInstanceAttribute=?";
            parameters.Add("N");
        }

        if (onlyListAttributes)
        {
            sql += " AND AttributeValueType=?";
            parameters.Add(ATTRIBUTEVALUETYPE_List);
        }

        var whereClause = "AD_Client_ID=?" + sql;

        var list = new Query(ctx, I_M_Attribute.Table_Name, whereClause, null)
            .SetParameters([.. parameters])
            .SetOnlyActiveRecords(true)
            .SetOrderBy("Name")
            .List<MAttribute>();

        Log.Fine("AD_Client_ID=" + adClientId + " - #" + list.Count);
        return [.. list];
    }

    /// <summary>Loads an attribute by ID.</summary>
    public MAttribute(IDictionary<string, object?> ctx, int mAttributeId, string? trxName = null)
        : base(ctx, mAttributeId, trxName)
    {
        if (mAttributeId == 0)
        {
            AttributeValueType = ATTRIBUTEVALUETYPE_StringMax40;
            IsInstanceAttribute = "N";
            IsMandatory = "N";
        }
    }

    /// <summary>Creates an attribute from the current reader row.</summary>
    public MAttribute(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The list values of the attribute (a <see langword="null"/> entry when not mandatory).</summary>
    public MAttributeValue?[]? GetMAttributeValues()
    {
        if (m_values is null && AttributeValueType == ATTRIBUTEVALUETYPE_List)
        {
            const string WhereClause = I_M_AttributeValue.COLUMNNAME_M_Attribute_ID + "=?";
            var list = new List<MAttributeValue?>();

            if (IsMandatory != "Y")
            {
                list.Add(null);
            }

            list.AddRange(new Query(GetCtx(), I_M_AttributeValue.Table_Name, WhereClause, null)
                .SetParameters(Get_ValueAsInt(GetColumnIndex("M_Attribute_ID")))
                .SetOrderBy("Value")
                .SetOnlyActiveRecords(true)
                .List<MAttributeValue>());

            m_values = [.. list];
        }

        return m_values;
    }

    /// <summary>The instance value of this attribute for an attribute-set instance, or <see langword="null"/>.</summary>
    public MAttributeInstance? GetMAttributeInstance(int mAttributeSetInstanceId)
    {
        const string WhereClause = I_M_AttributeInstance.COLUMNNAME_M_Attribute_ID + "=? AND "
                                   + I_M_AttributeInstance.COLUMNNAME_M_AttributeSetInstance_ID + "=?";
        return new Query(GetCtx(), I_M_AttributeInstance.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("M_Attribute_ID")), mAttributeSetInstanceId)
            .First<MAttributeInstance>();
    }

    /// <summary>Sets the instance value to the given list value (or clears it).</summary>
    public void SetMAttributeInstance(int mAttributeSetInstanceId, MAttributeValue? value)
    {
        var instance = GetMAttributeInstance(mAttributeSetInstanceId);
        if (instance is null)
        {
            instance = value is not null
                ? new MAttributeInstance(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Attribute_ID")),
                    mAttributeSetInstanceId,
                    value.Get_ValueAsInt(value.GetColumnIndex("M_AttributeValue_ID")), value.Name, Get_TrxName())
                : new MAttributeInstance(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Attribute_ID")),
                    mAttributeSetInstanceId, 0, null, Get_TrxName());
        }
        else if (value is not null)
        {
            instance.SetM_AttributeValue_ID(
                value.Get_ValueAsInt(value.GetColumnIndex("M_AttributeValue_ID")));
            instance.Value = value.Name; // Cached
        }
        else
        {
            instance.SetM_AttributeValue_ID(0);
            instance.Value = null;
        }

        instance.SaveEx();
    }

    /// <summary>Sets the instance value to a text value.</summary>
    public void SetMAttributeInstance(int mAttributeSetInstanceId, string? value)
    {
        var instance = GetMAttributeInstance(mAttributeSetInstanceId);
        if (instance is null)
        {
            instance = new MAttributeInstance(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Attribute_ID")),
                mAttributeSetInstanceId, value, Get_TrxName());
        }
        else
        {
            instance.Value = value;
        }

        instance.SaveEx();
    }

    /// <summary>Sets the instance value to a numeric value.</summary>
    public void SetMAttributeInstance(int mAttributeSetInstanceId, decimal? value)
    {
        var instance = GetMAttributeInstance(mAttributeSetInstanceId);
        if (instance is null)
        {
            instance = new MAttributeInstance(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Attribute_ID")),
                mAttributeSetInstanceId, value, Get_TrxName());
        }
        else
        {
            instance.SetValueNumber(value);
        }

        instance.SaveEx();
    }

    /// <inheritdoc />
    public override string ToString()
        => "MAttribute[" + GetID() + "-" + Name
           + ",Type=" + AttributeValueType
           + ",Instance=" + (IsInstanceAttribute == "Y")
           + "]";

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // Changed to instance attribute.
        if (!newRecord && Is_ValueChanged("IsInstanceAttribute") && IsInstanceAttribute == "Y")
        {
            var sql = "UPDATE M_AttributeSet mas "
                      + "SET IsInstanceAttribute='Y' "
                      + "WHERE IsInstanceAttribute='N'"
                      + " AND EXISTS (SELECT * FROM M_AttributeUse mau "
                      + "WHERE mas.M_AttributeSet_ID=mau.M_AttributeSet_ID"
                      + " AND mau.M_Attribute_ID=" + Get_ValueAsInt(GetColumnIndex("M_Attribute_ID")) + ")";
            var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            Log.Fine("AttributeSet Instance set #" + no);
        }

        return success;
    }
}
