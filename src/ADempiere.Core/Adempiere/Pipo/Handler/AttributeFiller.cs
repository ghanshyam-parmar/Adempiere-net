using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Fills the export attribute bag of a PO (UUID, table name/id, last-updated time and the column values).
/// Port of <c>org.adempiere.pipo.AttributeFiller</c> (Java package <c>org.adempiere.pipo</c>; staged in
/// <c>Adempiere.Pipo.Handler</c> as required by the staging layout, next to the <see cref="PoFiller"/> it pairs with).
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>org.xml.sax.helpers.AttributesImpl</c> → <see cref="Dictionary{TKey,TValue}"/> of attribute name to value:
/// the bag is only ever built and then written to the <see cref="System.Xml.XmlWriter"/>, and a dictionary gives the
/// same name→value view (<c>addAttribute("", "", name, "CDATA", value)</c> → <c>bag[name] = value</c>; a
/// <see langword="null"/> value is stored as an empty string because the dictionary cannot hold null).</item>
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/>; a <c>BigDecimal.toString()</c> keeps its invariant text
/// (plain notation, unlike Java's exponent form for extreme scales);
/// <c>java.sql.Timestamp.getTime()</c> → <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/> (Java's epoch
/// milliseconds, the value the import side reads back through <see cref="PoFiller.GetValueFromType(string)"/>).</item>
/// <item><c>java.lang.Boolean</c> → <see cref="bool"/>, written as Java's <c>"true"</c>/<c>"false"</c> (not Adempiere's
/// <c>"Y"</c>/<c>"N"</c>, which is what the Java class writes as well).</item>
/// <item><c>po.isActive()</c> → <see cref="PO.Get_ValueAsBoolean(string)"/> on <c>IsActive</c>, the accessor the port's
/// <see cref="PO"/> exposes for that flag.</item>
/// </list>
/// </remarks>
public class AttributeFiller
{
    private readonly Dictionary<string, string> atts;
    private PO? po;

    /// <summary>Creates a filler for an attribute bag.</summary>
    /// <param name="attributes">Attribute bag.</param>
    public AttributeFiller(Dictionary<string, string> attributes)
    {
        atts = attributes;
        po = null;
    }

    /// <summary>Creates a filler that also auto-fills from a PO.</summary>
    /// <param name="attributes">Attribute bag.</param>
    /// <param name="poToAutoFill">PO to read the values from.</param>
    public AttributeFiller(Dictionary<string, string> attributes, PO poToAutoFill)
    {
        atts = attributes;
        po = poToAutoFill;
    }

    /// <summary>Clean the values.</summary>
    public void CleanValues()
    {
        atts.Clear();
        po = null;
    }

    /// <summary>Add a value without conversion.</summary>
    /// <param name="name">Attribute name.</param>
    /// <param name="value">Attribute value.</param>
    public void AddUnchecked(string name, string? value) => atts[name] = value ?? "";

    /// <summary>Add a string value (Java writes <c>""</c> for null).</summary>
    /// <param name="name">Attribute name.</param>
    /// <param name="stringValue">Attribute value.</param>
    public void AddString(string name, string? stringValue) => atts[name] = stringValue ?? "";

    /// <summary>Add an int value.</summary>
    /// <param name="name">Attribute name.</param>
    /// <param name="value">Attribute value.</param>
    public void AddInt(string name, int value)
        => atts[name] = value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Add a long value.</summary>
    /// <param name="name">Attribute name.</param>
    /// <param name="value">Attribute value.</param>
    public void AddLong(string name, long value)
        => atts[name] = value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Add the last-updated time of the PO.</summary>
    public void AddLastUpdatedTime()
    {
        var time = 0L;
        var entity = po!;
        if (entity.Get_ValueAsDateTime(entity.GetColumnIndex("Updated")) is { } updated)
        {
            time = new DateTimeOffset(updated).ToUnixTimeMilliseconds();
        }

        AddLong(GetLastUpdatedTimeAttribute(), time);
    }

    /// <summary>UUID attribute name of a column.</summary>
    /// <param name="name">Column name.</param>
    /// <returns>The column name followed by <c>UUID</c>.</returns>
    public static string GetUUIDAttribute(string name) => name + I_AD_Element.COLUMNNAME_UUID;

    /// <summary>Last-updated attribute name.</summary>
    /// <returns><c>Last_</c> followed by <c>Updated</c>.</returns>
    public static string GetLastUpdatedTimeAttribute() => "Last_" + I_AD_Element.COLUMNNAME_Updated;

    /// <summary>Add a boolean value.</summary>
    /// <param name="name">Attribute name.</param>
    /// <param name="boolValue">Attribute value.</param>
    public void AddBoolean(string name, bool boolValue) => atts[name] = boolValue ? "true" : "false";

    /// <summary>Add the value of a PO column.</summary>
    /// <param name="columnName">Column name.</param>
    public void Add(string columnName) => Add(columnName, false);

    /// <summary>Add the UUID of the record.</summary>
    public void AddUUID()
    {
        var entity = po!;
        AddString(GetUUIDAttribute(entity.Get_TableName()!), entity.Get_ValueAsString(I_AD_Element.COLUMNNAME_UUID));
    }

    /// <summary>Add a UUID attribute.</summary>
    /// <param name="name">Column name.</param>
    /// <param name="uuid">UUID value.</param>
    public void AddUUID(string name, string? uuid) => AddString(GetUUIDAttribute(name), uuid);

    /// <summary>Add the value of a PO column, optionally dropping non-positive ids.</summary>
    /// <param name="columnName">Column name.</param>
    /// <param name="onlyValidId">Whether non-positive ids are written as empty.</param>
    /// <remarks>Java throws <c>IllegalArgumentException</c> for an unsupported value type; the port throws
    /// <see cref="ArgumentException"/> with the same message.</remarks>
    public void Add(string columnName, bool onlyValidId)
    {
        var value = po!.Get_Value(columnName);
        if (value is null)
        {
            atts[columnName] = "";
            return;
        }

        switch (value)
        {
            case string stringValue:
                atts[columnName] = stringValue;
                break;
            case bool boolValue:
                //	Java: (Boolean)value == true ? "true" : "false"
                atts[columnName] = boolValue ? "true" : "false";
                break;
            case int intValue:
                if (onlyValidId)
                {
                    atts[columnName] = intValue > 0
                        ? intValue.ToString(CultureInfo.InvariantCulture)
                        : "";
                }
                else
                {
                    atts[columnName] = intValue.ToString(CultureInfo.InvariantCulture);
                }

                break;
            case decimal decimalValue:
                atts[columnName] = decimalValue.ToString(CultureInfo.InvariantCulture);
                break;
            case DateTime timestamp:
                atts[columnName] = new DateTimeOffset(timestamp).ToUnixTimeMilliseconds()
                    .ToString(CultureInfo.InvariantCulture);
                break;
            default:
                throw new ArgumentException("Add your own type implementation here.");
        }
    }

    /// <summary>Add the <c>IsActive</c> flag of the PO.</summary>
    public void AddIsActive() => atts["IsActive"] = po!.Get_ValueAsBoolean("IsActive") ? "true" : "false";

    /// <summary>Returns the attribute bag.</summary>
    /// <returns>The attribute bag.</returns>
    public Dictionary<string, string> GetAttributes() => atts;
}
