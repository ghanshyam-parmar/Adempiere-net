using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Physical Inventory Line Model.
/// Line-for-line port of <c>org.compiere.model.MInventoryLine</c> (478 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>java.math.BigDecimal</c> →
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>Env.ZERO</c> → <c>0m</c>; <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/> (the convention of the ported <c>MTax</c>/<c>MRequisition</c>);
/// <c>setProcessed(false)</c> → the <c>Processed</c> flag <c>"N"</c>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_M_InventoryLine"/> cannot be edited):</para>
/// <list type="bullet">
/// <item><c>INVENTORYTYPE_*</c> reference-list constants are not emitted by the C# generator; they are declared here
/// with the identical Java names and values (<c>"D"</c>/<c>"C"</c>), as <c>MMigrationStep</c> does for its
/// constants.</item>
/// <item><c>M_Inventory_ID</c> and <c>QtyBook</c> are getter-only properties in C#, so Java's <c>setM_Inventory_ID</c>
/// / <c>setQtyBook</c> are written through the protected <see cref="PO"/> value layer on this instance
/// (<c>Set_Value(COLUMNNAME_…, value)</c>), which is what Java's generated setter does.</item>
/// <item>The generated setters of <c>QtyCount</c>/<c>QtyInternalUse</c> are properties and therefore not virtual, so
/// Java's <c>setQtyCount</c>/<c>setQtyInternalUse</c> overrides (UOM precision enforcement) are exposed as the methods
/// <see cref="SetQtyCount"/> and <see cref="SetQtyInternalUse"/>; every internal Java <c>setQtyCount</c> call uses them
/// (the same substitution <c>MInOutLine</c> uses for its generated setters).</item>
/// <item>Java's <c>getC_DocType_ID</c>, <c>getC_Currency_ID</c>, <c>getC_ConversionType_ID</c>,
/// <c>getM_AttributeSetInstanceTo_ID</c>, <c>getM_LocatorTo_ID</c>, <c>getReversalDocumentLine</c>,
/// <c>isReversalParent</c>, <c>getDescription</c>, <c>getMovementQty</c>, <c>getDateAcct</c> and
/// <c>getPriceActual*</c> implement <see cref="IDocumentLine"/>; the ported interface declares the id members as
/// properties, so the three document ids that are not columns of this table are exposed as properties <em>and</em> as
/// the Java-named <c>Get…()</c> methods (the same pattern <c>MInOutLine</c> uses), the two <c>*To_ID</c> members are the
/// interface properties returning <c>-1</c> (Java's methods return that constant), and
/// <see cref="GetReversalLine_ID"/>/<see cref="SetReversalLine_ID"/> implement
/// <see cref="DocumentReversalLineEnable"/>. <c>getReversalLine()</c> (a generated relation loader) has no C#
/// counterpart, so <see cref="GetReversalDocumentLine"/> loads the reversal line by id, exactly as
/// <c>MInOutLine</c> documents for the same gap.</item>
/// <item><c>MClient.getC_Currency_ID()</c> → <c>MClientInfo.Get(ctx, getAD_Client_ID()).GetC_Currency_ID()</c> (the
/// client-info currency is what Java's <c>MClient.getC_Currency_ID()</c> returns; the same substitution
/// <c>MInOutLine</c> documents).</item>
/// </list>
/// <para><b>Absent classes:</b> <c>MInventoryLineMA</c> is not ported. Java's private <c>createMA()</c> is dead code
/// (its only call site in <c>afterSave</c> is commented out), so it is omitted rather than invented on top of the
/// generated <see cref="X_M_InventoryLineMA"/> row; see the remark at the <c>createMA</c> call site. The
/// <see cref="IDocumentLine"/> cost conversions use the ported <c>MConversionRate</c> (namespace
/// <c>Compiere.Model.Cost</c>).</para>
/// <para><b>Callers that can now be rebased:</b> <c>Compiere.Model.Documents.MInventory</c> documents that it currently
/// substitutes this class with the generated <see cref="X_M_InventoryLine"/> record (its <c>GetLines</c> returns the
/// generated rows, and its reversal path notes that the generated row "has no cached parent"). Now that this model exists,
/// <c>MInventory.GetLines</c>/<c>getLines(true)</c> can return <see cref="MInventoryLine"/>[] and the reversal path can
/// call <see cref="SetParent"/> (exposed as <c>internal</c> for exactly that same-assembly call); the persisted columns do
/// not change.</para>
/// <para><b>Assertions kept where Java throws:</b> <c>MAttributeSet.validateAttributeSetInstanceMandatory(product, …)</c>
/// dereferences the product, which Java performs without a null test (an NPE when the product id is unknown) — the
/// port passes the loaded product with the null-forgiving operator so the same failure surfaces.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and <c>createMA()</c> (see above).</para>
/// </remarks>
public class MInventoryLine : X_M_InventoryLine, IDocumentLine, DocumentReversalLineEnable
{
    // ---------------------------------------------------------------- Java generated-constant mirror

    /// <summary>Inventory type reference id.</summary>
    public const int INVENTORYTYPE_AD_Reference_ID = 292;

    /// <summary>Inventory difference.</summary>
    public const string INVENTORYTYPE_InventoryDifference = "D";

    /// <summary>Charge account.</summary>
    public const string INVENTORYTYPE_ChargeAccount = "C";

    // ---------------------------------------------------------------- state

    /// <summary>Manually created.</summary>
    private bool m_isManualEntry = true;

    /// <summary>Parent.</summary>
    private MInventory? m_parent;

    /// <summary>Product.</summary>
    private MProduct? m_product;

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInventoryLine));

    /// <summary>
    /// Get Inventory Line with parameters.
    /// </summary>
    /// <param name="inventory">inventory.</param>
    /// <param name="M_Locator_ID">locator.</param>
    /// <param name="M_Product_ID">product.</param>
    /// <param name="M_AttributeSetInstance_ID">asi.</param>
    /// <returns>line or null.</returns>
    public static MInventoryLine? Get(MInventory inventory,
        int M_Locator_ID, int M_Product_ID, int M_AttributeSetInstance_ID)
    {
        var whereClause = "M_Inventory_ID=? AND M_Locator_ID=?"
                          + " AND M_Product_ID=? AND M_AttributeSetInstance_ID=?";
        return new Query(inventory.GetCtx(), Table_Name, whereClause, inventory.Get_TrxName())
            .SetParameters(inventory.GetID(), M_Locator_ID, M_Product_ID, M_AttributeSetInstance_ID)
            .First<MInventoryLine>();
    }

    /// <summary>
    /// Default Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_InventoryLine_ID">line.</param>
    /// <param name="trxName">transaction.</param>
    public MInventoryLine(IDictionary<string, object?> ctx, int M_InventoryLine_ID, string? trxName)
        : base(ctx, M_InventoryLine_ID, trxName)
    {
        if (M_InventoryLine_ID == 0)
        {
        //	SetM_Inventory_ID (0);			//	Parent
        //	SetM_InventoryLine_ID (0);		//	PK
        //	SetM_Locator_ID (0);			//	FK
            Line = 0;
        //	SetM_Product_ID (0);			//	FK
            M_AttributeSetInstance_ID = 0;	//	FK
            InventoryType = INVENTORYTYPE_InventoryDifference;
            Set_Value(COLUMNNAME_QtyBook, 0m); //	Java: setQtyBook (Env.ZERO) - generated QtyBook is getter-only
            QtyCount = 0m; //	Java: setQtyCount (Env.ZERO); no product is set yet, so no UOM scaling applies
            Processed = "N"; //	setProcessed(false)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MInventoryLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Detail Constructor.
    /// Locator/Product/AttributeSetInstance must be unique.
    /// </summary>
    /// <param name="inventory">parent.</param>
    /// <param name="M_Locator_ID">locator.</param>
    /// <param name="M_Product_ID">product.</param>
    /// <param name="M_AttributeSetInstance_ID">instance.</param>
    /// <param name="QtyBook">book value.</param>
    /// <param name="QtyCount">count value.</param>
    public MInventoryLine(MInventory inventory,
        int M_Locator_ID, int M_Product_ID, int M_AttributeSetInstance_ID,
        decimal? QtyBook, decimal? QtyCount)
        : this(inventory.GetCtx(), 0, inventory.Get_TrxName())
    {
        if (inventory.GetID() == 0)
        {
            throw new ArgumentException("Header not saved");
        }
        m_parent = inventory;
        Set_Value(COLUMNNAME_M_Inventory_ID, inventory.M_Inventory_ID); //	Java: setM_Inventory_ID (Parent)
        SetClientOrg(inventory.GetAD_Client_ID(), inventory.GetAD_Org_ID());
        this.M_Locator_ID = M_Locator_ID;		//	FK
        this.M_Product_ID = M_Product_ID;		//	FK
        this.M_AttributeSetInstance_ID = M_AttributeSetInstance_ID;
        //
        if (QtyBook is not null)
        {
            Set_Value(COLUMNNAME_QtyBook, QtyBook); //	Java: setQtyBook (QtyBook)
        }
        if (QtyCount is { } qtyCount && qtyCount != 0m)
        {
            SetQtyCount(qtyCount);
        }
        m_isManualEntry = false;
    }

    /// <summary>
    /// Get Product.
    /// </summary>
    /// <returns>product or null if not defined.</returns>
    public MProduct? GetProduct()
    {
        var M_Product_ID = this.M_Product_ID;
        if (M_Product_ID == 0)
        {
            return null;
        }
        if (m_product is not null && m_product.M_Product_ID != M_Product_ID)
        {
            m_product = null;	//	reset
        }
        if (m_product is null)
        {
            m_product = MProduct.Get(GetCtx(), M_Product_ID);
        }
        return m_product;
    }

    /// <summary>
    /// Set Count Qty - enforce UOM.
    /// </summary>
    /// <param name="QtyCount">qty.</param>
    /// <remarks>Java overrides the generated <c>setQtyCount</c>; the generated C# setter is a property and cannot be
    /// overridden, so the override is this method (see the type remarks).</remarks>
    public void SetQtyCount(decimal? QtyCount)
    {
        if (QtyCount is not null)
        {
            var product = GetProduct();
            if (product is not null)
            {
                var precision = product.GetUOMPrecision();
                QtyCount = Math.Round(QtyCount ?? 0m, precision, MidpointRounding.AwayFromZero);
            }
        }
        Set_Value(COLUMNNAME_QtyCount, QtyCount); //	super.setQtyCount(QtyCount)
    }

    /// <summary>
    /// Set Internal Use Qty - enforce UOM.
    /// </summary>
    /// <param name="QtyInternalUse">qty.</param>
    /// <remarks>Java overrides the generated <c>setQtyInternalUse</c>; see <see cref="SetQtyCount"/>.</remarks>
    public void SetQtyInternalUse(decimal? QtyInternalUse)
    {
        if (QtyInternalUse is not null)
        {
            var product = GetProduct();
            if (product is not null)
            {
                var precision = product.GetUOMPrecision();
                QtyInternalUse = Math.Round(QtyInternalUse ?? 0m, precision, MidpointRounding.AwayFromZero);
            }
        }
        Set_Value(COLUMNNAME_QtyInternalUse, QtyInternalUse); //	super.setQtyInternalUse(QtyInternalUse)
    }

    /// <summary>
    /// Add to Description.
    /// </summary>
    /// <param name="description">text.</param>
    public void AddDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            Description = desc + " | " + description;
        }
    }

    /// <summary>
    /// Set Parent.
    /// </summary>
    /// <param name="parent">parent.</param>
    /// <remarks>Java's <c>protected</c> member is also reachable from the rest of <c>org.compiere.model</c> (its Java
    /// package), which is why <see cref="MInventory"/> calls it; C# <c>protected</c> is inheritance-only, so the
    /// same-package reach is expressed as <c>internal</c> (the substitution <c>MAllocationLine</c> uses for the same
    /// case).</remarks>
    internal void SetParent(MInventory parent)
    {
        m_parent = parent;
    }

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>parent.</returns>
    public MInventory GetParent()
    {
        if (m_parent is null)
        {
            m_parent = new MInventory(GetCtx(), M_Inventory_ID, Get_TrxName());
        }
        return m_parent;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MInventoryLine[");
        sb.Append(GetID())
            .Append("-M_Product_ID=").Append(M_Product_ID)
            .Append(",QtyCount=").Append(QtyCount)
            .Append(",QtyInternalUse=").Append(QtyInternalUse)
            .Append(",QtyBook=").Append(QtyBook)
            .Append(",M_AttributeSetInstance_ID=").Append(M_AttributeSetInstance_ID)
            .Append("]");
        return sb.ToString();
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true if can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && GetParent().IsComplete())
        {
            Log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "M_InventoryLine"));
            return false;
        }
        if (newRecord && m_isManualEntry)
        {
            //	Product requires ASI
            if (M_AttributeSetInstance_ID == 0)
            {
                var product = MProduct.Get(GetCtx(), M_Product_ID);
                MAttributeSet.ValidateAttributeSetInstanceMandatory(product!, Table_ID, IsSOTrx(),
                    M_AttributeSetInstance_ID);
                /*if (product != null && product.isASIMandatory(isSOTrx(), getAD_Org_ID()))
                {
                    log.saveError("FillMandatory", Msg.getElement(getCtx(), COLUMNNAME_M_AttributeSetInstance_ID));
                    return false;
                }*/
            }	//	No ASI
        }	//	new or manual

        //	Set Line No
        if (Line == 0)
        {
            var sql = "SELECT COALESCE(MAX(Line),0)+10 AS DefaultValue FROM M_InventoryLine WHERE M_Inventory_ID=?";
            var ii = DB.GetSQLValue(Get_TrxName(), sql, M_Inventory_ID);
            Line = ii;
        }

        // Enforce QtyCount >= 0  - teo_sarca BF [ 1722982 ]
        // GlobalQSS -> reverting this change because of Bug 2904321 - Create Inventory Count List not taking negative qty products
        /*
        if ( (!newRecord) && is_ValueChanged("QtyCount") && getQtyCount().signum() < 0)
        {
            log.saveError("Warning", Msg.getElement(getCtx(), COLUMNNAME_QtyCount)+" < 0");
            return false;
        }
        */
        //	Enforce Qty UOM
        if (newRecord || Is_ValueChanged(COLUMNNAME_QtyCount))
        {
            SetQtyCount(QtyCount);
        }
        if (newRecord || Is_ValueChanged(COLUMNNAME_QtyInternalUse))
        {
            SetQtyInternalUse(QtyInternalUse);
        }

        //	InternalUse Inventory
        if ((QtyInternalUse ?? 0m) != 0m)
        {
            if (!INVENTORYTYPE_ChargeAccount.Equals(InventoryType))
            {
                InventoryType = INVENTORYTYPE_ChargeAccount;
            }
            //
            if (C_Charge_ID == 0)
            {
                Log.SaveError("InternalUseNeedsCharge", "");
                return false;
            }
        }
        else if (INVENTORYTYPE_ChargeAccount.Equals(InventoryType))
        {
            if (C_Charge_ID == 0)
            {
                Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "C_Charge_ID"));
                return false;
            }
        }
        else if (C_Charge_ID != 0)
        {
            C_Charge_ID = 0;
        }

        //	Set AD_Org to parent if not charge
        if (C_Charge_ID == 0)
        {
            Set_Value(COLUMNNAME_AD_Org_ID, GetParent().AD_Org_ID); //	Java: setAD_Org_ID (parent's)
        }

        return true;
    }

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>true.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return false;
        }

        //	Create MA
        //if (newRecord && success
        //	&& m_isManualEntry && getM_AttributeSetInstance_ID() == 0)
        //	createMA();
        //  Java's createMA() is a private method that is never called (the call above is commented out); it also
        //  depends on the absent MInventoryLineMA model, so it is omitted rather than invented on the generated
        //  X_M_InventoryLineMA row (see the type remarks).
        return true;
    }

    /// <summary>
    /// Is Internal Use Inventory.
    /// </summary>
    /// <returns>true if is internal use inventory.</returns>
    public bool IsInternalUseInventory()
    {
        /* TODO: need to add M_Inventory.IsInternalUseInventory flag
            see FR [ 1879029 ] Added IsInternalUseInventory flag to M_Inventory table
        MInventory parent = GetParent();
        return parent != null && parent.isInternalUseInventory();
        */
        return (QtyInternalUse ?? 0m) != 0m;
    }

    /// <summary>
    /// Get Movement Qty (absolute value).
    /// <li>negative value means outgoing trx.</li>
    /// <li>positive value means incoming trx.</li>
    /// </summary>
    /// <returns>movement qty.</returns>
    public decimal? GetMovementQty()
    {
        if (IsInternalUseInventory())
        {
            return -(QtyInternalUse ?? 0m);
        }
        return (QtyCount ?? 0m) - (QtyBook ?? 0m);
    }

    /// <summary>
    /// Is an outgoing transaction.
    /// </summary>
    /// <returns>true if is an outgoing transaction.</returns>
    public bool IsSOTrx() => (GetMovementQty() ?? 0m) < 0m;

    /// <summary>
    /// Get Price Actual (base currency).
    /// </summary>
    /// <returns>price actual.</returns>
    public decimal? GetPriceActual()
    {
        var priceActual = MConversionRate.ConvertBase(GetCtx(), CurrentCostPrice, C_Currency_ID,
            GetDateAcct(), C_ConversionType_ID,
            GetAD_Client_ID(), GetAD_Org_ID());
        return priceActual;
    }

    /// <summary>
    /// Get Date Acct (the parent's movement date).
    /// </summary>
    /// <returns>date.</returns>
    public DateTime? GetDateAcct() => GetParent().MovementDate;

    /// <summary>
    /// Get the reversal document line.
    /// </summary>
    /// <returns>The reversal line, or <see langword="null"/> when there is none.</returns>
    public IDocumentLine? GetReversalDocumentLine()
    {
        if (GetReversalLine_ID() <= 0)
        {
            return null;
        }
        return new MInventoryLine(GetCtx(), GetReversalLine_ID(), Get_TrxName());
    }

    /// <summary>Attribute Set Instance To (not applicable to inventory lines).</summary>
    /// <inheritdoc />
    public int M_AttributeSetInstanceTo_ID
    {
        get
        {
            // TODO Auto-generated method stub
            return -1;
        }
    }

    /// <summary>Locator To (not applicable to inventory lines).</summary>
    /// <inheritdoc />
    public int M_LocatorTo_ID
    {
        get
        {
            // TODO Auto-generated method stub
            return -1;
        }
    }

    /// <inheritdoc />
    public int C_DocType_ID => GetParent().C_DocType_ID;

    /// <summary>Java <c>getC_DocType_ID()</c>.</summary>
    /// <returns>Document type id of the parent inventory.</returns>
    public int GetC_DocType_ID() => C_DocType_ID;

    /// <inheritdoc />
    public decimal? GetPriceActualCurrency() => CurrentCostPrice;

    /// <inheritdoc />
    public int C_Currency_ID => GetC_Currency_ID();

    /// <summary>Java <c>getC_Currency_ID()</c>.</summary>
    /// <returns>The client currency.</returns>
    public int GetC_Currency_ID() => MClientInfo.Get(GetCtx(), GetAD_Client_ID()).GetC_Currency_ID();

    /// <inheritdoc />
    public int C_ConversionType_ID => GetC_ConversionType_ID();

    /// <summary>Java <c>getC_ConversionType_ID()</c>.</summary>
    /// <returns>The default conversion type of the client.</returns>
    public int GetC_ConversionType_ID() => MConversionType.GetDefault(GetAD_Client_ID());

    /// <inheritdoc />
    public bool IsReversalParent() => M_InventoryLine_ID < GetReversalLine_ID();

    /// <inheritdoc />
    public int GetReversalLine_ID() => ReversalLine_ID;

    /// <inheritdoc />
    public void SetReversalLine_ID(int reversalLineId) => ReversalLine_ID = reversalLineId;

    /// <summary>Java's inherited <c>getDescription()</c>.</summary>
    /// <returns>The description.</returns>
    public string? GetDescription() => Description;
}
