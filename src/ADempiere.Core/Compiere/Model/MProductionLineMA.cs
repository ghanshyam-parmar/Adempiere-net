using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Production Line Material Allocation.
/// Line-for-line port of <c>org.compiere.model.MProductionLineMA</c> (96 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> → <see cref="decimal"/> (the generated
/// <c>MovementQty</c> column is <see cref="decimal"/>?); <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/>
/// declares no <c>ZERO</c>); <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; Java's
/// <c>finally { DB.close(rs, pstmt); }</c> → <c>using</c> disposal of the ported <see cref="SqlStatement"/> and
/// reader, as in the ported <see cref="MChat"/>.</para>
/// <para><b>Generated-base substitutions</b>: Java's generated <c>X_M_ProductionLineMA</c> exposes
/// <c>setM_AttributeSetInstance_ID</c>, <c>setM_ProductionLine_ID</c> and <c>setAD_Org_ID</c>. In the C# generated
/// row those three columns are getter-only, so the same no-check writes go through the public
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (house rule for getter-only columns);
/// <c>setMovementQty</c> keeps its generated property setter.</para>
/// <para><b>Absent navigation/load helpers</b>: Java's <c>MTable.get(ctx, Table_Name).createQuery(where, trxName)</c>
/// is the ported <see cref="MTable.CreateQuery(string?, string?)"/> on the same <see cref="MTable"/> row (the C#
/// <see cref="Query"/> constructor would query the same table); Java's <c>firstOnly()</c> is
/// <see cref="Query.First{T}()"/>.</para>
/// <para><b>Logger</b>: Java initialises <c>s_log</c> with <c>CLogger.getCLogger(MInventoryLineMA.class)</c> — a logger
/// named after the <em>other</em> (unported) model class. <c>MInventoryLineMA</c> is absent from the port, so the port
/// takes the logger of this class (the only difference is the logger name in the log output; both loggers write the same
/// error record).</para>
/// <para><b>No Java member is omitted</b>; <c>serialVersionUID</c> and the Java <c>// TODO Auto-generated constructor
/// stub</c> comments have no counterpart.</para>
/// </remarks>
public class MProductionLineMA : X_M_ProductionLineMA
{
    /// <summary>Logger (Java <c>s_log</c>; see the class remarks for the substituted logger name).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MProductionLineMA));

    /// <summary>Standard Constructor (Java <c>MProductionLineMA(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_ProductionLineMA_ID">ID.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductionLineMA(IDictionary<string, object?> ctx, int M_ProductionLineMA_ID, string? trxName)
        : base(ctx, M_ProductionLineMA_ID, trxName)
    {
    }

    /// <summary>Load Constructor (Java <c>MProductionLineMA(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductionLineMA(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor (Java <c>MProductionLineMA(MProductionLine, int, BigDecimal)</c>).</summary>
    /// <param name="parent">Production line.</param>
    /// <param name="asi">Attribute set instance.</param>
    /// <param name="qty">Movement quantity.</param>
    public MProductionLineMA(MProductionLine parent, int asi, decimal qty)
        : base(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_M_AttributeSetInstance_ID, asi);
        Set_ValueOfColumn(COLUMNNAME_M_ProductionLine_ID, parent.GetID());
        MovementQty = qty;
        Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, parent.AD_Org_ID);
    }

    /// <summary>
    /// Get Material Allocation for a line and attribute set instance, creating an empty one when absent
    /// (Java <c>get(MProductionLine, int)</c>).
    /// </summary>
    /// <param name="parent">Production line.</param>
    /// <param name="asi">Attribute set instance.</param>
    /// <returns>The existing or new allocation.</returns>
    public static MProductionLineMA Get(MProductionLine parent, int asi)
    {
        const string Where = " M_ProductionLine_ID = ? AND M_AttributeSetInstance_ID = ? ";

        var lineMA = MTable.Get(parent.GetCtx(), Table_Name)!
            .CreateQuery(Where, parent.Get_TrxName())
            .SetParameters(parent.M_ProductionLine_ID, asi)
            .First<MProductionLineMA>();

        if (lineMA is not null)
        {
            return lineMA;
        }

        return new MProductionLineMA(parent, asi, 0m);
    }

    /// <summary>
    /// Get Material Allocations for a production line (Java <c>get(Properties, int, String)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_ProductionLine_ID">Production line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Allocations of the line (empty array when none / on error).</returns>
    public static MProductionLineMA[] Get(IDictionary<string, object?> ctx, int M_ProductionLine_ID, string? trxName)
    {
        var list = new List<MProductionLineMA>();
        const string Sql = "SELECT * FROM M_ProductionLineMA WHERE M_ProductionLine_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [M_ProductionLine_ID], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MProductionLineMA(ctx, reader, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return list.ToArray();
    }
}
