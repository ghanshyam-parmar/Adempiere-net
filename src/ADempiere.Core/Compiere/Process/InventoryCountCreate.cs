using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Inventory Count List with current Book value.
/// Port of <c>org.compiere.process.InventoryCountCreate</c> (425 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> declares no arithmetic constants);
/// <c>BigDecimal.signum()</c>/<c>compareTo</c> → comparison with <c>0m</c>; <c>String.trim().length()</c> →
/// <see cref="string.Trim()"/> and <see cref="string.Length"/>.</item>
/// <item><c>PreparedStatement</c> with <c>setInt</c>/<c>setString</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>
/// with a positional parameter array (the port binds parameters when the statement is created). <c>Statement</c> of the
/// category tree query → the same call without parameters.</item>
/// <item><c>ResultSet</c> → <see cref="DbDataReader"/>; JDBC's 1-based indexes are 0-based here and JDBC's
/// <c>getInt</c>/<c>getBigDecimal</c> NULL behaviour (0/null) is supplied by the <see cref="JdbcRead"/> helpers.</item>
/// <item>Java keeps the <c>ResultSet</c> of the line query open while it inserts inventory lines; ADO.NET allows a
/// single active reader per connection, so the rows are materialized first and then processed in the same order.
/// Java's second <c>try</c>/<c>catch</c> that only closes the statement is omitted: the <c>using</c> declarations of the
/// ported block dispose the reader and the statement at the same point.</item>
/// <item><c>AdempiereSystemError</c> is not ported as a separate type; the failures are thrown as
/// <see cref="AdempiereException"/> with the same message (the same substitution the sibling process ports use).
/// <c>java.util.Vector</c> → <see cref="List{T}"/>; the raw <c>Iterator</c> loop → <c>foreach</c>.</item>
/// <item><c>SQLException</c>/checked exceptions have no counterpart; the blocks keep Java's catches as
/// <see cref="Exception"/>.</item>
/// </list>
/// <para>Absent classes (never invented here; the generated rows replace them):</para>
/// <list type="bullet">
/// <item><c>MInventoryLineMA</c>: <see cref="NewInventoryLineMA"/> creates the generated
/// <see cref="X_M_InventoryLineMA"/> with the client/organization of the line and the line id, attribute set instance
/// and movement quantity Java's <c>new MInventoryLineMA(line, asi, qty)</c> assigns. (<c>MInventoryLine</c> itself is
/// ported in <c>Compiere.Model</c>, so the parent constructor, <c>SetQtyCount</c> UOM rounding, the line numbering and
/// the before-save validation are the real model's; the model has no public <c>setQtyBook</c> because the generated
/// <c>QtyBook</c> is getter-only, so that column is written with <see cref="PO.Set_ValueOfColumn"/>, its public
/// counterpart).</item>
/// <item><c>MAttributeSet.isInstanceAttribute()</c>: the generated column is read as
/// <c>IsInstanceAttribute == "Y"</c>.</item>
/// </list>
/// <para>Omitted Java members: none functional. The nested <see cref="SimpleTreeNode"/> helper keeps Java's two getters
/// and the same loop-detection behaviour.</para>
/// </remarks>
public class InventoryCountCreate : SvrProcess
{
    /// <summary>Physical Inventory Parameter.</summary>
    private int p_M_Inventory_ID;

    /// <summary>Physical Inventory.</summary>
    private MInventory? m_inventory;

    /// <summary>Locator Parameter.</summary>
    private int p_M_Locator_ID;

    /// <summary>Locator Parameter.</summary>
    private string? p_LocatorValue;

    /// <summary>Product Parameter.</summary>
    private string? p_ProductValue;

    /// <summary>Product Category Parameter.</summary>
    private int p_M_Product_Category_ID;

    /// <summary>Qty Range Parameter.</summary>
    private string? p_QtyRange;

    /// <summary>Update to What.</summary>
    private bool p_InventoryCountSetZero;

    /// <summary>Delete Parameter.</summary>
    private bool p_DeleteOld;

    /// <summary>Vendor Parameter.</summary>
    private int p_C_BPartner_ID;

    /// <summary>Inventory Line.</summary>
    private MInventoryLine? m_line;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        for (var i = 0; i < parameters.Length; i++)
        {
            var name = parameters[i].GetParameterName();
            if (parameters[i].GetParameter() is null)
            {
                // Java skips parameters without a value.
            }
            else if (name == "M_Locator_ID")
            {
                p_M_Locator_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "LocatorValue")
            {
                p_LocatorValue = parameters[i].GetParameterAsString();
            }
            else if (name == "ProductValue")
            {
                p_ProductValue = parameters[i].GetParameterAsString();
            }
            else if (name == "M_Product_Category_ID")
            {
                p_M_Product_Category_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "QtyRange")
            {
                p_QtyRange = parameters[i].GetParameterAsString();
            }
            else if (name == "InventoryCountSet")
            {
                p_InventoryCountSetZero = parameters[i].GetParameterAsString() == "Z";
            }
            else if (name == "DeleteOld")
            {
                p_DeleteOld = parameters[i].GetParameterAsString() == "Y";
            }
            else if (name == "C_BPartner_ID")
            {
                p_C_BPartner_ID = parameters[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_M_Inventory_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("M_Inventory_ID=" + p_M_Inventory_ID
                 + ", M_Locator_ID=" + p_M_Locator_ID + ", LocatorValue=" + p_LocatorValue
                 + ", ProductValue=" + p_ProductValue
                 + ", M_Product_Category_ID=" + p_M_Product_Category_ID
                 + ", QtyRange=" + p_QtyRange + ", DeleteOld=" + p_DeleteOld
                 + ", Vendor=" + p_C_BPartner_ID);
        m_inventory = new MInventory(GetCtx(), p_M_Inventory_ID, Get_TrxName());
        var inventory = m_inventory;
        if (inventory.GetID() == 0)
        {
            //	Java: throw new AdempiereSystemError ("Not found: M_Inventory_ID=" + p_M_Inventory_ID);
            throw new AdempiereException("Not found: M_Inventory_ID=" + p_M_Inventory_ID);
        }

        if (inventory.Processed == "Y") //	Java: m_inventory.isProcessed()
        {
            //	Java: throw new AdempiereSystemError ("@M_Inventory_ID@ @Processed@");
            throw new AdempiereException("@M_Inventory_ID@ @Processed@");
        }

        //
        if (p_DeleteOld)
        {
            //Added Line by armen
            var sql1 = "DELETE FROM M_InventoryLineMA ma WHERE EXISTS "
                       + "(SELECT * FROM M_InventoryLine l WHERE l.M_InventoryLine_ID=ma.M_InventoryLine_ID"
                       + " AND Processed='N' AND M_Inventory_ID=" + p_M_Inventory_ID + ")";
            var no1 = DB.ExecuteUpdate(sql1, parameters: null, trxName: Get_TrxName());
            log.Fine("doIt - Deleted MA #" + no1);
            //End of Added Line

            var deleteSql = "DELETE M_InventoryLine WHERE Processed='N' "
                            + "AND M_Inventory_ID=" + p_M_Inventory_ID;
            var no = DB.ExecuteUpdate(deleteSql, parameters: null, trxName: Get_TrxName());
            log.Fine("doIt - Deleted #" + no);
        }

        //	Create Null Storage records
        if (p_QtyRange is not null && p_QtyRange == "=")
        {
            var sql = new StringBuilder("INSERT INTO M_Storage ")
                .Append("(AD_Client_ID, AD_Org_ID, IsActive, Created, CreatedBy, Updated, UpdatedBy,")
                .Append(" M_Locator_ID, M_Product_ID, M_AttributeSetInstance_ID,")
                .Append(" QtyOnHand, QtyReserved, QtyOrdered, DateLastInventory) ")
                .Append("SELECT l.AD_CLIENT_ID, l.AD_ORG_ID, 'Y', SysDate, 0,SysDate, 0,")
                .Append(" l.M_Locator_ID, p.M_Product_ID, 0,")
                .Append(" 0,0,0,null ")
                .Append("FROM M_Locator l")
                .Append(" INNER JOIN M_Product p ON (l.AD_Client_ID=p.AD_Client_ID) ")
                .Append("WHERE l.M_Warehouse_ID=").Append(inventory.M_Warehouse_ID);
            if (p_M_Locator_ID != 0)
            {
                sql.Append(" AND l.M_Locator_ID=").Append(p_M_Locator_ID);
            }

            sql.Append(" AND l.IsDefault='Y'")
                .Append(" AND p.IsActive='Y' AND p.IsStocked='Y' and p.ProductType='I'")
                .Append(" AND NOT EXISTS (SELECT * FROM M_Storage s")
                .Append(" INNER JOIN M_Locator sl ON (s.M_Locator_ID=sl.M_Locator_ID) ")
                .Append("WHERE sl.M_Warehouse_ID=l.M_Warehouse_ID")
                .Append(" AND s.M_Product_ID=p.M_Product_ID)");
            var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("'0' Inserted #" + no);
        }

        var lineSql = new StringBuilder(
            "SELECT DISTINCT s.M_Product_ID, s.M_Locator_ID, s.M_AttributeSetInstance_ID,"
            + " s.QtyOnHand, p.M_AttributeSet_ID "
            + "FROM M_Product p"
            + " INNER JOIN M_Storage s ON (s.M_Product_ID=p.M_Product_ID)"
            + " INNER JOIN M_Locator l ON (s.M_Locator_ID=l.M_Locator_ID) "
            + " LEFT JOIN M_Product_PO ppo ON (p.M_Product_ID=ppo.M_Product_ID) "
            + "WHERE l.M_Warehouse_ID=?"
            + " AND p.IsActive='Y' AND p.IsStocked='Y' and p.ProductType='I'");
        //
        if (p_M_Locator_ID != 0)
        {
            lineSql.Append(" AND s.M_Locator_ID=?");
        }

        //
        if (p_LocatorValue is not null &&
            (p_LocatorValue.Trim().Length == 0 || p_LocatorValue == "%"))
        {
            p_LocatorValue = null;
        }

        if (p_LocatorValue is not null)
        {
            lineSql.Append(" AND UPPER(l.Value) LIKE ?");
        }

        //
        if (p_ProductValue is not null &&
            (p_ProductValue.Trim().Length == 0 || p_ProductValue == "%"))
        {
            p_ProductValue = null;
        }

        if (p_ProductValue is not null)
        {
            lineSql.Append(" AND UPPER(p.Value) LIKE ?");
        }

        //
        if (p_M_Product_Category_ID != 0)
        {
            lineSql.Append(" AND p.M_Product_Category_ID IN (")
                .Append(GetSubCategoryWhereClause(p_M_Product_Category_ID)).Append(")");
        }

        //
        if (p_C_BPartner_ID != 0)
        {
            lineSql.Append(" AND ppo.C_BPartner_ID = ").Append(p_C_BPartner_ID).Append(" ");
        }

        //	Do not overwrite existing records
        if (!p_DeleteOld)
        {
            lineSql.Append(" AND NOT EXISTS (SELECT * FROM M_InventoryLine il "
                           + "WHERE il.M_Inventory_ID=?"
                           + " AND il.M_Product_ID=s.M_Product_ID"
                           + " AND il.M_Locator_ID=s.M_Locator_ID"
                           + " AND COALESCE(il.M_AttributeSetInstance_ID,0)=COALESCE(s.M_AttributeSetInstance_ID,0))");
        }

        //	+ " AND il.M_AttributeSetInstance_ID=s.M_AttributeSetInstance_ID)");
        //
        lineSql.Append(" ORDER BY s.M_Locator_ID, s.M_Product_ID, s.QtyOnHand DESC");	//	Locator/Product

        //
        var count = 0;
        try
        {
            var parameters = new List<object?>();
            parameters.Add(inventory.M_Warehouse_ID);
            if (p_M_Locator_ID != 0)
            {
                parameters.Add(p_M_Locator_ID);
            }

            if (p_LocatorValue is not null)
            {
                parameters.Add(p_LocatorValue.ToUpperInvariant());
            }

            if (p_ProductValue is not null)
            {
                parameters.Add(p_ProductValue.ToUpperInvariant());
            }

            if (!p_DeleteOld)
            {
                parameters.Add(p_M_Inventory_ID);
            }

            var rows = new List<(int M_Product_ID, int M_Locator_ID, int M_AttributeSetInstance_ID,
                decimal? QtyOnHand, int M_AttributeSet_ID)>();
            using (var pstmt = DB.PrepareStatement(lineSql.ToString(), parameters, Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    rows.Add((JdbcRead.GetInt(rs, 0), JdbcRead.GetInt(rs, 1), JdbcRead.GetInt(rs, 2),
                        JdbcRead.GetDecimal(rs, 3), JdbcRead.GetInt(rs, 4)));
                }
            }

            foreach (var row in rows)
            {
                var M_Product_ID = row.M_Product_ID;
                var M_Locator_ID = row.M_Locator_ID;
                var M_AttributeSetInstance_ID = row.M_AttributeSetInstance_ID;
                var QtyOnHand = row.QtyOnHand ?? 0m;
                var M_AttributeSet_ID = row.M_AttributeSet_ID;
                //
                var compare = QtyOnHand.CompareTo(0m);
                if (p_QtyRange is null
                    || (p_QtyRange == ">" && compare > 0)
                    || (p_QtyRange == "<" && compare < 0)
                    || (p_QtyRange == "=" && compare == 0)
                    || (p_QtyRange == "N" && compare != 0))
                {
                    count += CreateInventoryLine(M_Locator_ID, M_Product_ID,
                        M_AttributeSetInstance_ID, QtyOnHand, M_AttributeSet_ID);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, lineSql.ToString(), e);
        }

        //	Set Count to Zero
        if (p_InventoryCountSetZero)
        {
            var sql1 = "UPDATE M_InventoryLine l "
                       + "SET QtyCount=0 "
                       + "WHERE M_Inventory_ID=" + p_M_Inventory_ID;
            var no = DB.ExecuteUpdate(sql1, parameters: null, trxName: Get_TrxName());
            log.Info("Set Cont to Zero=" + no);
        }

        //
        return "@M_InventoryLine_ID@ - #" + count;
    }   //	doIt

    /// <summary>
    /// Create/Add to Inventory Line.
    /// </summary>
    /// <param name="M_Locator_ID">Locator.</param>
    /// <param name="M_Product_ID">Product.</param>
    /// <param name="M_AttributeSetInstance_ID">Attribute set instance.</param>
    /// <param name="QtyOnHand">Quantity on hand.</param>
    /// <param name="M_AttributeSet_ID">Attribute set.</param>
    /// <returns>Lines added.</returns>
    private int CreateInventoryLine(int M_Locator_ID, int M_Product_ID,
        int M_AttributeSetInstance_ID, decimal QtyOnHand, int M_AttributeSet_ID)
    {
        //	Java would throw a NullPointerException here if the header had not been loaded; doIt validated it.
        var inventory = m_inventory!;
        var oneLinePerASI = false;
        if (M_AttributeSet_ID != 0)
        {
            var mas = MAttributeSet.Get(GetCtx(), M_AttributeSet_ID);
            //	Java: mas.isInstanceAttribute()
            oneLinePerASI = mas is not null && mas.IsInstanceAttribute == "Y";
        }

        if (oneLinePerASI)
        {
            var singleLine = new MInventoryLine(inventory, M_Locator_ID,
                M_Product_ID, M_AttributeSetInstance_ID,
                QtyOnHand, QtyOnHand);		//	book/count
            if (singleLine.Save())
            {
                return 1;
            }

            return 0;
        }

        if (QtyOnHand == 0m) //	Java: QtyOnHand.signum() == 0
        {
            M_AttributeSetInstance_ID = 0;
        }

        if (m_line is not null
            && m_line.M_Locator_ID == M_Locator_ID
            && m_line.M_Product_ID == M_Product_ID)
        {
            if (QtyOnHand == 0m)
            {
                return 0;
            }

            //	Same ASI (usually 0)
            if (m_line.M_AttributeSetInstance_ID == M_AttributeSetInstance_ID)
            {
                m_line.Set_ValueOfColumn(MInventoryLine.COLUMNNAME_QtyBook,
                    (m_line.QtyBook ?? 0m) + QtyOnHand);
                m_line.SetQtyCount((m_line.QtyCount ?? 0m) + QtyOnHand);
                m_line.SaveEx();
                return 0;
            }

            //	Save Old Line info
            if (m_line.M_AttributeSetInstance_ID != 0)
            {
                var maOld = NewInventoryLineMA(m_line,
                    m_line.M_AttributeSetInstance_ID, m_line.QtyBook ?? 0m);
                maOld.Save(Get_TrxName());
            }

            m_line.M_AttributeSetInstance_ID = 0;
            m_line.Set_ValueOfColumn(MInventoryLine.COLUMNNAME_QtyBook,
                (m_line.QtyBook ?? 0m) + QtyOnHand);
            m_line.SetQtyCount((m_line.QtyCount ?? 0m) + QtyOnHand);
            m_line.SaveEx();
            //
            var ma = NewInventoryLineMA(m_line, M_AttributeSetInstance_ID, QtyOnHand);
            ma.Save(Get_TrxName());
            return 0;
        }

        //	new line
        m_line = new MInventoryLine(inventory, M_Locator_ID,
            M_Product_ID, M_AttributeSetInstance_ID,
            QtyOnHand, QtyOnHand);		//	book/count
        if (m_line.Save())
        {
            return 1;
        }

        return 0;
    }   //	createInventoryLine

    /// <summary>
    /// Creates the generated material allocation that the absent <c>MInventoryLineMA</c> constructor would create.
    /// </summary>
    /// <param name="line">Inventory line.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="movementQty">Quantity.</param>
    /// <returns>The unsaved allocation row.</returns>
    private X_M_InventoryLineMA NewInventoryLineMA(MInventoryLine line, int mAttributeSetInstanceId,
        decimal movementQty)
    {
        var ma = new X_M_InventoryLineMA(GetCtx(), 0, Get_TrxName());
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_AD_Client_ID, line.AD_Client_ID);
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_AD_Org_ID, line.AD_Org_ID);
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_M_InventoryLine_ID, line.M_InventoryLine_ID);
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_M_AttributeSetInstance_ID, mAttributeSetInstanceId);
        ma.MovementQty = movementQty;
        return ma;
    }

    /// <summary>
    /// Returns a sql where string with the given category id and all of its subcategory ids.
    /// It is used as restriction in MQuery.
    /// </summary>
    /// <param name="productCategoryId">Product category.</param>
    /// <returns>Comma separated list of category ids.</returns>
    private string GetSubCategoryWhereClause(int productCategoryId)
    {
        //if a node with this id is found later in the search we have a loop in the tree
        var subTreeRootParentId = 0;
        var retString = " ";
        var sql = " SELECT M_Product_Category_ID, M_Product_Category_Parent_ID FROM M_Product_Category";
        var categories = new List<SimpleTreeNode>(100);
        using (var statement = DB.PrepareStatement(sql, parameters: null, trxName: Get_TrxName()))
        using (var rs = statement.ExecuteReader())
        {
            while (rs.Read())
            {
                if (JdbcRead.GetInt(rs, 0) == productCategoryId)
                {
                    subTreeRootParentId = JdbcRead.GetInt(rs, 1);
                }

                categories.Add(new SimpleTreeNode(JdbcRead.GetInt(rs, 0), JdbcRead.GetInt(rs, 1)));
            }
        }

        retString += GetSubCategoriesString(productCategoryId, categories, subTreeRootParentId);
        return retString;
    }

    /// <summary>
    /// Recursive search for subcategories with loop detection.
    /// </summary>
    /// <param name="productCategoryId">Product category.</param>
    /// <param name="categories">All categories.</param>
    /// <param name="loopIndicatorId">Loop indicator.</param>
    /// <returns>Comma separated list of category ids.</returns>
    /// <exception cref="AdempiereException">When a loop is detected.</exception>
    private string GetSubCategoriesString(int productCategoryId, List<SimpleTreeNode> categories,
        int loopIndicatorId)
    {
        var ret = "";
        foreach (var node in categories)
        {
            if (node.GetParentId() == productCategoryId)
            {
                if (node.GetNodeId() == loopIndicatorId)
                {
                    //	Java: throw new AdempiereSystemError("The product category tree contains a loop on categoryId: " + loopIndicatorId);
                    throw new AdempiereException(
                        "The product category tree contains a loop on categoryId: " + loopIndicatorId);
                }

                ret = ret + GetSubCategoriesString(node.GetNodeId(), categories, loopIndicatorId) + ",";
            }
        }

        log.Fine(ret);
        return ret + productCategoryId;
    }

    /// <summary>
    /// Simple tree node class for product category tree search.
    /// </summary>
    private sealed class SimpleTreeNode
    {
        /// <summary>Node id.</summary>
        private readonly int nodeId;

        /// <summary>Parent id.</summary>
        private readonly int parentId;

        /// <summary>Creates a node.</summary>
        /// <param name="nodeId">Node id.</param>
        /// <param name="parentId">Parent id.</param>
        public SimpleTreeNode(int nodeId, int parentId)
        {
            this.nodeId = nodeId;
            this.parentId = parentId;
        }

        /// <summary>Node id.</summary>
        /// <returns>Node id.</returns>
        public int GetNodeId() => nodeId;

        /// <summary>Parent id.</summary>
        /// <returns>Parent id.</returns>
        public int GetParentId() => parentId;
    }
}   //	InventoryCountCreate
