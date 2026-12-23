using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Order tax model: one aggregated tax line per order and tax.
/// Port of <c>org.compiere.model.MOrderTax</c> (282 lines).
/// </summary>
/// <remarks>
/// <para>Substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// over <see cref="DbDataReader"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>Env.ZERO</c> →
/// <c>0m</c> (the port has no <c>Env.ZERO</c>); <c>IllegalArgumentException</c> →
/// <see cref="ArgumentException"/>.</para>
/// <para>Java's two loggers (<c>s_log</c> static and the inherited protected <c>log</c>) are collapsed into the single
/// <c>Log</c> field, because <see cref="PO"/> exposes its logger through <c>Get_Logger()</c> only.</para>
/// <para>The generated <see cref="X_C_OrderTax"/> exposes getter-only properties for the non-updateable columns
/// (<c>C_Order_ID</c>, <c>C_Tax_ID</c>, <c>TaxAmt</c>, <c>TaxBaseAmt</c>), so the writes Java performs through the
/// generated setters go through <c>PO.Set_ValueNoCheck</c> with the generated <c>COLUMNNAME_*</c> constants — exactly
/// the call the Java generated setters make. The <c>set*</c> members below are the public entry points that the other
/// ported document classes need for those columns (Java reaches them through the generated public setters; the port
/// would otherwise be unable to write them from a different class).</para>
/// <para>Gaps and deviations:</para>
/// <list type="bullet">
/// <item>Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's no-unused-members rule).</item>
/// <item><c>MTax.isDocumentLevel()</c> / <c>MTax.isSummary()</c> in Java are boolean accessors of <c>Y</c>/<c>N</c>
/// columns; the port keeps the generated <c>string?</c> properties, so they are compared with <c>"Y"</c>.</item>
/// <item>Java's <c>setPrecision</c> and <c>getTax</c> are <c>protected</c> and are called from <c>MOrder</c> because it
/// lives in the same package; the port widens <c>setPrecision</c> to <c>public</c> and keeps <c>getTax</c>
/// <c>internal</c> (the assembly is the closest equivalent of the Java package).</item>
/// </list>
/// </remarks>
public class MOrderTax : X_C_OrderTax
{
    /// <summary>Logger (Java's <c>s_log</c> / inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MOrderTax));

    /// <summary>Cached tax.</summary>
    private MTax? m_tax;

    /// <summary>Cached precision; <see langword="null"/> means 2.</summary>
    private int? m_precision;

    /// <summary>
    /// Gets the tax line of an order line, creating a new one when none exists yet.
    /// </summary>
    /// <param name="line">Order line.</param>
    /// <param name="precision">Currency precision.</param>
    /// <param name="oldTax">Get the old tax instead of the current one.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Existing or new tax line, or <see langword="null"/>.</returns>
    public static MOrderTax? get(MOrderLine? line, int precision, bool oldTax, string? trxName)
    {
        MOrderTax? retValue = null;
        if (line is null || line.C_Order_ID == 0)
        {
            Log.Fine("No Order");
            return null;
        }

        var C_Tax_ID = line.C_Tax_ID;
        var isOldTax = oldTax && line.Is_ValueChanged(MOrderTax.COLUMNNAME_C_Tax_ID);
        if (isOldTax)
        {
            var old = line.Get_ValueOld(MOrderTax.COLUMNNAME_C_Tax_ID);
            if (old is null)
            {
                Log.Fine("No Old Tax");
                return null;
            }

            C_Tax_ID = Convert.ToInt32(old);
        }

        if (C_Tax_ID == 0)
        {
            Log.Fine("No Tax");
            return null;
        }

        var sql = "SELECT * FROM C_OrderTax WHERE C_Order_ID=? AND C_Tax_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [line.C_Order_ID, C_Tax_ID], trxName);
            using var rs = statement.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MOrderTax(line.GetCtx(), rs, trxName);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        if (retValue is not null)
        {
            retValue.setPrecision(precision);
            retValue.Set_TrxName(trxName);
            Log.Fine("(old=" + oldTax + ") " + retValue);
            return retValue;
        }

        // If the old tax was required and there is no MOrderTax for that
        // return null, and not create another MOrderTax - teo_sarca [ 1583825 ]
        if (isOldTax)
        {
            return null;
        }

        //	Create New
        retValue = new MOrderTax(line.GetCtx(), 0, trxName);
        retValue.Set_TrxName(trxName);
        retValue.SetClientOrg(line);
        retValue.setC_Order_ID(line.C_Order_ID);
        retValue.setC_Tax_ID(line.C_Tax_ID);
        retValue.setPrecision(precision);
        retValue.IsTaxIncluded = line.isTaxIncluded() ? "Y" : "N";
        Log.Fine("(new) " + retValue);
        return retValue;
    }

    /// <summary>
    /// Creates a new tax line; the identity of a <c>C_OrderTax</c> row is the (order, tax) pair.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="ignored">Ignored multi-key parameter; must be 0.</param>
    /// <param name="trxName">Transaction.</param>
    public MOrderTax(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }

        Set_ValueNoCheck(COLUMNNAME_TaxAmt, 0m);
        Set_ValueNoCheck(COLUMNNAME_TaxBaseAmt, 0m);
        IsTaxIncluded = "N";
    }

    /// <summary>Loads a tax line from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the row.</param>
    /// <param name="trxName">Transaction.</param>
    public MOrderTax(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Gets the precision, or 2 when unset.</summary>
    private int getPrecision() => m_precision ?? 2;

    /// <summary>Sets the precision used for tax rounding.</summary>
    /// <remarks>Java's member is <c>protected</c>; the port makes it <c>public</c> because <c>MOrder</c> calls it
    /// across classes (Java does so from the same package).</remarks>
    /// <param name="precision">Precision.</param>
    public void setPrecision(int precision) => m_precision = precision;

    /// <summary>Gets the tax.</summary>
    /// <remarks>Java's member is <c>protected</c>; the port keeps it <c>internal</c> (same assembly) because
    /// <c>MOrder</c> reads it across classes.</remarks>
    /// <returns>The tax.</returns>
    internal MTax getTax()
    {
        var tax = m_tax;
        if (tax is null)
        {
            tax = MTax.Get(GetCtx(), C_Tax_ID);
            m_tax = tax;
        }

        return tax;
    }

    /// <summary>Sets the order.</summary>
    /// <remarks>Getter-only generated column; Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cOrderId">Order.</param>
    public void setC_Order_ID(int cOrderId) => Set_ValueNoCheck(COLUMNNAME_C_Order_ID, cOrderId);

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
    private bool isTaxIncluded() => IsTaxIncluded == "Y";

    /// <summary>
    /// Calculates and sets the tax amount from the order lines of this tax.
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
        var sql = "SELECT LineNetAmt FROM C_OrderLine WHERE C_Order_ID=? AND C_Tax_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [C_Order_ID, C_Tax_ID], Get_TrxName());
            using var rs = statement.ExecuteReader();
            while (rs.Read())
            {
                var baseAmt = rs.IsDBNull(0) ? 0m : rs.GetDecimal(0);
                taxBaseAmt += baseAmt;
                //
                if (!documentLevel) // calculate line tax
                {
                    taxAmt += tax.CalculateTax(baseAmt, isTaxIncluded(), getPrecision());
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Get_TrxName() ?? "", e);
            // Java sets taxBaseAmt = null and returns false below.
            return false;
        }

        //	Calculate Tax
        if (documentLevel) //	document level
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

        Log.Fine(ToString());
        return true;
    }

    /// <summary>String representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
        => "MOrderTax[" + "C_Order_ID=" + C_Order_ID + ", C_Tax_ID=" + C_Tax_ID
           + ", Base=" + TaxBaseAmt + ", Tax=" + TaxAmt + "]";
}
