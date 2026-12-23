using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Project Issue Model.
/// Line-for-line port of <c>org.compiere.model.MProjectIssue</c> (254 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> →
/// <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c>; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; flags are the <c>"Y"</c>/<c>"N"</c> strings (<c>setPosted(false)</c> →
/// <c>"N"</c>, <c>setProcessed(false)</c> → <c>"N"</c>). The inherited Java <c>log</c> field → a private static
/// <see cref="CLogger"/> (no instance logger on <see cref="PO"/>).</para>
/// <para><b>Generated-base substitutions:</b> the C# generator does not emit the Java reference-list constants, so the
/// <c>MOVEMENTTYPE_WorkOrder_</c> value referenced by <c>MTransaction</c> (declared by Java's generated
/// <c>X_M_Transaction</c>, value <c>"W-"</c>) and <c>DOCBASETYPE_ProjectIssue</c> (declared by Java's generated
/// <c>X_C_DocType</c>, value <c>"PJI"</c>) are declared here with the identical values (the same substitution already
/// used by <see cref="MBankAccount"/>). The generated C# <c>X_C_ProjectIssue.C_Project_ID</c> is getter-only, so Java's
/// generated setter is written through the instance <see cref="PO.Set_ValueOfColumn(string, object?)"/>; the same is
/// done for the getter-only <c>X_M_Transaction.C_ProjectIssue_ID</c> of the new transaction row.</para>
/// <para><b>Absent dependencies:</b> none of this class's Java dependencies is missing from the port — <c>MProduct</c>,
/// <c>MTransaction</c>, <c>MLocator</c>, <c>MStorage</c>, <c>MDocType</c>, <c>MClientInfo</c>,
/// <c>MConversionType</c> and <c>IDocumentLine</c> are all compiled. <c>MProduct.isStocked()</c> (Java's override
/// <c>super.isStocked() &amp;&amp; isItem()</c>) is the ported <see cref="MProduct.IsStockedProduct()"/>;
/// <c>MClient.getC_Currency_ID()</c> (which null-checks its cached <c>MClientInfo</c> and returns 0) is reproduced as
/// <c>MClientInfo.Get(...).GetC_Currency_ID()</c>; the ported <c>MClientInfo.Get</c> throws when the mandatory
/// <c>AD_ClientInfo</c> row is missing, which is the same information Java would have logged as an inconsistency.</para>
/// <para><b>Interface</b>: Java's <c>implements IDocumentLine</c> is kept. The C# interface declares the Java getters as
/// properties where the ported interface does (<c>C_DocType_ID</c>, <c>C_Currency_ID</c>,
/// <c>C_ConversionType_ID</c>, <c>M_LocatorTo_ID</c>, <c>M_AttributeSetInstanceTo_ID</c>) and keeps the
/// <c>getDateAcct/getMovementQty/isSOTrx/...</c> methods; <c>getDescription()</c> is added over the generated
/// <c>Description</c> property and <c>getMovementQty()</c> over the generated <c>MovementQty</c> property.</para>
/// <para><b>Nullable arithmetic:</b> Java's <c>getMovementQty().negate()</c> raises a <c>NullPointerException</c> on a
/// null quantity; the port reads the column with <c>?? 0m</c>, which is the same value for every non-null quantity and
/// cannot crash (the convention of the ported <c>MDunningRunLine</c>).</para>
/// <para><b>Omitted Java members</b>: <c>serialVersionUID</c> (no Java serialization). Java's <c>/** @todo Transaction
/// */</c> marker is kept as a comment. No other member is omitted.</para>
/// <para><b>Rebase note:</b> this real class removes the <c>MProjectIssue</c> gap documented in
/// <c>MProject</c>, <c>MProjectLine</c> (whose <c>SetMProjectIssue</c> takes the generated row) and
/// <c>Doc_ProjectIssue</c> (whose <c>MProjectIssue.getParent()</c> is reproduced inline). Those compiled files were not
/// edited by this port; they can be rebased onto this model without changing the persisted columns.</para>
/// </remarks>
public class MProjectIssue : X_C_ProjectIssue, IDocumentLine
{
    /// <summary>Movement type: work order ("W-"); Java's generated <c>X_M_Transaction</c> declares it.</summary>
    private const string MOVEMENTTYPE_WorkOrder_ = "W-";

    /// <summary>Document base type: project issue ("PJI"); Java's generated <c>X_C_DocType</c> declares it.</summary>
    private const string DOCBASETYPE_ProjectIssue = "PJI";

    /// <summary>Logger (Java's inherited <c>log</c> field).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProjectIssue));

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectIssue_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectIssue(IDictionary<string, object?> ctx, int C_ProjectIssue_ID, string? trxName)
        : base(ctx, C_ProjectIssue_ID, trxName)
    {
        if (C_ProjectIssue_ID == 0)
        {
            //	setC_Project_ID (0);
            //	setLine (0);
            //	setM_Locator_ID (0);
            //	setM_Product_ID (0);
            //	setMovementDate (new Timestamp(System.currentTimeMillis()));
            MovementQty = 0m; //	setMovementQty (Env.ZERO)
            Posted = "N"; //	setPosted (false)
            Processed = "N"; //	setProcessed (false)
        }
    }	//	MProjectIssue

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectIssue(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MProjectIssue

    /// <summary>
    /// New Parent Constructor.
    /// </summary>
    /// <param name="project">parent.</param>
    public MProjectIssue(MProject project)
        : this(project.GetCtx(), 0, project.Get_TrxName())
    {
        SetClientOrg(project.AD_Client_ID, project.AD_Org_ID);
        Set_ValueOfColumn(COLUMNNAME_C_Project_ID, project.C_Project_ID); //	setC_Project_ID (getter-only in the generated base)
        Line = GetNextLine(); //	setLine (getNextLine())
        m_parent = project;
        //
        //	setM_Locator_ID (0);
        //	setM_Product_ID (0);
        //
        MovementDate = DateTime.Now; //	setMovementDate (new Timestamp(System.currentTimeMillis()))
        MovementQty = 0m; //	setMovementQty (Env.ZERO)
        Posted = "N"; //	setPosted (false)
        Processed = "N"; //	setProcessed (false)
    }	//	MProjectIssue

    /// <summary>Parent.</summary>
    private MProject? m_parent;

    /// <summary>
    /// Get the next Line No.
    /// </summary>
    /// <returns>next line no.</returns>
    private int GetNextLine()
        => DB.GetSQLValue(Get_TrxName(),
            "SELECT COALESCE(MAX(Line),0)+10 FROM C_ProjectIssue WHERE C_Project_ID=?", C_Project_ID);

    /// <summary>
    /// Set Mandatory Values.
    /// </summary>
    /// <param name="M_Locator_ID">locator.</param>
    /// <param name="M_Product_ID">product.</param>
    /// <param name="MovementQty">qty.</param>
    public void SetMandatory(int M_Locator_ID, int M_Product_ID, decimal? MovementQty)
    {
        this.M_Locator_ID = M_Locator_ID;
        this.M_Product_ID = M_Product_ID;
        this.MovementQty = MovementQty;
    }	//	setMandatory

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>project, or <see langword="null"/> when this issue has no project.</returns>
    public MProject? GetParent()
    {
        if (m_parent is null && C_Project_ID != 0)
        {
            m_parent = new MProject(GetCtx(), C_Project_ID, Get_TrxName());
        }

        return m_parent;
    }	//	getParent

    /**************************************************************************
     * 	Process Issue
     *	@return true if processed
     */
    /// <summary>
    /// Process Issue.
    /// </summary>
    /// <returns><see langword="true"/> if processed.</returns>
    public bool Process()
    {
        if (!Save())
        {
            return false;
        }

        if (M_Product_ID == 0)
        {
            Log.Log(LogLevel.Severe, "No Product");
            return false;
        }

        var product = MProduct.Get(GetCtx(), M_Product_ID);

        //	If not a stocked Item nothing to do
        if (!product!.IsStockedProduct())
        {
            Processed = "Y"; //	setProcessed(true)
            return Save();
        }

        /** @todo Transaction */

        //	**	Create Material Transactions **
        var mTrx = new MTransaction(GetCtx(), AD_Org_ID,
            MOVEMENTTYPE_WorkOrder_,
            M_Locator_ID, M_Product_ID, M_AttributeSetInstance_ID,
            -(MovementQty ?? 0m), MovementDate, Get_TrxName());
        mTrx.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_C_ProjectIssue_ID, C_ProjectIssue_ID); //	setC_ProjectIssue_ID (getter-only in the generated base)
        //
        var loc = MLocator.Get(GetCtx(), M_Locator_ID);
        if (MStorage.Add(GetCtx(), loc!.M_Warehouse_ID, M_Locator_ID,
                M_Product_ID, M_AttributeSetInstance_ID, M_AttributeSetInstance_ID,
                -(MovementQty ?? 0m), null, null, Get_TrxName()))
        {
            if (mTrx.Save(Get_TrxName()))
            {
                Processed = "Y"; //	setProcessed (true)
                if (Save())
                {
                    return true;
                }
                else
                {
                    Log.Log(LogLevel.Severe, "Issue not saved");		//	requires trx !!
                }
            }
            else
            {
                Log.Log(LogLevel.Severe, "Transaction not saved");	//	requires trx !!
            }
        }
        else
        {
            Log.Log(LogLevel.Severe, "Storage not updated");			//	OK
        }

        //
        return false;
    }	//	process

    /// <summary>Document type id (Java <c>getC_DocType_ID</c>).</summary>
    public int C_DocType_ID
        => MDocType.GetDocType(DOCBASETYPE_ProjectIssue, AD_Org_ID);

    /// <summary>Target locator id (Java <c>getM_LocatorTo_ID</c>; always 0 for a project issue).</summary>
    public int M_LocatorTo_ID => 0;

    /// <summary>Target attribute-set instance id (Java <c>getM_AttributeSetInstanceTo_ID</c>; always 0).</summary>
    public int M_AttributeSetInstanceTo_ID => 0;

    /// <summary>Accounting date (Java <c>getDateAcct</c>): the movement date.</summary>
    /// <returns>the movement date.</returns>
    public DateTime? GetDateAcct() => MovementDate;

    /// <summary>Whether this is a sales transaction (Java <c>isSOTrx</c>; always <see langword="false"/>).</summary>
    /// <returns><see langword="false"/>.</returns>
    public bool IsSOTrx() => false;

    /// <summary>Reversed line id (Java <c>getReversalLine_ID</c>; none).</summary>
    /// <returns>0.</returns>
    public int GetReversalLine_ID() => 0;

    /// <summary>Actual price (Java <c>getPriceActual</c>; a project issue has no price).</summary>
    /// <returns><c>0m</c>.</returns>
    public decimal? GetPriceActual() => 0m;

    /// <summary>Reversed document line (Java <c>getReversalDocumentLine</c>; none).</summary>
    /// <returns><see langword="null"/>.</returns>
    public IDocumentLine? GetReversalDocumentLine() => null;

    /// <summary>Actual price in the document currency (Java <c>getPriceActualCurrency</c>; no price).</summary>
    /// <returns><c>0m</c>.</returns>
    public decimal? GetPriceActualCurrency() => 0m;

    /// <summary>Description (Java <c>getDescription</c> over the generated property).</summary>
    /// <returns>the description.</returns>
    public string? GetDescription() => Description;

    /// <summary>Movement quantity (Java <c>getMovementQty</c> over the generated property).</summary>
    /// <returns>the movement quantity.</returns>
    public decimal? GetMovementQty() => MovementQty;

    /// <summary>Currency id (Java <c>getC_Currency_ID</c>): the client's accounting currency.</summary>
    public int C_Currency_ID
    {
        get
        {
            var client = MClient.Get(GetCtx());
            return MClientInfo.Get(GetCtx(), client.GetID()).GetC_Currency_ID();
        }
    }

    /// <summary>Conversion type id (Java <c>getC_ConversionType_ID</c>): the client default.</summary>
    public int C_ConversionType_ID
        => MConversionType.GetDefault(AD_Client_ID);

    /// <summary>Whether this line is a reversal parent (Java <c>isReversalParent</c>; never).</summary>
    /// <returns><see langword="false"/>.</returns>
    public bool IsReversalParent() => false;
}	//	MProjectIssue
