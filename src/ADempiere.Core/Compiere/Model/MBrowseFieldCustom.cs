using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Model;

namespace Compiere.Model;

/// <summary>
/// Browse field customization handler.
/// Line-for-line port of <c>org.compiere.model.MBrowseFieldCustom</c> (85 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage16</c>.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>getCtx()</c>/<c>get_TrxName()</c> →
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>AdempiereException</c> →
/// <see cref="Adempiere.Exceptions.AdempiereException"/>; <c>serialVersionUID</c> is omitted (no Java
/// serialization).</para>
/// <para><b>Browse field model</b>: the Java code uses <c>org.adempiere.model.MBrowseField</c>, which is ported as
/// <see cref="Adempiere.Model.MBrowseField"/>; its generated columns are read unchanged.</para>
/// <para><b>Generated-base substitutions</b>: <c>AD_Browse_Field_ID</c>, <c>AD_BrowseCustom_ID</c> and
/// <c>AD_BrowseFieldCustom_ID</c> are getter-only properties in <see cref="X_AD_BrowseFieldCustom"/>, so Java's
/// <c>setAD_Browse_Field_ID</c> override is the public <see cref="SetAD_Browse_Field_ID"/> writing through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>, and the parent-id write of the constructor uses the same helper.
/// The flags and sequence numbers written by <see cref="SetField"/> are the generated property setters (<c>"Y"</c>/<c>"N"</c>
/// values are copied as-is, per the house Y/N rule). <c>set_ValueNoCheck</c> is instance-scoped in Java and C#: it is the
/// protected <see cref="PO.Set_ValueNoCheck"/> used on <see langword="this"/> only, preserving the two key columns after
/// <see cref="PO.CopyValues(PO,PO)"/> (the house rule only forbids cross-instance use).</para>
/// </remarks>
public class MBrowseFieldCustom : X_AD_BrowseFieldCustom
{
    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_BrowseFieldCustom_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MBrowseFieldCustom(IDictionary<string, object?> ctx, int AD_BrowseFieldCustom_ID, string? trxName)
        : base(ctx, AD_BrowseFieldCustom_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MBrowseFieldCustom(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Create from parent.</summary>
    /// <param name="customBrowse">parent browse customization.</param>
    public MBrowseFieldCustom(MBrowseCustom customBrowse)
        : this(customBrowse.GetCtx(), 0, customBrowse.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_AD_BrowseCustom_ID, customBrowse.AD_BrowseCustom_ID);
    }

    /// <summary>Set Browse Field (Java's <c>setAD_Browse_Field_ID</c> override).</summary>
    /// <param name="browseFieldId">browse field.</param>
    public void SetAD_Browse_Field_ID(int browseFieldId)
    {
        if (browseFieldId > 0)
        {
            var field = new MBrowseField(GetCtx(), browseFieldId, Get_TrxName());
            SetField(field);
        }
    }

    /// <summary>
    /// Copy all values from custom field. Note that if the current custom field already exists, the referenced field is
    /// kept. Call <see cref="PO.SaveEx()"/> after using this method.
    /// </summary>
    /// <param name="customField">source custom field.</param>
    public void OverwriteValuesFromCustomField(MBrowseFieldCustom customField)
    {
        if (AD_BrowseFieldCustom_ID == 0)
        {
            throw new AdempiereException("Use default constructor based on other custom field");
        }
        int browseFieldId = AD_Browse_Field_ID;
        int customBrowseId = AD_BrowseCustom_ID;
        PO.CopyValues(customField, this);
        Set_ValueNoCheck(COLUMNNAME_AD_BrowseCustom_ID, customBrowseId);
        Set_ValueNoCheck(COLUMNNAME_AD_Browse_Field_ID, browseFieldId);
    }

    /// <summary>Set Field.</summary>
    /// <param name="field">browse field.</param>
    public void SetField(MBrowseField field)
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Browse_Field_ID, field.AD_Browse_Field_ID); //	super.setAD_Browse_Field_ID
        IsActive = field.IsActive; //	setIsActive (field.isActive())
        IsDisplayed = field.IsDisplayed; //	setIsDisplayed
        IsOrderBy = field.IsOrderBy; //	setIsOrderBy
        IsQueryCriteria = field.IsQueryCriteria; //	setIsQueryCriteria
        SeqNo = field.SeqNo; //	setSeqNo
        SeqNoGrid = field.SeqNoGrid; //	setSeqNoGrid
    }
}
