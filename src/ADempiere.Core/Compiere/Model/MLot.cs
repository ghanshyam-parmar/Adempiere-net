using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Product Lot.
/// Line-for-line port of <c>org.compiere.model.MLot</c> (197 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>java.util.List</c> → <see cref="List{T}"/>; <c>ArrayList&lt;Object&gt;</c> →
/// <see cref="List{T}"/> of <see cref="object"/>?; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>;
/// <c>org.compiere.util.CLogger</c> → <see cref="CLogger"/>.</para>
/// <para>Query/reference substitutions: <c>new Query(ctx, Table_Name, whereClause, trxName)</c> uses the ported generic
/// <see cref="Query"/>; <c>I_M_Lot.Table_Name</c>/<c>I_M_Lot.COLUMNNAME_M_Lot_ID</c> exist in the generated
/// <c>Adempiere.Core.Domains.Models.I_M_Lot</c> interface and are used unchanged. The Java
/// <c>setParameters(List&lt;Object&gt;)</c> overload maps to <see cref="Query.SetParameters(object?[])"/> with
/// <c>parameters.ToArray()</c>; <c>DB.prepareStatement(sql, trxName)</c> maps to
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> with a <see cref="DbDataReader"/>
/// and <see cref="JdbcRead"/> accessors (JDBC <c>getInt</c>/<c>getString</c> null semantics). The Java
/// <c>finally { DB.close(rs, pstmt); }</c> becomes <c>using</c> declarations.</para>
/// <para>Absent dependency — <c>MLotCtl</c>: the lot-control model is not ported, so the Java parent constructor
/// <c>MLot(MLotCtl ctl, int M_Product_ID, String Name)</c> (defaults, client/org, <c>M_LotCtl_ID</c>, product and name)
/// is omitted. Documented gap: the lot-control table <c>M_LotCtl</c> still exists in the dictionary, so a caller that
/// needs the parent constructor can write the same five column values through this class's constructors and
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> helpers. No other Java member needs <c>MLotCtl</c>.</para>
/// <para>Callers that can now be rebased: with this class ported, <c>MAttributeSetInstance</c>'s documented
/// "MLot/MLotCtl are not ported" gap (the <c>GetLot</c>/<c>SetLot</c> lot-resolution members) can be rebased onto
/// <see cref="GetProductLot"/> for the read path; the create path still needs the omitted <c>MLotCtl</c> constructor and
/// stays a documented gap. The persisted columns do not change.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). Java's
/// <c>toString()</c> returns <c>getName()</c>; C# <see cref="object.ToString"/> cannot return
/// <see langword="null"/>, so the port returns <c>Name ?? ""</c> (the same text for every non-null name).</para>
/// </remarks>
public class MLot : X_M_Lot
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MLot));

    /// <summary>Get By Attribute Set Id.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="attributeSetId">attribute set id.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>lots whose product carries the attribute set.</returns>
    public static List<MLot> GetByAttributeSetId(IDictionary<string, object?> ctx, int attributeSetId, string? trxName)
    {
        var whereClause = new System.Text.StringBuilder();
        var parameters = new List<object>();
        if (attributeSetId > 0)
        {
            whereClause.Append("M_Product_ID IN (SELECT M_Product_ID FROM M_Product WHERE M_AttributeSet_ID=? )");
            parameters.Add(attributeSetId);
        }

        return new Query(ctx, Table_Name, whereClause.ToString(), trxName)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(parameters.ToArray())
            .SetOrderBy("Name")
            .List<MLot>();
    }

    /// <summary>Get Lots for Product.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_Product_ID">product.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>Array of Lots for Product.</returns>
    public static MLot[] GetProductLots(IDictionary<string, object?> ctx, int M_Product_ID, string? trxName)
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        const string whereClause = "M_Product_ID=?";
        var list = new Query(ctx, I_M_Lot.Table_Name, whereClause, trxName)
            .SetParameters(M_Product_ID)
            .List<MLot>();
        //
        return list.ToArray();
    }

    /// <summary>Get Lot for Product.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_Product_ID">product.</param>
    /// <param name="lot">lot name.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>Last Lot for Product, or <see langword="null"/>.</returns>
    public static MLot? GetProductLot(IDictionary<string, object?> ctx, int M_Product_ID, string? lot, string? trxName)
    {
        const string whereClause = "M_Product_ID=? AND Name=?";
        return new Query(ctx, I_M_Lot.Table_Name, whereClause, trxName)
            .SetParameters(M_Product_ID, lot)
            .SetOrderBy(I_M_Lot.COLUMNNAME_M_Lot_ID + " DESC")
            .First<MLot>();
    }

    /// <summary>Get Lot Key Name Pairs for Product.</summary>
    /// <param name="M_Product_ID">product.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>Array of Lot Key Name Pairs for Product.</returns>
    public static KeyNamePair[] GetProductLotPairs(int M_Product_ID, string? trxName)
    {
        const string sql = "SELECT M_Lot_ID, Name FROM M_Lot WHERE M_Product_ID=?";
        var list = new List<KeyNamePair>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { M_Product_ID }, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1)));
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, sql, ex);
        }

        //
        return list.ToArray();
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_Lot_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MLot(IDictionary<string, object?> ctx, int M_Lot_ID, string? trxName)
        : base(ctx, M_Lot_ID, trxName)
    {
        /** if (M_Lot_ID == 0)
        {
            setM_Lot_ID (0);
            setM_Product_ID (0);
            setName (null);
        }
        **/
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MLot(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>String Representation.</summary>
    /// <returns>info.</returns>
    public override string ToString() => Name ?? ""; //	toString -> getName()
}
