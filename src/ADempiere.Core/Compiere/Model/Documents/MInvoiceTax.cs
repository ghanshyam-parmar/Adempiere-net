using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Invoice tax model: one aggregated tax line per invoice and tax.
/// Port of <c>org.compiere.model.MInvoiceTax</c> (260 lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules): <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// over <see cref="DbDataReader"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>Env.ZERO</c> → <c>0m</c>
/// (the port has no <c>Env.ZERO</c>); <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>;</para>
/// <para>Java's two loggers (<c>s_log</c> static and the inherited protected <c>log</c>) are collapsed into the single
/// <c>Log</c> field, because <see cref="PO"/> exposes its logger through <c>Get_Logger()</c> only.</para>
/// <para>Generated-column deviations: the generated <see cref="X_C_InvoiceTax"/> exposes getter-only properties for
/// <c>C_Invoice_ID</c>, <c>C_Tax_ID</c>, <c>TaxAmt</c> and <c>TaxBaseAmt</c>. Java's generated setters write those
/// columns with <c>set_ValueNoCheck</c>, so the port keeps the same call in the <c>setC_Invoice_ID</c>,
/// <c>setC_Tax_ID</c>, <c>setTaxAmt</c> and <c>setTaxBaseAmt</c> members below (they are public because
/// <see cref="MInvoice"/> is a different class; Java reaches the generated setters because they are public there).</para>
/// <para>Gaps and deviations:</para>
/// <list type="bullet">
/// <item>Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's no-unused-members rule).</item>
/// <item>Java's <c>Query(...).firstOnly()</c> is <see cref="Query.First{T}"/>: the ported <see cref="Query"/> has no
/// <c>firstOnly</c> member, so uniqueness is not enforced (same deviation as the other ported models).</item>
/// <item><c>MTax.isDocumentLevel()</c>/<c>MTax.isSummary()</c> are Java boolean accessors of <c>Y</c>/<c>N</c> columns;
/// the port keeps the generated <c>string?</c> properties, compared with <c>"Y"</c>.</item>
/// <item>Java's <c>calculateTaxFromLines()</c> selects <c>i.IsSOTrx</c> into a local <c>boolean isSOTrx</c> that is never
/// read (dead code). The SQL below is kept identical for line-for-line fidelity, the dead local is omitted.</item>
/// <item><c>MTax.calculateTax()</c> returns a non-nullable <see cref="decimal"/> in this port (Java's
/// <c>BigDecimal</c> could be <see langword="null"/>); the call sites keep Java's null/zero semantics with
/// <c>?? 0m</c>.</item>
/// <item>Java's <c>setPrecision</c> and <c>getTax</c> are <c>protected</c> and are called from <see cref="MInvoice"/>
/// because it lives in the same package; the port widens <c>setPrecision</c> to <c>public</c> and keeps <c>getTax</c>
/// <c>internal</c> (the assembly is the closest equivalent of the Java package).</item>
/// </list>
/// </remarks>
public class MInvoiceTax : X_C_InvoiceTax
{
    /// <summary>Logger (Java's <c>s_log</c> / inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInvoiceTax));

    /// <summary>Cached tax.</summary>
    private MTax? m_tax;

    /// <summary>Cached precision; <see langword="null"/> means 2.</summary>
    private int? m_precision;

    /// <summary>
    /// Gets the tax line of an invoice line, creating a new one when none exists yet.
    /// </summary>
    /// <param name="line">Invoice line.</param>
    /// <param name="precision">Currency precision.</param>
    /// <param name="oldTax">Get the old tax instead of the current one.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Existing or new tax line, or <see langword="null"/>.</returns>
    public static MInvoiceTax? get(MInvoiceLine? line, int precision, bool oldTax, string? trxName)
    {
        MInvoiceTax? retValue = null;
        if (line is null || line.C_Invoice_ID == 0 || line.IsDescription == "Y")
        {
            return null;
        }

        var taxId = line.C_Tax_ID;
        var isOldTax = oldTax && line.Is_ValueChanged(COLUMNNAME_C_Tax_ID);
        if (isOldTax)
        {
            var old = line.Get_ValueOld(COLUMNNAME_C_Tax_ID);
            if (old is null)
            {
                return null;
            }

            taxId = Convert.ToInt32(old);
        }

        if (taxId == 0)
        {
            Log.Warning("C_Tax_ID=0");
            return null;
        }

        retValue = new Query(line.GetCtx(), Table_Name, "C_Invoice_ID=? AND C_Tax_ID=?", trxName)
            .SetParameters(line.C_Invoice_ID, taxId)
            .First<MInvoiceTax>();
        if (retValue is not null)
        {
            retValue.Set_TrxName(trxName);
            retValue.setPrecision(precision);
            Log.Fine("(old=" + oldTax + ") " + retValue);
            return retValue;
        }

        // If the old tax was required and there is no MInvoiceTax for that
        // return null, and not create another MInvoiceTax - teo_sarca [ 1583825 ]
        if (isOldTax)
        {
            return null;
        }

        //	Create New
        retValue = new MInvoiceTax(line.GetCtx(), 0, trxName);
        retValue.Set_TrxName(trxName);
        retValue.SetClientOrg(line);
        retValue.setC_Invoice_ID(line.C_Invoice_ID);
        retValue.setC_Tax_ID(line.C_Tax_ID);
        retValue.setPrecision(precision);
        retValue.IsTaxIncluded = line.isTaxIncluded() ? "Y" : "N";
        Log.Fine("(new) " + retValue);
        return retValue;
    }

    /// <summary>
    /// Creates a new tax line; the identity of a <c>C_InvoiceTax</c> row is the (invoice, tax) pair.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="ignored">Ignored multi-key parameter; must be 0.</param>
    /// <param name="trxName">Transaction.</param>
    public MInvoiceTax(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }

        setTaxAmt(0m);
        setTaxBaseAmt(0m);
        IsTaxIncluded = "N";
    }

    /// <summary>Loads a tax line from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the row.</param>
    /// <param name="trxName">Transaction.</param>
    public MInvoiceTax(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Gets the precision, or 2 when unset.</summary>
    /// <returns>Precision.</returns>
    private int getPrecision() => m_precision ?? 2;

    /// <summary>Sets the precision used for tax rounding.</summary>
    /// <remarks>Java's member is <c>protected</c>; the port makes it <c>public</c> because <see cref="MInvoice"/>
    /// calls it across classes (Java does so from the same package).</remarks>
    /// <param name="precision">Precision.</param>
    public void setPrecision(int precision) => m_precision = precision;

    /// <summary>Gets the tax.</summary>
    /// <remarks>Java's member is <c>protected</c>; the port keeps it <c>internal</c> (same assembly) because
    /// <see cref="MInvoice"/> reads it across classes.</remarks>
    /// <returns>The tax.</returns>
    internal MTax getTax()
    {
        m_tax ??= MTax.Get(GetCtx(), C_Tax_ID);
        return m_tax;
    }

    /// <summary>Sets the invoice.</summary>
    /// <remarks>Getter-only generated column; Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cInvoiceId">Invoice.</param>
    public void setC_Invoice_ID(int cInvoiceId) => Set_ValueNoCheck(COLUMNNAME_C_Invoice_ID, cInvoiceId);

    /// <summary>Sets the tax.</summary>
    /// <remarks>Getter-only generated column; Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cTaxId">Tax.</param>
    public void setC_Tax_ID(int cTaxId)
    {
        Set_ValueNoCheck(COLUMNNAME_C_Tax_ID, cTaxId);
        m_tax = null;
    }

    /// <summary>Sets the tax amount.</summary>
    /// <remarks>Getter-only generated column; Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="taxAmt">Tax amount.</param>
    public void setTaxAmt(decimal? taxAmt) => Set_ValueNoCheck(COLUMNNAME_TaxAmt, taxAmt);

    /// <summary>Sets the tax base amount.</summary>
    /// <remarks>Getter-only generated column; Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="taxBaseAmt">Tax base amount.</param>
    public void setTaxBaseAmt(decimal? taxBaseAmt) => Set_ValueNoCheck(COLUMNNAME_TaxBaseAmt, taxBaseAmt);

    /// <summary>Whether the tax is included in the amounts.</summary>
    /// <returns><see langword="true"/> when <c>IsTaxIncluded</c> is <c>Y</c>.</returns>
    private bool isTaxIncluded() => IsTaxIncluded == "Y";

    /// <summary>
    /// Calculates and sets the tax base amount and tax amount from the invoice lines of this tax.
    /// </summary>
    /// <returns><see langword="true"/> when calculated.</returns>
    public bool calculateTaxFromLines()
    {
        var taxBaseAmt = 0m;
        var taxAmt = 0m;
        //
        var tax = getTax();
        var documentLevel = tax.IsDocumentLevel == "Y";
        //
        //	The selected IsSOTrx column is not evaluated (dead local in the Java source, see the type remarks).
        var sql = "SELECT il.LineNetAmt, COALESCE(il.TaxAmt,0), i.IsSOTrx "
                  + "FROM C_InvoiceLine il"
                  + " INNER JOIN C_Invoice i ON (il.C_Invoice_ID=i.C_Invoice_ID) "
                  + "WHERE il.C_Invoice_ID=? AND il.C_Tax_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [C_Invoice_ID, C_Tax_ID], Get_TrxName());
            using var rs = statement.ExecuteReader();
            while (rs.Read())
            {
                //	BaseAmt
                var baseAmt = rs.IsDBNull(0) ? 0m : rs.GetDecimal(0);
                taxBaseAmt += baseAmt;
                //	TaxAmt
                var amt = rs.IsDBNull(1) ? 0m : rs.GetDecimal(1);
                //
                // phib [ 1702807 ]: manual tax should never be amended
                // on line level taxes
                if (!documentLevel && amt != 0m) //	manually entered
                {
                }
                else if (documentLevel || baseAmt == 0m)
                {
                    amt = 0m;
                }
                else // calculate line tax
                {
                    amt = tax.CalculateTax(baseAmt, isTaxIncluded(), getPrecision());
                }

                //
                taxAmt += amt;
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql);
        }

        //	Calculate Tax
        if (documentLevel || taxAmt == 0m)
        {
            taxAmt = tax.CalculateTax(taxBaseAmt, isTaxIncluded(), getPrecision());
        }

        setTaxAmt(taxAmt);

        //	Set Base
        if (isTaxIncluded())
        {
            setTaxBaseAmt(taxBaseAmt - taxAmt);
        }
        else
        {
            setTaxBaseAmt(taxBaseAmt);
        }

        return true;
    }

    /// <summary>String representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
        => "MInvoiceTax[" + "C_Invoice_ID=" + C_Invoice_ID
           + ",C_Tax_ID=" + C_Tax_ID
           + ", Base=" + TaxBaseAmt + ",Tax=" + TaxAmt + "]";
}
