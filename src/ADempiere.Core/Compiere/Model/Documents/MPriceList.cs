using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Price list header: default lookup, currency precision and the version valid at a date.
/// Port of <c>org.compiere.model.MPriceList</c> (298 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Substitutions: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.Iterator</c> over the cache values →
/// <c>foreach</c>; <c>java.util.Optional</c> → a nullable string with explicit null tests (the port has no
/// <c>Optional</c>); <c>Integer</c> → <see cref="int"/>?; <c>MRole.getDefault().isOverwritePriceLimit()</c> → the generated
/// <c>X_AD_Role.OverwritePriceLimit</c> property compared to <c>"Y"</c> (the generated getter is
/// <c>"Y".equals(get_Value(...))</c>); <c>DB.getSQLValueString</c> → <c>DB.GetSQLValueStringEx</c>, the port's only scalar
/// string helper (Java's non-Ex variant logs and returns <see langword="null"/> on error).</para>
/// <para>Gap: Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's warnings-as-errors rule). The cached-version test in <see cref="GetPriceListVersion"/> uses a
/// <see langword="null"/> pattern instead of Java's direct <c>ValidFrom.before(...)</c>, so a cached version with a NULL
/// <c>ValidFrom</c> is reloaded instead of raising Java's <c>NullPointerException</c>.</para>
/// </remarks>
public class MPriceList : X_M_PriceList
{
    /// <summary>Cache of price lists.</summary>
    private static readonly CCache<int, MPriceList> s_cache = new(Table_Name, 5);

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPriceList));

    /// <summary>Cached price list version.</summary>
    private MPriceListVersion? m_plv;

    /// <summary>Cached standard currency precision.</summary>
    private int? m_precision;

    /// <summary>
    /// Checks whether the price limit of a price list has to be enforced.
    /// </summary>
    /// <param name="priceListId">Price list.</param>
    /// <returns><see langword="true"/> when the limit must be checked.</returns>
    public static bool IsCheckPriceLimit(int? priceListId)
    {
        var isCheckPriceLimit = false;
        var maybeEnforcePriceLimit = DB.GetSQLValueStringEx(null,
            "SELECT EnforcePriceLimit FROM M_PriceList WHERE M_PriceList_ID=?", priceListId);
        if (maybeEnforcePriceLimit is not null && maybeEnforcePriceLimit.Equals("Y"))
        {
            isCheckPriceLimit = true;
        }
        else if (maybeEnforcePriceLimit is not null && maybeEnforcePriceLimit.Equals("N"))
        {
            isCheckPriceLimit = false;
        }

        if (MRole.GetDefault().OverwritePriceLimit == "Y")
        {
            isCheckPriceLimit = false;
        }

        return isCheckPriceLimit;
    }

    /// <summary>
    /// Gets the price list, cached.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mPriceListId">Price list.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The price list.</returns>
    public static MPriceList Get(IDictionary<string, object?> ctx, int mPriceListId, string? trxName)
    {
        var retValue = s_cache.Get(mPriceListId);
        if (retValue is null)
        {
            retValue = new MPriceList(ctx, mPriceListId, trxName);
            s_cache.Put(mPriceListId, retValue);
        }

        return retValue;
    } // get

    /// <summary>
    /// Gets the default price list of the client for sales or purchase, cached.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="isSOPriceList">Sales (<see langword="true"/>) or purchase.</param>
    /// <returns>The price list, or <see langword="null"/>.</returns>
    public static MPriceList? GetDefault(IDictionary<string, object?> ctx, bool isSOPriceList)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        MPriceList? retValue = null;

        // Search for it in cache
        foreach (var cached in s_cache.Values())
        {
            retValue = cached;
            if (retValue.IsDefault == "Y"
                && retValue.AD_Client_ID == adClientId
                && (retValue.IsSOPriceList == "Y") == isSOPriceList)
            {
                return retValue;
            }
        }

        // Get from DB
        const string whereClause = "AD_Client_ID=? AND IsDefault=? AND IsSOPriceList=?";
        retValue = new Query(ctx, Table_Name, whereClause, null)
            .SetParameters(adClientId, "Y", isSOPriceList ? "Y" : "N")
            .SetOnlyActiveRecords(true)
            .SetOrderBy("M_PriceList_ID")
            .First<MPriceList>();

        // Return value
        if (retValue is not null)
        {
            s_cache.Put(retValue.GetID(), retValue);
        }

        return retValue;
    } // getDefault

    /// <summary>
    /// Gets the default price list of the client for sales or purchase in a currency, cached.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="isSOPriceList">Sales (<see langword="true"/>) or purchase.</param>
    /// <param name="isoCurrency">ISO currency code.</param>
    /// <returns>The price list, or <see langword="null"/>.</returns>
    public static MPriceList? GetDefault(IDictionary<string, object?> ctx, bool isSOPriceList, string? isoCurrency)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        var currency = MCurrency.Get(ctx, isoCurrency);

        // If currency is null, return the default without looking at currency
        if (currency is null)
        {
            return GetDefault(ctx, isSOPriceList);
        }

        var mCurrencyId = currency.GetID();

        MPriceList? retValue = null;

        // Search for it in cache
        foreach (var cached in s_cache.Values())
        {
            retValue = cached;
            if (retValue.IsDefault == "Y"
                && retValue.AD_Client_ID == adClientId
                && (retValue.IsSOPriceList == "Y") == isSOPriceList
                && retValue.C_Currency_ID == mCurrencyId)
            {
                return retValue;
            }
        }

        // Get from DB
        const string whereClause = "AD_Client_ID=? AND IsDefault=? AND IsSOPriceList=? AND C_Currency_ID=?";
        retValue = new Query(ctx, Table_Name, whereClause, null)
            .SetParameters(adClientId, "Y", isSOPriceList ? "Y" : "N", mCurrencyId)
            .SetOnlyActiveRecords(true)
            .SetOrderBy("M_PriceList_ID")
            .First<MPriceList>();

        // Return value
        if (retValue is not null)
        {
            s_cache.Put(retValue.GetID(), retValue);
        }

        return retValue;
    }

    /// <summary>
    /// Gets the standard currency precision of a price list.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mPriceListId">Price list.</param>
    /// <returns>Precision.</returns>
    public static int GetStandardPrecision(IDictionary<string, object?> ctx, int mPriceListId)
    {
        var pl = Get(ctx, mPriceListId, null);
        return pl.GetStandardPrecision();
    } // getStandardPrecision

    /// <summary>
    /// Gets the price precision of a price list.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mPriceListId">Price list.</param>
    /// <returns>Precision.</returns>
    public static int GetPricePrecision(IDictionary<string, object?> ctx, int mPriceListId)
    {
        var pl = Get(ctx, mPriceListId, null);
        return pl.PricePrecision;
    } // getPricePrecision

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mPriceListId">Price list.</param>
    /// <param name="trxName">Transaction.</param>
    public MPriceList(IDictionary<string, object?> ctx, int mPriceListId, string? trxName = null)
        : base(ctx, mPriceListId, trxName)
    {
        if (mPriceListId == 0)
        {
            EnforcePriceLimit = "N";
            IsDefault = "N";
            IsSOPriceList = "N";
            IsTaxIncluded = "N";
            PricePrecision = 2; // 2
            // Name (null);
            // C_Currency_ID (0);
        }
    } // MPriceList

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MPriceList(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } // MPriceList

    /// <summary>
    /// Import constructor.
    /// </summary>
    /// <param name="impPL">Import price list.</param>
    public MPriceList(X_I_PriceList impPL)
        : this(impPL.GetCtx(), 0, impPL.Get_TrxName())
    {
        SetClientOrg(impPL);
        Set_ValueNoCheck(COLUMNNAME_UpdatedBy, impPL.UpdatedBy);
        //
        Name = impPL.Name;
        Description = impPL.Description;
        C_Currency_ID = impPL.C_Currency_ID;
        PricePrecision = impPL.PricePrecision;
        IsSOPriceList = impPL.IsSOPriceList == "Y" ? "Y" : "N";
        IsTaxIncluded = impPL.IsTaxIncluded == "Y" ? "Y" : "N";
        EnforcePriceLimit = impPL.EnforcePriceLimit == "Y" ? "Y" : "N";
    } // MPriceList

    /// <summary>
    /// Gets the price list version valid at <paramref name="valid"/> (today when <see langword="null"/>).
    /// </summary>
    /// <param name="valid">Date at which the version must be valid.</param>
    /// <returns>The price list version, or <see langword="null"/>.</returns>
    public MPriceListVersion? GetPriceListVersion(DateTime? valid)
    {
        var validDate = valid ?? DateTime.Now;

        // Assume there is no later
        if (m_plv is not null && m_plv.ValidFrom is DateTime cachedValidFrom && cachedValidFrom < validDate)
        {
            return m_plv;
        }

        const string whereClause = "M_PriceList_ID=? AND TRUNC(ValidFrom, 'DD')<=?";
        m_plv = new Query(GetCtx(), I_M_PriceList_Version.Table_Name, whereClause, Get_TrxName())
            .SetParameters(M_PriceList_ID, validDate)
            .SetOnlyActiveRecords(true)
            .SetOrderBy("ValidFrom DESC")
            .First<MPriceListVersion>();
        if (m_plv is null)
        {
            Log.Warning("None found M_PriceList_ID=" + M_PriceList_ID + " - " + validDate);
        }
        else
        {
            Log.Fine(m_plv.ToString());
        }

        return m_plv;
    } // getPriceListVersion

    /// <summary>
    /// Gets the standard currency precision.
    /// </summary>
    /// <returns>Precision.</returns>
    public int GetStandardPrecision()
    {
        if (m_precision is not int precision)
        {
            var c = MCurrency.Get(GetCtx(), C_Currency_ID);
            precision = c.StdPrecision;
            m_precision = precision;
        }

        return precision;
    } // getStandardPrecision
} // MPriceList
