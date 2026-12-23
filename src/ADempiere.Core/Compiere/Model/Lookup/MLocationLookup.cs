using System.Globalization;
using Compiere.Util;

namespace Compiere.Model.Lookup;

/// <summary>
/// Address Location Lookup Model.
/// Port of <c>org.compiere.model.MLocationLookup</c>.
/// </summary>
/// <remarks>
/// <para>Substitutions from Java:</para>
/// <list type="bullet">
/// <item><description>Java's <c>MLocationLookup extends Lookup</c> is a Swing list model
/// (<c>AbstractListModel</c>/<c>MutableComboBoxModel</c>); the ported <see cref="Lookup"/> base keeps the data/selection
/// API and replaces the Swing notifications with the <see cref="Lookup.ContentsChanged"/> event. No Swing or
/// <c>java.awt</c> type is referenced here.</description></item>
/// <item><description><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of the context; Java <c>final</c>
/// class → <see langword="sealed"/>; <c>ArrayList&lt;Object&gt;</c> → <see cref="List{T}"/>.</description></item>
/// <item><description>Java's <c>trxName</c> argument is a nullable <see cref="string"/>; it is forwarded unchanged to
/// <see cref="MLocation.Get"/>.</description></item>
/// <item><description><see cref="GetData"/> logs and returns <see langword="null"/> exactly as Java does ("not
/// implemented"); the non-nullable base signature forces the <c>null!</c> suppression.</description></item>
/// <item><description><see cref="ContainsKey"/> preserves Java's inverted test (<c>getLocation(key, null) == null</c>):
/// it reports <see langword="true"/> when the location does <b>not</b> exist. The port is line-for-line and does not
/// "fix" the Java behaviour.</description></item>
/// <item><description><c>implements Serializable</c> and <c>serialVersionUID</c> are not carried over: .NET 8 formatter
/// serialization is unavailable and no serialized form of a lookup exists in the port.</description></item>
/// <item><description><c>Integer.parseInt(key.toString())</c> → <c>int.Parse(key.ToString(), CultureInfo.InvariantCulture)</c>;
/// a <see cref="FormatException"/> replaces <c>NumberFormatException</c>.</description></item>
/// <item><description>Java string concatenation renders <see langword="null"/> as <c>"null"</c>; the port uses the same
/// <c>"&lt;" + value + "&gt;"</c> concatenation as the ported <see cref="MLookup"/>.</description></item>
/// </list>
/// </remarks>
public sealed class MLocationLookup : Lookup
{
    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window no (to derive AD_Client/Org for new records).</param>
    public MLocationLookup(IDictionary<string, object?> ctx, int WindowNo)
        : base(DisplayType.TableDir, WindowNo)
    {
        m_ctx = ctx;
    } // MLocation

    /// <summary>Get Display for Value (not cached).</summary>
    /// <param name="value">Location_ID.</param>
    /// <returns>String value, or <see langword="null"/>.</returns>
    public override string? GetDisplay(object? value)
    {
        if (value is null)
        {
            return null;
        }

        var loc = GetLocation(value, null);
        if (loc is null)
        {
            return "<" + value + ">";
        }

        return loc.ToString();
    } // getDisplay

    /// <summary>Get Object of Key Value.</summary>
    /// <param name="value">Value.</param>
    /// <returns>Object or <see langword="null"/>.</returns>
    public override NamePair? Get(object? value)
    {
        if (value is null)
        {
            return null;
        }

        var loc = GetLocation(value, null);
        if (loc is null)
        {
            return null;
        }

        return new KeyNamePair(loc.C_Location_ID, loc.ToString());
    } // get

    /// <summary>The Lookup contains the key.</summary>
    /// <param name="key">Location_ID.</param>
    /// <returns><see langword="true"/> if key known.</returns>
    /// <remarks>Line-for-line port of Java's <c>return getLocation(key, null) == null;</c>, which is inverted by
    /// mistake in Java (it returns <see langword="true"/> for an unknown key). The port keeps the Java behaviour.</remarks>
    public override bool ContainsKey(object? key) => GetLocation(key, null) is null; // containsKey

    /// <summary>Get Location.</summary>
    /// <param name="key">ID as string or integer.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Location, or <see langword="null"/>.</returns>
    /// <remarks>The Java <c>else if (key != null)</c> is retained although the earlier null test already returned;
    /// the parse is invariant.</remarks>
    public MLocation? GetLocation(object? key, string? trxName)
    {
        if (key is null)
        {
            return null;
        }

        var C_Location_ID = 0;
        if (key is int intKey)
        {
            C_Location_ID = intKey;
        }
        else if (key is not null)
        {
            C_Location_ID = int.Parse(key.ToString()!, CultureInfo.InvariantCulture);
        }

        //
        return GetLocation(C_Location_ID, trxName);
    } // getLocation

    /// <summary>Get Location.</summary>
    /// <param name="C_Location_ID">ID.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Location, or <see langword="null"/>.</returns>
    public MLocation? GetLocation(int C_Location_ID, string? trxName)
        => MLocation.Get(m_ctx, C_Location_ID, trxName); // getC_Location_ID

    /// <summary>Get underlying fully qualified Table.Column Name.</summary>
    /// <returns>Column name.</returns>
    /// <remarks>Used for VLookup.actionButton (Zoom).</remarks>
    public override string? GetColumnName() => "C_Location_ID"; // getColumnName

    /// <summary>Return data as sorted Array - not implemented.</summary>
    /// <param name="mandatory">Mandatory.</param>
    /// <param name="onlyValidated">Only validated.</param>
    /// <param name="onlyActive">Only active.</param>
    /// <param name="temporary">Force load for temporary display.</param>
    /// <returns><see langword="null"/>, as in Java.</returns>
    public override List<object?> GetData(bool mandatory, bool onlyValidated, bool onlyActive, bool temporary)
    {
        Log.Log(LogLevel.Severe, "not implemented");
        return null!;
    } // getArray
} // MLocation
