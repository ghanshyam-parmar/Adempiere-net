using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Movement Material Allocation.
/// Line-for-line port of <c>org.compiere.model.MMovementLineMA</c> (174 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> →
/// <see cref="decimal"/>?; <c>java.util.ArrayList</c> → <see cref="List{T}"/>; <c>java.sql.PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> with
/// <see cref="SqlStatement.ExecuteReader"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>;
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>; <c>StringBuffer</c> → string concatenation
/// (the sibling <c>MInOutLineMA</c> convention); the inherited Java <c>log</c> field → the private
/// <see cref="s_log"/> logger (no instance logger on <see cref="PO"/>).</para>
/// <para>Parent type: <c>MMovementLine</c> is ported (staged in <c>Compiere.Model.Stage8</c>; the C# namespace is
/// <c>Compiere.Model</c>), so the parent constructor takes the real model unchanged.</para>
/// <para>Generated-base substitution: in the generated <c>X_M_MovementLineMA</c> the two key columns
/// <c>M_MovementLine_ID</c> and <c>M_AttributeSetInstance_ID</c> are getter-only properties, so Java's generated
/// <c>setM_MovementLine_ID</c>/<c>setM_AttributeSetInstance_ID</c> are written through the protected
/// <see cref="PO.Set_Value(string, object?)"/> value layer (what the Java setters do), the substitution
/// <c>MMovementLine</c>/<c>MInOutLineMA</c> use for the same case. <c>setMovementQty</c> maps to the
/// <c>MovementQty</c> property.</para>
/// <para>Known infrastructure gap (not introduced here, documented for <c>MInOutLineMA</c> too):
/// <c>M_MovementLineMA</c> is a composite-key table (<c>M_MovementLine_ID</c> + <c>M_AttributeSetInstance_ID</c>).
/// The ported <see cref="PO"/> supports only the single-key insert path, so saving a new allocation row is expected to
/// fail at the <see cref="PO"/> layer; the model logic (queries, deletes, constructors and representation) is ported as
/// in Java.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the two Java <c>try</c>/<c>catch</c>
/// blocks that close the statement become <c>using</c> declarations (the redundant second close block is therefore not
/// reproduced, as in the sibling <c>MInOutLineMA</c> port).</para>
/// <para>Callers that can now be rebased: <c>MMovement</c> (whose private <c>GetMovementLineMA</c>/
/// <c>CreateMovementLineMA</c>/<c>DeleteMovementLineMA</c> helpers make do with generated rows), <c>MMovementLine</c>
/// (<c>GetMovementLineMA</c>) and the <c>MTransaction</c>/posting paths that substitute <c>X_M_MovementLineMA</c>.</para>
/// </remarks>
public class MMovementLineMA : X_M_MovementLineMA
{
    /// <summary>Get Material Allocations for Line.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_MovementLine_ID">line.</param>
    /// <param name="trxName">trx.</param>
    /// <returns>allocations.</returns>
    public static MMovementLineMA[] Get(IDictionary<string, object?> ctx, int M_MovementLine_ID, string? trxName)
    {
        var list = new List<MMovementLineMA>();
        const string Sql = "SELECT * FROM M_MovementLineMA WHERE M_MovementLine_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [M_MovementLine_ID], trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MMovementLineMA(ctx, rs, trxName));
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, Sql, ex);
        }

        return [.. list];
    }

    /// <summary>Delete all Material Allocation for Movement.</summary>
    /// <param name="M_Movement_ID">movement.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>number of rows deleted or -1 for error.</returns>
    public static int DeleteMovementMA(int M_Movement_ID, string? trxName)
    {
        var sql = "DELETE FROM M_MovementLineMA ma WHERE EXISTS "
                  + "(SELECT * FROM M_MovementLine l WHERE l.M_MovementLine_ID=ma.M_MovementLine_ID"
                  + " AND M_Movement_ID=" + M_Movement_ID + ")";
        return DB.ExecuteUpdate(sql, parameters: null, trxName);
    }

    /// <summary>Delete all Material Allocation for Movement Line.</summary>
    /// <param name="M_MovementLine_ID">movement line.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>number of rows deleted or -1 for error.</returns>
    public static int DeleteMovementLineMA(int M_MovementLine_ID, string? trxName)
    {
        var sql = "DELETE FROM M_MovementLineMA WHERE M_MovementLine_ID=" + M_MovementLine_ID;
        return DB.ExecuteUpdate(sql, parameters: null, trxName);
    }

    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MMovementLineMA));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_MovementLineMA_ID">ignored.</param>
    /// <param name="trxName">trx.</param>
    public MMovementLineMA(IDictionary<string, object?> ctx, int M_MovementLineMA_ID, string? trxName)
        : base(ctx, M_MovementLineMA_ID, trxName)
    {
        if (M_MovementLineMA_ID != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MMovementLineMA(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">parent.</param>
    /// <param name="attributeSetInstanceId">asi.</param>
    /// <param name="movementQty">qty.</param>
    public MMovementLineMA(MMovementLine parent, int attributeSetInstanceId, decimal? movementQty)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_Value(COLUMNNAME_M_MovementLine_ID, parent.M_MovementLine_ID);
        //
        Set_Value(COLUMNNAME_M_AttributeSetInstance_ID, attributeSetInstanceId);
        MovementQty = movementQty;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MMovementLineMA[" + "M_MovementLine_ID=" + M_MovementLine_ID
           + ",M_AttributeSetInstance_ID=" + M_AttributeSetInstance_ID
           + ", Qty=" + MovementQty
           + "]";
}
