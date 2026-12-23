using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Tab customization handler.
/// Line-for-line port of <c>org.compiere.model.MTabCustom</c> (117 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Properties</c> ->
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>; <c>getCtx()</c>/<c>get_TrxName()</c> ->
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>saveEx()</c> -> <see cref="PO.SaveEx()"/>;
/// <c>Util.isEmpty</c> -> <c>global::Compiere.Util.Util.IsEmpty</c>; <c>sessionUid</c> is omitted (no Java
/// serialization).</para>
/// <para><b>Reference-list constant</b>: the generated Java <c>X_AD_TabCustom.HIERARCHYTYPE_Overwrite</c> (<c>"O"</c>)
/// is not emitted by the C# generator, so it is redeclared privately with the identical Java value (the same
/// substitution <c>MWindowCustom</c>/<c>MBrowseCustom</c> document).</para>
/// <para><b>Getter-only generated columns</b>: <c>AD_WindowCustom_ID</c> and <c>AD_Tab_ID</c> have no setter in
/// <see cref="X_AD_TabCustom"/>, so Java's <c>setAD_WindowCustom_ID</c>/<c>setAD_Tab_ID</c> are written through
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> (house rule). Java's <c>setAD_Tab_ID</c> override becomes the
/// public <see cref="SetAD_Tab_ID"/> method, because a C# property without a setter cannot be overridden.</para>
/// <para><b>Navigation substitutes</b>: Java's <c>getAD_WindowCustom()</c> (a PO relation accessor) has no counterpart in
/// the generated class, so <see cref="AfterSave"/> loads the row with
/// <see cref="MWindowCustom(IDictionary{string,object?},int,string?)"/> when <c>AD_WindowCustom_ID &gt; 0</c> (the Java
/// <c>Optional.ofNullable(...)</c> guard). Java's <c>new MTab(getCtx(), tabId, get_TrxName())</c> is the ported
/// <see cref="MTab.Get"/> (same <c>AD_Tab</c> row, cached); <c>Arrays.asList(...)</c> + <c>forEach</c> is a
/// <c>foreach</c>, and <c>MTab.getFields(true, trxName)</c> is <see cref="MTab.GetFields"/>.</para>
/// </remarks>
public class MTabCustom : X_AD_TabCustom
{
    /// <summary>Hierarchy type: overwrite (Java's <c>HIERARCHYTYPE_Overwrite</c>).</summary>
    private const string HIERARCHYTYPE_Overwrite = "O";

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_TabCustom_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MTabCustom(IDictionary<string, object?> ctx, int AD_TabCustom_ID, string? trxName)
        : base(ctx, AD_TabCustom_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MTabCustom(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Create from Custom Window.</summary>
    /// <param name="customWindow">custom window.</param>
    public MTabCustom(MWindowCustom customWindow)
        : this(customWindow.GetCtx(), 0, customWindow.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_AD_WindowCustom_ID, customWindow.AD_WindowCustom_ID); //	setAD_WindowCustom_ID
    }

    /// <summary>Set Tab (Java's <c>setAD_Tab_ID</c> override).</summary>
    /// <param name="tabId">tab.</param>
    public void SetAD_Tab_ID(int tabId)
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Tab_ID, tabId); //	super.setAD_Tab_ID (tabId)
        if (tabId > 0)
        {
            MTab? tab = MTab.Get(GetCtx(), tabId); //	new MTab (getCtx(), tabId, get_TrxName())
            if (tab is not null)
            {
                IsActive = tab.IsActive;
                SeqNo = tab.SeqNo;
                TabLevel = tab.TabLevel;
            }
        }
    }

    /// <summary>
    /// Copy all values from custom tab. Note that if the current custom tab already exists then the referenced tab is
    /// kept.
    /// </summary>
    /// <param name="customTab">custom tab.</param>
    public void OverwriteValuesFromCustomTab(MTabCustom customTab)
    {
        if (AD_TabCustom_ID == 0)
        {
            throw new AdempiereException("Use default constructor based on other custom field");
        }

        int tabId = AD_Tab_ID;
        int customWindowId = AD_WindowCustom_ID;
        PO.CopyValues(customTab, this);
        IsActive = customTab.IsActive;
        Set_ValueOfColumn(COLUMNNAME_AD_WindowCustom_ID, customWindowId); //	set_ValueNoCheck (own record)
        Set_ValueOfColumn(COLUMNNAME_AD_Tab_ID, tabId); //	set_ValueNoCheck (own record)
    }

    /// <summary>Get the custom fields of this tab.</summary>
    /// <returns>custom fields.</returns>
    public List<MFieldCustom> GetFields()
    {
        //	Get
        return new Query(GetCtx(), X_AD_FieldCustom.Table_Name, COLUMNNAME_AD_TabCustom_ID + " = ?", Get_TrxName())
            .SetParameters(AD_TabCustom_ID)
            .SetOnlyActiveRecords(true)
            .List<MFieldCustom>();
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord
            && AD_WindowCustom_ID > 0
            && AD_Tab_ID > 0)
        {
            //	Java: Optional.ofNullable(getAD_WindowCustom()).ifPresent(...)
            var customWindow = new MWindowCustom(GetCtx(), AD_WindowCustom_ID, Get_TrxName());
            if (!global::Compiere.Util.Util.IsEmpty(customWindow.HierarchyType)
                && customWindow.HierarchyType!.Equals(HIERARCHYTYPE_Overwrite))
            {
                MTab? tab = MTab.Get(GetCtx(), AD_Tab_ID);
                if (tab is not null)
                {
                    //	For fields
                    foreach (var field in tab.GetFields(true, Get_TrxName()))
                    {
                        var customField = new MFieldCustom(this);
                        customField.SetField(field);
                        customField.SaveEx();
                    }
                }
            }
        }
        return base.AfterSave(newRecord, success);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MTabCustom [getAD_TabCustom_ID()=" + AD_TabCustom_ID + ", getAD_Tab_ID()="
            + AD_Tab_ID + "]";
    }
}
