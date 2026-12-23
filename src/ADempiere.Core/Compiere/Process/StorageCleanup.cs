using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Storage Cleanup (move negative on-hand stock to the locations that hold it).
/// Line-for-line port of <c>org.compiere.process.StorageCleanup</c> (302 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions (port-wide conventions):</b></para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>PreparedStatement</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>pstmt.setInt(n, ...)</c> → the positional parameter list.</item>
/// <item><c>Env.getAD_Client_ID(getCtx())</c> → <see cref="Env.GetAD_Client_ID"/>; <c>Env.ZERO</c> → <c>0m</c>
/// (the port has no <c>Env.ZERO</c> constant); <c>BigDecimal.signum()</c> → comparison with <c>0m</c>;
/// <c>negate()</c> → unary minus; <c>subtract</c> → <c>-=</c>.</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> → <see cref="DB.ExecuteUpdate"/> with a null parameter list and the
/// same transaction; the <c>DB.close(rs, pstmt)</c> calls in the Java <c>finally</c> blocks, followed by nulling both
/// locals, become <c>using</c> declarations that dispose the reader and the statement exactly once.</item>
/// <item><c>java.util.logging.Level.SEVERE</c> → <see cref="LogLevel.Severe"/>; <c>log.info</c>/<c>log.warning</c> →
/// <see cref="CLogger.Info"/>/<see cref="CLogger.Warning"/>; <c>addLog(..., new BigDecimal(lines), ...)</c> →
/// <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/> with the <see cref="int"/> line count (implicitly
/// converted).</item>
/// <item><c>MMovement.ACTION_Complete</c> → <see cref="DocAction.ACTION_Complete"/>: the Java constant is inherited by
/// <c>MMovement</c> from the <c>DocAction</c> interface, which C# does not do, so the interface constant is used; the
/// Java <c>processIt(...)</c> becomes the ported <c>ProcessIt(string)</c>. <c>saveEx()</c> → <c>SaveEx()</c>.</item>
/// <item><c>MMovement.DOCSTATUS_AD_Reference_ID</c> is not emitted by the C# domain generator; it is declared here as
/// <see cref="DOCSTATUS_AD_Reference_ID"/> with the Java value (<c>131</c>, from <c>X_M_Movement.java</c>).</item>
/// <item>The generated C# <c>M_MovementLine.M_AttributeSetInstanceTo_ID</c> property is getter-only, so Java's
/// generated <c>setM_AttributeSetInstanceTo_ID</c> is written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> —
/// the public equivalent already used for the same column by the ported <c>ReplenishReport</c> process. Java's overridden
/// setters keep their Java names in the port (<c>SetM_Locator_ID</c>, <c>SetM_LocatorTo_ID</c>,
/// <c>SetMovementQty</c>), and the remaining generated setters (<c>setM_Product_ID</c>,
/// <c>setM_AttributeSetInstance_ID</c>, <c>setLine</c>, <c>setC_DocType_ID</c>, <c>setDescription</c>,
/// <c>setAD_Org_ID</c>) are the generated properties of the C# rows. <c>M_Movement.AD_Org_ID</c> is getter-only too, so
/// that one column is written through <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.</item>
/// <item>Java dereferences the results of <c>MStorage.get</c>, <c>MLocator.getDefault</c> and <c>getName()</c> without a
/// null test (a <c>NullPointerException</c> when they are missing); the port passes the loaded values with the
/// null-forgiving operator so the same failure surfaces at the same point. <c>MStorage.get</c> itself returns
/// <see langword="null"/> exactly when Java returns null.</item>
/// <item>Java's checked <c>Exception</c> has no counterpart; the <c>catch</c> blocks catch <see cref="Exception"/>, as the
/// port does everywhere.</item>
/// </list>
/// <para><b>Omitted Java members:</b> <c>serialVersionUID</c> (no Java serialization) and the commented-out SQL fragments
/// in <c>doIt</c>/<c>getSources</c> are kept as comments next to the SQL they belong to.</para>
/// <para><b>Note on the reader loop:</b> the <c>M_Storage</c> source rows are still constructed from the open reader,
/// exactly as Java does (<c>new MStorage(getCtx(), rs, get_TrxName())</c> reads the current row); <see cref="Move"/> then
/// runs its own statements, as in Java.</para>
/// </remarks>
public class StorageCleanup : SvrProcess
{
    /// <summary>Reference id of the DocStatus list (Java <c>MMovement.DOCSTATUS_AD_Reference_ID</c>).</summary>
    private const int DOCSTATUS_AD_Reference_ID = 131;

    /// <summary>Movement Document Type.</summary>
    private int p_C_DocType_ID;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() == null)
            {
                //	Java's empty statement: no value to read for this parameter.
            }
            else if (name == "C_DocType_ID")
            {
                p_C_DocType_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Info message.</returns>
    protected override string? DoIt()
    {
        log.Info("");
        //	Clean up empty Storage
        var sql = "DELETE FROM M_Storage "
                  + "WHERE QtyOnHand = 0 AND QtyReserved = 0 AND QtyOrdered = 0"
                  + " AND Created < SysDate-3";
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        log.Info("Delete Empty #" + no);

        //
        sql = "SELECT * "
              + "FROM M_Storage s "
              + "WHERE AD_Client_ID = ?"
              + " AND QtyOnHand < 0"
              //	Instance Attribute
              //	+ " AND EXISTS (SELECT * FROM M_Product p"
              //		+ " INNER JOIN M_AttributeSet mas ON (p.M_AttributeSet_ID=mas.M_AttributeSet_ID) "
              //		+ "WHERE s.M_Product_ID=p.M_Product_ID AND mas.IsInstanceAttribute='Y')"
              //	Stock in same location
              + " AND EXISTS (SELECT * FROM M_Storage sl "
              + "WHERE sl.QtyOnHand > 0"
              + " AND s.M_Product_ID=sl.M_Product_ID"
              + " AND s.M_Locator_ID=sl.M_Locator_ID)"
              //	Stock in same Warehouse
              + " AND EXISTS (SELECT * FROM M_Storage sw"
              + " INNER JOIN M_Locator swl ON (sw.M_Locator_ID=swl.M_Locator_ID), M_Locator sl "
              + "WHERE sw.QtyOnHand > 0"
              + " AND s.M_Product_ID=sw.M_Product_ID"
              + " AND s.M_Locator_ID=sl.M_Locator_ID"
              + " AND sl.M_Warehouse_ID=swl.M_Warehouse_ID)";
        var lines = 0;
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql,
                [Env.GetAD_Client_ID(GetCtx())], Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                lines += Move(new MStorage(GetCtx(), resultSet, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //	Java's finally calls DB.close(rs, pstmt); the using declarations above dispose them.
        return "#" + lines;
    }	//	doIt

    /// <summary>
    /// Move stock to location.
    /// </summary>
    /// <param name="target">Target storage.</param>
    /// <returns>Number of movements.</returns>
    private int Move(MStorage target)
    {
        log.Info(target.ToString());
        var qty = -(target.QtyOnHand ?? 0m);

        var sources = GetSources(target.M_Product_ID, target.M_Locator_ID);
        MMovement mh;
        if (sources.Length > 0)
        {
            //	Create Movement
            mh = new MMovement(GetCtx(), 0, Get_TrxName());
            mh.Set_ValueOfColumn(X_M_Movement.COLUMNNAME_AD_Org_ID, target.AD_Org_ID);
            mh.C_DocType_ID = p_C_DocType_ID;
            mh.Description = GetName();
            if (!mh.Save())
            {
                return 0;
            }
        }
        else
        {
            // No available sources
            return 0;
        }

        var lines = 0;
        for (var i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            //	Movement Line
            var ml = new MMovementLine(mh);
            ml.M_Product_ID = target.M_Product_ID;
            ml.SetM_LocatorTo_ID(target.M_Locator_ID);
            ml.Set_ValueOfColumn(X_M_MovementLine.COLUMNNAME_M_AttributeSetInstanceTo_ID,
                target.M_AttributeSetInstance_ID);
            //	From
            ml.SetM_Locator_ID(source.M_Locator_ID);
            ml.M_AttributeSetInstance_ID = source.M_AttributeSetInstance_ID;

            var qtyMove = qty;
            if (qtyMove > (source.QtyOnHand ?? 0m))
            {
                qtyMove = source.QtyOnHand ?? 0m;
            }

            ml.SetMovementQty(qtyMove);
            //
            lines++;
            ml.Line = lines * 10;
            if (!ml.Save())
            {
                return 0;
            }

            qty -= qtyMove;
            if (qty <= 0m)
            {
                break;
            }
        }	//	for all movements

        //	Process
        mh.ProcessIt(DocAction.ACTION_Complete);
        mh.SaveEx();

        AddLog(0, null, lines, "@M_Movement_ID@ " + mh.GetDocumentNo() + " ("
                                 + MRefList.Get(GetCtx(), DOCSTATUS_AD_Reference_ID, mh.GetDocStatus(), Get_TrxName())
                                 + ")");

        EliminateReservation(target);
        return lines;
    }	//	move

    /// <summary>
    /// Eliminate Reserved/Ordered.
    /// </summary>
    /// <param name="target">Target storage.</param>
    private void EliminateReservation(MStorage target)
    {
        //	Negative Ordered / Reserved Qty
        if ((target.QtyReserved ?? 0m) != 0m || (target.QtyOrdered ?? 0m) != 0m)
        {
            var locatorId = target.M_Locator_ID;
            var storage0 = MStorage.Get(GetCtx(), locatorId,
                target.M_Product_ID, 0, Get_TrxName());
            if (storage0 is null)
            {
                //	Java dereferences the default locator without a null test (a NullPointerException when missing).
                var defaultLoc = MLocator.GetDefault(GetCtx(), locatorId)!;
                if (locatorId != defaultLoc.M_Locator_ID)
                {
                    locatorId = defaultLoc.M_Locator_ID;
                    storage0 = MStorage.Get(GetCtx(), locatorId,
                        target.M_Product_ID, 0, Get_TrxName());
                }
            }

            if (storage0 is not null)
            {
                var reserved = 0m;
                var ordered = 0m;
                if ((target.QtyReserved ?? 0m) + (storage0.QtyReserved ?? 0m) >= 0m)
                {
                    reserved = target.QtyReserved ?? 0m;		//	negative
                }

                if ((target.QtyOrdered ?? 0m) + (storage0.QtyOrdered ?? 0m) >= 0m)
                {
                    ordered = target.QtyOrdered ?? 0m;		//	negative
                }

                //	Eliminate Reservation
                if (reserved != 0m || ordered != 0m)
                {
                    if (MStorage.Add(GetCtx(), target.GetM_Warehouse_ID(), target.M_Locator_ID,
                            target.M_Product_ID,
                            target.M_AttributeSetInstance_ID, target.M_AttributeSetInstance_ID,
                            0m, -reserved, -ordered, Get_TrxName()))
                    {
                        if (MStorage.Add(GetCtx(), storage0.GetM_Warehouse_ID(), storage0.M_Locator_ID,
                                storage0.M_Product_ID,
                                storage0.M_AttributeSetInstance_ID, storage0.M_AttributeSetInstance_ID,
                                0m, reserved, ordered, Get_TrxName()))
                        {
                            log.Info("Reserved=" + reserved + ",Ordered=" + ordered);
                        }
                        else
                        {
                            log.Warning("Failed Storage0 Update");
                        }
                    }
                    else
                    {
                        log.Warning("Failed Target Update");
                    }
                }
            }
        }
    }	//	eliminateReservation

    /// <summary>
    /// Get Storage Sources.
    /// </summary>
    /// <param name="M_Product_ID">Product.</param>
    /// <param name="M_Locator_ID">Locator.</param>
    /// <returns>Sources.</returns>
    private MStorage[] GetSources(int M_Product_ID, int M_Locator_ID)
    {
        var list = new List<MStorage>();
        var sql = "SELECT * "
                  + "FROM M_Storage s "
                  + "WHERE QtyOnHand > 0"
                  + " AND M_Product_ID=?"
                  //	Empty ASI or ASI with no attribute set
                  + " AND (M_AttributeSetInstance_ID=0"
                  + "  OR EXISTS (SELECT * FROM M_AttributeSetInstance asi"
                  + " 	RIGHT OUTER JOIN M_AttributeSet mas ON (asi.M_AttributeSet_ID = mas.M_AttributeSet_ID)"
                  + " 	WHERE s.M_AttributeSetInstance_ID=asi.M_AttributeSetInstance_ID"
                  + " 	AND (mas.M_AttributeSet_ID IS NULL OR mas.isinstanceattribute = 'N')))"
                  //	+ " OR EXISTS (SELECT * FROM M_AttributeSetInstance asi "
                  //	+ "WHERE s.M_AttributeSetInstance_ID=asi.M_AttributeSetInstance_ID"
                  //	+ " AND (asi.M_AttributeSet_ID = 0 OR asi.M_AttributeSet_ID IS NULL)) )"
                  //	Stock in same Warehouse
                  + " AND EXISTS (SELECT * FROM M_Locator sl, M_Locator x "
                  + "WHERE s.M_Locator_ID=sl.M_Locator_ID"
                  + " AND x.M_Locator_ID=?"
                  + " AND sl.M_Warehouse_ID=x.M_Warehouse_ID) "
                  + "ORDER BY M_AttributeSetInstance_ID";
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql,
                [M_Product_ID, M_Locator_ID], Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                list.Add(new MStorage(GetCtx(), resultSet, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //	Java's finally calls DB.close(rs, pstmt) and then builds the array with list.toArray().
        return [.. list];
    }	//	getSources
}	//	StorageCleanup
