using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Adempiere Paper.
/// Port of <c>org.compiere.print.CPaper</c>.
/// </summary>
/// <remarks>
/// Substitutions (the Java class extends <c>java.awt.print.Paper</c>, which .NET does not have):
/// <list type="bullet">
/// <item>Java's <c>Paper</c> superclass state (width, height, imageable x/y/width/height in 1/72 inch) is held
/// directly by this class, so Java's inherited <c>getWidth()</c>/<c>getHeight()</c>/<c>getImageable*()</c>/
/// <c>setSize()</c>/<c>setImageableArea()</c> calls keep their names and units without any AWT inheritance. There is
/// no <c>PageFormat</c> bridge: <c>CPaper(PageFormat)</c> and <c>getPageFormat()</c> are omitted (see below).</item>
/// <item><c>javax.print.attribute.standard.MediaSize</c> → <see cref="Compiere.Util.MediaSize"/>. Java computes
/// <c>mediaSize.getX(MediaSize.INCH) * 72</c>; the substitute already stores 1/72-inch points
/// (<see cref="Compiere.Util.MediaSize.WidthPoints"/>), so the conversion is a plain field read.</item>
/// <item><c>MediaSizeName</c> → the substitute's <see cref="Compiere.Util.MediaSize.Name"/> string. The type does
/// not exist in the port, so <c>getMediaSizeName()</c> is omitted; the name is available through
/// <see cref="GetMediaSize"/> and is what <see cref="ToString(IDictionary{string, object?})"/> prints.</item>
/// <item><c>MediaPrintableArea</c> is not ported: <c>getMediaPrintableArea()</c> and
/// <c>setMediaPrintableArea(MediaPrintableArea)</c> are omitted. <see cref="ToString(IDictionary{string, object?})"/>
/// renders the same printable-area text from this class's imageable geometry with the layout of
/// <c>MediaPrintableArea.toString(units, unitsName)</c>, so the info string is unchanged.</item>
/// <item><c>PageFormat</c>, <c>PrinterJob</c> and the <c>javax.print.attribute</c> request sets are not ported, so
/// <c>CPaper(PageFormat)</c>, <c>pageSetupDialog(PrinterJob)</c>, <c>getPrintRequestAttributeSet()</c>,
/// <c>setPrintRequestAttributeSet(PrintRequestAttributeSet)</c> and <c>getPageFormat()</c> are omitted.</item>
/// <item><c>java.awt.Insets</c> is not ported, so <c>getMargin(boolean)</c> is omitted; the four margins are the
/// differences of the imageable geometry returned by the <c>GetImageable*</c>/<c>GetWidth</c>/<c>GetHeight</c>
/// members.</item>
/// <item>Java's <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>. Java's <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>.</item>
/// <item>Java overrides <c>equals(Object)</c> only; C# warns when <c>Equals</c> is overridden without
/// <see cref="GetHashCode"/>, so the hash is built from the same fields. (Java inherits the identity hash, which is
/// inconsistent with its own <c>equals</c>.)</item>
/// </list>
/// </remarks>
public class CPaper
{
    /// <summary>Micrometres per inch (Java's <c>javax.print.attribute.Size2DSyntax.INCH</c>).</summary>
    public const int Size2DSyntax_INCH = 25400;

    /// <summary>Micrometres per millimetre (Java's <c>javax.print.attribute.Size2DSyntax.MM</c>).</summary>
    public const int Size2DSyntax_MM = 1000;

    // State inherited from java.awt.print.Paper: the no-argument Paper state is US Letter with one-inch margins.
    private double m_width = 612;
    private double m_height = 792;
    private double m_imageableX = 72;
    private double m_imageableY = 72;
    private double m_imageableWidth = 468;
    private double m_imageableHeight = 648;

    /// <summary>Media size.</summary>
    private MediaSize? m_mediaSize;

    /// <summary>Landscape flag.</summary>
    private bool m_landscape;

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(CPaper));

    /// <summary>
    /// Constructor.
    /// Get Media Size from Default Language.
    /// </summary>
    /// <param name="landscape">true if landscape, false if portrait.</param>
    public CPaper(bool landscape)
        : this(Language.GetLoginLanguage(), landscape)
    {
    }   //	CPaper

    /// <summary>
    /// Constructor.
    /// Get Media Size from Language.
    /// </summary>
    /// <param name="language">language to derive media size.</param>
    /// <param name="landscape">true if landscape, false if portrait.</param>
    private CPaper(Language language, bool landscape)
        : this(language.GetMediaSize(), landscape)
    {
    }   //	CPaper

    /// <summary>
    /// Detail Constructor 1/2 inch on all sides.
    /// </summary>
    /// <param name="mediaSize">media size.</param>
    /// <param name="landscape">true if landscape, false if portrait.</param>
    private CPaper(MediaSize mediaSize, bool landscape)
        : this(mediaSize, landscape, 36, 36, 36, 36)
    {
    }   //	CPaper

    /// <summary>
    /// Detail Constructor.
    /// </summary>
    /// <param name="mediaSize">media size.</param>
    /// <param name="landscape">true if landscape, false if portrait.</param>
    /// <param name="left">x in 1/72 inch.</param>
    /// <param name="top">y in 1/72 inch.</param>
    /// <param name="right">right x in 1/72.</param>
    /// <param name="bottom">bottom y in 1/72.</param>
    public CPaper(MediaSize mediaSize, bool landscape,
        double left, double top, double right, double bottom)
    {
        SetMediaSize(mediaSize, landscape);
        SetImageableArea(left, top, GetWidth() - left - right, GetHeight() - top - bottom);
    }   //	CPaper

    /// <summary>
    /// Set Media Size.
    /// </summary>
    /// <param name="mediaSize">media size.</param>
    /// <param name="landscape">true if landscape, false if portrait.</param>
    public void SetMediaSize(MediaSize mediaSize, bool landscape)
    {
        if (mediaSize is null)
        {
            throw new ArgumentException("MediaSize is null");
        }

        m_mediaSize = mediaSize;
        m_landscape = landscape;

        //	Get Size in Inch * 72 (the substitute stores 1/72-inch points already).
        var width = mediaSize.WidthPoints;
        var height = mediaSize.HeightPoints;
        //	Set Size
        SetSize(width, height);
        log.Fine(mediaSize.Name + ": " + mediaSize + " - Landscape=" + m_landscape);
    }   //	setMediaSize

    /// <summary>
    /// Constructor for a custom size (AA Goodwill: Custom Paper Support).
    /// </summary>
    /// <param name="x">the value to which to set this object's width.</param>
    /// <param name="y">the value to which to set this object's height.</param>
    /// <param name="units">number of microns (see <see cref="Size2DSyntax_INCH"/>, <see cref="Size2DSyntax_MM"/>).</param>
    /// <param name="landscape">true if landscape.</param>
    /// <param name="left">x in 1/72 inch.</param>
    /// <param name="top">y in 1/72 inch.</param>
    /// <param name="right">right x in 1/72.</param>
    /// <param name="bottom">bottom y in 1/72.</param>
    public CPaper(double x, double y, int units,
        bool landscape,
        double left, double top, double right, double bottom)
    {
        SetMediaSize(x, y, units, landscape);
        SetImageableArea(left, top, GetWidth() - left - right, GetHeight() - top - bottom);
    }

    /// <summary>
    /// Set Media Size.
    /// </summary>
    /// <param name="x">the value to which to set this object's width.</param>
    /// <param name="y">the value to which to set this object's height.</param>
    /// <param name="units">number of microns (see <see cref="Size2DSyntax_INCH"/>, <see cref="Size2DSyntax_MM"/>).</param>
    /// <param name="landscape">true if it's landscape format.</param>
    public void SetMediaSize(double x, double y, int units, bool landscape)
    {
        if (x == 0 || y == 0)
        {
            throw new ArgumentException("MediaSize is null");
        }

        m_landscape = landscape;

        //	Get Size in Inch * 72
        var mult = (double)units / (double)Size2DSyntax_INCH * (double)72;
        var width = x * mult;
        var height = y * mult;
        //	Set Size
        SetSize(width, height);
        log.Fine("Width & Height" + ": " + x + "/" + y + " - Landscape=" + m_landscape);
    }   //	setMediaSize

    /// <summary>
    /// Get Media Size.
    /// </summary>
    /// <returns>media size.</returns>
    public MediaSize? GetMediaSize() => m_mediaSize;   //	getMediaSize

    /// <summary>
    /// Is Landscape.
    /// </summary>
    /// <returns>true if landscape.</returns>
    public bool IsLandscape() => m_landscape;   //	isLandscape

    /// <summary>
    /// Get the String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("CPaper[");
        sb.Append((GetWidth() / 72).ToString(CultureInfo.InvariantCulture)).Append('x')
            .Append((GetHeight() / 72).ToString(CultureInfo.InvariantCulture)).Append('"')
            .Append(m_landscape ? " Landscape " : " Portrait ")
            .Append("x=").Append(GetImageableX().ToString(CultureInfo.InvariantCulture))
            .Append(",y=").Append(GetImageableY().ToString(CultureInfo.InvariantCulture))
            .Append(" w=").Append(GetImageableWidth().ToString(CultureInfo.InvariantCulture))
            .Append(",h=").Append(GetImageableHeight().ToString(CultureInfo.InvariantCulture))
            .Append(']');
        return sb.ToString();
    }   //	toString

    /// <summary>
    /// Get "nice" String Representation.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <returns>info.</returns>
    public string ToString(IDictionary<string, object?> ctx)
    {
        var sb = new StringBuilder();
        //	Print Media size
        if (m_mediaSize is not null)
        {
            //	Print dimension
            sb.Append(m_mediaSize.Name);
            var name = m_mediaSize.Name;

            if (name is not null)
            {
                if (!name.StartsWith("iso", StringComparison.Ordinal))
                {
                    sb.Append(" - ").Append(GetMediaSizeText(m_mediaSize, Size2DSyntax_INCH, "\""))
                        .Append(" (").Append(GetMediaPrintableAreaText(Size2DSyntax_INCH, "\""));
                }

                if (!name.StartsWith("na", StringComparison.Ordinal))
                {
                    sb.Append(" - ").Append(GetMediaSizeText(m_mediaSize, Size2DSyntax_MM, "mm"))
                        .Append(" (").Append(GetMediaPrintableAreaText(Size2DSyntax_MM, "mm"));
                }
            }

            //	Print Orientation
            sb.Append(") - ")
                .Append(Msg.GetMsg(ctx, m_landscape ? "Landscape" : "Portrait"));
        }
        else
        {
            sb.Append("Custom - ").Append(ToString());
        }

        return sb.ToString();
    }   //	toString

    /// <summary>
    /// Equals.
    /// </summary>
    /// <param name="obj">compare.</param>
    /// <returns>true if equal.</returns>
    public override bool Equals(object? obj)
    {
        if (obj is CPaper cp)
        {
            if (cp.IsLandscape() != m_landscape)
            {
                return false;
            }

            //	media size is more descriptive
            if (GetImageableX() == cp.GetImageableX() && GetImageableY() == cp.GetImageableY()
                && GetImageableWidth() == cp.GetImageableWidth() && GetImageableHeight() == cp.GetImageableHeight())
            {
                return true;
            }
        }

        return false;
    }   //	equals

    /// <summary>Hash code built from the same fields as <see cref="Equals"/>.</summary>
    /// <returns>hash code.</returns>
    public override int GetHashCode()
        => HashCode.Combine(m_landscape,
            GetImageableX(), GetImageableY(), GetImageableWidth(), GetImageableHeight());

    /// <summary>
    /// Get Width in 1/72 inch.
    /// </summary>
    /// <param name="orientationCorrected">correct for orientation.</param>
    /// <returns>width.</returns>
    public double GetWidth(bool orientationCorrected)
    {
        if (orientationCorrected && m_landscape)
        {
            return GetHeight();
        }

        return GetWidth();
    }

    /// <summary>
    /// Get Height in 1/72 inch.
    /// </summary>
    /// <param name="orientationCorrected">correct for orientation.</param>
    /// <returns>height.</returns>
    public double GetHeight(bool orientationCorrected)
    {
        if (orientationCorrected && m_landscape)
        {
            return GetWidth();
        }

        return GetHeight();
    }

    /// <summary>
    /// Get Image Y in 1/72 inch.
    /// </summary>
    /// <param name="orientationCorrected">correct for orientation.</param>
    /// <returns>imagable Y.</returns>
    public double GetImageableY(bool orientationCorrected)
    {
        if (orientationCorrected && m_landscape)
        {
            return GetImageableX();
        }

        return GetImageableY();
    }

    /// <summary>
    /// Get Image X in 1/72 inch.
    /// </summary>
    /// <param name="orientationCorrected">correct for orientation.</param>
    /// <returns>imagable X.</returns>
    public double GetImageableX(bool orientationCorrected)
    {
        if (orientationCorrected && m_landscape)
        {
            return GetImageableY();
        }

        return GetImageableX();
    }

    /// <summary>
    /// Get Image Height in 1/72 inch.
    /// </summary>
    /// <param name="orientationCorrected">correct for orientation.</param>
    /// <returns>imagable height.</returns>
    public double GetImageableHeight(bool orientationCorrected)
    {
        if (orientationCorrected && m_landscape)
        {
            return GetImageableWidth();
        }

        return GetImageableHeight();
    }

    /// <summary>
    /// Get Image Width in 1/72 inch.
    /// </summary>
    /// <param name="orientationCorrected">correct for orientation.</param>
    /// <returns>imagable width.</returns>
    public double GetImageableWidth(bool orientationCorrected)
    {
        if (orientationCorrected && m_landscape)
        {
            return GetImageableHeight();
        }

        return GetImageableWidth();
    }

    /*************************************************************************/

    /// <summary>
    /// Get Width in 1/72 inch (base <c>java.awt.print.Paper.getWidth()</c>).
    /// </summary>
    /// <returns>width.</returns>
    public double GetWidth() => m_width;

    /// <summary>
    /// Get Height in 1/72 inch (base <c>java.awt.print.Paper.getHeight()</c>).
    /// </summary>
    /// <returns>height.</returns>
    public double GetHeight() => m_height;

    /// <summary>
    /// Get Image X in 1/72 inch (base <c>java.awt.print.Paper.getImageableX()</c>).
    /// </summary>
    /// <returns>imagable X.</returns>
    public double GetImageableX() => m_imageableX;

    /// <summary>
    /// Get Image Y in 1/72 inch (base <c>java.awt.print.Paper.getImageableY()</c>).
    /// </summary>
    /// <returns>imagable Y.</returns>
    public double GetImageableY() => m_imageableY;

    /// <summary>
    /// Get Image Width in 1/72 inch (base <c>java.awt.print.Paper.getImageableWidth()</c>).
    /// </summary>
    /// <returns>imagable width.</returns>
    public double GetImageableWidth() => m_imageableWidth;

    /// <summary>
    /// Get Image Height in 1/72 inch (base <c>java.awt.print.Paper.getImageableHeight()</c>).
    /// </summary>
    /// <returns>imagable height.</returns>
    public double GetImageableHeight() => m_imageableHeight;

    /// <summary>
    /// Set Size (base <c>java.awt.print.Paper.setSize(double, double)</c>).
    /// </summary>
    /// <param name="width">the value to which to set this object's width.</param>
    /// <param name="height">the value to which to set this object's height.</param>
    public void SetSize(double width, double height)
    {
        m_width = width;
        m_height = height;
    }

    /// <summary>
    /// Set Imageable Area (base <c>java.awt.print.Paper.setImageableArea(double, double, double, double)</c>).
    /// </summary>
    /// <param name="x">x in 1/72 inch.</param>
    /// <param name="y">y in 1/72 inch.</param>
    /// <param name="width">width in 1/72 inch.</param>
    /// <param name="height">height in 1/72 inch.</param>
    public void SetImageableArea(double x, double y, double width, double height)
    {
        m_imageableX = x;
        m_imageableY = y;
        m_imageableWidth = width;
        m_imageableHeight = height;
    }

    /// <summary>
    /// Renders the dimensions like <c>MediaSize.toString(units, unitsName)</c>.
    /// </summary>
    /// <param name="mediaSize">media size.</param>
    /// <param name="units">microns per unit (<see cref="Size2DSyntax_INCH"/> or <see cref="Size2DSyntax_MM"/>).</param>
    /// <param name="unitsName">unit suffix.</param>
    /// <returns>the dimension text.</returns>
    private static string GetMediaSizeText(MediaSize mediaSize, int units, string unitsName)
    {
        var width = GetValueInUnits(mediaSize.WidthPoints, units);
        var height = GetValueInUnits(mediaSize.HeightPoints, units);
        return width.ToString(CultureInfo.InvariantCulture) + "x"
               + height.ToString(CultureInfo.InvariantCulture) + unitsName;
    }

    /// <summary>
    /// Renders the imageable area like <c>MediaPrintableArea.toString(units, unitsName)</c>.
    /// </summary>
    /// <param name="units">microns per unit (<see cref="Size2DSyntax_INCH"/> or <see cref="Size2DSyntax_MM"/>).</param>
    /// <param name="unitsName">unit suffix.</param>
    /// <returns>the printable-area text.</returns>
    private string GetMediaPrintableAreaText(int units, string unitsName)
    {
        var x = GetValueInUnits(GetImageableX(), units);
        var y = GetValueInUnits(GetImageableY(), units);
        var width = GetValueInUnits(GetImageableWidth(), units);
        var height = GetValueInUnits(GetImageableHeight(), units);
        return "(" + x.ToString(CultureInfo.InvariantCulture)
               + "," + y.ToString(CultureInfo.InvariantCulture)
               + ")->(" + (x + width).ToString(CultureInfo.InvariantCulture)
               + "," + (y + height).ToString(CultureInfo.InvariantCulture)
               + ")" + unitsName;
    }

    /// <summary>
    /// Converts 1/72-inch points to the requested unit, keeping Java's <c>float</c> rendering.
    /// </summary>
    /// <param name="points">value in 1/72 inch.</param>
    /// <param name="units">microns per unit (<see cref="Size2DSyntax_INCH"/> or <see cref="Size2DSyntax_MM"/>).</param>
    /// <returns>value in <paramref name="units"/>.</returns>
    private static float GetValueInUnits(double points, int units)
    {
        if (units == Size2DSyntax_INCH)
        {
            return (float)(points / 72.0);
        }

        if (units == Size2DSyntax_MM)
        {
            return (float)(points * 25.4 / 72.0);
        }

        throw new ArgumentException("units=" + units, nameof(units));
    }
}   //	CPaper
