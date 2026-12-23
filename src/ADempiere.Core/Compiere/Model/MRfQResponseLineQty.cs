using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// RfQ Response Line Qty.
/// Port of <c>org.compiere.model.MRfQResponseLineQty</c> (249 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt;
/// <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>RoundingMode.HALF_UP</c> -&gt;
/// <see cref="MidpointRounding.AwayFromZero"/> (the port's substitution for HALF_UP, as in
/// <see cref="MRfQLineQty"/>); <c>IllegalArgumentException</c> -&gt; <see cref="ArgumentException"/>;
/// <c>ClassCastException</c> -&gt; <see cref="InvalidCastException"/> (the port's substitution for that Java type).</para>
/// <para><b>Java <c>Comparator</c>:</b> the Java class extends the generated PO row and (redundantly) implements the raw
/// <c>java.util.Comparator</c>, overriding <c>PO.compare(Object,Object)</c>. The port keeps that shape the way
/// <c>MCity</c>/<c>MCountry</c>/<c>MRegion</c> do for the same pattern: <see cref="IComparer{T}"/> over
/// <see cref="object"/> plus the overridden <see cref="PO.Compare(object?, object?)"/>. Java's <c>instanceof</c>
/// <c>ClassCastException</c> branches become <see cref="InvalidCastException"/> in the override.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_C_RfQResponseLineQty"/> cannot be edited): its
/// <c>C_RfQResponseLine_ID</c> and <c>C_RfQLineQty_ID</c> columns are getter-only, so the parent constructor writes them
/// with the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (never the protected <c>Set_ValueNoCheck</c> on
/// another instance); <c>setClientOrg(line)</c> is <see cref="PO.SetClientOrg(PO)"/>; <c>setPrice(Env.ZERO)</c>/
/// <c>setDiscount(Env.ZERO)</c>/<c>setRanking(999)</c> are the generated <see cref="X_C_RfQResponseLineQty.Price"/>/
/// <see cref="X_C_RfQResponseLineQty.Discount"/>/<see cref="X_C_RfQResponseLineQty.Ranking"/> setters with <c>0m</c>/
/// <c>999</c>; <c>getPrice()/getDiscount()/getRanking()</c> are the same generated properties; <c>isActive()</c> is
/// <see cref="X_C_RfQResponseLineQty.IsActive"/> compared to <c>"Y"</c>.</para>
/// <para><b>Dependencies now ported:</b> <see cref="MRfQLineQty"/> is in the live model set, so
/// <see cref="GetRfQLineQty"/> returns a cached <see cref="MRfQLineQty"/> through
/// <see cref="MRfQLineQty.Get(IDictionary{string, object?}, int, string?)"/>; <see cref="MRfQResponseLine"/> is ported
/// next to this class in the staging set (the parent constructor takes it).</para>
/// <para><b>Gap this class closes</b> (documented by the already-portted models): <see cref="MRfQLineQty"/> lines 27-34
/// record that this model was absent, so <c>GetResponseQtys(bool)</c> returns generated
/// <see cref="X_C_RfQResponseLineQty"/> rows and Java's <c>isValidAmt()</c>/<c>getNetAmt()</c> are reproduced as its private
/// <c>IsValidAmt</c>/<c>GetNetAmt</c> helpers; <see cref="MRfQResponse"/> lines 34-39 reproduce
/// <c>getRfQLineQty()</c>/<c>getNetAmt()</c> as private <c>GetRfQLineQty</c>/<c>GetNetAmt</c> helpers and lines 40-52 omit
/// its parent constructors. <c>RfQResponseRank</c> lines 24-57 (and <c>RfQCreatePO</c> lines 37-44) carry the inline
/// reproductions of <c>isValidAmt</c>/<c>getNetAmt</c> and of the <c>Comparator</c> as a nested
/// <c>RfQResponseLineQtyComparer</c>. All of those become rebasable once this class and <see cref="MRfQResponseLine"/>
/// are relocated out of staging (not edited by this port).</para>
/// <para><b>No Java static <c>get</c>/<c>CCache</c>:</b> the Java class declares neither; its only cache is the instance
/// field <c>m_rfqQty</c> reproduced below (the <c>CCache</c> lives on <see cref="MRfQLineQty.Get"/>). Java declares no
/// <c>getRfQResponse()</c> either — the only <c>getRfQResponse</c> in the Java tree is
/// <c>org.compiere.util.WebInfo.getRfQResponse</c>, a method of that class — so no member is invented here.</para>
/// <para><b>Kept Java quirk in <c>equals</c>:</b> Java reads <c>cmp.getNetAmt()</c> twice (the second read should be
/// <c>this.getNetAmt()</c>), so two valid quantities always compare equal; the body is kept verbatim so the observable
/// behaviour matches Java. Java overrides <c>equals</c> but not <c>hashCode</c>; the port keeps <see cref="PO"/>'s
/// <c>GetHashCode</c> (which is what Java's inherited identity hash amounts to for this purpose) because C# warns
/// (CS0659) on an <c>Equals</c> override without one.</para>
/// <para><b>Rebase opportunities (callers, not edited here):</b></para>
/// <list type="bullet">
/// <item><see cref="MRfQLineQty"/>: <c>GetResponseQtys(bool)</c> can return <see cref="MRfQResponseLineQty"/> records
/// (constructing this class from the reader row), and the private <c>IsValidAmt</c>/<c>GetNetAmt</c> substitutes disappear
/// in favour of <see cref="IsValidAmt"/> / <see cref="GetNetAmt"/>. The house rule against a bare <c>if (x) ;</c>
/// (CS0642) still applies, so Java's empty-statement form stays inverted as the class already documents.</item>
/// <item><see cref="MRfQResponse"/>: the private <c>GetRfQLineQty</c>/<c>GetNetAmt</c>/<c>GetQtys</c> substitutes are
/// replaced by <see cref="GetRfQLineQty"/> / <see cref="GetNetAmt"/> / <see cref="MRfQResponseLine.GetQtys(bool)"/> in
/// <c>checkComplete</c>, and its parent constructors become portable (see
/// <see cref="MRfQResponseLine"/>'s remarks).</item>
/// <item><c>Compiere.Process.RfQResponseRank</c> / <c>Compiere.Process.RfQCreatePO</c>: the inline
/// <c>IsValidAmt</c>/<c>GetNetAmt</c>/<c>GetRfQLineQty</c>/<c>GetResponseQtys</c> reproductions and the nested
/// <c>RfQResponseLineQtyComparer</c> are replaced by this class's members. Java's
/// <c>Arrays.sort(respQtys, respQtys[0])</c> becomes
/// <c>Array.Sort(respQtys, (x, y) =&gt; respQtys[0].Compare(x, y));</c> because the port's
/// <see cref="Compare(object?, object?)"/> is the <see cref="PO"/> virtual object comparator (the same lambda adapter can
/// use any row as the comparator, exactly like Java).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MRfQResponseLineQty : X_C_RfQResponseLineQty, IComparer<object?>
{
    /// <summary>100.</summary>
    private const decimal ONEHUNDRED = 100m;

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRfQResponseLineQty));

    /// <summary>RfQ Line Qty (Java's <c>m_rfqQty</c>).</summary>
    private MRfQLineQty? m_rfqQty;

    /// <summary>
    /// Persistency Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQResponseLineQty_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQResponseLineQty(IDictionary<string, object?> ctx, int C_RfQResponseLineQty_ID, string? trxName)
        : base(ctx, C_RfQResponseLineQty_ID, trxName)
    {
        if (C_RfQResponseLineQty_ID == 0)
        {
            //	setC_RfQResponseLineQty_ID (0);	//	PK
            //	setC_RfQLineQty_ID (0);
            //	setC_RfQResponseLine_ID (0);
            //
            Price = 0m; //	setPrice (Env.ZERO)
            Discount = 0m; //	setDiscount (Env.ZERO)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQResponseLineQty(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="line">line.</param>
    /// <param name="qty">qty.</param>
    public MRfQResponseLineQty(MRfQResponseLine line, MRfQLineQty qty)
        : this(line.GetCtx(), 0, line.Get_TrxName())
    {
        SetClientOrg(line);
        //	The generated C_RfQResponseLine_ID / C_RfQLineQty_ID columns are getter-only, so Java's generated setters are
        //	Set_ValueOfColumn here (never the protected Set_ValueNoCheck on another instance).
        Set_ValueOfColumn(COLUMNNAME_C_RfQResponseLine_ID, line.C_RfQResponseLine_ID);
        Set_ValueOfColumn(COLUMNNAME_C_RfQLineQty_ID, qty.C_RfQLineQty_ID);
    }

    /// <summary>
    /// Get RfQ Line Qty.
    /// </summary>
    /// <returns>RfQ Line Qty.</returns>
    /// <remarks>Java's <c>MRfQLineQty.get(ctx, id, trxName)</c> is the cached static factory
    /// <see cref="MRfQLineQty.Get(IDictionary{string, object?}, int, string?)"/> (its <c>CCache</c> is on that class, not on
    /// this one).</remarks>
    public MRfQLineQty GetRfQLineQty()
    {
        m_rfqQty ??= MRfQLineQty.Get(GetCtx(), C_RfQLineQty_ID, Get_TrxName());
        return m_rfqQty;
    }

    /// <summary>
    /// Is the Amount (price - discount) Valid.
    /// </summary>
    /// <returns>true if valid.</returns>
    public bool IsValidAmt()
    {
        var price = Price;
        if (price is null || price == 0m)
        {
            Log.Warning("No Price - " + price);
            return false;
        }

        //	Java's nested `if (discount != null) { if (discount.abs() > 100) }` is the same test as this pattern form.
        if (Discount is { } discount && Math.Abs(discount) > ONEHUNDRED)
        {
            Log.Warning("Discount > 100 - " + discount);
            return false;
        }

        var net = GetNetAmt();
        if (net is null)
        {
            Log.Warning("Net is null");
            return false;
        }

        if (net <= 0m)
        {
            Log.Warning("Net <= 0 - " + net);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Get Net Amt (price minus discount in %).
    /// </summary>
    /// <returns>net amount or null.</returns>
    public decimal? GetNetAmt()
    {
        if (Price is not { } price || price == 0m)
        {
            return null;
        }

        //
        if (Discount is not { } discount || discount == 0m)
        {
            return price;
        }

        //	Calculate
        //	double result = price.doubleValue() * (100.0 - discount.doubleValue()) / 100.0;
        var factor = ONEHUNDRED - discount;
        return Math.Round(price * factor / ONEHUNDRED, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MRfQResponseLineQty[");
        sb.Append(GetID()).Append(",Rank=").Append(Ranking)
            .Append(",Price=").Append(Price)
            .Append(",Discount=").Append(Discount)
            .Append(",Net=").Append(GetNetAmt())
            .Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Compare based on net amount (Java <c>Comparator.compare(Object,Object)</c>).
    /// </summary>
    /// <param name="o1">the first object to be compared.</param>
    /// <param name="o2">the second object to be compared.</param>
    /// <returns>a negative integer, zero, or a positive integer as the first argument is less than, equal to, or greater
    /// than the second.</returns>
    /// <remarks>Java's <c>IllegalArgumentException</c> for a null argument and <c>ClassCastException</c> for a wrong type
    /// are <see cref="ArgumentException"/> / <see cref="InvalidCastException"/>, the substitutions already used for the
    /// same branches by <c>RfQResponseRank</c>'s comparer and by <see cref="PO.Compare(object?, object?)"/>.</remarks>
    public override int Compare(object? o1, object? o2)
    {
        if (o1 is null)
        {
            throw new ArgumentException("o1 = null");
        }

        if (o2 is null)
        {
            throw new ArgumentException("o2 = null");
        }

        if (o1 is not MRfQResponseLineQty q1)
        {
            throw new InvalidCastException("o1");
        }

        if (o2 is not MRfQResponseLineQty q2)
        {
            throw new InvalidCastException("o2");
        }

        //
        if (!q1.IsValidAmt())
        {
            return -99;
        }

        if (!q2.IsValidAmt())
        {
            return +99;
        }

        var net1 = q1.GetNetAmt();
        if (net1 is null)
        {
            return -9;
        }

        var net2 = q2.GetNetAmt();
        if (net2 is null)
        {
            return +9;
        }

        return net1.GetValueOrDefault().CompareTo(net2.GetValueOrDefault());
    }

    /// <summary>
    /// Is Net Amount equal ?
    /// </summary>
    /// <param name="obj">the reference object with which to compare.</param>
    /// <returns>true if Net Amount equal.</returns>
    /// <remarks>Java's second read is <c>cmp.getNetAmt()</c>, not <c>this.getNetAmt()</c>; kept verbatim.</remarks>
    public override bool Equals(object? obj)
    {
        if (obj is MRfQResponseLineQty cmp)
        {
            if (!cmp.IsValidAmt() || !IsValidAmt())
            {
                return false;
            }

            var cmpNet = cmp.GetNetAmt();
            if (cmpNet is null)
            {
                return false;
            }

            //	Java: BigDecimal net = cmp.getNetAmt();	//	reads cmp again (see remarks)
            var net = cmp.GetNetAmt();
            if (net is null)
            {
                return false;
            }

            return cmpNet.GetValueOrDefault().CompareTo(net.GetValueOrDefault()) == 0;
        }

        return false;
    }

    /// <inheritdoc />
    /// <remarks>Java does not override <c>hashCode</c>; the override keeps <see cref="PO"/>'s hash and only satisfies the
    /// C# requirement (CS0659) that <c>Equals</c> and <c>GetHashCode</c> come in pairs.</remarks>
    public override int GetHashCode() => base.GetHashCode();

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (IsActive != "Y")
        {
            Ranking = 999; //	setRanking (999)
        }

        return true;
    }
}
