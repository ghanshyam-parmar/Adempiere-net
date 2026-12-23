using System.Globalization;
using Compiere.Util;

namespace Compiere.Model.Lookup;

/// <summary>
/// Product Attribute Lookup Model (not Cached).
/// Port of <c>org.compiere.model.MPAttributeLookup</c>.
/// </summary>
/// <remarks>
/// <para>Substitutions from Java:</para>
/// <list type="bullet">
/// <item><description>Java's <c>MPAttributeLookup extends Lookup</c> is a Swing list model
/// (<c>AbstractListModel</c>/<c>MutableComboBoxModel</c>); the ported <see cref="Lookup"/> base keeps the data/selection
/// API and replaces the Swing notifications with the <see cref="Lookup.ContentsChanged"/> event. No Swing or
/// <c>java.awt</c> type is referenced here.</description></item>
/// <item><description><c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement</c> with the bound
/// parameter list, a <see cref="System.Data.Common.DbDataReader"/> released by <c>using</c>, and the
/// <see cref="JdbcRead"/> accessors (JDBC's one-based ordinals become zero-based). Java's
/// <c>finally { DB.close(rs, pstmt); }</c> is the <c>using</c> scope; Java's <c>SQLException</c> becomes
/// <see cref="Exception"/> because the ADO.NET layer does not surface a JDBC exception type.</description></item>
/// <item><description><c>CLogMgt.isLevelFine()</c> → <c>CLogMgt.IsEnabled(LogLevel.Fine)</c>, the same
/// <c>level &lt;= FINE</c> test (the ported <see cref="CLogMgt"/> has no <c>isLevelFine</c> member).</description></item>
/// <item><description><c>java.util.logging.Level</c> → <see cref="LogLevel"/>; Java's inherited <c>log</c> field is the
/// ported protected <see cref="Lookup.Log"/>.</description></item>
/// <item><description>The constructor's Java <c>ctx</c> parameter is not stored (Java comments the assignment out); it is
/// kept for signature compatibility with <c>MLookupFactory</c> and has no <c>m_ctx</c> field.</description></item>
/// <item><description><c>implements Serializable</c> and <c>serialVersionUID</c> are not carried over: .NET 8 formatter
/// serialization is unavailable and no serialized form of a lookup exists in the port.</description></item>
/// <item><description><c>dispose()</c> is an <c>@Override</c> in Java, but the ported <see cref="Lookup"/> base declares
/// <see cref="Lookup.Dispose"/> non-virtual, so <c>Dispose</c> hides it with <c>new</c>.</description></item>
/// <item><description><see cref="GetData"/> logs and returns <see langword="null"/> exactly as Java does ("Not
/// implemented"); the non-nullable base signature forces the <c>null!</c> suppression.</description></item>
/// <item><description><c>Integer.parseInt(value.toString())</c> → <c>int.Parse(value.ToString(), CultureInfo.InvariantCulture)</c>;
/// a <see cref="FormatException"/> replaces <c>NumberFormatException</c> and is handled by the same catch as in
/// Java.</description></item>
/// <item><description>Java string concatenation renders <see langword="null"/> as <c>"null"</c>; the port uses the same
/// <c>"&lt;" + value + "&gt;"</c> concatenation as the ported <see cref="MLookup"/>.</description></item>
/// </list>
/// </remarks>
public class MPAttributeLookup : Lookup
{
    /// <summary>No Instance Value.</summary>
    private static readonly KeyNamePair NO_INSTANCE = new(0, "");

    /// <summary>Constructor.</summary>
    /// <param name="ctx">Context (not stored - Java comments the assignment out).</param>
    /// <param name="WindowNo">Window no.</param>
    public MPAttributeLookup(IDictionary<string, object?> ctx, int WindowNo)
        : base(DisplayType.TableDir, WindowNo)
    {
        // m_ctx = ctx;
    } // MPAttribute

    /// <summary>Get Display for Value (not cached).</summary>
    /// <param name="value">M_AttributeSetInstance_ID.</param>
    /// <returns>String value.</returns>
    public override string? GetDisplay(object? value)
    {
        if (value is null)
        {
            return "";
        }

        var pp = Get(value);
        if (pp is null)
        {
            return "<" + value + ">";
        }

        return pp.Name;
    } // getDisplay

    /// <summary>The Lookup contains the key (not cached).</summary>
    /// <param name="key">M_AttributeSetInstance_ID.</param>
    /// <returns><see langword="true"/> if key known.</returns>
    public override bool ContainsKey(object? key) => Get(key) is not null; // containsKey

    /// <summary>Get Object of Key Value.</summary>
    /// <param name="value">Value.</param>
    /// <returns>Object or <see langword="null"/>.</returns>
    /// <remarks>The JDBC <c>setInt(1, …)</c> bind is the statement's positional parameter array; the Java
    /// <c>finally { DB.close(rs, pstmt); }</c> is the <c>using</c> scope.</remarks>
    public override NamePair? Get(object? value)
    {
        if (value is null)
        {
            return null;
        }

        var M_AttributeSetInstance_ID = 0;
        if (value is int intValue)
        {
            M_AttributeSetInstance_ID = intValue;
        }
        else
        {
            try
            {
                M_AttributeSetInstance_ID = int.Parse(value.ToString()!, CultureInfo.InvariantCulture);
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "Value=" + value, e);
            }
        }

        if (M_AttributeSetInstance_ID == 0)
        {
            return NO_INSTANCE;
        }

        //
        string? Description = null;
        try
        {
            using var pstmt = DB.PrepareStatement("SELECT Description "
                + "FROM M_AttributeSetInstance "
                + "WHERE M_AttributeSetInstance_ID=?", [M_AttributeSetInstance_ID]);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                Description = JdbcRead.GetString(rs, 0); // Description
                if (string.IsNullOrEmpty(Description))
                {
                    if (CLogMgt.IsEnabled(LogLevel.Fine))
                    {
                        Description = "{" + M_AttributeSetInstance_ID + "}";
                    }
                    else
                    {
                        Description = "";
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "get", e);
        }

        if (Description is null)
        {
            return null;
        }

        return new KeyNamePair(M_AttributeSetInstance_ID, Description);
    } // get

    /// <summary>Dispose.</summary>
    /// <remarks>Java overrides <c>Lookup.dispose()</c>; the ported base declares <see cref="Lookup.Dispose"/> as
    /// non-virtual, so this member hides it.</remarks>
    public new void Dispose()
    {
        Log.Fine("");
        base.Dispose();
    } // dispose

    /// <summary>Return data as sorted Array - not implemented.</summary>
    /// <param name="mandatory">Mandatory.</param>
    /// <param name="onlyValidated">Only validated.</param>
    /// <param name="onlyActive">Only active.</param>
    /// <param name="temporary">Force load for temporary display.</param>
    /// <returns><see langword="null"/>, as in Java.</returns>
    public override List<object?> GetData(bool mandatory, bool onlyValidated, bool onlyActive, bool temporary)
    {
        Log.Log(LogLevel.Severe, "Not implemented");
        return null!;
    } // getArray

    /// <summary>Get underlying fully qualified Table.Column Name.</summary>
    /// <returns>Column name.</returns>
    /// <remarks>Used for VLookup.actionButton (Zoom).</remarks>
    public override string? GetColumnName() => "M_AttributeSetInstance_ID"; // getColumnName
} // MPAttribute
