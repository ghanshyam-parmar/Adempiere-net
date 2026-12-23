using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Unit of Measure Conversion Model.
/// Port of <c>org.compiere.model.MUOMConversion</c>.
/// </summary>
/// <remarks>
/// Documented substitutions for this port:
/// <list type="bullet">
/// <item>Java's <c>java.awt.Point</c> cache key is a <c>(int X, int Y)</c> value tuple; the AWT class does not exist here and
/// the tuple keeps value equality and the same <c>x</c>/<c>y</c> semantics.</item>
/// <item><c>Env.ZERO</c>/<c>Env.ONE</c> are written as <c>0m</c>/<c>1m</c>: the port's <see cref="Env"/> does not declare
/// those constants.</item>
/// <item><c>new BigDecimal(double)</c> and <c>Env.ONE.divide(mr, RoundingMode.HALF_UP)</c> become plain <c>decimal</c>
/// division (<c>1m / 60m</c>, <c>1m / mr</c>); the exact binary-expansion value that <c>BigDecimal(double)</c> produced is
/// not reproduced, only the mathematical rate.</item>
/// <item><c>GETRATE.equals(qty)</c> becomes <c>decimal</c> equality, which ignores scale (Java compares scale as well).</item>
/// <item><c>DB.close(rs, pstmt)</c> is replaced by <see langword="using"/>; <c>SQLException</c> is wrapped in
/// <see cref="DBException"/> as in Java.</item>
/// <item><c>serialVersionUID</c> is omitted; .NET has no Java serialization.</item>
/// <item>The port's <c>MProduct</c> is not staged yet (the <c>Compiere\Model\Product</c> folder is excluded from the
/// csproj compile until the MProduct closure is complete); the references below resolve once that closure lands.</item>
/// </list>
/// </remarks>
public class MUOMConversion : X_C_UOM_Conversion
{
    /// <summary>
    /// Convert qty to target UOM and round.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cUomId">From UOM.</param>
    /// <param name="cUomToId">To UOM.</param>
    /// <param name="qty">Quantity.</param>
    /// <returns>Converted qty (std precision).</returns>
    public static decimal? Convert(IDictionary<string, object?> ctx, int cUomId, int cUomToId, decimal? qty)
    {
        if (qty is null || qty.Value == 0m || cUomId == cUomToId)
        {
            return qty;
        }

        var retValue = GetRate(ctx, cUomId, cUomToId);
        if (retValue is not null)
        {
            var uom = MUOM.Get(ctx, cUomToId);
            if (uom is not null)
            {
                return uom.Round(retValue.Value * qty.Value, true);
            }

            return retValue.Value * qty.Value;
        }

        return null;
    }

    /// <summary>
    /// Get multiplier rate to target UOM.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cUomId">From UOM.</param>
    /// <param name="cUomToId">To UOM.</param>
    /// <returns>Multiplier.</returns>
    public static decimal? GetRate(IDictionary<string, object?> ctx, int cUomId, int cUomToId)
    {
        // nothing to do
        if (cUomId == cUomToId)
        {
            return 1m;
        }

        //
        var p = (X: cUomId, Y: cUomToId);
        // get conversion
        var retValue = GetRate(ctx, p);
        return retValue;
    }

    /// <summary>
    /// Convert qty to target UOM and round.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cUomId">From UOM.</param>
    /// <param name="qty">Quantity.</param>
    /// <returns>Minutes - 0 if not found.</returns>
    public static int ConvertToMinutes(IDictionary<string, object?> ctx, int cUomId, decimal? qty)
    {
        if (qty is null)
        {
            return 0;
        }

        var cUomToId = MUOM.GetMinute_UOM_ID(ctx);
        if (cUomId == cUomToId)
        {
            return (int)qty.Value;
        }

        //
        var result = Convert(ctx, cUomId, cUomToId, qty);
        if (result is null)
        {
            return 0;
        }

        return (int)result.Value;
    }

    /// <summary>
    /// Calculate end date based on start date and qty.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="startDate">Start date.</param>
    /// <param name="cUomId">UOM.</param>
    /// <param name="qty">Quantity.</param>
    /// <returns>End date.</returns>
    /// <remarks>Java raises a <c>NullPointerException</c> for a null start date; the port throws
    /// <see cref="ArgumentNullException"/>.</remarks>
    public static DateTime? GetEndDate(IDictionary<string, object?> ctx, DateTime? startDate, int cUomId, decimal? qty)
    {
        if (startDate is null)
        {
            throw new ArgumentNullException(nameof(startDate));
        }

        var endDate = startDate.Value;
        //
        var minutes = ConvertToMinutes(ctx, cUomId, qty);
        endDate = endDate.AddMinutes(minutes);
        //
        var retValue = endDate;
        //	log.config( "TimeUtil.getEndDate", "Start=" + startDate
        //		+ ", Qty=" + qty + ", End=" + retValue);
        return retValue;
    }

    /**************************************************************************
     * Get Conversion Multiplier Rate, try to derive it if not found directly
     * @param ctx context
     * @param p Point with from(x) - to(y) C_UOM_ID
     * @return conversion multiplier or null
     */
    private static decimal? GetRate(IDictionary<string, object?> ctx, (int X, int Y) p)
    {
        decimal? retValue;
        if (Ini.IsClient())
        {
            if (s_conversions is null)
            {
                CreateRates(ctx);
            }

            retValue = s_conversions!.Get(p);
        }
        else
        {
            retValue = GetRate(p.X, p.Y);
        }

        if (retValue is not null)
        {
            return retValue;
        }

        // try to derive
        return DeriveRate(ctx, p.X, p.Y);
    }

    /// <summary>
    /// Create Conversion Matrix (Client).
    /// </summary>
    /// <param name="ctx">Context.</param>
    private static void CreateRates(IDictionary<string, object?> ctx)
    {
        var conversions = new CCache<(int X, int Y), decimal?>("C_UOMConversion", 20);
        s_conversions = conversions;
        //
        var sql = MRole.GetDefault(ctx, false).AddAccessSQL(
            "SELECT C_UOM_ID, C_UOM_To_ID, MultiplyRate, DivideRate "
            + "FROM C_UOM_Conversion "
            + "WHERE IsActive='Y' AND M_Product_ID IS NULL",
            "C_UOM_Conversion", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        try
        {
            using var pstmt = DB.PrepareStatement(sql, null, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var p = (X: JdbcRead.GetInt(rs, 0), Y: JdbcRead.GetInt(rs, 1));
                var mr = JdbcRead.GetDecimal(rs, 2);
                var dr = JdbcRead.GetDecimal(rs, 3);
                if (mr is not null)
                {
                    conversions.Put(p, mr);
                }

                // reverse
                if (dr is null && mr is not null)
                {
                    dr = 1m / mr.Value;
                }

                if (dr is not null)
                {
                    conversions.Put((p.Y, p.X), dr);
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
    }

    /// <summary>
    /// Derive Standard Conversions.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cUomId">From UOM.</param>
    /// <param name="cUomToId">To UOM.</param>
    /// <returns>Conversion or <see langword="null"/>.</returns>
    public static decimal? DeriveRate(IDictionary<string, object?> ctx, int cUomId, int cUomToId)
    {
        if (cUomId == cUomToId)
        {
            return 1m;
        }

        // get Info
        var from = MUOM.Get(ctx, cUomId);
        var to = MUOM.Get(ctx, cUomToId);
        if (from is null || to is null)
        {
            return null;
        }

        // Time - Minute
        if (from.IsMinute())
        {
            if (to.IsHour())
            {
                return 1m / 60m;
            }

            if (to.IsDay())
            {
                return 1m / 1440m; // 24 * 60
            }

            if (to.IsWorkDay())
            {
                return 1m / 480m; // 8 * 60
            }

            if (to.IsWeek())
            {
                return 1m / 10080m; // 7 * 24 * 60
            }

            if (to.IsMonth())
            {
                return 1m / 43200m; // 30 * 24 * 60
            }

            if (to.IsWorkMonth())
            {
                return 1m / 9600m; // 4 * 5 * 8 * 60
            }

            if (to.IsYear())
            {
                return 1m / 525600m; // 365 * 24 * 60
            }
        }

        // Time - Hour
        if (from.IsHour())
        {
            if (to.IsMinute())
            {
                return 60m;
            }

            if (to.IsDay())
            {
                return 1m / 24m;
            }

            if (to.IsWorkDay())
            {
                return 1m / 8m;
            }

            if (to.IsWeek())
            {
                return 1m / 168m; // 7 * 24
            }

            if (to.IsMonth())
            {
                return 1m / 720m; // 30 * 24
            }

            if (to.IsWorkMonth())
            {
                return 1m / 160m; // 4 * 5 * 8
            }

            if (to.IsYear())
            {
                return 1m / 8760m; // 365 * 24
            }
        }

        // Time - Day
        if (from.IsDay())
        {
            if (to.IsMinute())
            {
                return 1440m; // 24 * 60
            }

            if (to.IsHour())
            {
                return 24m;
            }

            if (to.IsWorkDay())
            {
                return 3m; // 24 / 8
            }

            if (to.IsWeek())
            {
                return 1m / 7m; // 7
            }

            if (to.IsMonth())
            {
                return 1m / 30m; // 30
            }

            if (to.IsWorkMonth())
            {
                return 1m / 20m; // 4 * 5
            }

            if (to.IsYear())
            {
                return 1m / 365m; // 365
            }
        }

        // Time - WorkDay
        if (from.IsWorkDay())
        {
            if (to.IsMinute())
            {
                return 480m; // 8 * 60
            }

            if (to.IsHour())
            {
                return 8m; // 8
            }

            if (to.IsDay())
            {
                return 1m / 3m; // 24 / 8
            }

            if (to.IsWeek())
            {
                return 1m / 5m; // 5
            }

            if (to.IsMonth())
            {
                return 1m / 20m; // 4 * 5
            }

            if (to.IsWorkMonth())
            {
                return 1m / 20m; // 4 * 5
            }

            if (to.IsYear())
            {
                return 1m / 240m; // 4 * 5 * 12
            }
        }

        // Time - Week
        if (from.IsWeek())
        {
            if (to.IsMinute())
            {
                return 10080m; // 7 * 24 * 60
            }

            if (to.IsHour())
            {
                return 168m; // 7 * 24
            }

            if (to.IsDay())
            {
                return 7m;
            }

            if (to.IsWorkDay())
            {
                return 5m;
            }

            if (to.IsMonth())
            {
                return 1m / 4m; // 4
            }

            if (to.IsWorkMonth())
            {
                return 1m / 4m; // 4
            }

            if (to.IsYear())
            {
                return 1m / 50m; // 50
            }
        }

        // Time - Month
        if (from.IsMonth())
        {
            if (to.IsMinute())
            {
                return 43200m; // 30 * 24 * 60
            }

            if (to.IsHour())
            {
                return 720m; // 30 * 24
            }

            if (to.IsDay())
            {
                return 30m; // 30
            }

            if (to.IsWorkDay())
            {
                return 20m; // 4 * 5
            }

            if (to.IsWeek())
            {
                return 4m; // 4
            }

            if (to.IsWorkMonth())
            {
                return 1.5m; // 30 / 20
            }

            if (to.IsYear())
            {
                return 1m / 12m; // 12
            }
        }

        // Time - WorkMonth
        if (from.IsWorkMonth())
        {
            if (to.IsMinute())
            {
                return 9600m; // 4 * 5 * 8 * 60
            }

            if (to.IsHour())
            {
                return 160m; // 4 * 5 * 8
            }

            if (to.IsDay())
            {
                return 20m; // 4 * 5
            }

            if (to.IsWorkDay())
            {
                return 20m; // 4 * 5
            }

            if (to.IsWeek())
            {
                return 4m; // 4
            }

            if (to.IsMonth())
            {
                return 20m / 30m; // 20 / 30
            }

            if (to.IsYear())
            {
                return 1m / 12m; // 12
            }
        }

        // Time - Year
        if (from.IsYear())
        {
            if (to.IsMinute())
            {
                return 518400m; // 12 * 30 * 24 * 60
            }

            if (to.IsHour())
            {
                return 8640m; // 12 * 30 * 24
            }

            if (to.IsDay())
            {
                return 365m; // 365
            }

            if (to.IsWorkDay())
            {
                return 240m; // 12 * 4 * 5
            }

            if (to.IsWeek())
            {
                return 50m; // 52
            }

            if (to.IsMonth())
            {
                return 12m; // 12
            }

            if (to.IsWorkMonth())
            {
                return 12m; // 12
            }
        }

        //
        return null;
    }

    /**************************************************************************
     * Get Conversion Multiplier Rate from Server
     * @param C_UOM_ID from UOM
     * @param C_UOM_To_ID to UOM
     * @return conversion multiplier or null
     */
    /// <summary>
    /// Get conversion multiplier rate from the server.
    /// </summary>
    /// <param name="cUomId">From UOM.</param>
    /// <param name="cUomToId">To UOM.</param>
    /// <returns>Conversion multiplier or <see langword="null"/>.</returns>
    public static decimal? GetRate(int cUomId, int cUomToId)
        => Convert(cUomId, cUomToId, GETRATE, false);

    /// <summary>
    /// Get converted qty from the server (no cache).
    /// </summary>
    /// <param name="cUomFromId">The <c>C_UOM_ID</c> of the qty.</param>
    /// <param name="cUomToId">The targeted UOM.</param>
    /// <param name="qty">The quantity to be converted.</param>
    /// <param name="stdPrecision">If true, standard precision, if false costing precision.</param>
    /// <returns>Amount.</returns>
    public static decimal? Convert(int cUomFromId, int cUomToId, decimal? qty, bool stdPrecision)
    {
        //  Nothing to do
        if (qty is null || qty.Value == 0m
                        || cUomFromId == cUomToId)
        {
            return qty;
        }

        //
        decimal? retValue = null;
        var precision = 2;
        const string Sql = "SELECT c.MultiplyRate, uomTo.StdPrecision, uomTo.CostingPrecision "
                           + "FROM	C_UOM_Conversion c"
                           + " INNER JOIN C_UOM uomTo ON (c.C_UOM_TO_ID=uomTo.C_UOM_ID) "
                           + "WHERE c.IsActive='Y' AND c.C_UOM_ID=? AND c.C_UOM_TO_ID=? " //	#1/2
                           + " AND c.M_Product_ID IS NULL"
                           + " ORDER BY c.AD_Client_ID DESC, c.AD_Org_ID DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [cUomFromId, cUomToId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = JdbcRead.GetDecimal(rs, 0);
                precision = JdbcRead.GetInt(rs, stdPrecision ? 1 : 2);
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, Sql);
        }

        if (retValue is null)
        {
            s_log.Info("NOT found - FromUOM=" + cUomFromId + ", ToUOM=" + cUomToId);
            return null;
        }

        // Just get Rate
        if (GETRATE == qty)
        {
            return retValue;
        }

        // Calculate & Scale
        var value = retValue.Value * qty.Value;
        if (DecimalScale(value) > precision)
        {
            value = Math.Round(value, precision, MidpointRounding.AwayFromZero);
        }

        return value;
    }

    /**************************************************************************
     *	Convert PRICE expressed in entered UoM to equivalent price in product UoM and round.
     *  OR Convert QTY in product UOM to qty in entered UoM and round.
     *
     *   eg: $6/6pk => $1/ea
     *   OR 6 X ea => 1 X 6pk
     *
     *  @param ctx context
     *  @param M_Product_ID product
     *  @param C_UOM_To_ID entered UOM
     *  @param qtyPrice quantity or price
     *  @return Product: Qty/Price (precision rounded)
     */
    /// <summary>
    /// Convert a price expressed in the entered UoM to the equivalent price in the product UoM, or a qty in the product
    /// UOM to a qty in the entered UoM, and round.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="cUomToId">Entered UOM.</param>
    /// <param name="qtyPrice">Quantity or price.</param>
    /// <returns>Product qty/price (precision rounded).</returns>
    public static decimal? ConvertProductTo(IDictionary<string, object?> ctx, int mProductId, int cUomToId,
        decimal? qtyPrice)
    {
        if (qtyPrice is null || qtyPrice.Value == 0m
                             || mProductId == 0 || cUomToId == 0)
        {
            return qtyPrice;
        }

        var retValue = GetProductRateTo(ctx, mProductId, cUomToId);
        if (retValue is not null)
        {
            if (retValue.Value == 1m)
            {
                return qtyPrice;
            }

            var uom = MUOM.Get(ctx, cUomToId);
            if (uom is not null)
            {
                return uom.Round(retValue.Value * qtyPrice.Value, true);
            }

            return retValue.Value * qtyPrice.Value;
        }

        return null;
    }

    /// <summary>
    /// Get multiply rate to convert a price from the entered UOM to the product UOM, or a qty from the product UOM to the
    /// entered UOM.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="cUomToId">Entered UOM.</param>
    /// <returns>Multiplier or <see langword="null"/>.</returns>
    public static decimal? GetProductRateTo(IDictionary<string, object?> ctx, int mProductId, int cUomToId)
    {
        if (mProductId == 0)
        {
            return null;
        }

        var rates = GetProductConversions(ctx, mProductId);
        if (rates.Length == 0)
        {
            s_log.Fine("None found");
            return null;
        }

        for (var i = 0; i < rates.Length; i++)
        {
            var rate = rates[i];
            if (rate.C_UOM_To_ID == cUomToId)
            {
                return rate.MultiplyRate;
            }
        }

        s_log.Fine("None applied");
        return null;
    }

    /**************************************************************************
     *	Convert PRICE expressed in product UoM to equivalent price in entered UoM and round.
     *  OR Convert QTY in entered UOM to qty in product UoM and round.
     *
     *   eg: $1/ea => $6/6pk
     *   OR 1 X 6pk => 6 X ea
     *
     *  @param ctx context
     *  @param M_Product_ID product
     *  @param C_UOM_To_ID entered UOM
     *  @param qtyPrice quantity or price
     *  @return Product: Qty/Price (precision rounded)
     */
    /// <summary>
    /// Convert a price expressed in the product UoM to the equivalent price in the entered UoM, or a qty in the entered
    /// UOM to a qty in the product UoM, and round.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="cUomToId">Entered UOM.</param>
    /// <param name="qtyPrice">Quantity or price.</param>
    /// <returns>Product qty/price (precision rounded).</returns>
    public static decimal? ConvertProductFrom(IDictionary<string, object?> ctx, int mProductId, int cUomToId,
        decimal? qtyPrice)
    {
        //	No conversion
        if (qtyPrice is null || qtyPrice.Value == 0m
                             || cUomToId == 0 || mProductId == 0)
        {
            s_log.Fine("No Conversion - QtyPrice=" + qtyPrice);
            return qtyPrice;
        }

        var retValue = GetProductRateFrom(ctx, mProductId, cUomToId);
        if (retValue is not null)
        {
            if (retValue.Value == 1m)
            {
                return qtyPrice;
            }

            var uom = MUOM.Get(ctx, cUomToId);
            if (uom is not null)
            {
                return uom.Round(retValue.Value * qtyPrice.Value, true);
            }

            return retValue.Value * qtyPrice.Value;
        }

        s_log.Fine("No Rate M_Product_ID=" + mProductId);
        return null;
    }

    /// <summary>
    /// Get multiply rate to convert a price from the entered UOM to the product UOM, or a qty from the product UOM to the
    /// entered UOM.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="cUomToId">Entered UOM.</param>
    /// <returns>Multiplier or <see langword="null"/>.</returns>
    public static decimal? GetProductRateFrom(IDictionary<string, object?> ctx, int mProductId, int cUomToId)
    {
        var rates = GetProductConversions(ctx, mProductId);
        if (rates.Length == 0)
        {
            s_log.Fine("getProductRateFrom - none found");
            return null;
        }

        for (var i = 0; i < rates.Length; i++)
        {
            var rate = rates[i];
            if (rate.C_UOM_To_ID == cUomToId)
            {
                return rate.DivideRate;
            }
        }

        s_log.Fine("None applied");
        return null;
    }

    /// <summary>
    /// Get product conversions (cached).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <returns>Array of conversions.</returns>
    public static MUOMConversion[] GetProductConversions(IDictionary<string, object?> ctx, int mProductId)
    {
        if (mProductId == 0)
        {
            return [];
        }

        var key = mProductId;
        var result = s_conversionProduct.Get(key);
        if (result is not null)
        {
            return result;
        }

        var list = new List<MUOMConversion>();
        //	Add default conversion
        var defRate = new MUOMConversion(MProduct.Get(ctx, mProductId)!);
        list.Add(defRate);
        //
        const string WhereClause = "M_Product_ID=?"
                                   + " AND EXISTS (SELECT 1 FROM M_Product p "
                                   + "WHERE C_UOM_Conversion.M_Product_ID=p.M_Product_ID AND C_UOM_Conversion.C_UOM_ID=p.C_UOM_ID)";
        var conversions = new Query(ctx, Table_Name, WhereClause, null)
            .SetParameters(mProductId)
            .SetOnlyActiveRecords(true)
            .List<MUOMConversion>();
        list.AddRange(conversions);

        //	Convert & save
        result = list.ToArray();
        s_conversionProduct.Put(key, result);
        s_log.Fine("getProductConversions - M_Product_ID=" + mProductId + " #" + result.Length);
        return result;
    }

    /// <summary>Static logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MUOMConversion));

    /// <summary>Indicator for Rate (<see cref="decimal"/> value of Java's <c>GETRATE</c>).</summary>
    private static readonly decimal GETRATE = 123.456m;

    /// <summary>Conversion map: key = Point(from, to), value = rate.</summary>
    private static CCache<(int X, int Y), decimal?>? s_conversions;

    /// <summary>Product conversion map.</summary>
    private static readonly CCache<int, MUOMConversion[]> s_conversionProduct
        = new("C_UOMConversion", 20);

    /// <summary>
    /// Default constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cUomConversionId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MUOMConversion(IDictionary<string, object?> ctx, int cUomConversionId, string? trxName = null)
        : base(ctx, cUomConversionId, trxName)
    {
    }

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MUOMConversion(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Parent constructor.
    /// </summary>
    /// <param name="parent">UOM parent.</param>
    public MUOMConversion(MUOM parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueNoCheck(COLUMNNAME_C_UOM_ID, parent.C_UOM_ID);
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, 0);
        //
        Set_ValueNoCheck(COLUMNNAME_C_UOM_To_ID, parent.C_UOM_ID);
        Set_ValueNoCheck(COLUMNNAME_MultiplyRate, 1m);
        Set_ValueNoCheck(COLUMNNAME_DivideRate, 1m);
    }

    /// <summary>
    /// Parent constructor.
    /// </summary>
    /// <param name="parent">Product parent.</param>
    public MUOMConversion(MProduct parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueNoCheck(COLUMNNAME_C_UOM_ID, parent.C_UOM_ID);
        Set_ValueNoCheck(COLUMNNAME_M_Product_ID, parent.M_Product_ID);
        //
        Set_ValueNoCheck(COLUMNNAME_C_UOM_To_ID, parent.C_UOM_ID);
        Set_ValueNoCheck(COLUMNNAME_MultiplyRate, 1m);
        Set_ValueNoCheck(COLUMNNAME_DivideRate, 1m);
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">New.</param>
    /// <returns>True if it can be saved.</returns>
    /// <remarks>The Java code assumes the product exists and dereferences it; the port keeps that contract by using the
    /// null-forgiving operator, so a missing product still throws at runtime.</remarks>
    protected override bool BeforeSave(bool newRecord)
    {
        //	From - To is the same
        if (C_UOM_ID == C_UOM_To_ID)
        {
            s_log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@C_UOM_ID@ = @C_UOM_To_ID@"));
            return false;
        }

        //	Nothing to convert
        if ((MultiplyRate ?? 0m) <= 0m)
        {
            s_log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@MultiplyRate@ <= 0"));
            return false;
        }

        //	Enforce Product UOM
        if (MSysConfig.GetBooleanValue("ProductUOMConversionUOMValidate", true))
        {
            if (M_Product_ID != 0
                && (newRecord || Is_ValueChanged(COLUMNNAME_M_Product_ID)))
            {
                var product = MProduct.Get(GetCtx(), M_Product_ID)!;
                if (product.C_UOM_ID != C_UOM_ID)
                {
                    var uom = MUOM.Get(GetCtx(), product.C_UOM_ID);
                    s_log.SaveError("ProductUOMConversionUOMError", uom.Name!);
                    return false;
                }
            }
        }

        //	The Product UoM needs to be the smallest UoM - Multiplier must be < 0; Divider must be > 0
        if (MSysConfig.GetBooleanValue("ProductUOMConversionRateValidate", true))
        {
            if (M_Product_ID != 0 && (DivideRate ?? 0m) < 1m)
            {
                s_log.SaveError("ProductUOMConversionRateError", "");
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MUOMConversion[");
        sb.Append(GetID()).Append("-C_UOM_ID=").Append(C_UOM_ID)
            .Append(",C_UOM_To_ID=").Append(C_UOM_To_ID)
            .Append(",M_Product_ID=").Append(M_Product_ID)
            .Append("-Multiply=").Append(MultiplyRate)
            .Append("/Divide=").Append(DivideRate)
            .Append("]");
        return sb.ToString();
    }

    /// <summary>Returns the scale (digits after the decimal point) of a <see cref="decimal"/>.</summary>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
}
