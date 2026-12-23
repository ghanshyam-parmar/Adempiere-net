using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// Barcode print element: prints the barcode of a print-format item's value, scaled to fit the field.
/// Port of <c>org.compiere.print.layout.BarcodeElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>; <c>java.awt.geom.Point2D</c> →
/// <see cref="PointSpec"/>; <c>java.awt.Color</c> → <see cref="Rgb"/>; <c>java.awt.Font</c> →
/// <see cref="FontSpec"/>; <c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object.</item>
/// <item><b>No barcode library.</b> Java imports <c>net.sourceforge.barbecue.Barcode</c>/<c>BarcodeFactory</c>/
/// <c>UCCEAN128Barcode</c> and the checked <c>net.sourceforge.barbecue.output.OutputException</c>; none of them
/// exists in this port and no replacement library is introduced. <c>Barcode</c> →
/// <see cref="BarcodeSymbol"/>, a data-driven placeholder that keeps exactly the members the Java code calls
/// (<c>getWidth()</c>, <c>getHeight()</c>, <c>getData()</c>, <c>setDrawingText(boolean)</c>, <c>setFont(Font)</c>,
/// <c>setBarHeight(int)</c>, <c>draw(Graphics2D, int, int)</c>). Every <c>BarcodeFactory.createXxx(code)</c> call maps
/// to the same placeholder constructor with the Java type's symbology family (Codabar, Code 3 of 9, Code 128/UCC-EAN,
/// EAN-13, PDF417) — the if/else chain is kept line for line so the accepted type list and the
/// <c>log.warning("Invalid Type")</c> branch are Java's.</item>
/// <item>The placeholder <b>geometry model</b> (the layout arithmetic that consumes it is unchanged Java arithmetic):
/// module width 2 px; quiet zone 10 modules on each side; an alternating start/stop guard per symbology; modules per
/// data character 12 (Codabar), 16 (Code 39), 11 (Code 128/UCC-EAN), 7 (EAN-13) and 17 (PDF417, whose stacked row
/// layout is not modelled — only the extent the layout sees); one bar/space bit per module taken from the character's
/// 8-bit code, cycled; nominal bar height 50 px, overridden by <c>MPrintFormatItem.MaxHeight</c> exactly where Java
/// calls <c>setBarHeight</c>; when drawing text is enabled the text metrics from <see cref="PrintTextMetrics"/> add the
/// text height, as barbecue's raster includes the text row. The resulting <c>getWidth()</c>/<c>getHeight()</c> feed
/// Java's scale-factor and alignment arithmetic unchanged.</item>
/// <item><c>getBarcode()</c> is omitted: its Java return type is barbecue's <c>Barcode</c> and the only callers of the
/// members it exposed are served here (<see cref="Draw(PrintSurface, int, int)"/> for Java
/// <c>barcode.draw(g2D, x, y)</c>, <see cref="GetScaleFactor"/>, <see cref="IsAllowOverflow"/>). <c>toString()</c>
/// keeps appending <c>m_barcode.getData()</c>.</item>
/// <item>The <c>BufferedImage</c> + <c>AffineTransform</c> path of <c>paint</c> (and of <c>TableElement</c>) is folded
/// into <see cref="BarcodeSymbol.Draw"/>: the placeholder emits the same module rectangles already mapped by
/// <c>translate(x, y)</c> + <c>scale(scaleFactor, scaleFactor)</c>. The Java <c>catch (OutputException)</c> has no
/// counterpart — the placeholder cannot throw, and C# has no checked exceptions.</item>
/// <item>The <c>BARCODETYPE_*</c> constants are not emitted by the port's generator (they live in the generated
/// <c>X_AD_PrintFormatItem</c> reference list 377 in Java); they are declared here with the Java values, the same way
/// <see cref="LayoutEngine"/> declares <c>BARCODETYPE_QuickResponseCode</c>.</item>
/// </list>
/// </remarks>
public class BarcodeElement : PrintElement
{
    /// <summary>Codabar 2 of 7 linear (Java <c>BARCODETYPE_Codabar2Of7Linear</c>).</summary>
    private const string BARCODETYPE_Codabar2Of7Linear = "2o9";

    /// <summary>Code 39 3 of 9 linear w/o checksum (Java <c>BARCODETYPE_Code393Of9LinearWOChecksum</c>).</summary>
    private const string BARCODETYPE_Code393Of9LinearWOChecksum = "3o9";

    /// <summary>Codeabar linear (Java <c>BARCODETYPE_CodeabarLinear</c>).</summary>
    private const string BARCODETYPE_CodeabarLinear = "COD";

    /// <summary>Code 128 dynamically switching (Java <c>BARCODETYPE_Code128DynamicallySwitching</c>).</summary>
    private const string BARCODETYPE_Code128DynamicallySwitching = "C28";

    /// <summary>Code 128 A character set (Java <c>BARCODETYPE_Code128ACharacterSet</c>).</summary>
    private const string BARCODETYPE_Code128ACharacterSet = "28A";

    /// <summary>Code 128 B character set (Java <c>BARCODETYPE_Code128BCharacterSet</c>).</summary>
    private const string BARCODETYPE_Code128BCharacterSet = "28B";

    /// <summary>Code 128 C character set (Java <c>BARCODETYPE_Code128CCharacterSet</c>).</summary>
    private const string BARCODETYPE_Code128CCharacterSet = "28C";

    /// <summary>Code 39 linear with checksum (Java <c>BARCODETYPE_Code39LinearWithChecksum</c>).</summary>
    private const string BARCODETYPE_Code39LinearWithChecksum = "C39";

    /// <summary>EAN 128 (Java <c>BARCODETYPE_EAN128</c>).</summary>
    private const string BARCODETYPE_EAN128 = "E28";

    /// <summary>Global Trade Item No GTIN UCC/EAN 128 (Java
    /// <c>BARCODETYPE_GlobalTradeItemNoGTINUCCEAN128</c>).</summary>
    private const string BARCODETYPE_GlobalTradeItemNoGTINUCCEAN128 = "GTN";

    /// <summary>Codabar Monarch linear (Java <c>BARCODETYPE_CodabarMonarchLinear</c>).</summary>
    private const string BARCODETYPE_CodabarMonarchLinear = "MON";

    /// <summary>Codabar NW-7 linear (Java <c>BARCODETYPE_CodabarNW_7Linear</c>).</summary>
    private const string BARCODETYPE_CodabarNW_7Linear = "NW7";

    /// <summary>PDF417 two dimensional (Java <c>BARCODETYPE_PDF417TwoDimensional</c>).</summary>
    private const string BARCODETYPE_PDF417TwoDimensional = "417";

    /// <summary>SCC-14 shipping code UCC/EAN 128 (Java <c>BARCODETYPE_SCC_14ShippingCodeUCCEAN128</c>).</summary>
    private const string BARCODETYPE_SCC_14ShippingCodeUCCEAN128 = "C14";

    /// <summary>Shipment ID number UCC/EAN 128 (Java <c>BARCODETYPE_ShipmentIDNumberUCCEAN128</c>).</summary>
    private const string BARCODETYPE_ShipmentIDNumberUCCEAN128 = "SID";

    /// <summary>UCC 128 (Java <c>BARCODETYPE_UCC128</c>).</summary>
    private const string BARCODETYPE_UCC128 = "U28";

    /// <summary>Code 39 USD3 with checksum (Java <c>BARCODETYPE_Code39USD3WithChecksum</c>).</summary>
    private const string BARCODETYPE_Code39USD3WithChecksum = "US3";

    /// <summary>Codabar USD-4 linear (Java <c>BARCODETYPE_CodabarUSD_4Linear</c>).</summary>
    private const string BARCODETYPE_CodabarUSD_4Linear = "US4";

    /// <summary>US Postal Service UCC/EAN 128 (Java <c>BARCODETYPE_USPostalServiceUCCEAN128</c>).</summary>
    private const string BARCODETYPE_USPostalServiceUCCEAN128 = "USP";

    /// <summary>SSCC-18 number UCC/EAN 128 (Java <c>BARCODETYPE_SSCC_18NumberUCCEAN128</c>).</summary>
    private const string BARCODETYPE_SSCC_18NumberUCCEAN128 = "C18";

    /// <summary>Code 39 USD3 w/o checksum (Java <c>BARCODETYPE_Code39USD3WOChecksum</c>).</summary>
    private const string BARCODETYPE_Code39USD3WOChecksum = "us3";

    /// <summary>Code 39 3 of 9 linear with checksum (Java <c>BARCODETYPE_Code393Of9LinearWithChecksum</c>).</summary>
    private const string BARCODETYPE_Code393Of9LinearWithChecksum = "3O9";

    /// <summary>Code 39 linear w/o checksum (Java <c>BARCODETYPE_Code39LinearWOChecksum</c>).</summary>
    private const string BARCODETYPE_Code39LinearWOChecksum = "c39";

    /// <summary>EAN 13 (Java <c>BARCODETYPE_EAN13</c>).</summary>
    private const string BARCODETYPE_EAN13 = "E13";

    /// <summary>Nominal module width of the placeholder symbol in pixels (the rasterisation step barbecue does).</summary>
    private const int MODULE_WIDTH = 2;

    /// <summary>White space in modules on each side of the symbol (the symbologies' quiet zone).</summary>
    private const int QUIET_ZONE_MODULES = 10;

    /// <summary>Nominal bar height in pixels when the item does not set a maximum height.</summary>
    private const int DEFAULT_BAR_HEIGHT = 50;

    /// <summary>Valid (Java <c>m_valid</c>).</summary>
    private bool m_valid = true;

    /// <summary>Barcode (Java <c>m_barcode</c>; barbecue's <c>Barcode</c> → <see cref="BarcodeSymbol"/>).</summary>
    private BarcodeSymbol? m_barcode;

    /// <summary>Allow this field to overflow over next fields (Java <c>m_allowOverflow</c>; teo_sarca, [ 1673590 ]).</summary>
    private bool m_allowOverflow = true;

    /// <summary>Scale factor (Java <c>m_scaleFactor</c>).</summary>
    private float m_scaleFactor = 1;

    /// <summary>
    /// Barcode element constructor.
    /// </summary>
    /// <param name="code">barcode data string.</param>
    /// <param name="item">format item.</param>
    public BarcodeElement(string? code, MPrintFormatItem? item)
    {
        if (code is null || code.Length == 0
            || item is null
            || item.BarcodeType is null || item.BarcodeType.Length == 0)
        {
            m_valid = false;
        }

        CreateBarcode(code, item);
        if (m_barcode is null)
        {
            m_valid = false;
        }

        //	Java dereferences the item here (after createBarcode has already dereferenced it), so '!' keeps that
        //	exact NullPointerException contract.
        m_allowOverflow = "Y".Equals(item!.IsHeightOneLine); // teo_sarca, [ 1673590 ]
    }   //	BarcodeElement

    /// <summary>
    /// Creates the barcode placeholder from the data and the print-format item.
    /// </summary>
    /// <param name="code">barcode data string.</param>
    /// <param name="item">print-format item.</param>
    private void CreateBarcode(string? code, MPrintFormatItem? item)
    {
        //	Java reads the type before its try block and dereferences the item (NullPointerException for null).
        var formatItem = item!;
        var type = formatItem.BarcodeType;
        try
        {
            //	Java calls type.equals(...); a null type throws NullPointerException inside the try and is swallowed by
            //	the catch below, so '!' keeps that contract.
            var t = type!;
            if (t.Equals(BARCODETYPE_Codabar2Of7Linear))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Codabar);
            }
            else if (t.Equals(BARCODETYPE_CodabarMonarchLinear))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Codabar);
            }
            else if (t.Equals(BARCODETYPE_CodabarNW_7Linear))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Codabar);
            }
            else if (t.Equals(BARCODETYPE_CodabarUSD_4Linear))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Codabar);
            }
            else if (t.Equals(BARCODETYPE_Code128ACharacterSet))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_Code128BCharacterSet))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_Code128CCharacterSet))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_Code128DynamicallySwitching))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_Code393Of9LinearWithChecksum))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code39);
            }
            else if (t.Equals(BARCODETYPE_Code393Of9LinearWOChecksum))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code39);
            }
            else if (t.Equals(BARCODETYPE_Code39LinearWithChecksum))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code39);
            }
            else if (t.Equals(BARCODETYPE_Code39LinearWOChecksum))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code39);
            }
            else if (t.Equals(BARCODETYPE_Code39USD3WithChecksum))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code39);
            }
            else if (t.Equals(BARCODETYPE_Code39USD3WOChecksum))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code39);
            }
            else if (t.Equals(BARCODETYPE_CodeabarLinear))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Codabar);
            }
            //	http://www.idautomation.com/code128faq.html
            else if (t.Equals(BARCODETYPE_EAN128))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_GlobalTradeItemNoGTINUCCEAN128))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_PDF417TwoDimensional))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Pdf417);
            }
            else if (t.Equals(BARCODETYPE_SCC_14ShippingCodeUCCEAN128))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_ShipmentIDNumberUCCEAN128))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_SSCC_18NumberUCCEAN128))
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_UCC128))
            {
                //	Java passes UCCEAN128Barcode.EAN128_AI as the application identifier; the placeholder does not model
                //	the AI prefix, so only the data is carried.
                m_barcode = new BarcodeSymbol(code, Symbology.Code128);
            }
            else if (t.Equals(BARCODETYPE_EAN13)) //	@Trifon
            {
                m_barcode = new BarcodeSymbol(code, Symbology.Ean13); //	@Trifon
            }
            //	http://www.usps.com/cpim/ftp/pubs/pub97/97apxs_006.html#_Toc481397331
            else if (t.Equals(BARCODETYPE_USPostalServiceUCCEAN128))
            {
                var barcode = new BarcodeSymbol(code, Symbology.Code128);
                barcode.SetDrawingText(false);
                m_barcode = barcode;
            }
            else
            {
                log.Warning("Invalid Type" + t);
            }
        }
        catch (Exception e)
        {
            log.Warning(code + " - " + e);
            m_valid = false;
        }

        if (m_valid && m_barcode is not null)
        {
            if ("Y".Equals(formatItem.IsPrintBarcodeText))
            {
                m_barcode.SetDrawingText(true);
            }
            else
            {
                m_barcode.SetDrawingText(false);
            }

            //
            if (formatItem.AD_PrintFont_ID != 0)
            {
                //	Java checks the loaded MPrintFont for null; the port's MPrintFont.Get is non-nullable, so the check
                //	is folded away (it only guarded against a failed lookup).
                m_barcode.SetFont(MPrintFont.Get(formatItem.AD_PrintFont_ID).GetFont());
            }

            if (formatItem.MaxHeight > 0)
            {
                m_barcode.SetBarHeight(formatItem.MaxHeight);
            }
        }
    }   //	createBarcode

    /// <summary>
    /// Whether the barcode is valid.
    /// </summary>
    /// <returns><see langword="true"/> when valid.</returns>
    public bool IsValid()
    {
        return m_valid;
    }   //	isValid

    /// <summary>
    /// Lays out and calculates the size, setting <see cref="PrintElement.p_width"/> and
    /// <see cref="PrintElement.p_height"/>.
    /// </summary>
    /// <returns><see langword="true"/> when calculated.</returns>
    protected override bool CalculateSize()
    {
        p_width = 0;
        p_height = 0;
        if (m_barcode is null)
        {
            return true;
        }

        p_width = m_barcode.GetWidth();
        p_height = m_barcode.GetHeight();

        if (p_width * p_height == 0)
        {
            return true; //	don't bother scaling and prevent div by 0
        }

        m_scaleFactor = 1f;
        if (p_maxWidth != 0 && p_width > p_maxWidth)
        {
            m_scaleFactor = p_maxWidth / p_width;
        }

        if (p_maxHeight != 0 && p_height > p_maxHeight && p_maxHeight / p_height < m_scaleFactor)
        {
            m_scaleFactor = p_maxHeight / p_height;
        }

        p_width = (float)m_scaleFactor * p_width;
        p_height = (float)m_scaleFactor * p_height;

        return true;
    }   //	calculateSize

    /// <summary>
    /// Gets the scale factor, calculating the size first when required (Java <c>getScaleFactor</c>).
    /// </summary>
    /// <returns>the scale factor.</returns>
    public float GetScaleFactor()
    {
        if (!p_sizeCalculated)
        {
            p_sizeCalculated = CalculateSize();
        }

        return m_scaleFactor;
    }

    /// <summary>
    /// Whether this element may overflow over the next fields (Java <c>isAllowOverflow</c>; teo_sarca, [ 1673590 ]).
    /// </summary>
    /// <returns>whether this element may overflow over the next fields.</returns>
    public bool IsAllowOverflow()
    {
        return m_allowOverflow;
    }

    /// <summary>
    /// Draws the barcode symbol at an absolute position (used by <see cref="TableElement"/> for barcodes in table cells).
    /// </summary>
    /// <param name="g2D">the graphics surface.</param>
    /// <param name="x">the absolute x.</param>
    /// <param name="y">the absolute y.</param>
    /// <remarks>
    /// Java's <c>TableElement</c> calls <c>getScaleFactor()</c> and then either <c>barcode.draw(g2D, x, y)</c> for a
    /// scale of 1 or draws the symbol through a raster buffer with a translate+scale transform. The port has no raster
    /// buffer, so both paths are folded into this call, which paints the placeholder at the element's scale factor
    /// (identical geometry: the scaled buffer maps every module rectangle by the same transform).
    /// </remarks>
    public void Draw(PrintSurface g2D, int x, int y)
    {
        if (m_barcode is null)
        {
            return;
        }

        m_barcode.Draw(g2D, x, y, GetScaleFactor());
    }

    /// <summary>
    /// Paints the element.
    /// </summary>
    /// <param name="g2D">graphics surface.</param>
    /// <param name="pageNo">page number.</param>
    /// <param name="pageStart">page start.</param>
    /// <param name="ctx">context.</param>
    /// <param name="isView">view.</param>
    public override void Paint(PrintSurface g2D, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView)
    {
        if (!m_valid || m_barcode is null)
        {
            return;
        }

        //	Position.
        var location = GetAbsoluteLocation(pageStart);
        var x = (int)location.X;
        if (MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight == p_FieldAlignmentType)
        {
            //	Java's int += float compound assignment truncates the float sum to int.
            x += (int)(p_maxWidth - p_width);
        }
        else if (MPrintFormatItem.FIELDALIGNMENTTYPE_Center == p_FieldAlignmentType)
        {
            x += (int)((p_maxWidth - p_width) / 2);
        }

        var y = (int)location.Y;

        //	Java renders the symbol into a BufferedImage of its natural size and maps that image to device space with
        //	AffineTransform.translate(x, y) + scale(m_scaleFactor, m_scaleFactor); the placeholder emits the same
        //	transformed module geometry directly.
        m_barcode.Draw(g2D, x, y, m_scaleFactor);
    }   //	paint

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        if (m_barcode is null)
        {
            return base.ToString();
        }

        return base.ToString() + " " + m_barcode.GetData();
    }   //	toString

    /// <summary>
    /// The symbology family of a Java barbecue factory, used only for the placeholder's module density.
    /// </summary>
    private enum Symbology
    {
        /// <summary>Codabar family (2 of 7, Monarch, NW-7, USD-4, Codabar).</summary>
        Codabar,

        /// <summary>Code 3 of 9 family (3O9/3o9, C39/c39, US3/us3).</summary>
        Code39,

        /// <summary>Code 128 family, including the UCC/EAN-128 (GS1-128) application-identifier symbols.</summary>
        Code128,

        /// <summary>EAN-13.</summary>
        Ean13,

        /// <summary>PDF417 two dimensional.</summary>
        Pdf417,
    }

    /// <summary>
    /// Data-driven placeholder for <c>net.sourceforge.barbecue.Barcode</c>: the data, the drawing state and a module
    /// strip whose width/height feed Java's layout arithmetic unchanged.
    /// </summary>
    private sealed class BarcodeSymbol
    {
        /// <summary>The bar/space strip (true = bar), quiet zones and guards included.</summary>
        private readonly bool[] m_modules;

        /// <summary>The symbology family (module density).</summary>
        private readonly Symbology m_symbology;

        /// <summary>The barcode data (Java <c>Barcode.getData</c>).</summary>
        private readonly string m_data;

        /// <summary>Whether the data text is drawn under the bars (Java <c>setDrawingText</c>).</summary>
        private bool m_drawingText;

        /// <summary>The text font (Java <c>setFont</c>).</summary>
        private FontSpec m_font = FontSpec.Default;

        /// <summary>The bar height in pixels (Java <c>setBarHeight</c>).</summary>
        private int m_barHeight = DEFAULT_BAR_HEIGHT;

        /// <summary>
        /// Creates the placeholder symbol.
        /// </summary>
        /// <param name="code">the barcode data.</param>
        /// <param name="symbology">the symbology family.</param>
        public BarcodeSymbol(string? code, Symbology symbology)
        {
            m_data = code ?? string.Empty;
            m_symbology = symbology;
            m_modules = BuildModules();
        }

        /// <summary>
        /// Gets the barcode data.
        /// </summary>
        /// <returns>the barcode data.</returns>
        public string GetData() => m_data;

        /// <summary>
        /// Gets the symbol width in pixels (Java <c>Barcode.getWidth</c>).
        /// </summary>
        /// <returns>the width.</returns>
        public int GetWidth() => m_modules.Length * MODULE_WIDTH;

        /// <summary>
        /// Gets the symbol height in pixels (Java <c>Barcode.getHeight</c>), text row included when drawing text.
        /// </summary>
        /// <returns>the height.</returns>
        public int GetHeight() => m_barHeight + GetDrawingTextHeight();

        /// <summary>
        /// Sets whether the data text is drawn under the bars (Java <c>Barcode.setDrawingText</c>).
        /// </summary>
        /// <param name="drawingText">whether the data text is drawn.</param>
        public void SetDrawingText(bool drawingText) => m_drawingText = drawingText;

        /// <summary>
        /// Sets the text font (Java <c>Barcode.setFont</c>).
        /// </summary>
        /// <param name="font">the font.</param>
        public void SetFont(FontSpec font) => m_font = font;

        /// <summary>
        /// Sets the bar height in pixels (Java <c>Barcode.setBarHeight</c>).
        /// </summary>
        /// <param name="barHeight">the bar height.</param>
        public void SetBarHeight(int barHeight) => m_barHeight = barHeight;

        /// <summary>
        /// Draws the symbol at an absolute position with a uniform scale factor.
        /// </summary>
        /// <param name="g2D">the graphics surface.</param>
        /// <param name="x">the absolute x.</param>
        /// <param name="y">the absolute y.</param>
        /// <param name="scale">the uniform scale factor (Java's <c>AffineTransform.scale</c>).</param>
        public void Draw(PrintSurface g2D, int x, int y, float scale)
        {
            g2D.SetColor(Rgb.Black);
            var barHeight = m_barHeight * scale;
            var i = 0;
            while (i < m_modules.Length)
            {
                if (!m_modules[i])
                {
                    i++;
                    continue;
                }

                var start = i;
                while (i < m_modules.Length && m_modules[i])
                {
                    i++;
                }

                //	Adjacent bars are emitted as one rectangle: the transform maps every module edge the same way.
                var left = (int)(x + (start * MODULE_WIDTH * scale));
                var right = (int)(x + (i * MODULE_WIDTH * scale));
                var height = (int)barHeight;
                if (right > left && height > 0)
                {
                    g2D.FillRect(left, y, right - left, height);
                }
            }

            if (m_drawingText && m_data.Length > 0)
            {
                var metrics = PrintTextMetrics.Measure(m_data, m_font);
                g2D.SetFont(m_font);
                var textX = x + ((GetWidth() * scale) - (metrics.Advance * scale)) / 2f;
                var textY = y + barHeight + (metrics.Ascent * scale);
                g2D.DrawString(m_data, textX, textY);
            }
        }

        /// <summary>
        /// Gets the height the drawn data text adds to the symbol (0 when no text is drawn).
        /// </summary>
        /// <returns>the text row height in pixels.</returns>
        private int GetDrawingTextHeight()
        {
            if (!m_drawingText || m_data.Length == 0)
            {
                return 0;
            }

            var metrics = PrintTextMetrics.Measure(m_data, m_font);
            return (int)(metrics.Ascent + metrics.Descent + metrics.Leading);
        }

        /// <summary>
        /// Builds the bar/space module strip: quiet zone, start guard, one module per bit of each character's code,
        /// stop guard, quiet zone.
        /// </summary>
        /// <returns>the module strip.</returns>
        private bool[] BuildModules()
        {
            var (perCharacter, startStop) = GetDensity(m_symbology);
            var modules = new List<bool>(QUIET_ZONE_MODULES * 2 + (startStop * 2) + (perCharacter * m_data.Length));
            for (var i = 0; i < QUIET_ZONE_MODULES; i++)
            {
                modules.Add(false);
            }

            AddGuard(modules, startStop);
            foreach (var c in m_data)
            {
                for (var i = 0; i < perCharacter; i++)
                {
                    //	One module per bit of the character's 8-bit code, cycled over the character's modules.
                    modules.Add(((c >> (i % 8)) & 1) == 1);
                }
            }

            AddGuard(modules, startStop);
            for (var i = 0; i < QUIET_ZONE_MODULES; i++)
            {
                modules.Add(false);
            }

            return modules.ToArray();
        }

        /// <summary>
        /// Adds an alternating start/stop guard, the shape every linear symbology begins and ends with.
        /// </summary>
        /// <param name="modules">the module strip to append to.</param>
        /// <param name="length">the guard length in modules.</param>
        private static void AddGuard(List<bool> modules, int length)
        {
            for (var i = 0; i < length; i++)
            {
                modules.Add(i % 2 == 0);
            }
        }

        /// <summary>
        /// Gets the placeholder module density of a symbology family.
        /// </summary>
        /// <param name="symbology">the symbology family.</param>
        /// <returns>the modules per data character and the modules of one start/stop guard.</returns>
        private static (int PerCharacter, int StartStop) GetDensity(Symbology symbology) => symbology switch
        {
            Symbology.Codabar => (12, 12),
            Symbology.Code39 => (16, 16),
            Symbology.Code128 => (11, 11),
            Symbology.Ean13 => (7, 3),
            Symbology.Pdf417 => (17, 17),
            _ => (12, 12),
        };
    }
}
