using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// RfQ Line.
/// Port of <c>org.compiere.model.MRfQLine</c> (216 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt;
/// <see cref="DbDataReader"/>; <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>PreparedStatement</c>/
/// <c>ResultSet</c> -&gt; <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over
/// <see cref="DbDataReader"/> (Java's explicit closes are the <c>using</c> declarations);
/// <c>java.util.logging.Level.SEVERE</c> -&gt; <see cref="LogLevel.Severe"/>; <c>MProduct.get(ctx, id)</c> -&gt;
/// <see cref="MProduct.Get(IDictionary{string, object?}, int, string?)"/>; <c>TimeUtil.addDays</c>/
/// <c>TimeUtil.getDaysBetween</c> -&gt; <see cref="TimeUtil.AddDays(DateTime?, int)"/>/
/// <see cref="TimeUtil.GetDaysBetween(DateTime?, DateTime?)"/>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_C_RfQLine"/> cannot be edited): Java's
/// generated <c>setC_RfQ_ID</c> has no setter on the getter-only generated <c>C_RfQ_ID</c> column, so the parent
/// constructor writes it with the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (never the protected
/// <c>Set_ValueNoCheck</c> on another instance); <c>setClientOrg(rfq)</c> is the ported <see cref="PO.SetClientOrg(PO)"/>.
/// <c>getM_Product_ID()</c>/<c>getDeliveryDays()</c>/<c>getDateWorkStart()</c>/<c>getDateWorkComplete()</c> are the
/// generated column properties.</para>
/// <para><b>Dependencies now ported:</b> <see cref="MRfQ"/> and <see cref="MRfQLineQty"/> exist in this model set, so the
/// parent constructor takes an <see cref="MRfQ"/> and <see cref="GetQtys(bool)"/> returns real
/// <see cref="MRfQLineQty"/> records (Java's cache field, SQL, ordering and the default-quantity creation kept).</para>
/// <para><b>Callers that can now be rebased:</b> <c>Compiere.Process.RfQResponseRank</c>'s private
/// <c>GetQtys(X_C_RfQLine)</c> substitute (and its per-line-id cache) can become this class's <see cref="GetQtys(bool)"/>
/// over <see cref="Get"/>-loaded lines.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MRfQLine : X_C_RfQLine
{
    /// <summary>Cache (Java's <c>s_cache</c>).</summary>
    private static readonly CCache<int, MRfQLine> s_cache = new("C_RfQLine", 20);

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRfQLine));

    /// <summary>Quantities (Java's <c>m_qtys</c>).</summary>
    private MRfQLineQty[]? m_qtys;

    /// <summary>
    /// Get MRfQLine from Cache.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>MRfQLine.</returns>
    public static MRfQLine Get(IDictionary<string, object?> ctx, int C_RfQLine_ID, string? trxName)
    {
        var retValue = s_cache.Get(C_RfQLine_ID);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MRfQLine(ctx, C_RfQLine_ID, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(C_RfQLine_ID, retValue);
        }

        return retValue;
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQLine(IDictionary<string, object?> ctx, int C_RfQLine_ID, string? trxName)
        : base(ctx, C_RfQLine_ID, trxName)
    {
        if (C_RfQLine_ID == 0)
        {
            Line = 0; //	setLine (0)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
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
    /// <param name="rfq">RfQ.</param>
    public MRfQLine(MRfQ rfq)
        : this(rfq.GetCtx(), 0, rfq.Get_TrxName())
    {
        SetClientOrg(rfq);
        //	The generated C_RfQ_ID column is getter-only, so Java's generated setC_RfQ_ID is Set_ValueOfColumn here.
        Set_ValueOfColumn(COLUMNNAME_C_RfQ_ID, rfq.C_RfQ_ID);
    }

    /// <summary>
    /// Get Quantities.
    /// </summary>
    /// <returns>array of quantities.</returns>
    public MRfQLineQty[] GetQtys() => GetQtys(false);

    /// <summary>
    /// Get Quantities.
    /// </summary>
    /// <param name="requery">requery.</param>
    /// <returns>array of quantities.</returns>
    public MRfQLineQty[] GetQtys(bool requery)
    {
        if (m_qtys is not null && !requery)
        {
            return m_qtys;
        }

        var list = new List<MRfQLineQty>();
        const string Sql = "SELECT * FROM C_RfQLineQty "
                           + "WHERE C_RfQLine_ID=? AND IsActive='Y' "
                           + "ORDER BY Qty";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [C_RfQLine_ID], Get_TrxName());
            using var reader = pstmt.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRfQLineQty(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        //	Create Default (1)
        if (list.Count == 0)
        {
            var qty = new MRfQLineQty(this);
            qty.SaveEx();
            list.Add(qty);
        }

        m_qtys = [.. list];
        return m_qtys;
    }

    /// <summary>
    /// Get Product Details.
    /// </summary>
    /// <returns>Product Name, etc.</returns>
    public string GetProductDetailHTML()
    {
        if (M_Product_ID == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        var product = MProduct.Get(GetCtx(), M_Product_ID, Get_TrxName());
        if (product is null)
        {
            return string.Empty;
        }

        sb.Append(product.Name);
        if (product.Description is not null && product.Description.Length > 0)
        {
            sb.Append("<br><i>").Append(product.Description).Append("</i>");
        }

        return sb.ToString();
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MRfQLine[");
        sb.Append(GetID()).Append(',').Append(Line)
            .Append(']');
        return sb.ToString();
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        //	Calculate Complete Date (also used to verify)
        if (DateWorkStart is not null && DeliveryDays != 0)
        {
            DateWorkComplete = TimeUtil.AddDays(DateWorkStart, DeliveryDays);
        }
        //	Calculate Delivery Days
        else if (DateWorkStart is not null && DeliveryDays == 0 && DateWorkComplete is not null)
        {
            DeliveryDays = TimeUtil.GetDaysBetween(DateWorkStart, DateWorkComplete);
        }
        //	Calculate Start Date
        else if (DateWorkStart is null && DeliveryDays != 0 && DateWorkComplete is not null)
        {
            DateWorkStart = TimeUtil.AddDays(DateWorkComplete, DeliveryDays * -1);
        }

        return true;
    }
}
