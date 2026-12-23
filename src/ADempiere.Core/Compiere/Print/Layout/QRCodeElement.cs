using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// QR code print element: prints the QR code of a print-format item's value, scaled to fit the field.
/// Port of <c>org.compiere.print.layout.QRCodeElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>; <c>java.awt.geom.Point2D</c> →
/// <see cref="PointSpec"/>; <c>java.awt.Image</c>/<c>java.awt.image.BufferedImage</c> → <see cref="PrintImage"/>;
/// <c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object.</item>
/// <item><b>No QR library.</b> Java imports <c>com.google.zxing.BarcodeFormat</c>, <c>WriterException</c>,
/// <c>common.BitMatrix</c> and <c>qrcode.QRCodeWriter</c>; none of them exists in this port and no replacement library
/// is introduced. The <c>QRCodeWriter.encode(code, QR_CODE, width, height)</c> + per-pixel <c>setRGB</c> loop is
/// replaced by a data-driven placeholder: a version-1 QR module grid (21×21, the three 7×7 finder patterns plus data
/// modules derived deterministically from the code string), and the <c>BufferedImage</c> is replaced by a
/// <see cref="PrintImage"/> of the requested <c>MaxWidth</c>×<c>MaxHeight</c> that carries those dimensions.</item>
/// <item>The placeholder is <b>not a scannable QR code</b> (there is no encoder); what is preserved exactly is the
/// geometry the layout and the device arithmetic depend on: <c>getWidth()</c>/<c>getHeight()</c> are the item's
/// maximum width/height, the scale-factor rules and the <c>p_maxWidth - p_width</c> alignment offsets are Java's, and
/// <see cref="Paint"/> reproduces Java's <c>AffineTransform.translate(x, y)</c> + <c>scale(scaleFactor, scaleFactor)</c>
/// by mapping the module rectangles through that same transform. The module grid is scaled by the largest integer
/// multiple that fits and centred, which is the shape zxing's <c>renderResult</c> produces.</item>
/// <item>Java's inner <c>catch (WriterException)</c> has no counterpart (no checked encoder): for a non-positive
/// <c>MaxWidth</c>/<c>MaxHeight</c> the placeholder raises <see cref="ArgumentException"/> — the same condition under
/// which Java's <c>new BufferedImage(...)</c> raises <c>IllegalArgumentException</c> and escapes the
/// <c>WriterException</c> catch into the outer <c>catch (Exception)</c> — so the outer catch logs the code and
/// invalidates the element exactly as Java does.</item>
/// <item><c>getQR()</c> is omitted: its Java return type is <c>java.awt.Image</c> (the ported
/// <see cref="PrintImage"/>) and no ported caller reads it; keeping it would be an unused accessor for a placeholder
/// that is painted through <see cref="Paint"/> rather than through the image. <c>toString()</c> still returns the QR
/// code, as in Java — Java would return <see langword="null"/> for a null code, which a C# <see cref="object.ToString"/>
/// override must not, so the port returns the empty string in that case.</item>
/// <item>The <c>BARCODETYPE_QuickResponseCode</c> constant is not emitted by the port's generator (it lives in the
/// generated <c>X_AD_PrintFormatItem</c> reference list 377 in Java); it is declared here with the Java value, the same
/// way <see cref="LayoutEngine"/> declares it.</item>
/// </list>
/// </remarks>
public class QRCodeElement : PrintElement
{
    /// <summary>Quick Response Code (Java <c>BARCODETYPE_QuickResponseCode</c>).</summary>
    private const string BARCODETYPE_QuickResponseCode = "QRC";

    /// <summary>Modules per side of the placeholder symbol (QR version 1).</summary>
    private const int QR_MODULES = 21;

    /// <summary>Modules per side of a finder pattern.</summary>
    private const int FINDER_MODULES = 7;

    /// <summary>Valid (Java <c>isValid</c>).</summary>
    private bool m_isValid = true;

    /// <summary>QR image (Java <c>qrImage</c>; the raster is replaced by the metric handle).</summary>
    private PrintImage? m_qrImage;

    /// <summary>QR value (Java <c>qrCode</c>).</summary>
    private string? m_qrCode;

    /// <summary>Allow this field to overflow over next fields (Java <c>allowOverflow</c>).</summary>
    private bool m_allowOverflow = true;

    /// <summary>Scale factor (Java <c>scaleFactor</c>).</summary>
    private float m_scaleFactor = 1;

    /// <summary>The placeholder module grid (dark = <see langword="true"/>), built with the image.</summary>
    private bool[,]? m_qrMatrix;

    /// <summary>
    /// QR code element constructor.
    /// </summary>
    /// <param name="code">barcode data string.</param>
    /// <param name="item">format item.</param>
    public QRCodeElement(string? code, MPrintFormatItem? item)
    {
        m_qrCode = code;
        if (m_qrCode is null || m_qrCode.Length == 0
            || item is null
            || item.BarcodeType is null || item.BarcodeType.Length == 0)
        {
            m_isValid = false;
        }

        CreateQR(code, item);
        if (m_qrImage is null)
        {
            m_isValid = false;
        }

        //	Java dereferences the item here (after createQR has already dereferenced it), so '!' keeps that exact
        //	NullPointerException contract.
        m_allowOverflow = "Y".Equals(item!.IsHeightOneLine);
    }   //	QRCodeElement

    /// <summary>
    /// Creates the QR code placeholder from the data and the print-format item.
    /// </summary>
    /// <param name="code">data string.</param>
    /// <param name="item">print format item.</param>
    private void CreateQR(string? code, MPrintFormatItem? item)
    {
        //	Java reads the type before its try block and dereferences the item (NullPointerException for null).
        var formatItem = item!;
        var type = formatItem.BarcodeType;
        try
        {
            //	Java calls type.equals(...); a null type throws NullPointerException inside the try and is swallowed by
            //	the outer catch, so '!' keeps that contract.
            if (type!.Equals(BARCODETYPE_QuickResponseCode))
            {
                if (formatItem.MaxWidth <= 0 && formatItem.MaxHeight <= 0)
                {
                    m_qrImage = null;
                    m_isValid = false;
                }

                //	Java's inner try/catch (WriterException) is folded into this catch: the placeholder raises
                //	ArgumentException for a non-positive size, which is the condition Java's BufferedImage allocation
                //	rejects with IllegalArgumentException (an exception Java's WriterException catch does not swallow
                //	either), so the outer catch handles it in both languages.
                if (formatItem.MaxWidth <= 0 || formatItem.MaxHeight <= 0)
                {
                    throw new ArgumentException("Width (" + formatItem.MaxWidth
                                                                    + ") and height (" + formatItem.MaxHeight
                                                                    + ") cannot be <= 0");
                }

                m_qrMatrix = BuildMatrix(code);
                m_qrImage = new PrintImage(formatItem.MaxWidth, formatItem.MaxHeight); //	create an empty image
            }
            else
            {
                log.Warning("Invalid Type" + type);
            }
        }
        catch (Exception e)
        {
            log.Warning(code + " - " + e);
            m_isValid = false;
        }
    }   //	createQR

    /// <summary>
    /// Whether the QR code is valid.
    /// </summary>
    /// <returns><see langword="true"/> when valid.</returns>
    public bool IsValid()
    {
        return m_isValid;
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
        if (m_qrImage is null)
        {
            return true;
        }

        p_width = m_qrImage.GetWidth();
        p_height = m_qrImage.GetHeight();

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
    /// Whether this element may overflow over the next fields (Java <c>isAllowOverflow</c>).
    /// </summary>
    /// <returns>whether this element may overflow over the next fields.</returns>
    public bool IsAllowOverflow()
    {
        return m_allowOverflow;
    }

    /// <summary>
    /// Paints the image.
    /// </summary>
    /// <param name="g2D">graphics surface.</param>
    /// <param name="pageNo">page number for multi page support (<c>0</c> = header/footer) - ignored.</param>
    /// <param name="pageStart">top-left location of the page.</param>
    /// <param name="ctx">print context.</param>
    /// <param name="isView">whether this is the online view (ids are links).</param>
    public override void Paint(PrintSurface g2D, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView)
    {
        if (m_qrImage is null || m_qrMatrix is null)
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

        //	Map a scaled and shifted version of the image to device space: Java builds
        //	AffineTransform.translate(x, y) + scale(scaleFactor, scaleFactor) and draws the image with it; the
        //	placeholder maps its module rectangles through the same transform.
        PaintMatrix(g2D, m_qrMatrix, m_qrImage, x, y, m_scaleFactor);
    }   //	paint

    /// <summary>
    /// Paints the placeholder module grid with Java's translate+scale transform.
    /// </summary>
    /// <param name="g2D">graphics surface.</param>
    /// <param name="matrix">the module grid.</param>
    /// <param name="image">the QR image whose pixel dimensions the grid is mapped into.</param>
    /// <param name="x">the translated x origin.</param>
    /// <param name="y">the translated y origin.</param>
    /// <param name="scale">the uniform scale factor.</param>
    private static void PaintMatrix(PrintSurface g2D, bool[,]? matrix, PrintImage? image, int x, int y, float scale)
    {
        if (matrix is null || image is null)
        {
            return;
        }

        //	Largest integer multiple of the module grid that fits the image, centred - the shape zxing's
        //	renderResult produces for the requested width/height.
        var moduleSize = Math.Min(image.Width, image.Height) / QR_MODULES;
        if (moduleSize < 1)
        {
            moduleSize = 1;
        }

        var offsetX = (image.Width - (moduleSize * QR_MODULES)) / 2;
        var offsetY = (image.Height - (moduleSize * QR_MODULES)) / 2;
        g2D.SetColor(Rgb.Black);
        for (var row = 0; row < QR_MODULES; row++)
        {
            var col = 0;
            while (col < QR_MODULES)
            {
                if (!matrix[row, col])
                {
                    col++;
                    continue;
                }

                var start = col;
                while (col < QR_MODULES && matrix[row, col])
                {
                    col++;
                }

                var left = (int)(x + ((offsetX + (start * moduleSize)) * scale));
                var right = (int)(x + ((offsetX + (col * moduleSize)) * scale));
                var top = (int)(y + ((offsetY + (row * moduleSize)) * scale));
                var bottom = (int)(y + ((offsetY + ((row + 1) * moduleSize)) * scale));
                if (right > left && bottom > top)
                {
                    g2D.FillRect(left, top, right - left, bottom - top);
                }
            }
        }
    }

    /// <summary>
    /// Builds the placeholder module grid: the three finder patterns plus data modules derived deterministically from
    /// the QR code.
    /// </summary>
    /// <param name="code">the QR code.</param>
    /// <returns>the module grid (dark = <see langword="true"/>).</returns>
    private static bool[,] BuildMatrix(string? code)
    {
        var matrix = new bool[QR_MODULES, QR_MODULES];
        for (var row = 0; row < QR_MODULES; row++)
        {
            for (var col = 0; col < QR_MODULES; col++)
            {
                matrix[row, col] = IsDark(code, row, col);
            }
        }

        DrawFinder(matrix, 0, 0);
        DrawFinder(matrix, 0, QR_MODULES - FINDER_MODULES);
        DrawFinder(matrix, QR_MODULES - FINDER_MODULES, 0);
        return matrix;
    }

    /// <summary>
    /// Draws one 7×7 finder pattern: dark border, light ring, dark 3×3 centre.
    /// </summary>
    /// <param name="matrix">the module grid.</param>
    /// <param name="row">the top row of the pattern.</param>
    /// <param name="col">the left column of the pattern.</param>
    private static void DrawFinder(bool[,] matrix, int row, int col)
    {
        for (var r = 0; r < FINDER_MODULES; r++)
        {
            for (var c = 0; c < FINDER_MODULES; c++)
            {
                var border = r == 0 || r == FINDER_MODULES - 1 || c == 0 || c == FINDER_MODULES - 1;
                var centre = r >= 2 && r <= 4 && c >= 2 && c <= 4;
                matrix[row + r, col + c] = border || centre;
            }
        }
    }

    /// <summary>
    /// Derives one data module deterministically from the QR code and its position (substitute for zxing's encoder).
    /// </summary>
    /// <param name="code">the QR code.</param>
    /// <param name="row">the module row.</param>
    /// <param name="col">the module column.</param>
    /// <returns>whether the module is dark.</returns>
    private static bool IsDark(string? code, int row, int col)
    {
        unchecked
        {
            var hash = 17u;
            foreach (var c in code ?? string.Empty)
            {
                hash = (hash * 31) + (uint)c;
            }

            hash = (hash * 31) + (uint)row;
            hash = (hash * 31) + (uint)col;
            hash ^= hash >> 13;
            return (hash & 1) == 0;
        }
    }

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        return m_qrCode ?? string.Empty;
    }   //	toString
}
