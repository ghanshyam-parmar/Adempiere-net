using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

namespace Eevolution.Services;

/// <summary>
/// Base implementation of the Scan Bar UI: it resolves a scanned bar code to a product, keeps the scanned lines and
/// creates the document lines of the window it was opened from. Port of <c>org.eevolution.services.ScanBar</c>.
/// </summary>
/// <remarks>
/// <para>The Java class is abstract: the concrete Scan Bar forms supply the process info through
/// <see cref="GetProcessInfo"/>, and the scanned lines are shown through the ported <see cref="IMiniTable"/>
/// contract.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> â†’ <see cref="decimal"/> (nullable where Java can hold <c>null</c>);
/// <c>java.util.LinkedHashMap&lt;MProduct,BigDecimal&gt;</c> â†’ <see cref="Dictionary{TKey,TValue}"/> (the CLR dictionary
/// does not preserve insertion order; the map is only used for look-up, as in Java); the raw
/// <c>Vector</c>-of-<c>Object</c> rows â†’ <see cref="List{T}"/> of <see cref="object"/>?.</item>
/// <item><c>java.lang.Boolean</c> flags (<c>isLot</c>, <c>isSerNo</c>, <c>isSerNoMandotory</c>) â†’ <see cref="bool"/>?,
/// so "not computed yet" stays distinct from <see langword="false"/>.</item>
/// <item><c>Env.ZERO</c> â†’ <c>0m</c> (the ported <see cref="Env"/> declares no numeric constants);
/// <c>Timestamp</c> is not used by this class.</item>
/// <item><c>Query.first()</c>/<c>firstOnly()</c> â†’ <see cref="Query.First{T}()"/> (the ported query has no
/// <c>firstOnly</c> and does not enforce uniqueness), <c>Query.list()</c> â†’ <see cref="Query.List{T}()"/>.</item>
/// <item><c>MProduct.getM_AttributeSet()</c> â†’ <see cref="MProduct.GetAttributeSet"/>; the generated
/// <c>IsLot</c>/<c>IsSerNo</c> flags are read as <c>== "Y"</c>; <c>isSerNoMandatory</c> is the generated
/// <c>IsSerNoMandatory</c> flag.</item>
/// <item><c>asi.setLot/setSerNo/setDescription</c> â†’ the settable generated properties <c>Lot</c>/<c>SerNo</c>/
/// <c>Description</c>; <c>asi.getM_AttributeSetInstance_ID()</c>/<c>get_ID()</c> â†’
/// <c>M_AttributeSetInstance_ID</c>/<see cref="PO.GetID"/>.</item>
/// <item><c>po.get_ValueAsInt(...)</c>/<c>get_Value(...)</c> â†’ <see cref="PO.Get_ValueAsInt(int)"/>/
/// <see cref="PO.Get_Value(int)"/>; <c>po.get_ColumnIndex(...)</c> â†’ <see cref="PO.GetColumnIndex(string)"/>.</item>
/// <item><c>tableLine.Table_Name</c> (Java reads the <c>X_AD_Table</c> <b>static</b> constant through the instance, which is
/// the literal <c>"AD_Table"</c> â€” a bug in the unused <c>getPOWithASI</c> helper) â†’
/// <see cref="MTable.GetTableName"/> in that helper, i.e. the table the line model actually belongs to.</item>
/// <item><c>tableLine.getAD_Table_ID()</c> â†’ the generated <c>AD_Table_ID</c> property;
/// <c>product.getCtx()</c> â†’ <see cref="PO.GetCtx"/>; <c>table.getPO(id, trx)</c> â†’
/// <see cref="MTable.GetPO(int,string?)"/>.</item>
/// <item><c>ioLine.getC_OrderLine_ID()</c>: the ported <c>X_M_InOutLine</c> has no generated property for
/// <c>C_OrderLine_ID</c> (the model writes it through <c>SetC_OrderLine_ID</c>), so the value is read with
/// <see cref="PO.Get_ValueAsInt(int)"/> on the column index.</item>
/// <item><c>findProduct(String)</c>/<c>getProductQty(String)</c>: Java looks a <see cref="string"/> key up in a map keyed
/// by <see cref="MProduct"/>, which can never match (type erasure makes both methods return "not found"/"null"). The port
/// implements the evident intent â€” look the product up by its <c>Value</c> â€” and documents the deviation.</item>
/// <item><c>AdempiereException</c> â†’ <see cref="AdempiereException"/>; <c>Msg.translate</c> â†’
/// <see cref="Msg.Translate(IDictionary{string,object?},string?)"/>; <c>DB.getSQLValueEx</c> â†’
/// <see cref="DB.GetSQLValueEx(string?,string,object?[])"/>.</item>
/// </list>
/// </remarks>
public abstract class ScanBar
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    public static readonly CLogger Log = CLogger.GetCLogger(typeof(ScanBar));

    /// <summary>The scanned product lines (Java <c>scanLines</c>).</summary>
    private Dictionary<MProduct, decimal>? scanLines = null;

    /// <summary>Whether the product tracks lots (Java <c>isLot</c>).</summary>
    protected bool? isLot;

    /// <summary>Whether the product tracks serial numbers (Java <c>isSerNo</c>).</summary>
    protected bool? isSerNo;

    /// <summary>Whether the serial number is mandatory (Java <c>isSerNoMandotory</c>).</summary>
    protected bool? isSerNoMandotory;

    /// <summary>The current product (Java <c>product</c>).</summary>
    protected MProduct? product;

    /// <summary>The current lot number (Java <c>lotNo</c>).</summary>
    protected string? lotNo;

    /// <summary>The current serial number (Java <c>serNo</c>).</summary>
    protected string? serNo;

    /// <summary>The source locator (Java <c>locatorId</c>).</summary>
    protected int locatorId;

    /// <summary>The target locator (Java <c>locatorToId</c>).</summary>
    protected int locatorToId;

    /// <summary>The table of the parent document (Java <c>table</c>).</summary>
    protected MTable? table;

    /// <summary>The table of the document lines (Java <c>tableLine</c>).</summary>
    protected MTable? tableLine;

    /// <summary>The parent record id (Java <c>recordId</c>).</summary>
    protected int recordId;

    /// <summary>The parent record (Java <c>parent</c>).</summary>
    protected PO? parent;

    /// <summary>Index of the id in the source row (Java <c>ID</c>).</summary>
    protected static int ID;

    /// <summary>Index of the product id in the source row (Java <c>PRODUCT_ID</c>).</summary>
    protected static int PRODUCT_ID = 1;

    /// <summary>Index of the ordered quantity in the source row (Java <c>QTY_ORDERED</c>).</summary>
    protected static int QTY_ORDERED = 2;

    /// <summary>Index of the picked quantity in the source row (Java <c>QTY_PICKED</c>).</summary>
    protected static int QTY_PICKED = 3;

    /// <summary>The scanned data, keyed by product value + lot + serial (Java <c>data</c>).</summary>
    public Dictionary<string, List<object?>>? data;

    /// <summary>The source lines, keyed by line id (Java <c>source</c>).</summary>
    public Dictionary<int, List<object?>>? source;

    /// <summary>
    /// Returns the scanned data, loading it on first use (Java <c>getData</c>).
    /// </summary>
    /// <returns>the data.</returns>
    public Dictionary<string, List<object?>> GetData()
    {
        if (data is null)
        {
            LoadData();
        }

        return data ?? new Dictionary<string, List<object?>>();
    }

    /// <summary>
    /// Resolves a scanned bar code to a product: UPC first, then the product value, then the value after a <c>P</c>
    /// prefix in the first three characters (Java <c>getMProduct</c>).
    /// </summary>
    /// <param name="barCode">the bar code.</param>
    /// <returns>the product, or <see langword="null"/>.</returns>
    public MProduct? GetMProduct(string barCode)
    {
        var product = GetProductByUPC(barCode);
        if (product is not null)
        {
            return product;
        }

        product = GetProductByValueC(barCode);
        if (product is not null)
        {
            return product;
        }

        var prefixPosition = barCode.ToUpperInvariant().IndexOf('P');
        if (prefixPosition > 0 && prefixPosition <= 3)
        {
            product = GetProductByValueC(barCode[(prefixPosition + 1)..]);
        }

        return product;
    }

    /// <summary>Finds a product by its UPC (Java <c>getProductByUPC</c>).</summary>
    /// <param name="barCode">the bar code.</param>
    /// <returns>the product, or <see langword="null"/>.</returns>
    public MProduct? GetProductByUPC(string barCode)
    {
        var whereClause = new System.Text.StringBuilder();
        whereClause.Append("UPPER(").Append(I_M_Product.COLUMNNAME_UPC).Append(")=?");
        return new Query(Env.GetCtx(), I_M_Product.Table_Name,
                whereClause.ToString(), null)
            .SetClient_ID()
            .SetParameters(barCode.ToUpperInvariant())
            .First<MProduct>();
    }

    /// <summary>Finds a product by its value (Java <c>getProductByValueC</c>).</summary>
    /// <param name="barCode">the bar code.</param>
    /// <returns>the product, or <see langword="null"/>.</returns>
    public MProduct? GetProductByValueC(string barCode)
    {
        var whereClause = new System.Text.StringBuilder();
        whereClause.Append("UPPER(").Append(I_M_Product.COLUMNNAME_Value).Append(")=?");
        return new Query(Env.GetCtx(), I_M_Product.Table_Name,
                whereClause.ToString(), null)
            .SetClient_ID()
            .SetParameters(barCode.ToUpperInvariant())
            .First<MProduct>();
    }

    /// <summary>The scanned product lines (Java <c>getLines</c>).</summary>
    /// <returns>the map of scanned products and quantities, or <see langword="null"/>.</returns>
    public Dictionary<MProduct, decimal>? GetLines() => scanLines;

    /// <summary>
    /// Whether a product value is present in the scanned lines (Java <c>findProduct</c>).
    /// </summary>
    /// <param name="searchKey">the product value.</param>
    /// <returns>the flag.</returns>
    public bool FindProduct(string searchKey)
        => scanLines is not null
           && scanLines.Keys.Any(p => string.Equals(p.Value, searchKey, StringComparison.Ordinal));

    /// <summary>The scanned quantity of a product value (Java <c>getProductQty</c>).</summary>
    /// <param name="serachKey">the product value (the Java spelling is kept).</param>
    /// <returns>the quantity, or <c>0m</c> when the product is not in the map.</returns>
    public decimal GetProductQty(string serachKey)
    {
        if (scanLines is null)
        {
            return 0m;
        }

        foreach (var entry in scanLines)
        {
            if (string.Equals(entry.Key.Value, serachKey, StringComparison.Ordinal))
            {
                return entry.Value;
            }
        }

        return 0m;
    }

    /// <summary>The column names of the scanned lines table (Java <c>getColumnNames</c>).</summary>
    /// <returns>the column headers.</returns>
    public List<string> GetColumnNames()
    {
        // Header Info
        var columnNames = new List<string>(5)
        {
            Msg.Translate(Env.GetCtx(), "Value"),
            Msg.Translate(Env.GetCtx(), "Name"),
            Msg.Translate(Env.GetCtx(), "Lot"),
            Msg.Translate(Env.GetCtx(), "SerNo"),
            Msg.Translate(Env.GetCtx(), "QtyEntered"),
        };
        return columnNames;
    }

    /// <summary>Configures the columns of the scanned lines table (Java <c>setColumnClass</c>).</summary>
    /// <param name="dataTable">the table.</param>
    public void SetColumnClass(IMiniTable dataTable)
    {
        dataTable.SetColumnClass(0, typeof(string), true); // 0-Value
        dataTable.SetColumnClass(1, typeof(string), true); // 1-Name
        dataTable.SetColumnClass(2, typeof(string), true); // 3-Lot
        dataTable.SetColumnClass(3, typeof(string), true); // 4-SerNo
        dataTable.SetColumnClass(4, typeof(decimal), true); // 5-Qty Entered
        // Table UI
        dataTable.AutoSize();
    }

    /// <summary>Whether the current product tracks lots (Java <c>isLot</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsLot()
    {
        if (isLot is null)
        {
            if (product is not null && product.M_AttributeSet_ID > 0)
            {
                var attributeSet = product.GetAttributeSet();
                isLot = attributeSet is not null && attributeSet.IsLot == "Y";
                var isExcludeEntry = attributeSet is not null
                                     && attributeSet.ExcludeEntry(GetTableLine()!.GetID(),
                                         Env.IsSOTrx(product.GetCtx()));
                if (isExcludeEntry)
                {
                    isLot = false;
                }
            }
            else
            {
                isLot = false;
            }
        }

        return isLot == true;
    }

    /// <summary>Whether the current product tracks serial numbers (Java <c>isSerNo</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsSerNo()
    {
        if (isSerNo is null)
        {
            if (product is not null && product.M_AttributeSet_ID > 0)
            {
                var attributeSet = product.GetAttributeSet();
                isSerNo = attributeSet is not null && attributeSet.IsSerNo == "Y";
                isSerNoMandotory = attributeSet is not null && attributeSet.IsSerNoMandatory == "Y";
                var isExcludeEntry = attributeSet is not null
                                     && attributeSet.ExcludeEntry(GetTableLine()!.GetID(),
                                         Env.IsSOTrx(product.GetCtx()));
                if (isExcludeEntry)
                {
                    isSerNo = false;
                }
            }
            else
            {
                isSerNo = false;
            }
        }

        return isSerNo == true;
    }

    /// <summary>Whether the serial number is mandatory (Java <c>isSerNoMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsSerNoMandatory()
    {
        if (isSerNoMandotory is not null)
        {
            return isSerNoMandotory == true;
        }

        _ = IsSerNo();

        return isSerNoMandotory == true;
    }

    /// <summary>Sets the current product and resets the lot/serial state (Java <c>setProduct</c>).</summary>
    /// <param name="product">the product.</param>
    public void SetProduct(MProduct product)
    {
        this.product = product;
        lotNo = null;
        serNo = null;
        isLot = null;
        isSerNo = null;
        _ = IsLot();
        _ = IsSerNo();
    }

    /// <summary>The current lot number (Java <c>getLotNo</c>).</summary>
    /// <returns>the lot number, or <see langword="null"/>.</returns>
    public string? GetLotNo() => lotNo;

    /// <summary>The current serial number (Java <c>getSerNo</c>).</summary>
    /// <returns>the serial number, or <see langword="null"/>.</returns>
    public string? GetSerNo() => serNo;

    /// <summary>Sets the current lot number (Java <c>setLotNo</c>).</summary>
    /// <param name="lotNo">the lot number.</param>
    protected void SetLotNo(string? lotNo) => this.lotNo = lotNo;

    /// <summary>Sets the current serial number (Java <c>setSerNo</c>).</summary>
    /// <param name="serNo">the serial number.</param>
    protected void SetSerNo(string? serNo) => this.serNo = serNo;

    /// <summary>The current product (Java <c>getProduct</c>).</summary>
    /// <returns>the product, or <see langword="null"/>.</returns>
    public MProduct? GetProduct() => product;

    /// <summary>Sets the scanned data (Java <c>setData</c>).</summary>
    /// <param name="data">the data.</param>
    protected void SetData(Dictionary<string, List<object?>> data) => this.data = data;

    /// <summary>
    /// Builds the row model shown by the table: the first five values of every scanned row (Java <c>getDataModel</c>).
    /// </summary>
    /// <returns>the rows.</returns>
    protected List<List<object?>> GetDataModel()
    {
        var dataModel = new List<List<object?>>();
        foreach (var line in GetData().Values)
        {
            var targetLine = new List<object?>
            {
                line[0],
                line[1],
                line[2],
                line[3],
                line[4],
            };
            dataModel.Add(targetLine);
        }

        return dataModel;
    }

    /// <summary>The parent record, loaded on first use (Java <c>getParent</c>).</summary>
    /// <returns>the parent, or <see langword="null"/>.</returns>
    protected PO? GetParent()
    {
        parent ??= GetTable()?.GetPO(GetRecord_ID(), null);

        return parent;
    }

    /// <summary>
    /// The source lines of the parent document, keyed by line id (Java <c>getSource</c>).
    /// </summary>
    /// <returns>the source lines.</returns>
    protected Dictionary<int, List<object?>> GetSource()
    {
        if (source is not null)
        {
            return source;
        }

        var po = GetParent();
        var C_Order_ID = Convert.ToInt32(po?.Get_Value(MOrder.COLUMNNAME_C_Order_ID) ?? 0);
        if (C_Order_ID > 0)
        {
            var whereClause = new System.Text.StringBuilder();
            whereClause.Append(MOrderLine.COLUMNNAME_C_Order_ID).Append("=? AND ");
            whereClause.Append('(').Append(MOrderLine.COLUMNNAME_QtyOrdered).Append('-');
            whereClause.Append(MOrderLine.COLUMNNAME_QtyDelivered).Append(")>0");
            var orderLines = new Query(Env.GetCtx(), MOrderLine.Table_Name, whereClause.ToString(), null)
                .SetClient_ID()
                .SetParameters(C_Order_ID)
                .List<MOrderLine>();

            source = new();
            foreach (var line in orderLines)
            {
                var openQuantity = (line.QtyOrdered ?? 0m) - (line.QtyDelivered ?? 0m);
                if (openQuantity > 0m)
                {
                    //	The Java code writes the four values by index; the static indexes are 0..3 in order,
                    //	so appending them is equivalent.
                    var parameters = new List<object?>(4)
                    {
                        line.C_OrderLine_ID, //	ID
                        line.M_Product_ID, //	PRODUCT_ID
                        openQuantity, //	QTY_ORDERED
                        openQuantity, //	QTY_PICKED
                    };
                    source[line.GetID()] = parameters;
                }
            }
        }
        else
        {
            var whereClause = new System.Text.StringBuilder();
            whereClause.Append(GetTable()?.GetKeyColumns()[0]).Append("=? ");
            var lines = new Query(Env.GetCtx(), GetTable()?.GetTableName() ?? "", whereClause.ToString(), null)
                .SetClient_ID()
                .SetParameters(GetRecord_ID())
                .List<PO>();

            source = new();
            foreach (var line in lines)
            {
                if (Convert.ToInt32(line.Get_Value(MProduct.COLUMNNAME_M_Product_ID) ?? 0) > 0)
                {
                    var parameters = new List<object?>(4)
                    {
                        line.GetID(), //	ID
                        Convert.ToInt32(line.Get_Value(MProduct.COLUMNNAME_M_Product_ID) ?? 0), //	PRODUCT_ID
                        line.Get_Value(MInOutLine.COLUMNNAME_PickedQty), //	QTY_ORDERED
                        line.Get_Value(MInOutLine.COLUMNNAME_PickedQty), //	QTY_PICKED
                    };
                    source[line.GetID()] = parameters;
                }
            }
        }

        return source;
    }

    /// <summary>
    /// Checks whether a scanned quantity fits an open source line and updates the picked quantity (Java
    /// <c>checkProduct</c>).
    /// </summary>
    /// <param name="product">the product.</param>
    /// <param name="qty">the scanned quantity.</param>
    /// <param name="reset">whether the picked quantity is reset to the ordered quantity minus the scanned quantity.</param>
    /// <returns>the updated source row, or <see langword="null"/> when nothing fits.</returns>
    protected List<object?>? CheckProduct(MProduct product, decimal? qty, bool reset)
    {
        foreach (var entry in GetSource())
        {
            var values = entry.Value;
            var M_Product_ID = values[PRODUCT_ID] is int productId ? productId : 0;
            var qtyPicked = values[QTY_PICKED] is decimal picked ? picked : 0m;
            if (product.GetID() != M_Product_ID)
            {
                continue;
            }

            if (qtyPicked <= 0m)
            {
                continue;
            }

            var qtyOrdered = values[QTY_ORDERED] is decimal ordered ? ordered : 0m;
            var scanned = qty ?? 0m;

            if (qtyPicked >= scanned)
            {
                qtyPicked = reset ? qtyOrdered - scanned : qtyPicked - scanned;

                if (qtyPicked < 0m)
                {
                    return null;
                }

                values[QTY_PICKED] = qtyPicked;
                GetSource()[entry.Key] = values;
                return values;
            }
        }

        return null;
    }

    /// <summary>The source locator (Java <c>getM_Locater_ID</c>).</summary>
    /// <returns>the locator id.</returns>
    protected int GetM_Locater_ID() => locatorId;

    /// <summary>The target locator (Java <c>getM_LocaterTo_ID</c>).</summary>
    /// <returns>the locator id.</returns>
    protected int GetM_LocaterTo_ID() => locatorToId;

    /// <summary>The parent record id (Java <c>getRecord_ID</c>).</summary>
    /// <returns>the record id.</returns>
    protected int GetRecord_ID()
    {
        if (recordId <= 0)
        {
            recordId = GetProcessInfo().GetRecord_ID();
        }

        return recordId;
    }

    /// <summary>The table of the parent document (Java <c>getTable</c>).</summary>
    /// <returns>the table, or <see langword="null"/>.</returns>
    protected MTable? GetTable()
    {
        if (table is null)
        {
            table = MTable.Get(Env.GetCtx(), GetProcessInfo().GetTable_ID());
            if (table is null)
            {
                return null;
            }

            if ("WM_InOutBound".Equals(table.GetTableName(), StringComparison.Ordinal))
            {
                tableLine = MTable.Get(Env.GetCtx(), table.GetTableName() + "LineMA");
            }
            else
            {
                tableLine = MTable.Get(Env.GetCtx(), table.GetTableName() + "Line");
            }
        }

        return table;
    }

    /// <summary>The table of the document lines (Java <c>getTableLine</c>).</summary>
    /// <returns>the table, or <see langword="null"/>.</returns>
    protected MTable? GetTableLine()
    {
        if (tableLine is null)
        {
            _ = GetTable();
        }

        return tableLine;
    }

    /// <summary>
    /// Creates (or updates) the document lines of the parent document from the scanned data (Java <c>createLine</c>).
    /// </summary>
    public void CreateLine()
    {
        var tableLine = GetTableLine() ?? throw new AdempiereException("ScanBar: unknown line table");
        var table = GetTable() ?? throw new AdempiereException("ScanBar: unknown table");
        var lineNo = DB.GetSQLValueEx(null,
            "SELECT Line FROM " + tableLine.GetTableName() + " WHERE "
            + table.GetTableName() + "_ID=?", GetRecord_ID());
        if (lineNo <= 0)
        {
            lineNo = 10;
        }

        foreach (var line in GetData().Values)
        {
            var value = (string?)line[0];
            var lotNo = line[2] as string;
            var serNo = line[3] as string;
            var isASI = !string.IsNullOrEmpty(lotNo) || !string.IsNullOrEmpty(serNo);
            var qty = line[4] as decimal?;
            var id = line[5] is int lineId ? lineId : 0;
            var referenceId = line[6] is int reference ? reference : 0;

            var product = new Query(Env.GetCtx(), I_M_Product.Table_Name,
                    "Value = ? ", null)
                .SetClient_ID()
                .SetParameters(value)
                .First<MProduct>();
            if (product is null)
            {
                continue;
            }

            string? desc = null;

            var poLine = tableLine.GetPO(id, null);
            if (poLine is null)
            {
                continue;
            }

            MAttributeSetInstance? asi = null;
            if (product.M_AttributeSet_ID > 0 && isASI)
            {
                if (Convert.ToInt32(poLine.Get_Value(I_M_AttributeSetInstance.COLUMNNAME_M_AttributeSetInstance_ID) ?? 0) > 0)
                {
                    asi = new MAttributeSetInstance(Env.GetCtx(),
                        Convert.ToInt32(poLine.Get_Value(I_M_AttributeSetInstance.COLUMNNAME_M_AttributeSetInstance_ID) ?? 0), null);
                }
                else
                {
                    asi = GetAttributeSetInstance(product, lotNo, serNo, GetM_Locater_ID(), null);
                }
            }

            poLine.Set_ValueOfColumn(table.GetKeyColumns()[0], GetRecord_ID());
            poLine.Set_ValueOfColumn(I_M_Product.COLUMNNAME_M_Product_ID, product.GetID());
            poLine.Set_ValueOfColumn(I_M_Product.COLUMNNAME_C_UOM_ID, product.C_UOM_ID);
            poLine.Set_ValueOfColumn(I_M_InOutLine.COLUMNNAME_Line, lineNo);
            poLine.Set_ValueOfColumn(I_M_InOutLine.COLUMNNAME_IsActive, true);
            var locatorColumnId = poLine.GetColumnIndex(I_M_InOutLine.COLUMNNAME_M_Locator_ID);
            if (locatorColumnId > 0 && GetM_Locater_ID() > 0)
            {
                poLine.Set_ValueOfColumn(I_M_InOutLine.COLUMNNAME_M_Locator_ID, GetM_Locater_ID());
            }

            if (asi is null && isASI)
            {
                asi = new MAttributeSetInstance(Env.GetCtx(), 0, product.M_AttributeSet_ID, null);
                if (lotNo is not null)
                {
                    asi.Lot = lotNo;
                    desc = lotNo;
                }

                if (serNo is not null)
                {
                    asi.SerNo = serNo;
                    desc = desc is not null ? desc + " - " + serNo : serNo;
                }

                asi.Description = desc;
                asi.SaveEx();
            }

            if (poLine is MInventoryLine)
            {
                var storage = MStorage.Get(Env.GetCtx(),
                    GetM_Locater_ID(), product.M_Product_ID,
                    asi?.M_AttributeSetInstance_ID ?? 0,
                    null);
                poLine.Set_CustomColumn(I_M_InventoryLine.COLUMNNAME_QtyCount, qty);
                poLine.Set_CustomColumn(I_M_InventoryLine.COLUMNNAME_QtyBook, storage?.QtyOnHand ?? 0m);
            }
            else if (poLine is MInOutLine ioLine)
            {
                ioLine.SetQty(qty);
                ioLine.SetC_OrderLine_ID(referenceId);
            }
            else if (poLine is MMovementLine movementLine)
            {
                movementLine.M_LocatorTo_ID = GetM_LocaterTo_ID();
                movementLine.SetMovementQty(qty);
            }
            else
            {
                poLine.Set_ValueOfColumn(I_M_InOutLine.COLUMNNAME_MovementQty, qty);
            }

            poLine.Set_ValueOfColumn(
                MAttributeSetInstance.COLUMNNAME_M_AttributeSetInstance_ID,
                asi?.GetID() ?? 0);
            if (poLine.Is_Changed())
            {
                poLine.SaveEx();
            }

            lineNo += 10;
        }
    }

    /// <summary>
    /// Finds a line of the parent document that belongs to a lot/serial of a product (Java <c>getPOWithASI</c>).
    /// </summary>
    /// <param name="product">the product.</param>
    /// <param name="lotNo">the lot number.</param>
    /// <param name="serNo">the serial number.</param>
    /// <param name="trxName">the transaction name.</param>
    /// <returns>the line, or <see langword="null"/>.</returns>
    private PO? GetPOWithASI(MProduct product, string? lotNo, string? serNo, string? trxName)
    {
        var tableLine = GetTableLine();
        var table = GetTable();
        if (tableLine is null || table is null)
        {
            return null;
        }

        var whereClause = new System.Text.StringBuilder();
        var parameters = new List<object?>
        {
            GetRecord_ID(),
            product.GetID(),
        };

        whereClause.Append("EXISTS (SELECT 1 FROM ").Append(tableLine.GetTableName());
        whereClause.Append("INNER JOIN M_AttributeSetInstance asi ON (asi.M_AttributeSetInstance_ID=")
            .Append(tableLine.GetTableName())
            .Append(".M_AttributeSetInstance_ID) ");
        whereClause.Append("WHERE ").Append(tableLine.GetTableName()).Append(',')
            .Append(table.GetKeyColumns()[0]).Append("=? AND M_Product_ID=?");

        if (!string.IsNullOrEmpty(lotNo))
        {
            whereClause.Append(" AND ").Append(MAttributeSetInstance.COLUMNNAME_Lot).Append("=? ");
            parameters.Add(lotNo);
        }

        if (!string.IsNullOrEmpty(serNo))
        {
            whereClause.Append(" AND ").Append(MAttributeSetInstance.COLUMNNAME_SerNo).Append("=? ");
            parameters.Add(serNo);
        }

        whereClause.Append(')');

        return new Query(Env.GetCtx(), tableLine.GetTableName() ?? string.Empty,
                whereClause.ToString(), null)
            .SetClient_ID()
            .SetParameters(parameters)
            .First<PO>();
    }

    /// <summary>
    /// Finds the attribute-set instance of a product/lot/serial in a locator (Java <c>getAttributeSetInstance</c>).
    /// </summary>
    /// <param name="product">the product.</param>
    /// <param name="lotNo">the lot number.</param>
    /// <param name="serNo">the serial number.</param>
    /// <param name="M_Locator_ID">the locator.</param>
    /// <param name="trxName">the transaction name.</param>
    /// <returns>the attribute set instance, or <see langword="null"/>.</returns>
    protected MAttributeSetInstance? GetAttributeSetInstance(MProduct product, string? lotNo, string? serNo,
        int M_Locator_ID, string? trxName)
    {
        var whereClause = new System.Text.StringBuilder(
            "EXISTS (SELECT 1 FROM M_Storage s WHERE s.M_Product_ID=? AND s.M_Locator_ID=? AND s.M_AttributeSetInstance_ID=M_AttributeSetInstance.M_AttributeSetInstance_ID ORDER BY s.QtyOnhand )");

        var parameters = new List<object?>
        {
            product.GetID(),
            M_Locator_ID,
        };

        if (!string.IsNullOrEmpty(lotNo))
        {
            whereClause.Append(" AND ").Append(MAttributeSetInstance.COLUMNNAME_Lot).Append("=?");
            parameters.Add(lotNo);
        }

        if (!string.IsNullOrEmpty(serNo))
        {
            whereClause.Append(" AND ").Append(MAttributeSetInstance.COLUMNNAME_SerNo).Append("=?");
            parameters.Add(serNo);
        }

        return new Query(Env.GetCtx(), MAttributeSetInstance.Table_Name,
                whereClause.ToString(), trxName)
            .SetClient_ID()
            .SetParameters(parameters)
            .First<MAttributeSetInstance>();
    }

    /// <summary>
    /// Loads the scanned data from the document lines (Java <c>loadData</c>).
    /// </summary>
    protected void LoadData()
    {
        data = new();
        foreach (var po in GetDocumentLines())
        {
            MProduct? product;
            string? lotNo = null;
            string? serNo = null;
            int? referenceId = null;
            decimal? qty = null;
            var reset = false;

            var M_Product_ID = Convert.ToInt32(po.Get_Value(MProduct.COLUMNNAME_M_Product_ID) ?? 0);
            var M_AttributeSetInstance_ID =
                Convert.ToInt32(po.Get_Value(MAttributeSetInstance.COLUMNNAME_M_AttributeSetInstance_ID) ?? 0);
            if (M_Product_ID > 0)
            {
                product = MProduct.Get(Env.GetCtx(), M_Product_ID);
            }
            else
            {
                continue;
            }

            if (product is null)
            {
                continue;
            }

            if (M_AttributeSetInstance_ID > 0)
            {
                var asi = new MAttributeSetInstance(Env.GetCtx(), M_AttributeSetInstance_ID, null);
                lotNo = asi.Lot;
                serNo = asi.SerNo;
            }
            else
            {
                M_AttributeSetInstance_ID = 0;
                reset = true;
                lotNo = null;
                serNo = null;
            }

            if (po is MInOutLine ioLine)
            {
                referenceId = ioLine.Get_ValueAsInt(ioLine.GetColumnIndex("C_OrderLine_ID"));
                qty = ioLine.MovementQty;
            }

            if (po is MInventoryLine inventoryLine)
            {
                qty = inventoryLine.QtyCount;
            }

            if (GetSource().Count > 0)
            {
                var values = CheckProduct(product, qty, reset);

                if (values is null)
                {
                    throw new AdempiereException("@M_Product_ID@ ; " + product.Name + " @InValid@");
                }
            }

            var key = product.Value ?? "";
            if (!string.IsNullOrEmpty(lotNo))
            {
                key += lotNo;
            }

            if (!string.IsNullOrEmpty(serNo))
            {
                key += serNo;
            }

            var line = new List<object?>(7)
            {
                product.Value, // 0
                product.Name, // 1
                lotNo, // 2
                serNo, // 3
                qty, // 4
                po.GetID(), // 5
                referenceId ?? 0, // 6
            };
            data[key] = line;
        }
    }

    /// <summary>The document lines of the parent record (Java <c>getDocumentLines</c>).</summary>
    /// <returns>the lines.</returns>
    private List<PO> GetDocumentLines()
    {
        var table = GetTable();
        var tableLine = GetTableLine();
        if (table is null || tableLine is null)
        {
            return [];
        }

        var whereClause = new System.Text.StringBuilder();
        whereClause.Append(table.GetKeyColumns()[0]).Append("=? ");
        return new Query(Env.GetCtx(), tableLine.GetTableName() ?? string.Empty,
                whereClause.ToString(), null)
            .SetClient_ID()
            .SetParameters(GetRecord_ID())
            .List<PO>();
    }

    /// <summary>The process info of the concrete Scan Bar form (Java <c>getProcessInfo</c>).</summary>
    /// <returns>the process info.</returns>
    public abstract ProcessInfo GetProcessInfo();
}
