using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Model;

namespace Compiere.Model;

/// <summary>
/// Browse customization handler.
/// Line-for-line port of <c>org.compiere.model.MBrowseCustom</c> (79 Java lines); Java package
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
/// <para><b>Reference-list constant</b>: the generated Java <c>X_AD_BrowseCustom.HIERARCHYTYPE_Overwrite</c> (<c>"O"</c>) is
/// not emitted by the C# generator, so it is redeclared privately with the identical Java value.</para>
/// <para><b>Browse models</b>: the Java code uses <c>org.adempiere.model.MBrowse</c>/<c>MBrowseField</c>, which are ported
/// as <see cref="Adempiere.Model.MBrowse"/> and <see cref="Adempiere.Model.MBrowseField"/>; the generated Java constants
/// <c>I_AD_BrowseFieldCustom.Table_Name</c> and <c>COLUMNNAME_AD_BrowseCustom_ID</c> exist in C# on
/// <see cref="X_AD_BrowseFieldCustom"/>/<see cref="X_AD_BrowseCustom"/>. <see cref="GetFields"/> returns the ported
/// <see cref="MBrowseFieldCustom"/> rows from the same query, exactly as Java returns <c>List&lt;MBrowseFieldCustom&gt;</c>.</para>
/// <para><b>Generated-base substitutions</b>: <c>AD_Browse_ID</c> and <c>AD_BrowseCustom_ID</c> are getter-only properties in
/// <see cref="X_AD_BrowseCustom"/> (only read here); the six <c>null</c> flag writes of the constructor are the generated
/// property setters. Java's <c>MBrowse.get(ctx, id)</c> is the ported <see cref="Adempiere.Model.MBrowse"/> constructor
/// for the same row (the port has no static <c>Get</c>); <c>getFields()</c> keeps its Java name in the port.</para>
/// </remarks>
public class MBrowseCustom : X_AD_BrowseCustom
{
    /// <summary>Hierarchy type: overwrite (Java's <c>HIERARCHYTYPE_Overwrite</c>).</summary>
    private const string HIERARCHYTYPE_Overwrite = "O";

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_BrowseCustom_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MBrowseCustom(IDictionary<string, object?> ctx, int AD_BrowseCustom_ID, string? trxName)
        : base(ctx, AD_BrowseCustom_ID, trxName)
    {
        IsCollapsibleByDefault = null; //	setIsCollapsibleByDefault (null)
        IsDeleteable = null; //	setIsDeleteable (null)
        IsExecutedQueryByDefault = null; //	setIsExecutedQueryByDefault (null)
        IsSelectedByDefault = null; //	setIsSelectedByDefault (null)
        IsShowTotal = null; //	setIsShowTotal (null)
        IsUpdateable = null; //	setIsUpdateable (null)
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MBrowseCustom(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get parameters for it.</summary>
    /// <returns>custom browse fields.</returns>
    public List<MBrowseFieldCustom> GetFields()
    {
        //	Get
        return new Query(GetCtx(), X_AD_BrowseFieldCustom.Table_Name,
                COLUMNNAME_AD_BrowseCustom_ID + " = ?", Get_TrxName())
            .SetParameters(AD_BrowseCustom_ID)
            .SetOnlyActiveRecords(true)
            .List<MBrowseFieldCustom>();
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord
            && !global::Compiere.Util.Util.IsEmpty(HierarchyType)
            && HierarchyType!.Equals(HIERARCHYTYPE_Overwrite)
            && AD_Browse_ID > 0)
        {
            MBrowse browse = new MBrowse(GetCtx(), AD_Browse_ID, Get_TrxName());
            foreach (var field in browse.getFields())
            {
                var customBrowseField = new MBrowseFieldCustom(this);
                customBrowseField.SetField(new MBrowseField(GetCtx(), field.AD_Browse_Field_ID, Get_TrxName()));
                customBrowseField.SaveEx();
            }
        }
        return true;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MBrowseCustom [getAD_BrowseCustom_ID()=" + AD_BrowseCustom_ID + ", getAD_Browse_ID()="
            + AD_Browse_ID + ", getAD_Role_ID()=" + AD_Role_ID + ", getAD_User_ID()=" + AD_User_ID
            + ", getASP_Level_ID()=" + ASP_Level_ID + "]";
    }
}
