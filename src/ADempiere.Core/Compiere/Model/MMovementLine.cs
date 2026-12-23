using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Inventory Move Line Model.
/// Line-for-line port of <c>org.compiere.model.MMovementLine</c> (419 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>BigDecimal.ZERO</c> -&gt; <c>0m</c>; <c>StringBuilder</c> -&gt; <see cref="StringBuilder"/>;
/// <c>RoundingMode.HALF_UP</c> -&gt; <see cref="MidpointRounding.AwayFromZero"/> (the ported
/// <c>MInventoryLine</c>/<c>MInOutLine</c> convention); <c>IllegalArgumentException</c> -&gt;
/// <see cref="ArgumentException"/>; <c>Util.isEmpty</c> -&gt; <c>global::Compiere.Util.Util.IsEmpty</c>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_M_MovementLine"/> cannot be edited):</para>
/// <list type="bullet">
/// <item>The Java document constants this class compares (<c>MMovement.DOCACTION_Void</c>,
/// <c>MMovement.DOCSTATUS_*</c>, inherited from <c>X_M_Movement</c>/<c>DocAction</c>) are not emitted by the C#
/// generator; the identical values are taken from the ported <see cref="Compiere.Process.DocAction"/> interface, the same
/// substitution <c>MCash</c>/<c>MMovement</c> document.</item>
/// <item><c>M_Movement_ID</c> and <c>M_AttributeSetInstanceTo_ID</c> are getter-only properties in C#, so Java's
/// generated <c>setM_Movement_ID</c>/<c>setM_AttributeSetInstanceTo_ID</c> are written through the protected
/// <see cref="PO.Set_Value(string, object?)"/> value layer on this instance (what the Java setters do).</item>
/// <item>Java overrides <c>setMovementQty</c> (UOM precision enforcement) and <c>setM_Locator_ID</c>/
/// <c>setM_LocatorTo_ID</c> (negative-id guard); the generated C# setters are properties and therefore not virtual, so
/// the overrides are exposed as <see cref="SetMovementQty"/>, <see cref="SetM_Locator_ID"/> and
/// <see cref="SetM_LocatorTo_ID"/> and every internal Java call uses them (the substitution <c>MInventoryLine</c> uses
/// for the same case). <c>getM_AttributeSetInstanceTo_ID()</c> is a Java override of a generated getter, so it is kept as
/// the <see cref="GetM_AttributeSetInstanceTo_ID"/> method.</item>
/// <item>The Java generated relation loader <c>getReversalLine()</c> (returning <c>I_M_MovementLine</c>) has no C#
/// counterpart, so <see cref="GetReversalDocumentLine"/> loads the reversal line by id — exactly what
/// <c>MInventoryLine</c>/<c>MInOutLine</c> document for the same gap.</item>
/// <item><c>MClient.getC_Currency_ID()</c> is replaced by <c>MClientInfo.Get(ctx, getAD_Client_ID()).GetC_Currency_ID()</c>
/// (the client-info currency is what Java's <c>MClient.getC_Currency_ID()</c> returns; the same substitution
/// <c>MInventoryLine</c> documents).</item>
/// <item>Java's <c>getMovementLineMA()</c> returns <c>List&lt;MMovementLineMA&gt;</c>; that model is absent, so the rows
/// are read through <see cref="Query"/> as the generated <see cref="X_M_MovementLineMA"/> (same table, client filter,
/// parameters and <c>Created</c> ordering as Java). Java passes <c>get_TableName()</c> as the transaction name there (a
/// copy/paste bug); the port keeps the same argument for line-for-line parity.</item>
/// </list>
/// <para><b>Interface implementation:</b> this class implements <see cref="IDocumentLine"/> and
/// <see cref="DocumentReversalLineEnable"/> exactly as Java does; the document id/currency/conversion members that are
/// not columns of <c>M_MovementLine</c> are exposed both as the interface properties and as the Java-named
/// <c>Get…()</c> methods (the pattern <c>MInOutLine</c>/<c>MInventoryLine</c> use).</para>
/// <para><b>Assertions kept where Java throws:</b> <c>MAttributeSet.ValidateAttributeSetInstanceMandatory(product, …)</c>
/// dereferences the product, which Java performs without a null test (a <c>NullPointerException</c> when the product id
/// is unknown) — the port passes the loaded product with the null-forgiving operator so the same failure surfaces.
/// <c>MWarehouse.Get</c>/<c>MLocator.GetDefault</c> results are dereferenced the same way.</para>
/// <para><b>Callers that can now be rebased:</b> <c>Compiere.Model.Documents.MMovement.GetLines</c> returns
/// <see cref="X_M_MovementLine"/>[] and documents that this class is missing (it also has private
/// <c>AddLineDescription</c>/<c>CreateMovementLineMA</c> helpers); it can now return
/// <see cref="MMovementLine"/>[] and use <see cref="AddDescription"/> and the generated
/// <see cref="X_M_MovementLineMA"/> row for the MA records. The postings (<c>Compiere.Acct.Post.Doc_Movement</c>) and the
/// costing layer (<c>CostEngine</c>/<c>AbstractCostingMethod</c>/<c>AverageInvoiceCostingMethod</c>/<c>MTransaction</c>)
/// document the same generated-row substitution for this class and can now use it. The persisted columns do not
/// change.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and the commented-out body of
/// <c>getM_AttributeSetInstanceTo_ID</c> (kept as one expression).</para>
/// </remarks>
public class MMovementLine : X_M_MovementLine, IDocumentLine, DocumentReversalLineEnable
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MMovementLine));

    /// <summary>Parent.</summary>
    private MMovement? m_parent;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_MovementLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MMovementLine(IDictionary<string, object?> ctx, int M_MovementLine_ID, string? trxName)
        : base(ctx, M_MovementLine_ID, trxName)
    {
        if (M_MovementLine_ID == 0)
        {
            //	SetM_LocatorTo_ID (0);	// @M_LocatorTo_ID@
            //	SetM_Locator_ID (0);	// @M_Locator_ID@
            //	SetM_MovementLine_ID (0);
            //	SetLine (0);
            //	SetM_Product_ID (0);
            M_AttributeSetInstance_ID = 0; //	ID
            SetMovementQty(0m); //	Java: setMovementQty (Env.ZERO) - 1
            TargetQty = 0m; //	0
            ScrappedQty = 0m;
            ConfirmedQty = 0m;
            Processed = "N"; //	setProcessed(false)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MMovementLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent constructor.
    /// </summary>
    /// <param name="parent">parent.</param>
    public MMovementLine(MMovement parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_Value(COLUMNNAME_M_Movement_ID, parent.M_Movement_ID); //	setM_Movement_ID (getter-only in C#)
    }

    /// <summary>
    /// Get AttributeSetInstance To.
    /// </summary>
    /// <returns>ASI.</returns>
    /// <remarks>Java's override of the generated getter only returns <c>super.getM_AttributeSetInstanceTo_ID()</c>; the
    /// generated C# property is getter-only and not virtual, so the Java-named method is kept here.</remarks>
    public int GetM_AttributeSetInstanceTo_ID() => M_AttributeSetInstanceTo_ID;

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
    /// Get Product.
    /// </summary>
    /// <returns>product or null if not defined.</returns>
    public MProduct? GetProduct()
    {
        if (M_Product_ID != 0)
        {
            return MProduct.Get(GetCtx(), M_Product_ID);
        }

        return null;
    }

    /// <summary>
    /// Set Movement Qty - enforce UOM precision.
    /// </summary>
    /// <param name="MovementQty">qty.</param>
    /// <remarks>Java overrides the generated <c>setMovementQty</c>; the generated C# setter is a property and cannot be
    /// overridden, so the override is this method (see the type remarks).</remarks>
    public void SetMovementQty(decimal? MovementQty)
    {
        if (MovementQty is not null)
        {
            var product = GetProduct();
            if (product is not null)
            {
                var precision = product.GetUOMPrecision();
                MovementQty = Math.Round(MovementQty ?? 0m, precision, MidpointRounding.AwayFromZero);
            }
        }

        Set_Value(COLUMNNAME_MovementQty, MovementQty); //	super.setMovementQty(MovementQty)
    }

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>Parent Movement.</returns>
    public MMovement GetParent()
    {
        m_parent ??= new MMovement(GetCtx(), M_Movement_ID, Get_TrxName());
        return m_parent;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && GetParent().IsComplete())
        {
            Log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "M_MovementLine"));
            return false;
        }

        //	Set Line No
        if (Line == 0)
        {
            const string LineSql =
                "SELECT COALESCE(MAX(Line),0)+10 AS DefaultValue FROM M_MovementLine WHERE M_Movement_ID=?";
            var ii = DB.GetSQLValue(Get_TrxName(), LineSql, M_Movement_ID);
            Line = ii;
        }

        //either movement between locator or movement between lot
        if (M_Locator_ID == M_LocatorTo_ID && M_AttributeSetInstance_ID == M_AttributeSetInstanceTo_ID)
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(),
                "@M_Locator_ID@ == @M_LocatorTo_ID@ and @M_AttributeSetInstance_ID@ == @M_AttributeSetInstanceTo_ID@"));
            return false;
        }

        //	Java's getMovementQty().signum() == 0 (a NullPointerException on a null quantity); the port compares the
        //	value or zero, as the ported cost classes document for the same pattern.
        if ((MovementQty ?? 0m) == 0m)
        {
            if (Compiere.Process.DocAction.ACTION_Void.Equals(GetParent().DocAction)
                && (Compiere.Process.DocAction.STATUS_Drafted.Equals(GetParent().DocStatus)
                    || Compiere.Process.DocAction.STATUS_Invalid.Equals(GetParent().DocStatus)
                    || Compiere.Process.DocAction.STATUS_InProgress.Equals(GetParent().DocStatus)
                    || Compiere.Process.DocAction.STATUS_Approved.Equals(GetParent().DocStatus)
                    || Compiere.Process.DocAction.STATUS_NotApproved.Equals(GetParent().DocStatus)
                )
               )
            {
                // [ 2092198 ] Error voiding an Inventory Move - globalqss
                // zero allowed in this case (action Void and status Draft)
            }
            else
            {
                Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "MovementQty"));
                return false;
            }
        }

        //	Qty Precision
        if (newRecord || Is_ValueChanged(COLUMNNAME_MovementQty))
        {
            SetMovementQty(MovementQty);
        }

        //      Mandatory Instance
        var product = GetProduct();
        MAttributeSet.ValidateAttributeSetInstanceMandatory(product!, Table_ID, IsSOTrx(), M_AttributeSetInstance_ID);
        /*if (getM_AttributeSetInstance_ID() == 0) {
            if (product != null && product.isASIMandatory(false, getAD_Org_ID())) {
                log.saveError("FillMandatory", Msg.getElement(getCtx(), COLUMNNAME_M_AttributeSetInstance_ID));
                return false;
            }
        }*/
        if (M_AttributeSetInstanceTo_ID == 0)
        {
            //instance id default to same for movement between locator
            if (M_Locator_ID != M_LocatorTo_ID)
            {
                if (M_AttributeSetInstance_ID != 0) //set to from
                {
                    Set_Value(COLUMNNAME_M_AttributeSetInstanceTo_ID, M_AttributeSetInstance_ID);
                }
            }

            MAttributeSet.ValidateAttributeSetInstanceMandatory(product!, Table_ID, IsSOTrx(),
                M_AttributeSetInstanceTo_ID);
            /*if (product != null && product.isASIMandatory(true, getAD_Org_ID()) && getM_AttributeSetInstanceTo_ID() == 0)
            {
                log.saveError("FillMandatory", Msg.getElement(getCtx(), COLUMNNAME_M_AttributeSetInstanceTo_ID));
                return false;
            }*/
        } //      ASI

        return true;
    }

    /// <summary>
    /// Set Distribution Order Line. Does not set Quantity!
    /// </summary>
    /// <param name="distributionOrderLineId">distribution order line.</param>
    /// <param name="productId">product.</param>
    /// <param name="attributeSetInstanceId">attribute set instance.</param>
    /// <param name="attributeSetInstanceToId">attribute set instance to.</param>
    /// <param name="warehouseId">warehouse.</param>
    /// <param name="locatorId">locator.</param>
    /// <param name="locatorToId">locator to.</param>
    /// <param name="line">line.</param>
    /// <param name="description">description.</param>
    /// <param name="Qty">used only to find suitable locator.</param>
    /// <param name="isReceipt">receipt.</param>
    public void SetOrderLine(int distributionOrderLineId, int productId, int attributeSetInstanceId,
        int attributeSetInstanceToId, int warehouseId, int locatorId, int locatorToId, int line, string? description,
        decimal? Qty, bool isReceipt)
    {
        DD_OrderLine_ID = distributionOrderLineId;
        Line = line;
        //setC_UOM_ID(oLine.getC_UOM_ID());
        var product = MProduct.Get(GetCtx(), productId);
        if (product is null)
        {
            Set_ValueNoCheck(COLUMNNAME_M_Product_ID, null);
            Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstance_ID, null);
            Set_ValueNoCheck(COLUMNNAME_M_AttributeSetInstanceTo_ID, null);
            Set_ValueNoCheck(COLUMNNAME_M_Locator_ID, null);
            Set_ValueNoCheck(COLUMNNAME_M_LocatorTo_ID, null);
        }
        else
        {
            M_Product_ID = productId;
            M_AttributeSetInstance_ID = attributeSetInstanceId;
            Set_Value(COLUMNNAME_M_AttributeSetInstanceTo_ID, attributeSetInstanceToId); // getter-only in C#
            //
            if (product.IsItem())
            {
                //	Java dereferences the warehouse without a null test (a NullPointerException when it is unknown).
                var warehouse = MWarehouse.Get(GetCtx(), warehouseId);
                var locator = MLocator.GetDefault(warehouse!);
                if (locator is null)
                {
                    throw new AdempiereException("@M_Warehouse_ID@ " + warehouse!.Name
                                                 + " @M_Locator_ID@ @IsDefault@ @NotFound@");
                }

                if (isReceipt)
                {
                    SetM_Locator_ID(locator.M_Locator_ID);
                    SetM_LocatorTo_ID(locatorToId);
                }
                else
                {
                    SetM_Locator_ID(locatorId);
                    SetM_LocatorTo_ID(locator.M_Locator_ID);
                }
            }
            else
            {
                Set_ValueNoCheck(COLUMNNAME_M_Locator_ID, null);
                Set_ValueNoCheck(COLUMNNAME_M_LocatorTo_ID, null);
            }
        }

        Description = description;
        SetMovementQty(Qty);
    }

    /// <summary>
    /// Set M_Locator_ID.
    /// </summary>
    /// <param name="M_Locator_ID">id.</param>
    /// <remarks>Java overrides the generated setter; the generated C# setter is a property, so the override is this
    /// method (see the type remarks).</remarks>
    public void SetM_Locator_ID(int M_Locator_ID)
    {
        if (M_Locator_ID < 0)
        {
            throw new ArgumentException("M_Locator_ID is mandatory.");
        }

        //      set to 0 explicitly to reset
        Set_Value(COLUMNNAME_M_Locator_ID, M_Locator_ID);
    }

    /// <summary>
    /// Set M_LocatorTo_ID.
    /// </summary>
    /// <param name="M_LocatorTo_ID">id.</param>
    /// <remarks>Java overrides the generated setter; the generated C# setter is a property, so the override is this
    /// method (see the type remarks).</remarks>
    public void SetM_LocatorTo_ID(int M_LocatorTo_ID)
    {
        if (M_LocatorTo_ID < 0)
        {
            throw new ArgumentException("M_LocatorTo_ID is mandatory.");
        }

        //      set to 0 explicitly to reset
        Set_Value(COLUMNNAME_M_LocatorTo_ID, M_LocatorTo_ID);
    }

    /// <summary>
    /// Get Movement lines Of Distribution Order Line.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="DD_OrderLine_ID">line.</param>
    /// <param name="where">optional addition where clause.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>array of receipt lines.</returns>
    public static MMovementLine[] GetOfOrderLine(IDictionary<string, object?> ctx,
        int DD_OrderLine_ID, string? where, string? trxName)
    {
        var whereClause = COLUMNNAME_DD_OrderLine_ID + "=?";
        if (!global::Compiere.Util.Util.IsEmpty(where))
        {
            whereClause += " AND (" + where + ")";
        }

        //
        var list = new Query(ctx, Table_Name, whereClause, trxName)
            .SetParameters(DD_OrderLine_ID)
            .List<MMovementLine>();
        return [.. list];
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Table_Name + "[" + GetID()
               + ", M_Product_ID=" + M_Product_ID
               + ", M_ASI_ID=" + M_AttributeSetInstance_ID
               + ", M_ASITo_ID=" + M_AttributeSetInstanceTo_ID
               + ", M_Locator_ID=" + M_Locator_ID
               + ", M_LocatorTo_ID=" + M_LocatorTo_ID
               + "]";
    }

    /// <summary>
    /// Get the reversal document line.
    /// </summary>
    /// <returns>the reversal line, or <see langword="null"/> when there is none.</returns>
    /// <remarks>Java casts the generated relation loader <c>getReversalLine()</c>; that loader is not emitted by the C#
    /// generator, so the line is loaded by id (the substitution <c>MInventoryLine</c> documents).</remarks>
    public IDocumentLine? GetReversalDocumentLine()
    {
        if (ReversalLine_ID <= 0)
        {
            return null;
        }

        return new MMovementLine(GetCtx(), ReversalLine_ID, Get_TrxName());
    }

    /// <summary>
    /// Get Date Acct (the parent's movement date).
    /// </summary>
    /// <returns>date.</returns>
    public DateTime? GetDateAcct() => GetParent().MovementDate;

    /// <summary>
    /// Get Price Actual (always zero for movement lines).
    /// </summary>
    /// <returns><c>Env.ZERO</c>.</returns>
    public decimal? GetPriceActual() => 0m;

    /// <summary>Java <c>getC_DocType_ID()</c>.</summary>
    /// <returns>The document type of the parent movement.</returns>
    public int GetC_DocType_ID() => C_DocType_ID;

    /// <summary>
    /// Is SO Trx (movement lines are never sales transactions).
    /// </summary>
    /// <returns><see langword="false"/>.</returns>
    public bool IsSOTrx() => false;

    /// <inheritdoc />
    public decimal? GetPriceActualCurrency() => 0m; //	Java: BigDecimal.ZERO

    /// <summary>Java <c>getC_Currency_ID()</c>.</summary>
    /// <returns>The client currency.</returns>
    public int GetC_Currency_ID() => MClientInfo.Get(GetCtx(), GetAD_Client_ID()).GetC_Currency_ID();

    /// <summary>Java <c>getC_ConversionType_ID()</c>.</summary>
    /// <returns>The default conversion type of the client.</returns>
    public int GetC_ConversionType_ID() => MConversionType.GetDefault(GetAD_Client_ID());

    /// <summary>
    /// Get Movement Instance.
    /// </summary>
    /// <returns>the movement-line MA rows.</returns>
    /// <remarks>Java returns <c>List&lt;MMovementLineMA&gt;</c>; that model is absent, so the generated
    /// <see cref="X_M_MovementLineMA"/> records are returned from the same table (same client filter, parameters and
    /// <c>Created</c> ordering). Java passes <c>get_TableName()</c> as the transaction name here (a Java copy/paste
    /// bug), which the port keeps for parity.</remarks>
    public List<X_M_MovementLineMA> GetMovementLineMA()
    {
        var whereClause = new StringBuilder();
        whereClause.Append(X_M_MovementLineMA.COLUMNNAME_M_MovementLine_ID).Append("=?");
        return new Query(GetCtx(), X_M_MovementLineMA.Table_Name, whereClause.ToString(), Get_TableName())
            .SetClient_ID()
            .SetParameters(M_MovementLine_ID)
            .SetOrderBy(X_M_MovementLineMA.COLUMNNAME_Created)
            .List<X_M_MovementLineMA>();
    }

    /// <inheritdoc />
    public bool IsReversalParent() => M_MovementLine_ID < ReversalLine_ID;

    // ---------------------------------------------------------------- IDocumentLine / DocumentReversalLineEnable

    /// <inheritdoc />
    public int C_DocType_ID => GetParent().C_DocType_ID;

    /// <inheritdoc />
    public int C_Currency_ID => GetC_Currency_ID();

    /// <inheritdoc />
    public int C_ConversionType_ID => GetC_ConversionType_ID();

    /// <summary>Java's inherited <c>getDescription()</c>.</summary>
    /// <returns>The description.</returns>
    public string? GetDescription() => Description;

    /// <summary>The movement quantity (Java's inherited <c>getMovementQty()</c>).</summary>
    /// <returns>The movement quantity.</returns>
    public decimal? GetMovementQty() => MovementQty;

    /// <inheritdoc />
    public int GetReversalLine_ID() => ReversalLine_ID;

    /// <inheritdoc />
    public void SetReversalLine_ID(int reversalLineId) => ReversalLine_ID = reversalLineId;
}
