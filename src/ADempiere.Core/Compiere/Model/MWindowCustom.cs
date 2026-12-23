using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Window customization handler.
/// Line-for-line port of <c>org.compiere.model.MWindowCustom</c> (77 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage16</c>.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>saveEx()</c> →
/// <see cref="PO.SaveEx()"/>; <c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>;
/// <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Reference-list constant</b>: the generated Java <c>X_AD_WindowCustom.HIERARCHYTYPE_Overwrite</c> (<c>"O"</c>)
/// is not emitted by the C# generator, so it is redeclared privately with the identical Java value (the same substitution
/// <c>MMedia</c> documents for its media types).</para>
/// <para><b>Absent model — <c>MTabCustom</c></b>: the tab-customization model is not ported, so <see cref="GetTabs"/>
/// returns the generated <see cref="X_AD_TabCustom"/> rows from the same query, and <see cref="AfterSave"/> creates the
/// generated row and sets the columns that the Java <c>MTabCustom(customWindow)</c> constructor and
/// <c>setAD_Tab_ID(tabId)</c> set: <c>AD_WindowCustom_ID</c>, <c>AD_Tab_ID</c>, and the tab's <c>IsActive</c>/<c>SeqNo</c>/
/// <c>TabLevel</c> (read from the same <c>AD_Tab</c> row). No column is invented; the calls can be rebased onto
/// <c>MTabCustom</c> once it is ported.</para>
/// <para><b>Generated-base substitutions</b>: <c>AD_Window_ID</c>, <c>AD_WindowCustom_ID</c> and <c>ASP_Level_ID</c> are
/// getter-only properties in <see cref="X_AD_WindowCustom"/> (only read here); the two <c>null</c> flag writes of the
/// constructor are the generated property setters. <c>MWindow.getTabs(true, trxName)</c> is the ported
/// <see cref="MWindow.GetTabs"/>.</para>
/// </remarks>
public class MWindowCustom : X_AD_WindowCustom
{
    /// <summary>Hierarchy type: overwrite (Java's <c>HIERARCHYTYPE_Overwrite</c>).</summary>
    private const string HIERARCHYTYPE_Overwrite = "O";

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_WindowCustom_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MWindowCustom(IDictionary<string, object?> ctx, int AD_WindowCustom_ID, string? trxName)
        : base(ctx, AD_WindowCustom_ID, trxName)
    {
        IsReadOnly = null; //	setIsReadOnly (null)
        IsUserUpdateable = null; //	setIsUserUpdateable (null)
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MWindowCustom(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get tabs for it.</summary>
    /// <returns>custom tabs.</returns>
    public List<X_AD_TabCustom> GetTabs()
    {
        //	Get
        return new Query(GetCtx(), X_AD_TabCustom.Table_Name, COLUMNNAME_AD_WindowCustom_ID + " = ?", Get_TrxName())
            .SetParameters(AD_WindowCustom_ID)
            .SetOnlyActiveRecords(true)
            .List<X_AD_TabCustom>();
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord
            && !global::Compiere.Util.Util.IsEmpty(HierarchyType)
            && HierarchyType!.Equals(HIERARCHYTYPE_Overwrite)
            && AD_Window_ID > 0)
        {
            MWindow window = MWindow.Get(GetCtx(), AD_Window_ID);
            foreach (var tab in window.GetTabs(true, Get_TrxName()))
            {
                var customTab = new X_AD_TabCustom(GetCtx(), 0, Get_TrxName());
                customTab.Set_ValueOfColumn(X_AD_TabCustom.COLUMNNAME_AD_WindowCustom_ID, AD_WindowCustom_ID);
                //	Absent MTabCustom.setAD_Tab_ID: generated column + tab defaults
                customTab.Set_ValueOfColumn(X_AD_TabCustom.COLUMNNAME_AD_Tab_ID, tab.AD_Tab_ID);
                customTab.IsActive = tab.IsActive;
                customTab.SeqNo = tab.SeqNo;
                customTab.TabLevel = tab.TabLevel;
                customTab.SaveEx();
            }
        }
        return true;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MWindowCustom [getAD_WindowCustom_ID()=" + AD_WindowCustom_ID + ", getAD_Window_ID()="
            + AD_Window_ID + ", getAD_Role_ID()=" + AD_Role_ID + ", getAD_User_ID()=" + AD_User_ID
            + ", getASP_Level_ID()=" + ASP_Level_ID + "]";
    }
}
