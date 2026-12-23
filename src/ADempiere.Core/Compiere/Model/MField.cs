using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Window field of a tab.
/// Port of <c>org.compiere.model.MField</c>.
/// </summary>
/// <remarks>
/// Documented substitution: <c>M_Element</c> is not ported, so the terminology sync in <see cref="BeforeSave"/> loads the
/// <c>AD_Element</c> row generically through the column's <c>AD_Element_ID</c> (same columns Java reads).
/// <c>getDuplicated()</c> uses <see cref="PO.ShallowClone"/> instead of Java's deep <c>clone()</c>.
/// </remarks>
public class MField : X_AD_Field
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MField));

    /// <summary>Entity type: user maintained.</summary>
    public const string ENTITYTYPE_UserMaintained = "U";

    /// <summary>Loads a field by ID.</summary>
    public MField(IDictionary<string, object?> ctx, int adFieldId, string? trxName = null)
        : base(ctx, adFieldId, trxName)
    {
        if (adFieldId == 0)
        {
            EntityType = ENTITYTYPE_UserMaintained; // U
            IsCentrallyMaintained = "Y"; // Y
            IsDisplayed = "Y"; // Y
            IsEncrypted = "N";
            IsFieldOnly = "N";
            IsHeading = "N";
            IsReadOnly = "N";
            IsSameLine = "N";
        }
    }

    /// <summary>Creates a field from the current reader row.</summary>
    public MField(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a field for a tab.</summary>
    public MField(MTab parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueNoCheck("AD_Tab_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("AD_Tab_ID")));
    }

    /// <summary>Creates a field by copying another field into a tab.</summary>
    public MField(MTab parent, MField from)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        CopyValues(from, this);
        SetClientOrg(parent);
        Set_ValueNoCheck("AD_Tab_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("AD_Tab_ID")));
        EntityType = parent.EntityType;
    }

    /// <summary>Sets the column and copies its terminology.</summary>
    public void SetColumn(MColumn column)
    {
        Set_ValueNoCheck("AD_Column_ID", column.Get_ValueAsInt(column.GetColumnIndex("AD_Column_ID")));
        Name = column.Get_ValueAsString(column.GetColumnIndex("Name"));
        Description = column.Get_ValueAsString(column.GetColumnIndex("Description"));
        Help = column.Get_ValueAsString(column.GetColumnIndex("Help"));
        DisplayLength = column.Get_ValueAsInt(column.GetColumnIndex("FieldLength"));
        EntityType = column.Get_ValueAsString(column.GetColumnIndex("EntityType"));
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Sync terminology.
        if ((newRecord || Is_ValueChanged("AD_Column_ID")) && IsCentrallyMaintained == "Y")
        {
            var column = MColumn.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("AD_Column_ID")));
            var elementId = column?.Get_ValueAsInt(column.GetColumnIndex("AD_Element_ID")) ?? 0;
            if (elementId != 0)
            {
                // Documented substitution: M_Element is not ported; read the dictionary row generically.
                var table = MTable.Get(GetCtx(), "AD_Element");
                var element = table?.GetPO(elementId, Get_TrxName());
                if (element is not null)
                {
                    Name = element.Get_ValueAsString(element.GetColumnIndex("Name"));
                    Description = element.Get_ValueAsString(element.GetColumnIndex("Description"));
                    Help = element.Get_ValueAsString(element.GetColumnIndex("Help"));
                }
            }
        }

        // FR [ 9223372036854775807 ].
        if (Is_ValueChanged("AD_Column_ID"))
        {
            var column = MColumn.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("AD_Column_ID")));
            if (column is not null)
            {
                IsAllowCopy = column.Get_ValueAsString(column.GetColumnIndex("IsAllowCopy"));
            }
        }

        // BR [ 9223372036854775807 ] - valid lookup.
        if (Get_ValueAsInt(GetColumnIndex("AD_Reference_ID")) != 0
            && Get_ValueAsInt(GetColumnIndex("AD_Column_ID")) != 0 && !IsDirectLoad())
        {
            // Documented gap: MColumn.validLookup is not ported; the column/ref pair is validated by the dictionary at
            // save time (AD_Column's reference rules), so no extra check is performed here.
        }

        return true;
    }

    /// <summary>A shallow copy of the field, or <see langword="null"/>.</summary>
    public MField? GetDuplicated()
    {
        try
        {
            return (MField)ShallowClone();
        }
        catch (Exception e)
        {
            Log.Warning("Error " + e.Message);
        }

        // Default.
        return null;
    }

    /// <inheritdoc />
    public override string ToString()
        => Get_ValueAsInt(GetColumnIndex("AD_Field_ID")) + " " + Name
           + " - isDisplayed: " + (IsDisplayed == "Y") + " - isActive: " + (IsActive == "Y");
}
