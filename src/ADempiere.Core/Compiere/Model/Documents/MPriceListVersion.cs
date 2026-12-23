using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Price list version: parent price list, product prices and the name set from <c>ValidFrom</c>.
/// Port of <c>org.compiere.model.MPriceListVersion</c> (162 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Substitutions: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>java.util.List</c> → <see cref="List{T}"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>; <c>String.trim().startsWith(...)</c> →
/// <see cref="string.Trim()"/> with <see cref="StringComparison.Ordinal"/> (Java's <c>startsWith</c> is ordinal).</para>
/// <para>Gaps: Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's warnings-as-errors rule). <c>setM_PriceList_ID</c> is a generated setter for a getter-only column in the
/// C# generated base class, so the parent constructor writes it through <c>Set_ValueNoCheck</c> on this instance —
/// exactly the call the Java generated setter makes.</para>
/// </remarks>
public class MPriceListVersion : X_M_PriceList_Version
{
    /// <summary>Product prices.</summary>
    private MProductPrice[]? m_pp;

    /// <summary>Price list.</summary>
    private MPriceList? m_pl;

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mPriceListVersionId">Price list version.</param>
    /// <param name="trxName">Transaction.</param>
    public MPriceListVersion(IDictionary<string, object?> ctx, int mPriceListVersionId, string? trxName = null)
        : base(ctx, mPriceListVersionId, trxName)
    {
        if (mPriceListVersionId == 0)
        {
            // Name (null); // @#Date@
            // M_PriceList_ID (0);
            // ValidFrom (TimeUtil.getDay(null)); // @#Date@
            // M_DiscountSchema_ID (0);
        }
    } // MPriceListVersion

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MPriceListVersion(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } // MPriceListVersion

    /// <summary>
    /// Parent constructor.
    /// </summary>
    /// <param name="pl">Parent price list.</param>
    public MPriceListVersion(MPriceList pl)
        : this(pl.GetCtx(), 0, pl.Get_TrxName())
    {
        SetClientOrg(pl);
        Set_ValueNoCheck(COLUMNNAME_M_PriceList_ID, pl.M_PriceList_ID);
    } // MPriceListVersion

    /// <summary>
    /// Gets the parent price list.
    /// </summary>
    /// <returns>The price list.</returns>
    public MPriceList? GetPriceList()
    {
        if (m_pl is null && M_PriceList_ID != 0)
        {
            m_pl = MPriceList.Get(GetCtx(), M_PriceList_ID, null);
        }

        return m_pl;
    } // PriceList

    /// <summary>
    /// Gets the product prices, cached.
    /// </summary>
    /// <param name="refresh">Whether to refresh the cache.</param>
    /// <returns>The product prices.</returns>
    public MProductPrice[] GetProductPrice(bool refresh)
    {
        if (m_pp is not null && !refresh)
        {
            return m_pp;
        }

        m_pp = GetProductPrice((string?)null);
        return m_pp;
    } // getProductPrice

    /// <summary>
    /// Gets the product prices with an optional extra where clause.
    /// </summary>
    /// <param name="whereClause">Optional where clause.</param>
    /// <returns>The product prices.</returns>
    public MProductPrice[] GetProductPrice(string? whereClause)
    {
        var localWhereClause = I_M_ProductPrice.COLUMNNAME_M_PriceList_Version_ID + "=?";
        if (!global::Compiere.Util.Util.IsEmpty(whereClause, true) && whereClause is not null)
        {
            if (!whereClause.Trim().StartsWith("AND", StringComparison.Ordinal))
            {
                localWhereClause += " AND ";
            }

            localWhereClause += " " + whereClause;
        }

        var list = new Query(GetCtx(), I_M_ProductPrice.Table_Name, localWhereClause, Get_TrxName())
            .SetParameters(M_PriceList_Version_ID)
            .List<MProductPrice>();
        var pp = new MProductPrice[list.Count];
        list.CopyTo(pp);
        return pp;
    } // getProductPrice

    /// <summary>
    /// Sets the name to the valid-from date. If valid-from is not set, today is used.
    /// </summary>
    public void SetName()
    {
        var validFrom = ValidFrom;
        if (validFrom is null)
        {
            validFrom = TimeUtil.GetDay((DateTime?)null);
            ValidFrom = validFrom;
        }

        if (Name is null && validFrom is DateTime date)
        {
            var name = DisplayType.GetDateFormat(DisplayType.Date)
                .Format(date);
            Name = name;
        }
    } // setName

    /// <summary>
    /// Before save.
    /// </summary>
    /// <param name="newRecord">Whether the record is new.</param>
    /// <returns><see langword="true"/>.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        SetName();

        return true;
    } // beforeSave
} // MPriceListVersion
