using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// RfQ Line Qty Model.
/// Port of <c>org.compiere.model.MRfQLineQty</c> (182 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt;
/// <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>Env.ONE</c> -&gt; <c>1m</c>;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>PreparedStatement</c>/
/// <c>ResultSet</c> -&gt; <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over
/// <see cref="DbDataReader"/> (Java's explicit closes are the <c>using</c> declarations);
/// <c>java.util.logging.Level.SEVERE</c> -&gt; <see cref="LogLevel.Severe"/>; <c>MUOM.get(ctx, id).getName()</c> -&gt;
/// <see cref="MUOM.Get(IDictionary{string, object?}, int)"/> plus the generated <c>Name</c> property.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_C_RfQLineQty"/> cannot be edited): the
/// <c>"Y"</c>/<c>"N"</c> flag columns mean <c>setIsOfferQty(false)</c>/<c>setIsPurchaseQty(false)</c> are the generated
/// property setters with <c>"N"</c>; <c>setQty(Env.ONE)</c> is the generated <c>Qty</c> setter with <c>1m</c>. Java's
/// generated <c>setC_RfQLine_ID</c> has no setter on the getter-only generated <c>C_RfQLine_ID</c> column, so the parent
/// constructor writes it with the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (never the protected
/// <c>Set_ValueNoCheck</c> on another instance); <c>setClientOrg(line)</c> is <see cref="PO.SetClientOrg(PO)"/>.</para>
/// <para><b>Absent dependency — <c>MRfQResponseLineQty</c>:</b> that model is not ported (only <see cref="MRfQResponse"/>
/// is), so <see cref="GetResponseQtys(bool)"/> returns the generated <see cref="X_C_RfQResponseLineQty"/> records (Java's
/// own SQL, active filter and transaction names are kept) and Java's
/// <c>MRfQResponseLineQty.isValidAmt()</c>/<c>getNetAmt()</c> are reproduced as the private <see cref="IsValidAmt"/> /
/// <see cref="GetNetAmt"/> helpers (same warnings, same formula). This is the same substitution
/// <see cref="MRfQResponse"/> documents for its absent response-line model. Java's empty
/// <c>if (onlyValidAmounts &amp;&amp; !qty.isValidAmt()) ; else list.add(qty)</c> is inverted to
/// <c>if (!onlyValidAmounts || isValidAmt) add</c> because a bare <c>if (x) ;</c> is a C# error (CS0642).</para>
/// <para><b>Callers that can now be rebased:</b> <c>Compiere.Process.RfQResponseRank</c>'s private
/// <c>GetResponseQtys</c>/<c>IsValidAmt</c>/<c>GetNetAmt</c> substitutes can become this class's
/// <see cref="GetResponseQtys(bool)"/> over <see cref="Get"/>-loaded quantities (the helpers stay needed only for the
/// still-absent <c>MRfQResponseLineQty</c> ordering/compare logic).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MRfQLineQty : X_C_RfQLineQty
{
    /// <summary>Cache (Java's <c>s_cache</c>).</summary>
    private static readonly CCache<int, MRfQLineQty> s_cache = new("C_RfQLineQty", 20);

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRfQLineQty));

    /// <summary>Unit of Measure (Java's <c>m_uom</c>).</summary>
    private MUOM? m_uom;

    /// <summary>
    /// Get MRfQLineQty from Cache.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQLineQty_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>MRfQLineQty.</returns>
    public static MRfQLineQty Get(IDictionary<string, object?> ctx, int C_RfQLineQty_ID, string? trxName)
    {
        var retValue = s_cache.Get(C_RfQLineQty_ID);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MRfQLineQty(ctx, C_RfQLineQty_ID, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(C_RfQLineQty_ID, retValue);
        }

        return retValue;
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQLineQty_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQLineQty(IDictionary<string, object?> ctx, int C_RfQLineQty_ID, string? trxName)
        : base(ctx, C_RfQLineQty_ID, trxName)
    {
        if (C_RfQLineQty_ID == 0)
        {
            IsOfferQty = "N"; //	setIsOfferQty (false)
            IsPurchaseQty = "N"; //	setIsPurchaseQty (false)
            Qty = 1m; //	setQty (Env.ONE)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQLineQty(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
        if (GetID() > 0)
        {
            s_cache.Put(GetID(), this);
        }
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="line">RfQ line.</param>
    public MRfQLineQty(MRfQLine line)
        : this(line.GetCtx(), 0, line.Get_TrxName())
    {
        SetClientOrg(line);
        //	The generated C_RfQLine_ID column is getter-only, so Java's generated setC_RfQLine_ID is Set_ValueOfColumn here.
        Set_ValueOfColumn(COLUMNNAME_C_RfQLine_ID, line.C_RfQLine_ID);
    }

    /// <summary>
    /// Get Uom Name.
    /// </summary>
    /// <returns>UOM name.</returns>
    public string GetUomName()
    {
        m_uom ??= MUOM.Get(GetCtx(), C_UOM_ID);
        return m_uom.Name ?? string.Empty;
    }

    /// <summary>
    /// Get active Response Qtys of this RfQ Qty.
    /// </summary>
    /// <param name="onlyValidAmounts">only valid amounts.</param>
    /// <returns>array of response line qtys.</returns>
    public X_C_RfQResponseLineQty[] GetResponseQtys(bool onlyValidAmounts)
    {
        var list = new List<X_C_RfQResponseLineQty>();
        const string Sql = "SELECT * FROM C_RfQResponseLineQty WHERE C_RfQLineQty_ID=? AND IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [C_RfQLineQty_ID], Get_TrxName());
            using var reader = pstmt.ExecuteReader();
            while (reader.Read())
            {
                var qty = new X_C_RfQResponseLineQty(GetCtx(), reader, Get_TrxName());
                //	Java's `if (onlyValidAmounts && !qty.isValidAmt()) ; else list.add(qty)` is inverted because a bare
                //	`if (x) ;` is a C# error (CS0642).
                if (!onlyValidAmounts || IsValidAmt(qty))
                {
                    list.Add(qty);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    }

    /// <summary>
    /// Is the Amount (price - discount) Valid (Java <c>MRfQResponseLineQty.isValidAmt</c>).
    /// </summary>
    /// <param name="qty">response line quantity.</param>
    /// <returns>true if valid.</returns>
    private static bool IsValidAmt(X_C_RfQResponseLineQty qty)
    {
        var price = qty.Price;
        if (price is null || price == 0m)
        {
            Log.Warning("No Price - " + price);
            return false;
        }

        if (qty.Discount is { } discount && Math.Abs(discount) > 100m)
        {
            Log.Warning("Discount > 100 - " + qty.Discount);
            return false;
        }

        var net = GetNetAmt(qty);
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
    /// Get Net Amt (price minus discount in %) (Java <c>MRfQResponseLineQty.getNetAmt</c>).
    /// </summary>
    /// <param name="qty">response line quantity.</param>
    /// <returns>net amount or null.</returns>
    private static decimal? GetNetAmt(X_C_RfQResponseLineQty qty)
    {
        if (qty.Price is not { } price || price == 0m)
        {
            return null;
        }

        //
        if (qty.Discount is not { } discount || discount == 0m)
        {
            return price;
        }

        //	Calculate
        //	double result = price.doubleValue() * (100.0 - discount.doubleValue()) / 100.0;
        var factor = 100m - discount;
        return Math.Round(price * factor / 100m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MRfQLineQty[");
        sb.Append(GetID()).Append(",Qty=").Append(Qty)
            .Append(",Offer=").Append(IsOfferQty == "Y")
            .Append(",Purchase=").Append(IsPurchaseQty == "Y")
            .Append(']');
        return sb.ToString();
    }
}
