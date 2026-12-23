using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.MiniGrid;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Model of the (deprecated) "Create From RMA" form: lists the receipt lines of an RMA that have no RMA line yet and
/// creates the selected RMA lines. Port of <c>org.compiere.apps.form.CreateFromRMA</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CreateFromHelper</c> and is driven by the view <c>VCreateFromRMAUI</c> (which extends this class,
/// so Java's <c>protected</c> methods are reachable); the port keeps the same base class and the same visibility so the
/// view can be ported on top of it.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c> → <see cref="List{T}"/> of <see cref="List{T}"/> of
/// <see cref="object"/>?; <c>Vector&lt;String&gt;</c> → <see cref="List{T}"/> of <see cref="string"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with a positional parameter list and a <see cref="System.Data.Common.DbDataReader"/>; Java's 1-based ordinals become
/// 0-based reader ordinals and <c>rs.close()</c>/<c>pstmt.close()</c> become the <c>using</c> scopes. Java catches
/// <c>SQLException</c>; the ported statement validates its SQL with an <see cref="ArgumentException"/>, so the block
/// catches <see cref="Exception"/> (as the port's other query builders do).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>Boolean.FALSE</c> → <see cref="bool"/> <see langword="false"/>.</item>
/// <item><c>IMiniTable.getValueAt(int,int)</c> is not declared by the ported <see cref="IMiniTable"/>; the private
/// <see cref="GetValueAt"/> resolves it through <see cref="MiniTable"/>, the single implementation (the same substitution
/// as <c>CreateFromStatement</c>).</item>
/// <item><c>I_M_RMA.Table_ID</c> is the ported domain constant of the generated interface
/// <see cref="I_M_RMA"/>; <c>AdempiereException</c> is the ported <see cref="AdempiereException"/>.</item>
/// <item>Java's <c>IllegalStateException</c> for a failed RMA-line save has no distinct .NET counterpart; the port throws
/// <see cref="InvalidOperationException"/>, which is the exact mapping of that Java type.</item>
/// <item>Java's <c>MRMALine.setM_RMA_ID</c> is the ported <see cref="MRMALine.SetM_RMA_ID"/> (it writes the column
/// through <c>Set_ValueOfColumn</c>, as Java does); <c>setM_InOutLine_ID</c>/<c>setQty</c> are the ported row properties
/// and <c>setAD_Org_ID</c> becomes <c>Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, …)</c> because the ported
/// <c>X_M_RMALine.AD_Org_ID</c> is read-only. <c>rma.getCtx()</c>/<c>get_TrxName()</c>/<c>getAD_Org_ID()</c> are
/// <see cref="Compiere.Model.PO.GetCtx"/>/<see cref="Compiere.Model.PO.Get_TrxName"/>/<c>AD_Org_ID</c>.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java; the logger is inherited from
/// <see cref="CreateFromHelper"/>.</para>
/// </remarks>
public class CreateFromRMA : CreateFromHelper
{
    /// <summary>Record identifier the form was opened for (Java <c>m_Record_ID</c>).</summary>
    private int m_Record_ID;

    /// <summary>
    /// Validates the table and record the form was opened for (Java <c>validTable</c>).
    /// </summary>
    /// <param name="adTableId">the table the form is invoked from.</param>
    /// <param name="recordId">the RMA record.</param>
    /// <exception cref="AdempiereException">when the table is not <c>M_RMA</c> or the record id is not set.</exception>
    protected void ValidTable(int adTableId, int recordId)
    {
        //	Valid Table
        if (adTableId != I_M_RMA.Table_ID)
        {
            throw new AdempiereException("@AD_Table_ID@ @M_RMA_ID@ @NotFound@");
        }

        //	Valid Record Identifier
        if (recordId <= 0)
        {
            throw new AdempiereException("@SaveErrorRowNotFound@");
        }

        //	Default
        m_Record_ID = recordId;
    }

    /// <summary>
    /// Loads the receipt lines of the RMA that have no RMA line yet (Java <c>getRMAData</c>).
    /// </summary>
    /// <returns>the rows: selection, line, product name, ASI, qty entered, movement qty.</returns>
    protected List<List<object?>> GetRMAData()
    {
        var rma = new MRMA(Env.GetCtx(), m_Record_ID, null);
        var m_InOut_ID = rma.InOut_ID;

        var data = new List<List<object?>>();

        /*
         * 1 M_InOutLine_ID
         * 2 Line
         * 3 Product Name
         * 4 Qty Entered
         * 5 Movement Qty
         * 6 ASI
         */
        var sqlStmt = new StringBuilder();

        sqlStmt.Append("SELECT iol.M_InOutLine_ID, iol.Line, ");
        sqlStmt.Append("CASE WHEN iol.M_Product_ID IS NOT NULL THEN (Select p.Name from M_Product p where p.M_Product_ID = iol.M_Product_ID) END as ProductName, ");
        sqlStmt.Append("iol.QtyEntered, ");
        sqlStmt.Append("iol.movementQty, ");
        sqlStmt.Append("CASE WHEN iol.M_AttributeSetInstance_ID IS NOT NULL THEN (SELECT SerNo FROM M_AttributeSetInstance asi where asi.M_AttributeSetInstance_ID=iol.M_AttributeSetInstance_ID) END as ASI ");
        sqlStmt.Append("from M_InOutLine iol where M_InOut_ID=? ");
        sqlStmt.Append("and iol.M_InOutLine_ID not in (select rmal.M_InOutLine_ID from M_RMALine rmal where rmal.M_RMA_ID=?)");

        try
        {
            using var pstmt = DB.PrepareStatement(sqlStmt.ToString(), new object?[] { m_InOut_ID, m_Record_ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(7);
                line.Add(false);           //  0-Selection

                var lineKNPair = new KeyNamePair(rs.IsDBNull(0) ? 0 : rs.GetInt32(0), rs.IsDBNull(1) ? null : rs.GetString(1)); // 1-Line
                line.Add(lineKNPair);
                line.Add(rs.IsDBNull(2) ? null : rs.GetString(2)); //2-Product
                line.Add(rs.IsDBNull(5) ? null : rs.GetString(5)); //3-ASI

                var qtyEntered = rs.IsDBNull(3) ? (decimal?)null : rs.GetDecimal(3);
                var movementQty = rs.IsDBNull(4) ? (decimal?)null : rs.GetDecimal(4);

                line.Add(qtyEntered);  //4-Qty
                line.Add(movementQty); //5-Movement Qty

                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sqlStmt.ToString(), e);
        }

        return data;
    }

    /// <summary>
    /// Configures the columns of the selection table (Java <c>configureMiniTable</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    protected void ConfigureMiniTable(IMiniTable miniTable)
    {
        miniTable.SetColumnClass(0, typeof(bool), false);           //  0-Selection
        miniTable.SetColumnClass(1, typeof(string), true);          //  1-Line
        miniTable.SetColumnClass(2, typeof(string), true);          //  2-Product
        miniTable.SetColumnClass(3, typeof(string), true);          //  3-ASI
        miniTable.SetColumnClass(4, typeof(decimal), true);         //  4-Qty
        miniTable.SetColumnClass(5, typeof(decimal), true);         //  5-Delivered Qty

        //  Table UI
        miniTable.AutoSize();
    }

    /// <summary>
    /// Creates an RMA line for every checked receipt line (Java <c>save</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <returns>always <see langword="true"/> (Java throws when a line cannot be saved).</returns>
    public bool Save(IMiniTable miniTable, string? trxName)
    {
        log.Config("");
        var rma = new MRMA(Env.GetCtx(), m_Record_ID, trxName);

        for (var i = 0; i < miniTable.GetRowCount(); i++)
        {
            if (GetValueAt(miniTable, i, 0) is bool selected && selected)
            {
                var d = (decimal?)GetValueAt(miniTable, i, 5) ?? 0m;            //  5-Movement Qty
                var pp = GetValueAt(miniTable, i, 1) as KeyNamePair;            //  1-Line

                var inOutLineId = pp?.Key ?? 0;

                var rmaLine = new MRMALine(rma.GetCtx(), 0, rma.Get_TrxName());
                rmaLine.SetM_RMA_ID(m_Record_ID);
                rmaLine.M_InOutLine_ID = inOutLineId;
                rmaLine.Qty = d;
                //	Java: rmaLine.setAD_Org_ID(rma.getAD_Org_ID()) — the ported X_M_RMALine exposes AD_Org_ID read-only,
                //	so the column is written through Set_ValueOfColumn (the generated setter's role).
                rmaLine.Set_ValueOfColumn(X_M_RMALine.COLUMNNAME_AD_Org_ID, rma.AD_Org_ID);
                if (!rmaLine.Save())
                {
                    throw new InvalidOperationException("Could not create RMA Line");
                }
            }
        }

        rma.SaveEx();
        return true;
    }

    /// <summary>
    /// The column headers of the selection table (Java <c>getOISColumnNames</c>).
    /// </summary>
    /// <returns>the translated column names.</returns>
    protected List<string> GetOISColumnNames()
    {
        //  Header Info
        var columnNames = new List<string>(7)
        {
            Msg.GetMsg(Env.GetCtx(), "Select"),
            "Line",
            Msg.Translate(Env.GetCtx(), "M_Product_ID"),
            "ASI",
            Msg.Translate(Env.GetCtx(), "Quantity"),
            Msg.GetElement(Env.GetCtx(), "QtyDelivered", false),
        };

        return columnNames;
    }

    /// <summary>
    /// The RMA's business partner, or 0 when no record is loaded (Java <c>getC_BPartner_ID</c>).
    /// </summary>
    /// <returns>the business partner id.</returns>
    protected int GetC_BPartner_ID()
    {
        if (m_Record_ID <= 0)
        {
            return 0;
        }

        //	For other
        var rma = new MRMA(Env.GetCtx(), m_Record_ID, null);
        //	Default
        return rma.C_BPartner_ID;
    }

    /// <summary>
    /// Reads a cell of the selection table (substitute for the <c>getValueAt</c> that the ported
    /// <see cref="IMiniTable"/> does not declare).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the cell value.</returns>
    /// <exception cref="NotSupportedException">when the table is not a <see cref="MiniTable"/>.</exception>
    private static object? GetValueAt(IMiniTable miniTable, int row, int column)
    {
        if (miniTable is MiniTable table)
        {
            return table.GetValueAt(row, column);
        }

        throw new NotSupportedException(
            "IMiniTable.getValueAt is not declared by the ported IMiniTable; pass a MiniGrid.MiniTable.");
    }
}
