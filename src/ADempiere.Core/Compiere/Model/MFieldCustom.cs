using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;

namespace Compiere.Model;

/// <summary>
/// Field customization handler.
/// Line-for-line port of <c>org.compiere.model.MFieldCustom</c> (92 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Properties</c> ->
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>; <c>getCtx()</c>/<c>get_TrxName()</c> ->
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>serialVersionUID</c> is omitted (no Java
/// serialization).</para>
/// <para><b>Getter-only generated columns</b>: <c>AD_Field_ID</c> and <c>AD_TabCustom_ID</c> have no setter in
/// <see cref="X_AD_FieldCustom"/>, so Java's setters are written through
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> (house rule). The overridden <c>setAD_Field_ID</c> becomes the
/// public <see cref="SetAD_Field_ID"/> method.</para>
/// <para><b>Y/N flags</b>: Java's <c>field.isActive()</c>/<c>isDisplayed()</c>/<c>isDisplayedGrid()</c> are the
/// <c>"Y"</c>/<c>"N"</c> generated string properties of <see cref="X_AD_Field"/>, so they are assigned directly
/// (house Y/N rule).</para>
/// <para><b>Navigation substitute</b>: Java's <c>getAD_Field().getName()</c> in <see cref="ToString"/> is read from the
/// generated <see cref="X_AD_Field"/> row (there is no PO relation accessor in the port).</para>
/// </remarks>
public class MFieldCustom : X_AD_FieldCustom
{
    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_FieldCustom_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MFieldCustom(IDictionary<string, object?> ctx, int AD_FieldCustom_ID, string? trxName)
        : base(ctx, AD_FieldCustom_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MFieldCustom(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Create from parent.</summary>
    /// <param name="customTab">custom tab.</param>
    public MFieldCustom(MTabCustom customTab)
        : this(customTab.GetCtx(), 0, customTab.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_AD_TabCustom_ID, customTab.AD_TabCustom_ID); //	setAD_TabCustom_ID
    }

    /// <summary>Set Field id (Java's <c>setAD_Field_ID</c> override).</summary>
    /// <param name="fieldId">field.</param>
    public void SetAD_Field_ID(int fieldId)
    {
        if (fieldId > 0)
        {
            var field = new MField(GetCtx(), fieldId, Get_TrxName());
            SetField(field);
        }
    }

    /// <summary>
    /// Copy all values from custom field. Note that if the current custom field already exists then the referenced
    /// field is kept.
    /// </summary>
    /// <param name="customField">custom field.</param>
    public void OverwriteValuesFromCustomField(MFieldCustom customField)
    {
        if (AD_FieldCustom_ID == 0)
        {
            throw new AdempiereException("Use default constructor based on other custom field");
        }

        int fieldId = AD_Field_ID;
        int customTabId = AD_TabCustom_ID;
        PO.CopyValues(customField, this);
        Set_ValueOfColumn(COLUMNNAME_AD_TabCustom_ID, customTabId); //	set_ValueNoCheck (own record)
        Set_ValueOfColumn(COLUMNNAME_AD_Field_ID, fieldId); //	set_ValueNoCheck (own record)
    }

    /// <summary>Set Field.</summary>
    /// <param name="field">field.</param>
    public void SetField(MField field)
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Field_ID, field.AD_Field_ID); //	super.setAD_Field_ID
        IsActive = field.IsActive;
        IsDisplayed = field.IsDisplayed;
        SeqNo = field.SeqNo;
        IsDisplayedGrid = field.IsDisplayedGrid;
        if (field.SeqNoGrid > 0)
        {
            SeqNoGrid = field.SeqNoGrid;
        }
        else
        {
            SeqNoGrid = field.SeqNo;
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var field = new X_AD_Field(GetCtx(), AD_Field_ID, Get_TrxName()); //	getAD_Field()
        return "MFieldCustom [getAD_Field_ID()=" + field.Name + " - " + AD_Field_ID + ", isDisplayed()=" + IsDisplayed
            + ", isActive()=" + IsActive + "]";
    }
}
