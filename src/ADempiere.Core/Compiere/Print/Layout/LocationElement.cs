using Compiere.Model;
using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// Location/address element: prints the address lines of a <c>C_Location</c> as a one-column grid.
/// Port of <c>org.compiere.print.layout.LocationElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Font</c> → <see cref="FontSpec"/>; <c>java.awt.Paint</c>/<c>java.awt.Color</c> →
/// <see cref="Rgb"/>; <c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object
/// (passed straight to <see cref="MLocation.Get"/>).</item>
/// <item><c>org.compiere.model.MLocation.get(ctx, C_Location_ID, null)</c> → <see cref="MLocation.Get"/>;
/// <c>getAddress1()</c>…<c>getAddress4()</c> → the generated <c>X_C_Location</c> properties
/// <c>Address1</c>…<c>Address4</c> (which is exactly what the Java getters read); <c>isAddressLinesReverse()</c> →
/// <see cref="MLocation.IsAddressLinesReverse"/>; <c>getCountry(true, language)</c> →
/// <see cref="MLocation.GetCountry(bool, string)"/>; <c>getCityRegionPostal()</c> →
/// <see cref="MLocation.GetCityRegionPostal"/>; <c>ml.toString()</c> → <see cref="MLocation.ToString"/>.</item>
/// <item><c>Pattern.compile("$", Pattern.MULTILINE).split(text)</c> → <see cref="SplitLines"/>, the same helper the
/// ported <see cref="StringElement"/> uses (Java inlines the call here, so the helper is repeated to keep this class
/// self-contained): every end of line becomes a split point, the line terminator stays at the start of the following
/// element, a zero-width match at index 0 is skipped and trailing empty strings are removed — exactly Java's
/// <c>Matcher</c>-based split semantics.</item>
/// <item>The padding/cell arithmetic is untouched: the grid is created with Java's <c>isHeightOneLine ? 1 : 10</c>
/// rows and one column, the gap is set to 0/0, and every line is added through
/// <see cref="GridElement.SetData(int, int, string, FontSpec, Rgb)"/> so
/// the row height/column width and <c>calculateSize</c> arithmetic stay Java's.</item>
/// </list>
/// The deprecated 4-argument constructor is kept (Java <c>@deprecated since 3.3.1b</c>) and delegates with
/// <c>isHeightOneLine = false, label = null, labelSuffix = null, language = null</c>, like Java.
/// </remarks>
public class LocationElement : GridElement
{
    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_Location_ID">location.</param>
    /// <param name="font">font.</param>
    /// <param name="color">color.</param>
    /// <param name="isHeightOneLine">whether the element is limited to one line.</param>
    /// <param name="label">label, or <see langword="null"/>.</param>
    /// <param name="labelSuffix">label suffix, or <see langword="null"/>.</param>
    /// <param name="language">language (Java <c>AD_Language</c>), or <see langword="null"/>.</param>
    public LocationElement(IDictionary<string, object?> ctx, int C_Location_ID, FontSpec font, Rgb color,
        bool isHeightOneLine,
        string? label, string? labelSuffix, string? language)
        : base(isHeightOneLine ? 1 : 10, 1)        //	max
    {
        SetGap(0, 0);
        var ml = MLocation.Get(ctx, C_Location_ID, null);
        //	log.fine("C_Location_ID=" + C_Location_ID);
        if (ml is not null)
        {
            var index = 0;
            if (isHeightOneLine)
            {
                var line = (label ?? string.Empty)
                           + ml.ToString()
                           + (labelSuffix ?? string.Empty);
                SetData(index++, 0, line, font, color);
            }
            else if (ml.IsAddressLinesReverse())
            {
                SetData(index++, 0, ml.GetCountry(true, language), font, color);
                var lines = SplitLines(ml.GetCityRegionPostal());
                for (var i = 0; i < lines.Length; i++)
                {
                    SetData(index++, 0, lines[i], font, color);
                }

                var address4 = ml.Address4;
                if (address4 is not null && address4.Length > 0)
                {
                    SetData(index++, 0, address4, font, color);
                }

                var address3 = ml.Address3;
                if (address3 is not null && address3.Length > 0)
                {
                    SetData(index++, 0, address3, font, color);
                }

                var address2 = ml.Address2;
                if (address2 is not null && address2.Length > 0)
                {
                    SetData(index++, 0, address2, font, color);
                }

                var address1 = ml.Address1;
                if (address1 is not null && address1.Length > 0)
                {
                    SetData(index++, 0, address1, font, color);
                }
            }
            else
            {
                var address1 = ml.Address1;
                if (address1 is not null && address1.Length > 0)
                {
                    SetData(index++, 0, address1, font, color);
                }

                var address2 = ml.Address2;
                if (address2 is not null && address2.Length > 0)
                {
                    SetData(index++, 0, address2, font, color);
                }

                var address3 = ml.Address3;
                if (address3 is not null && address3.Length > 0)
                {
                    SetData(index++, 0, address3, font, color);
                }

                var address4 = ml.Address4;
                if (address4 is not null && address4.Length > 0)
                {
                    SetData(index++, 0, address4, font, color);
                }

                var lines = SplitLines(ml.GetCityRegionPostal());
                for (var i = 0; i < lines.Length; i++)
                {
                    SetData(index++, 0, lines[i], font, color);
                }

                SetData(index++, 0, ml.GetCountry(true, language), font, color);
            }
        }
    }   //	LocationElement

    /// <summary>
    /// Deprecated constructor (Java <c>@deprecated since 3.3.1b</c>); delegates with
    /// <c>isHeightOneLine = false, label = null, labelSuffix = null, language = null</c>.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_Location_ID">location.</param>
    /// <param name="font">font.</param>
    /// <param name="color">color.</param>
    [Obsolete("Deprecated since 3.3.1b: use the constructor with isHeightOneLine/label/labelSuffix/language.")]
    public LocationElement(IDictionary<string, object?> ctx, int C_Location_ID, FontSpec font, Rgb color)
        : this(ctx, C_Location_ID, font, color, false, null, null, null)
    {
    }

    /// <summary>
    /// Splits text at every end-of-line, exactly as <c>Pattern.compile("$", Pattern.MULTILINE).split(text)</c> does:
    /// the line terminator stays at the start of the following element, a leading zero-width match at index 0 is
    /// skipped, and trailing empty strings are removed.
    /// </summary>
    /// <param name="text">The text to split.</param>
    /// <returns>The split elements.</returns>
    private static string[] SplitLines(string text)
    {
        var parts = new List<string>();
        var index = 0;
        for (var match = 0; match <= text.Length; match++)
        {
            if (match != text.Length && text[match] != '\n')
            {
                continue;
            }

            if (index == 0 && match == 0)
            {
                //	Java does not include an empty leading substring for a zero-width match at the beginning.
                continue;
            }

            parts.Add(text[index..match]);
            index = match;
        }

        if (index == 0)
        {
            return [text];
        }

        parts.Add(text[index..]);
        var length = parts.Count;
        while (length > 0 && parts[length - 1].Length == 0)
        {
            length--;
        }

        return parts.GetRange(0, length).ToArray();
    }
}
