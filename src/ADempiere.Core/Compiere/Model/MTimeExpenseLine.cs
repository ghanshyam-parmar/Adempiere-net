using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Cost;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Time + Expense Line Model.
/// Line-for-line port of <c>org.compiere.model.MTimeExpenseLine</c> (309 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <c>Compiere.Model</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage11</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere/Model/Stage11/**</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>ResultSet</c> → <see cref="DbDataReader"/>; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>?.</item>
/// <item><c>Env.ONE</c>/<c>Env.ZERO</c> → <c>1m</c>/<c>0m</c>: the ported <see cref="Env"/> declares no
/// <c>ONE</c>/<c>ZERO</c> constants (the same substitution the ported cost/engine classes document).</item>
/// <item><c>setDateExpense(new Timestamp(System.currentTimeMillis()))</c> → <c>DateExpense = DateTime.Now</c>.</item>
/// <item><b>Flag setters</b>: the Java generated setters take booleans (<c>setIsInvoiced(false)</c>,
/// <c>setIsTimeReport(false)</c>, <c>setProcessed(false)</c>); the generated C# row exposes those columns as
/// <see cref="string"/> properties, so the calls become the flag values <c>"N"</c> (the generated Java setters write the
/// same <c>"Y"</c>/<c>"N"</c>). Reads follow the same mapping: <c>isTimeReport()</c> → <c>IsTimeReport == "Y"</c>.</item>
/// <item><b>Overridden generated getters</b>: Java <c>MTimeExpenseLine</c> overrides the generated
/// <c>getQtyInvoiced()</c>, <c>getQtyReimbursed()</c>, <c>getPriceInvoiced()</c> and <c>getPriceReimbursed()</c> methods.
/// The generated C# columns are non-virtual properties, so the overrides are expressed as hiding properties
/// (<c>public new decimal? …</c>) that read the base value through <c>base.</c> and keep the base setter; this is the
/// established port idiom (see <c>MCostDetail.Amt</c>/<c>Qty</c>). Callers typed as
/// <see cref="MTimeExpenseLine"/> see the same fallback values the Java override produces.</item>
/// <item><c>Env.ZERO.compareTo(bd) == 0</c> → <c>bd == 0m</c>. Java throws a <c>NullPointerException</c> when the
/// column is unset (<c>bd</c> null); the C# comparison simply treats null as "not zero" and returns the fallback value,
/// i.e. the same value the unset-column path returns in Java when the quantity is zero.</item>
/// <item><c>MConversionRate.convert(ctx, amt, from, to, date, type, client, org)</c> →
/// <see cref="MConversionRate.Convert"/> (returns <see cref="decimal"/>?); the Java <c>BigDecimal</c> return maps to
/// the same nullable amount column.</item>
/// <item><c>Msg.translate(ctx, "S_TimeExpenseLine")</c> → <see cref="Msg.Translate(IDictionary{string, object}, string?)"/>;
/// <c>AdempiereException</c> → <see cref="AdempiereException"/>.</item>
/// <item><c>get_ValueOld("S_ResourceAssignment_ID") instanceof Integer</c> →
/// <c>Get_ValueOld(...) is int</c> (the old value is stored as a boxed <see cref="int"/>).</item>
/// <item><c>ra.setQty(...)</c>: the generated <c>X_S_ResourceAssignment.Qty</c> property is read-only in the port
/// (the Java <c>MResourceAssignment</c> flips the PO info to updateable), so the quantity is written with the public
/// cross-instance <c>Set_ValueOfColumn</c>; <c>ra.setDescription(...)</c>/<c>ra.saveEx()</c>/<c>ra.delete(false)</c> map
/// to the generated property, <see cref="PO.SaveEx()"/> and <see cref="PO.Delete(bool)"/>.</item>
/// <item><c>getApprovalAmt()</c> → <c>GetApprovalAmt()</c> returning <see cref="decimal"/>? (the nullable product, the
/// same null behaviour as the Java <c>BigDecimal.multiply</c> for an unset factor).</item>
/// <item><c>DB.executeUpdate(sql, trxName)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>
/// with <c>parameters: null</c>; the discarded row count is written with a discard (no Java variable is read).</item>
/// <item><c>java.io.Serializable</c>/<c>serialVersionUID</c>: no CLR equivalent, not used by any caller.</item>
/// </list>
/// <para><b>Absent models</b>: none - <c>MTimeExpense</c>, <c>MResourceAssignment</c>, <c>MConversionRate</c> and
/// <c>X_S_TimeExpenseLine</c>/<c>X_S_ResourceAssignment</c> are all ported.</para>
/// </remarks>
public class MTimeExpenseLine : X_S_TimeExpenseLine
{
    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="s_TimeExpenseLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MTimeExpenseLine(IDictionary<string, object?> ctx, int s_TimeExpenseLine_ID, string? trxName)
        : base(ctx, s_TimeExpenseLine_ID, trxName)
    {
        if (s_TimeExpenseLine_ID == 0)
        {
        //	SetS_TimeExpenseLine_ID (0);		//	PK
        //	SetS_TimeExpense_ID (0);			//	Parent
            Qty = 1m;
            QtyInvoiced = 0m;
            QtyReimbursed = 0m;
            //
            ExpenseAmt = 0m;
            ConvertedAmt = 0m;
            PriceReimbursed = 0m;
            InvoicePrice = 0m;
            PriceInvoiced = 0m;
            //
            DateExpense = DateTime.Now;
            IsInvoiced = "N";
            IsTimeReport = "N";
            Line = 10;
            Processed = "N";
        }
    }	//	MTimeExpenseLine

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MTimeExpenseLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MTimeExpenseLine

    /// <summary>Parent.</summary>
    private MTimeExpense? m_parent = null;

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>parent.</returns>
    public MTimeExpense GetParent()
    {
        var parent = m_parent;
        if (parent == null)
        {
            parent = new MTimeExpense(GetCtx(), S_TimeExpense_ID, Get_TrxName());
            m_parent = parent;
        }
        return parent;
    }	//	getParent

    /// <summary>Currency of Report.</summary>
    private int m_C_Currency_Report_ID = 0;

    /// <summary>
    /// Get Qty Invoiced.
    /// </summary>
    /// <returns>entered or qty.</returns>
    /// <remarks>Port of the Java override of the generated <c>getQtyInvoiced()</c> (hiding property, see type remarks).</remarks>
    public new decimal? QtyInvoiced
    {
        get
        {
            var bd = base.QtyInvoiced;
            if (bd == 0m)
                return Qty;
            return bd;
        }
        set => base.QtyInvoiced = value;
    }

    /// <summary>
    /// Get Qty Reimbursed.
    /// </summary>
    /// <returns>entered or qty.</returns>
    /// <remarks>Port of the Java override of the generated <c>getQtyReimbursed()</c> (hiding property, see type remarks).</remarks>
    public new decimal? QtyReimbursed
    {
        get
        {
            var bd = base.QtyReimbursed;
            if (bd == 0m)
                return Qty;
            return bd;
        }
        set => base.QtyReimbursed = value;
    }

    /// <summary>
    /// Get Price Invoiced.
    /// </summary>
    /// <returns>entered or invoice price.</returns>
    /// <remarks>Port of the Java override of the generated <c>getPriceInvoiced()</c> (hiding property, see type remarks).</remarks>
    public new decimal? PriceInvoiced
    {
        get
        {
            var bd = base.PriceInvoiced;
            if (bd == 0m)
                return InvoicePrice;
            return bd;
        }
        set => base.PriceInvoiced = value;
    }

    /// <summary>
    /// Get Price Reimbursed.
    /// </summary>
    /// <returns>entered or converted amt.</returns>
    /// <remarks>Port of the Java override of the generated <c>getPriceReimbursed()</c> (hiding property, see type remarks).</remarks>
    public new decimal? PriceReimbursed
    {
        get
        {
            var bd = base.PriceReimbursed;
            if (bd == 0m)
                return ConvertedAmt;
            return bd;
        }
        set => base.PriceReimbursed = value;
    }

    /// <summary>
    /// Get Approval Amt.
    /// </summary>
    /// <returns>qty * converted amt.</returns>
    public decimal? GetApprovalAmt()
    {
        return Qty * ConvertedAmt;
    }	//	getApprovalAmt

    /// <summary>
    /// Get C_Currency_ID of Report (Price List).
    /// </summary>
    /// <returns>currency.</returns>
    public int GetC_Currency_Report_ID()
    {
        if (m_C_Currency_Report_ID != 0)
            return m_C_Currency_Report_ID;
        //	Get it from header
        MTimeExpense te = new MTimeExpense(GetCtx(), S_TimeExpense_ID, Get_TrxName());
        m_C_Currency_Report_ID = te.GetC_Currency_ID();
        return m_C_Currency_Report_ID;
    }	//	getC_Currency_Report_ID

    /// <summary>
    /// Set C_Currency_ID of Report (Price List).
    /// </summary>
    /// <param name="c_Currency_ID">currency.</param>
    protected void SetC_Currency_Report_ID(int c_Currency_ID)
    {
        m_C_Currency_Report_ID = c_Currency_ID;
    }	//	setC_Currency_Report_ID

    /// <summary>
    /// Before Save. Calculate converted amt.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && GetParent().IsComplete())
        {
            throw new AdempiereException("Parent was Completed" + Msg.Translate(GetCtx(), "S_TimeExpenseLine"));
        }
        //	Calculate Converted Amount
        if (newRecord || Is_ValueChanged("ExpenseAmt") || Is_ValueChanged("C_Currency_ID"))
        {
            if (C_Currency_ID == GetC_Currency_Report_ID())
                ConvertedAmt = ExpenseAmt;
            else
            {
                ConvertedAmt = MConversionRate.Convert(GetCtx(),
                    ExpenseAmt, C_Currency_ID, GetC_Currency_Report_ID(),
                    DateExpense, 0, AD_Client_ID, AD_Org_ID);
            }
        }
        if (IsTimeReport == "Y")
        {
            ExpenseAmt = 0m;
            ConvertedAmt = 0m;
        }
        return true;
    }	//	beforeSave

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (success)
        {
            UpdateHeader();
            if (newRecord || Is_ValueChanged("S_ResourceAssignment_ID"))
            {
                int S_ResourceAssignment_ID = this.S_ResourceAssignment_ID;
                int old_S_ResourceAssignment_ID = 0;
                if (!newRecord)
                {
                    var ii = Get_ValueOld("S_ResourceAssignment_ID");
                    if (ii is int oldId)
                    {
                        old_S_ResourceAssignment_ID = oldId;
                        //	Changed Assignment
                        if (old_S_ResourceAssignment_ID != S_ResourceAssignment_ID
                            && old_S_ResourceAssignment_ID != 0)
                        {
                            MResourceAssignment ra = new MResourceAssignment(GetCtx(),
                                old_S_ResourceAssignment_ID, Get_TrxName());
                            ra.Delete(false);
                        }
                    }
                }
                //	Sync Assignment
                if (S_ResourceAssignment_ID != 0)
                {
                    MResourceAssignment ra = new MResourceAssignment(GetCtx(),
                        S_ResourceAssignment_ID, Get_TrxName());
                    if (Qty != ra.Qty)
                    {
                        ra.Set_ValueOfColumn(X_S_ResourceAssignment.COLUMNNAME_Qty, Qty);
                        if (Description is not null && Description.Length > 0)
                            ra.Description = Description;
                        ra.SaveEx();
                    }
                }
            }
        }
        return success;
    }	//	afterSave

    /// <summary>
    /// After Delete.
    /// </summary>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (success)
        {
            UpdateHeader();
            //
            var ii = Get_ValueOld("S_ResourceAssignment_ID");
            if (ii is int oldId)
            {
                //	Deleted Assignment
                if (oldId != 0)
                {
                    MResourceAssignment ra = new MResourceAssignment(GetCtx(),
                        oldId, Get_TrxName());
                    ra.Delete(false);
                }
            }
        }
        return success;
    }	//	afterDelete

    /// <summary>
    /// Update Header. Set Approved Amount.
    /// </summary>
    private void UpdateHeader()
    {
        var sql = "UPDATE S_TimeExpense te"
            + " SET ApprovalAmt = "
            + "(SELECT SUM(Qty*ConvertedAmt) FROM S_TimeExpenseLine tel "
            + "WHERE te.S_TimeExpense_ID=tel.S_TimeExpense_ID) "
            + "WHERE S_TimeExpense_ID=" + S_TimeExpense_ID;
        _ = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
    }	//	updateHeader
}	//	MTimeExpenseLine
