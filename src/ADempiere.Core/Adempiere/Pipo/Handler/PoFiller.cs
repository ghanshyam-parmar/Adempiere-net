using System.Globalization;
using System.Xml;
using Adempiere.Exceptions;
using Compiere.Model;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Fills a PO from the attributes of an imported XML element.
/// Port of <c>org.adempiere.pipo.PoFiller</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>org.xml.sax.Attributes</c> → <see cref="XmlElement"/>: values are read through
/// <see cref="XmlElement.GetAttribute(string)"/>, and a missing attribute reads as the empty string, which Java's
/// <c>Attributes.getValue</c> reports as empty as well for this parser setup (Java would return null for an absent
/// attribute and then normalize both cases to null; the helper below reproduces that normalization).</item>
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/> (<c>new BigDecimal(value)</c> → invariant
/// <see cref="decimal.Parse(string, IFormatProvider)"/>); <c>Integer</c> → <see cref="int"/>;
/// <c>Timestamp</c> → <see cref="DateTime"/> (epoch milliseconds, <see cref="DateTimeOffset.FromUnixTimeMilliseconds(long)"/>
/// in local time, the reverse of the export in <see cref="AttributeFiller"/>).</item>
/// <item>The column CLR type is compared against <see cref="Type"/> objects: Java's
/// <c>clazz == BigDecimal.class / Integer.class / String.class / Boolean.class / Timestamp.class</c> become
/// <c>typeof(decimal) / typeof(int) / typeof(string) / typeof(bool) / typeof(DateTime)</c>, which are the classes
/// <see cref="Compiere.Util.DisplayType.GetClass(int, bool)"/> assigns to the port's
/// <see cref="POInfoColumn.ColumnClass"/>.</item>
/// <item><c>entity.getDefaultValue(index)</c> (the mandatory-column fallback of <c>setAttribute</c>) is not ported: the
/// port's <see cref="PO"/> leaves default-logic evaluation to a later slice (see <c>PO.SetStandardDefaults</c>), so the
/// fallback assignment is skipped and the mandatory value is left unset — the PO save then reports the missing value,
/// which is where Java would have used the computed default.</item>
/// </list>
/// </remarks>
public class PoFiller
{
    private readonly PO? entity;
    private readonly XmlElement atts;
    private readonly POInfo? poInfo;

    /// <summary>Creates a filler for a PO.</summary>
    /// <param name="entity">PO to fill.</param>
    /// <param name="atts">Attributes of the element.</param>
    public PoFiller(PO entity, XmlElement atts)
    {
        this.entity = entity;
        this.atts = atts;
        poInfo = POInfo.GetPOInfo(entity.GetCtx(), entity.Get_Table_ID(), entity.Get_TrxName());
    }

    /// <summary>Creates a filler from table metadata.</summary>
    /// <param name="poInfo">Table metadata.</param>
    /// <param name="atts">Attributes of the element.</param>
    public PoFiller(POInfo poInfo, XmlElement atts)
    {
        this.atts = atts;
        this.poInfo = poInfo;
    }

    /// <summary>Set a string column (Java writes null for the empty string).</summary>
    /// <param name="columnName">Column name.</param>
    public void SetString(string columnName)
    {
        string? value = atts.GetAttribute(columnName);
        value = string.Equals(value, "", StringComparison.Ordinal) ? null : value;
        entity!.Set_ValueOfColumn(columnName, value);
    }

    /// <summary>Set a boolean column.</summary>
    /// <param name="columnName">Column name.</param>
    public void SetBoolean(string columnName)
    {
        var value = atts.GetAttribute(columnName);
        var flag = string.Equals(value, "true", StringComparison.Ordinal);
        entity!.Set_ValueOfColumn(columnName, flag);
    }

    /// <summary>Set a column from its attribute.</summary>
    /// <param name="columnName">Column name.</param>
    public void SetAttribute(string columnName)
    {
        string? value = atts.GetAttribute(columnName);
        if (global::Compiere.Util.Util.IsEmpty(value, true))
        {
            value = null;
        }
        else
        {
            value = value!.Trim();
        }

        var info = poInfo!;
        var index = info.GetColumnIndex(columnName);
        var isMandatory = info.IsColumnMandatory(index);
        var isKeyColumn = info.IsKey(index);
        if (isMandatory
            && global::Compiere.Util.Util.IsEmpty(value))
        {
            if (!isKeyColumn)
            {
                //	Java: Object valueObject = entity.getDefaultValue(index); if (valueObject != null) set it.
                //	PO.getDefaultValue is not ported (see the type remarks), so the fallback is skipped.
            }

            return;
        }

        //
        entity!.Set_ValueOfColumn(columnName, GetValueFromType(columnName));
    }

    /// <summary>Get the attribute value converted to the column CLR type.</summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>The typed value, or <see langword="null"/>.</returns>
    /// <remarks>Java throws <c>AdempiereException</c> for an unsupported column class; the port throws the same
    /// exception.</remarks>
    public object? GetValueFromType(string columnName)
    {
        string? value = atts.GetAttribute(columnName);
        var originalValue = value;
        if (global::Compiere.Util.Util.IsEmpty(value, true))
        {
            value = null;
        }
        else
        {
            value = value!.Trim();
        }

        var info = poInfo!;
        var index = info.GetColumnIndex(columnName);
        object? valueAsObject;
        //
        var clazz = info.GetColumnClass(index);
        if (value is null)
        {
            valueAsObject = null;
        }
        else if (clazz == typeof(decimal))
        {
            valueAsObject = decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        else if (clazz == typeof(int))
        {
            valueAsObject = int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
        else if (clazz == typeof(string))
        {
            valueAsObject = originalValue;
        }
        else if (clazz == typeof(bool))
        {
            //	Java: Boolean.valueOf(value)
            valueAsObject = string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }
        else if (clazz == typeof(DateTime))
        {
            var dateValue = DateTimeOffset
                .FromUnixTimeMilliseconds(long.Parse(value, CultureInfo.InvariantCulture))
                .LocalDateTime;
            valueAsObject = dateValue;
        }
        else
        {
            throw new AdempiereException("Class not supported - " + clazz);
        }

        //	Return object
        return valueAsObject;
    }

    /// <inheritdoc />
    public override string ToString() => "PO = " + entity + ", Attributes = " + atts;
}
