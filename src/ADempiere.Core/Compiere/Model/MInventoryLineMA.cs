using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Inventory Material Allocation.
/// Line-for-line port of <c>org.compiere.model.MInventoryLineMA</c> (167 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Adempiere.Model</c> and <c>Adempiere.Eevolution.Model</c> files of the same batch; the namespace
/// (not the folder) follows the Java package.</para>
/// <para><b>Base class</b>: Java <c>extends X_M_InventoryLineMA</c> (the generated row from
/// <c>org.adempiere.core.domains.models</c>); the ported generated <see cref="X_M_InventoryLineMA"/> is the base, so
/// <c>Table_Name</c> and the <c>COLUMNNAME_*</c> constants are inherited unchanged. The generated Java getters used by the
/// class become the generated properties: <c>getM_InventoryLine_ID()</c> →
/// <see cref="X_M_InventoryLineMA.M_InventoryLine_ID"/>,
/// <c>getM_AttributeSetInstance_ID()</c> →
/// <see cref="X_M_InventoryLineMA.M_AttributeSetInstance_ID"/>,
/// <c>getMovementQty()</c> → <see cref="X_M_InventoryLineMA.MovementQty"/>.</para>
/// <para><b>Ported members</b> (Java line ranges): <c>get</c> (52-79), <c>deleteInventoryMA</c> (87-93),
/// <c>deleteInventoryLineMA</c> (101-107), the static <c>s_log</c> field (110), the standard constructor (119-124), the
/// load constructor (132-135), the parent constructor (143-151) and <c>toString</c> (157-165). No Java member is omitted
/// and none is invented.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.util.ArrayList</c> →
/// <see cref="List{T}"/> (<c>list.toArray(...)</c> → <see cref="List{T}.CopyTo(T[])"/>); <c>PreparedStatement</c>/
/// <c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/> with the id as a
/// positional parameter and <see cref="System.Data.Common.DbDataReader"/>; Java's <c>finally { DB.close(rs, pstmt); }</c>
/// becomes <c>using</c>; <c>java.util.logging.Level.SEVERE</c> + <c>s_log.log</c> →
/// <see cref="LogLevel.Severe"/> + <see cref="CLogger.Log(LogLevel,string,Exception?)"/>; <c>DB.executeUpdate(sql,
/// trxName)</c> → <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?}?,string?,int)"/>; <c>getCtx()</c>/
/// <c>get_TrxName()</c> → <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>IllegalArgumentException</c> →
/// <see cref="ArgumentException"/> (the port's house rule); <c>serialVersionUID</c> is omitted (no Java
/// serialization).</para>
/// <para><b>Getter-only generated columns</b>: <c>M_InventoryLine_ID</c> and <c>M_AttributeSetInstance_ID</c> are emitted
/// without setters (Java's generated setters are <c>set_ValueNoCheck</c> calls), so the parent-constructor writes use the
/// public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> — the house rule for getter-only columns, exactly what the
/// compiled substitutes in <c>InventoryCountUpdate</c>/<c>InventoryCountCreate</c>/<c>MInventory</c> do.
/// <c>MovementQty</c> has a generated setter. Every write is on the new instance itself; no cross-instance
/// <c>Set_ValueNoCheck</c> is performed. <c>setClientOrg(parent)</c> → <see cref="PO.SetClientOrg(PO)"/>.</para>
/// <para><b>SQL parameterisation</b>: the two delete statements pass the id as a positional parameter
/// (<c>…AND M_Inventory_ID=?</c>) instead of concatenating it, matching the port's parameterised-SQL rule and the
/// compiled <c>InventoryCountUpdate.DeleteInventoryMA</c> substitute; the predicate text is otherwise Java's, including
/// the correlated <c>EXISTS</c> sub-query.</para>
/// <para><b>Absent classes</b>: none — the parent constructor takes the ported <see cref="MInventoryLine"/>, exactly the
/// Java parameter type, and the class itself is the return type of <c>get</c>. The compiled
/// <c>MInventory</c>/<c>MInventoryLine</c>/<c>InventoryCount*</c> currently carry private replicas of these members
/// because this model was missing; they can now be rebased on it without changing any persisted column.</para>
/// <para><b>Null text</b>: Java's <c>StringBuffer.append(BigDecimal)</c> writes the text <c>"null"</c> for a null argument
/// while <see cref="StringBuilder.Append(object?)"/> writes nothing; <c>MovementQty</c> is nullable, so the
/// <see cref="ToString"/> text differs only for a null quantity (diagnostic text only).</para>
/// </remarks>
public class MInventoryLineMA : X_M_InventoryLineMA
{
    /// <summary>
    /// Get Material Allocations for Line (Java <c>get(Properties, int, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_InventoryLine_ID">line.</param>
    /// <param name="trxName">trx.</param>
    /// <returns>allocations.</returns>
    public static MInventoryLineMA[] Get(IDictionary<string, object?> ctx, int M_InventoryLine_ID, string? trxName)
    {
        List<MInventoryLineMA> list = new List<MInventoryLineMA>();
        const string Sql = "SELECT * FROM M_InventoryLineMA WHERE M_InventoryLine_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { M_InventoryLine_ID }, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MInventoryLineMA(ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        MInventoryLineMA[] retValue = new MInventoryLineMA[list.Count];
        list.CopyTo(retValue);
        return retValue;
    } //	get

    /// <summary>
    /// Delete all Material Allocation for Inventory (Java <c>deleteInventoryMA</c>).
    /// </summary>
    /// <param name="M_Inventory_ID">inventory.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>number of rows deleted or -1 for error.</returns>
    public static int DeleteInventoryMA(int M_Inventory_ID, string? trxName)
    {
        const string Sql = "DELETE FROM M_InventoryLineMA ma WHERE EXISTS "
                           + "(SELECT * FROM M_InventoryLine l WHERE l.M_InventoryLine_ID=ma.M_InventoryLine_ID"
                           + " AND M_Inventory_ID=?)";
        return DB.ExecuteUpdate(Sql, [M_Inventory_ID], trxName);
    } //	deleteInventoryMA

    /// <summary>
    /// Delete all Material Allocation for Inventory Line (Java <c>deleteInventoryLineMA</c>).
    /// </summary>
    /// <param name="M_InventoryLine_ID">inventory line.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>number of rows deleted or -1 for error.</returns>
    public static int DeleteInventoryLineMA(int M_InventoryLine_ID, string? trxName)
    {
        const string Sql = "DELETE FROM M_InventoryLineMA ma WHERE EXISTS "
                           + "(SELECT * FROM M_InventoryLine l WHERE l.M_InventoryLine_ID=ma.M_InventoryLine_ID"
                           + " AND M_InventoryLine_ID=?)";
        return DB.ExecuteUpdate(Sql, [M_InventoryLine_ID], trxName);
    } //	deleteInventoryLineMA

    /// <summary>Logger (Java <c>private static CLogger s_log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MInventoryLineMA));

    /// <summary>
    /// Standard Constructor (Java <c>MInventoryLineMA(Properties, int, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_InventoryLineMA_ID">ignored.</param>
    /// <param name="trxName">trx.</param>
    public MInventoryLineMA(IDictionary<string, object?> ctx, int M_InventoryLineMA_ID, string? trxName)
        : base(ctx, M_InventoryLineMA_ID, trxName)
    {
        if (M_InventoryLineMA_ID != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    } //	MInventoryLineMA

    /// <summary>
    /// Load Constructor (Java <c>MInventoryLineMA(Properties, ResultSet, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MInventoryLineMA(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MInventoryLineMA

    /// <summary>
    /// Parent Constructor (Java <c>MInventoryLineMA(MInventoryLine, int, BigDecimal)</c>).
    /// </summary>
    /// <param name="parent">parent.</param>
    /// <param name="M_AttributeSetInstance_ID">asi.</param>
    /// <param name="MovementQty">qty.</param>
    public MInventoryLineMA(MInventoryLine parent, int M_AttributeSetInstance_ID, decimal MovementQty)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueOfColumn(COLUMNNAME_M_InventoryLine_ID, parent.M_InventoryLine_ID);
        //
        Set_ValueOfColumn(COLUMNNAME_M_AttributeSetInstance_ID, M_AttributeSetInstance_ID);
        this.MovementQty = MovementQty;
    } //	MInventoryLineMA

    /// <summary>
    /// String Representation (Java <c>toString</c>).
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MInventoryLineMA[");
        sb.Append("M_InventoryLine_ID=").Append(M_InventoryLine_ID)
            .Append(",M_AttributeSetInstance_ID=").Append(M_AttributeSetInstance_ID)
            .Append(", Qty=").Append(MovementQty)
            .Append("]");
        return sb.ToString();
    } //	toString
}
