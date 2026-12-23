using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Partner location model: the address of a business partner with unique-name handling, the location cache and the
/// latitude/longitude derivation from the map URL.
/// Port of <c>org.compiere.model.MBPartnerLocation</c> (318 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>Query.list()</c> → <c>List&lt;T&gt;()</c> plus an array (the port's Query has no typed array helper).</description></item>
/// <item><description><c>io.vavr.control.Option</c> (Java's <c>Option.of(getMapURL()).filter(...).map(...)</c>) is not
/// available: the same chain becomes an explicit null plus <c>contains("?q=")</c> test, so nothing is executed when the
/// map URL is missing or has no query part.</description></item>
/// <item><description><c>java.util.StringTokenizer</c> → <see cref="JavaStringTokenizer"/>; its
/// <c>NoSuchElementException</c> maps to <see cref="InvalidOperationException"/>.</description></item>
/// <item><description><c>java.math.BigDecimal</c> → <see cref="decimal"/>; <c>new BigDecimal(String)</c> →
/// <see cref="decimal.Parse(string, IFormatProvider)"/> with the invariant culture, and
/// <c>NumberFormatException</c> maps to <see cref="FormatException"/>.</description></item>
/// <item><description>The generated address getters (<c>getCity</c>/<c>getAddress1</c>/<c>getAddress2</c>/
/// <c>getRegionName</c>) map to the generated <c>MLocation</c> properties and
/// <c>MLocation.GetRegionName(bool)</c>; <c>setLatitude</c>/<c>setLongitude</c>/<c>saveEx</c> map to the
/// <c>Latitude</c>/<c>Longitude</c> properties and <see cref="PO.SaveEx()"/>.</description></item>
/// <item><description><c>C_BPartner_ID</c> is emitted getter-only, so <c>set_ValueNoCheck</c> on this instance is used,
/// exactly like the Java generated setter. <c>getLocation(boolean)</c> ignores its <c>requery</c> argument in Java too.
/// <c>serialVersionUID</c> is omitted (no Java serialization in .NET).</description></item>
/// <item><description>The Java code dereferences <c>m_uniqueName</c> and the address unconditionally; in those two places
/// the port keeps the null-forgiving operator (<c>!</c>) to preserve the Java NullPointerException contract.</description></item>
/// </list>
/// </remarks>
public class MBPartnerLocation : X_C_BPartner_Location
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MBPartnerLocation));

    /// <summary>Cached location.</summary>
    private MLocation? m_location;

    /// <summary>Unique name.</summary>
    private string? m_uniqueName;

    /// <summary>Uniqueness level.</summary>
    private int m_unique;

    /// <summary>
    /// Gets the locations for a business partner.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBPartnerId">Business partner.</param>
    /// <returns>Array of locations.</returns>
    public static MBPartnerLocation[] GetForBPartner(IDictionary<string, object?> ctx, int cBPartnerId)
        => GetForBPartner(ctx, cBPartnerId, null);

    /// <summary>
    /// Gets the locations for a business partner.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBPartnerId">Business partner.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of locations.</returns>
    public static MBPartnerLocation[] GetForBPartner(IDictionary<string, object?> ctx, int cBPartnerId, string? trxName)
        => GetForBPartner(ctx, cBPartnerId, null, trxName);

    /// <summary>
    /// Gets the locations for a business partner.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBPartnerId">Business partner.</param>
    /// <param name="whereClause">Additional where clause, or <see langword="null"/>.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of locations.</returns>
    public static MBPartnerLocation[] GetForBPartner(IDictionary<string, object?> ctx, int cBPartnerId,
        string? whereClause, string? trxName)
    {
        var finalwhereClause = "C_BPartner_ID=?";
        if (!string.IsNullOrEmpty(whereClause))
        {
            finalwhereClause += " AND " + whereClause;
        }

        var list = new Query(ctx, Table_Name, finalwhereClause, trxName)
            .SetParameters(cBPartnerId)
            .List<MBPartnerLocation>();
        return [.. list];
    }

    /// <summary>
    /// Default constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBPartnerLocationId">Business partner location.</param>
    /// <param name="trxName">Transaction.</param>
    public MBPartnerLocation(IDictionary<string, object?> ctx, int cBPartnerLocationId, string? trxName)
        : base(ctx, cBPartnerLocationId, trxName)
    {
        if (cBPartnerLocationId == 0)
        {
            Name = ".";
            //
            IsShipTo = "Y";
            IsRemitTo = "Y";
            IsPayFrom = "Y";
            IsBillTo = "Y";
        }
    }

    /// <summary>
    /// BP parent constructor.
    /// </summary>
    /// <param name="bp">Partner.</param>
    public MBPartnerLocation(MBPartner bp)
        : this(bp.GetCtx(), 0, bp.Get_TrxName())
    {
        SetClientOrg(bp);
        //	may (still) be 0
        Set_ValueNoCheck("C_BPartner_ID", bp.C_BPartner_ID);
    }

    /// <summary>
    /// Constructor from result set row.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row of the result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MBPartnerLocation(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Gets the location/address.
    /// </summary>
    /// <param name="requery">Ignored, as in Java.</param>
    /// <returns>Location, or <see langword="null"/>.</returns>
    public MLocation? GetLocation(bool requery)
    {
        if (m_location is null)
        {
            m_location = MLocation.Get(GetCtx(), C_Location_ID, Get_TrxName());
        }

        return m_location;
    }

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MBPartner_Location[ID=")
            .Append(GetID())
            .Append(",C_Location_ID=").Append(C_Location_ID)
            .Append(",Name=").Append(Name)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// After save.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Success.</param>
    /// <returns>True when the record can be saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        SetLatitudeAndLongitude();

        if (!success || newRecord)
        {
            return success;
        }

        return true;
    }

    /// <summary>
    /// Before save: sets the name.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>Whether the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (C_Location_ID == 0)
        {
            return false;
        }

        //	Set New Name
        if (!newRecord)
        {
            return true;
        }

        var address = GetLocation(true);
        m_uniqueName = Name;
        m_unique = MSysConfig.GetIntValue("START_VALUE_BPLOCATION_NAME", 0, GetAD_Client_ID(), GetAD_Org_ID());
        if (m_unique < 0 || m_unique > 4)
        {
            m_unique = 0;
        }

        if (m_uniqueName is not null && m_uniqueName.Equals("."))
        {
            //	default
            m_uniqueName = null;
            MakeUnique(address!); //	Java dereferences the address here.
        }

        //	Check uniqueness
        var locations = GetForBPartner(GetCtx(), C_BPartner_ID);
        var unique = locations.Length == 0;
        while (!unique)
        {
            unique = true;
            for (var i = 0; i < locations.Length; i++)
            {
                var location = locations[i];
                if (location.C_BPartner_Location_ID == GetID())
                {
                    continue;
                }

                if (m_uniqueName!.Equals(location.Name, StringComparison.Ordinal)) //	Java dereferences the name here.
                {
                    //m_uniqueName = null;
                    m_unique++;
                    MakeUnique(address!);
                    unique = false;
                    break;
                }
            }
        }

        Name = m_uniqueName;
        return true;
    }

    /// <summary>
    /// Sets the latitude and longitude from the map URL query part.
    /// </summary>
    public void SetLatitudeAndLongitude()
    {
        if (C_Location_ID <= 0)
        {
            return;
        }

        var mapUrl = MapURL;
        if (mapUrl is null || !mapUrl.Contains("?q=", StringComparison.Ordinal))
        {
            return;
        }

        var locationInfo = mapUrl[(mapUrl.IndexOf("?q=", StringComparison.Ordinal) + 3)..];
        var tokenizer = new JavaStringTokenizer(locationInfo, ",");
        var latitude = tokenizer.NextToken();
        var longitude = tokenizer.NextToken();
        var longitudeCheck = longitude.IndexOf('&');
        if (longitudeCheck <= 0)
        {
            longitudeCheck = longitude.Length;
        }

        var location = new MLocation(GetCtx(), C_Location_ID, Get_TrxName());
        location.Latitude = decimal.Parse(latitude, CultureInfo.InvariantCulture);
        location.Longitude = decimal.Parse(longitude[..longitudeCheck], CultureInfo.InvariantCulture);
        location.SaveEx();
    }

    /// <summary>
    /// Makes the name unique.
    /// </summary>
    /// <param name="address">Address.</param>
    private void MakeUnique(MLocation address)
    {
        m_uniqueName = "";

        //	0 - City
        if (m_unique >= 0 || m_uniqueName.Length == 0)
        {
            var xx = address.City;
            if (xx is not null && xx.Length > 0)
            {
                m_uniqueName = xx;
            }
        }

        //	1 + Address1
        if (m_unique >= 1 || m_uniqueName.Length == 0)
        {
            var xx = address.Address1;
            if (xx is not null && xx.Length > 0)
            {
                if (m_uniqueName.Length > 0)
                {
                    m_uniqueName += " ";
                }

                m_uniqueName += xx;
            }
        }

        //	2 + Address2
        if (m_unique >= 2 || m_uniqueName.Length == 0)
        {
            var xx = address.Address2;
            if (xx is not null && xx.Length > 0)
            {
                if (m_uniqueName.Length > 0)
                {
                    m_uniqueName += " ";
                }

                m_uniqueName += xx;
            }
        }

        //	3 - Region
        if (m_unique >= 3 || m_uniqueName.Length == 0)
        {
            var xx = address.GetRegionName(true);
            if (xx is not null && xx.Length > 0)
            {
                if (m_uniqueName.Length > 0)
                {
                    m_uniqueName += " ";
                }

                m_uniqueName += xx;
            }
        }

        //	4 - ID
        if (m_unique >= 4 || m_uniqueName.Length == 0)
        {
            var id = GetID();
            if (id == 0)
            {
                id = address.GetID();
            }

            m_uniqueName += "#" + id;
        }
    }
}
