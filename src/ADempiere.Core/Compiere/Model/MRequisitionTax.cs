using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Requisition Tax.
/// Line-for-line port of <c>org.compiere.model.MRequisitionTax</c> (169 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Selection note</b>: this class replaces <c>MAchievement</c> in this batch — another worker staged
/// <c>MAchievement.cs</c> first, so the task's fallback rule ("port the next largest unported class in
/// <c>org.compiere.model</c>") applies. The three larger unported files (<c>PP_PayFlowPro4</c> 273,
/// <c>PP_PayFlowPro</c> 217, <c>PP_PayPal</c> 207) depend on the absent third-party paypal/Verisign SDK classes
/// (<c>paypal.payflow.*</c>, <c>com.Verisign.payment.*</c>) and cannot be ported without inventing those SDKs;
/// <c>MRequisitionTax</c> is the next largest unported class whose whole dependency set is ported.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c> (the ported
/// <see cref="Env"/> declares no arithmetic constants).</para>
/// <para><b>Generated-base substitutions</b>: Java's <c>X_M_RequisitionTax</c> is the generated
/// <see cref="X_M_RequisitionTax"/> row. Its getter-only columns <c>C_Tax_ID</c>, <c>M_Requisition_ID</c>,
/// <c>TaxAmt</c> and <c>TaxBaseAmt</c> have no setters in the generated class, so Java's
/// <c>setC_Tax_ID</c>/<c>setM_Requisition_ID</c>/<c>setTaxAmt</c>/<c>setTaxBaseAmt</c> are written through
/// <see cref="PO.Set_ValueOfColumn"/> with the generated column-name constants (the port's rule for getter-only
/// columns). Java's boolean getters <c>isTaxIncluded()</c>, <c>isDocumentLevel()</c> are the generated Y/N string
/// properties compared with <c>"Y"</c>; <c>getC_Tax_ID()</c>/<c>getM_Requisition_ID()</c>/
/// <c>getLineNetAmt()</c> are the generated properties.</para>
/// <para><b>Model substitutions</b>: <c>MTax.get</c> → <see cref="MTax.Get"/>; <c>MTax.isDocumentLevel()</c> →
/// <c>IsDocumentLevel == "Y"</c>; <c>MTax.calculateTax(...)</c> → <see cref="MTax.CalculateTax"/> (same
/// <c>BigDecimal</c>→<see cref="decimal"/> signature); <c>MRequisition.getLines()</c> →
/// <see cref="MRequisition.GetLines"/> (returns the generated line rows, which carry <c>LineNetAmt</c>);
/// <c>getPrecision()</c>/<c>isTaxIncluded()</c> → <see cref="MRequisition.GetPrecision"/> and
/// <see cref="MRequisition.IsTaxIncluded"/> (Java uses the cached <c>parent</c> field, kept below).</para>
/// <para><b>Query</b>: <c>Query(...).setClient_ID().setParameters(...).first()</c> →
/// <see cref="Query.SetClient_ID"/>, <see cref="Query.SetParameters(object?[])"/> and
/// <see cref="Query.First{T}"/>.</para>
/// <para><b>Omitted/kept-as-is</b>: <c>serialVersionUID</c> does not occur; the static <c>log</c> becomes the named
/// <c>Log</c> field (called <see cref="CLogger"/> here). The Java <c>getTax()</c>/<c>getParent()</c> lazy getters are
/// kept. The unused-in-Java <c>precision</c> parameter of <c>get</c> is kept for signature fidelity (Java never reads
/// it). Java's impossible <c>if (taxBaseAmt == null)</c> check (the local is initialised to <c>Env.ZERO</c>) cannot be
/// expressed for a non-nullable <see cref="decimal"/> and could never trigger; it is omitted rather than replaced by a
/// dead branch.</para>
/// <para><b>Location</b>: staging folder <c>Compiere/Model/Staging</c> (compile-isolated); eventual home
/// <c>Compiere/Model/MRequisitionTax.cs</c> in namespace <see cref="Compiere.Model"/>.</para>
/// </remarks>
public class MRequisitionTax : X_M_RequisitionTax
{
    /// <summary>Tax (Java <c>private MTax tax</c>).</summary>
    private MTax? tax;

    /// <summary>Parent requisition (Java <c>private MRequisition parent</c>).</summary>
    private MRequisition? parent;

    /// <summary>Logger (Java <c>protected static CLogger log</c>).</summary>
    protected static readonly CLogger Log = CLogger.GetCLogger(typeof(MRequisitionTax));

    /// <summary>Requisition Tax (Java standard constructor).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_RequisitionTax_ID">Requisition tax id or 0 for a new record.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequisitionTax(IDictionary<string, object?> ctx, int M_RequisitionTax_ID, string? trxName)
        : base(ctx, M_RequisitionTax_ID, trxName)
    {
    }

    /// <summary>Requisition Tax (Java load constructor).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Current reader row.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequisitionTax(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get Tax (Java <c>getTax</c>; lazy).</summary>
    /// <returns>The tax of this row.</returns>
    protected MTax GetTax()
    {
        if (tax is null)
        {
            tax = MTax.Get(GetCtx(), C_Tax_ID);
        }

        return tax;
    } //	getTax

    /// <summary>
    /// Get the requisition tax of a requisition line for a tax (Java <c>get(MRequisitionLine, int, boolean, String)</c>).
    /// </summary>
    /// <param name="line">Requisition line.</param>
    /// <param name="precision">Unused in the Java source (kept for signature fidelity).</param>
    /// <param name="oldTax">Whether to look up the old tax value of the line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The tax row, or <see langword="null"/>.</returns>
    public static MRequisitionTax? Get(MRequisitionLine? line, int precision, bool oldTax, string? trxName)
    {
        MRequisitionTax? requisitionTax = null;
        if (line is null || line.M_Requisition_ID == 0)
        {
            Log.Fine("No Requisition");
            return null;
        }

        var taxId = line.C_Tax_ID;
        var isOldTax = oldTax && line.Is_ValueChanged(MRequisitionTax.COLUMNNAME_C_Tax_ID);
        if (isOldTax)
        {
            var old = line.Get_ValueOld(MRequisitionTax.COLUMNNAME_C_Tax_ID);
            if (old is null)
            {
                Log.Fine("No Old Tax");
                return null;
            }

            taxId = (int)old;
        }

        if (taxId == 0)
        {
            Log.Fine("No Tax");
            return null;
        }

        requisitionTax = new Query(line.GetCtx(), MRequisitionTax.Table_Name,
                "M_Requisition_ID = ? AND C_Tax_ID = ?", trxName)
            .SetClient_ID()
            .SetParameters(line.M_Requisition_ID, taxId)
            .First<MRequisitionTax>();

        if (requisitionTax is not null)
        {
            requisitionTax.Set_TrxName(trxName);
            Log.Fine("(old=" + oldTax + ") " + requisitionTax);
            return requisitionTax;
        }

        if (isOldTax)
        {
            return null;
        }

        //	Create New
        requisitionTax = new MRequisitionTax(line.GetCtx(), 0, trxName);
        requisitionTax.Set_TrxName(trxName);
        requisitionTax.SetClientOrg(line);
        requisitionTax.Set_ValueOfColumn(MRequisitionTax.COLUMNNAME_M_Requisition_ID, line.M_Requisition_ID);
        requisitionTax.Set_ValueOfColumn(MRequisitionTax.COLUMNNAME_C_Tax_ID, line.C_Tax_ID);
        Log.Fine("(new) " + requisitionTax);
        return requisitionTax;
    } //	get

    /// <summary>Calculate Tax From Lines (Java <c>calculateTaxFromLines</c>).</summary>
    /// <returns><see langword="true"/> when calculated.</returns>
    public bool CalculateTaxFromLines()
    {
        var taxBaseAmt = 0m; //	Env.ZERO
        var taxAmt = 0m; //	Env.ZERO
        var taxRow = GetTax();
        var documentLevel = taxRow.IsDocumentLevel == "Y";

        foreach (var requisitionLine in GetParent().GetLines())
        {
            taxBaseAmt += requisitionLine.LineNetAmt ?? 0m;
            if (!documentLevel) // calculate line tax
            {
                taxAmt += taxRow.CalculateTax(requisitionLine.LineNetAmt, IsTaxIncluded == "Y",
                    parent!.GetPrecision());
            }
        }

        //	Calculate Tax
        if (documentLevel) //	document level
        {
            taxAmt = taxRow.CalculateTax(taxBaseAmt, IsTaxIncluded == "Y", parent!.GetPrecision());
        }

        Set_ValueOfColumn(MRequisitionTax.COLUMNNAME_TaxAmt, taxAmt);

        //	Set Base
        if (IsTaxIncluded == "Y")
        {
            Set_ValueOfColumn(MRequisitionTax.COLUMNNAME_TaxBaseAmt, taxBaseAmt - taxAmt);
        }
        else
        {
            Set_ValueOfColumn(MRequisitionTax.COLUMNNAME_TaxBaseAmt, taxBaseAmt);
        }

        Log.Fine(ToString());
        return true;
    } //	calculateTaxFromLines

    /// <summary>Get Parent (Java <c>getParent</c>; cached).</summary>
    /// <returns>The parent requisition.</returns>
    public MRequisition GetParent()
    {
        if (parent is not null)
        {
            return parent;
        }

        parent = new MRequisition(GetCtx(), M_Requisition_ID, Get_TrxName());
        return parent;
    }
}
