using System.Drawing.Printing;
using Compiere.Print;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Print-screen painter: renders a window into the page imageable area with a header line, scaled to fit.
/// Port of <c>org.compiere.apps.PrintScreenPainter</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.print.Pageable</c>/<c>Printable</c> → the .NET printing model: <see cref="PrintDocument"/> plus a
/// <see cref="PrintDocument.PrintPage"/> handler, which is the documented mapping for
/// <c>java.awt.print.PrinterJob</c>/<c>PrintGraphics</c>. The Java <c>PrintUtil.print(Pageable, …)</c> helper is not
/// ported (it is listed as omitted in the ported <see cref="PrintUtil"/>), so <see cref="PrintScreen"/> builds and runs
/// the <see cref="PrintDocument"/> itself: document name <c>Adempiere_PrintScreen</c>, one copy and no dialog, exactly as
/// the Java call asked for.</item>
/// <item><c>java.awt.print.PageFormat</c> → the ported <see cref="CPaper"/>. The ported <see cref="CPaper"/> has no
/// <c>getPageFormat()</c> (the Java <c>PageFormat</c> bridge is omitted there), but it carries exactly the geometry the
/// Java <c>PageFormat</c> exposed (<c>getImageableX/Y/Width/Height</c> and the orientation), so it is the page-format value
/// of the port.</item>
/// <item><c>java.awt.Graphics2D</c> → <see cref="Graphics"/> from <see cref="PrintPageEventArgs"/>. The .NET print graphics
/// works in 1/100 inch; the Java arithmetic is in 1/72 inch, so <see cref="Print"/> first scales the transform by
/// <c>100/72</c> and from then on one unit is one point, exactly like Java.</item>
/// <item><c>Window</c> → <see cref="Form"/>; <c>m_element.printAll(g2)</c> → the window is rendered into a
/// <see cref="Bitmap"/> with <see cref="Control.DrawToBitmap"/> and drawn at the component's own pixel size (the Java
/// <c>printAll</c> painted the window's component tree at the same size).</item>
/// <item><c>Printable.NO_SUCH_PAGE</c>/<c>Printable.PAGE_EXISTS</c> keep the Java values (<c>1</c>/<c>0</c>) as
/// <see cref="NO_SUCH_PAGE"/>/<see cref="PAGE_EXISTS"/>.</item>
/// <item><c>FontMetrics.getHeight()</c> → <see cref="Font.GetHeight(Graphics)"/> of the printer's default dialog font
/// (12 point), which is the same leading + ascent + descent the Java call returned.</item>
/// </list>
/// </remarks>
public class PrintScreenPainter
{
    /// <summary>Returned when the requested page does not exist (Java <c>Printable.NO_SUCH_PAGE</c>).</summary>
    public const int NO_SUCH_PAGE = 1;

    /// <summary>Returned when the page was painted (Java <c>Printable.PAGE_EXISTS</c>).</summary>
    public const int PAGE_EXISTS = 0;

    /// <summary>Conversion factor from 1/100 inch (the .NET print unit) to 1/72 inch (the Java print unit).</summary>
    private const float HundredthToPoint = 100F / 72F;

    /// <summary>Element to print (Java <c>m_element</c>).</summary>
    private readonly Form? m_element;

    /// <summary>Creates a print-screen painter (Java <c>PrintScreenPainter(Window)</c>).</summary>
    /// <param name="element">window to print.</param>
    public PrintScreenPainter(Form? element)
    {
        m_element = element;
    }

    /// <summary>Gets the number of pages (Java <c>getNumberOfPages()</c>).</summary>
    /// <returns>always 1.</returns>
    public int GetNumberOfPages() => 1;

    /// <summary>Gets the printable (Java <c>getPrintable(int)</c>).</summary>
    /// <param name="pageIndex">page index.</param>
    /// <returns>this painter.</returns>
    public PrintScreenPainter GetPrintable(int pageIndex)
    {
        _ = pageIndex;
        return this;
    }

    /// <summary>
    /// Gets the page format: a portrait <see cref="CPaper"/> (Java <c>getPageFormat(int)</c>, which built
    /// <c>new CPaper(false).getPageFormat()</c>).
    /// </summary>
    /// <param name="pageIndex">page index.</param>
    /// <returns>the page format.</returns>
    public CPaper GetPageFormat(int pageIndex)
    {
        _ = pageIndex;
        var paper = new CPaper(false);
        return paper;
    }

    /// <summary>
    /// Prints one page: the header line, then the window image scaled evenly to the remaining imageable area and never
    /// inflated (Java <c>print(Graphics, PageFormat, int)</c>).
    /// </summary>
    /// <param name="graphics">the print graphics (1/100 inch).</param>
    /// <param name="pageFormat">the page format.</param>
    /// <param name="pageIndex">the page index.</param>
    /// <returns><see cref="NO_SUCH_PAGE"/> or <see cref="PAGE_EXISTS"/>.</returns>
    public int Print(Graphics graphics, CPaper pageFormat, int pageIndex)
    {
        if (pageIndex > 0)
        {
            return NO_SUCH_PAGE;
        }

        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(pageFormat);

        var state = graphics.Save();
        try
        {
            //	From here on one unit is 1/72 inch, as in Java.
            graphics.ScaleTransform(HundredthToPoint, HundredthToPoint);

            //	Start position - top of page.
            graphics.TranslateTransform((float)pageFormat.GetImageableX(), (float)pageFormat.GetImageableY());

            //	Print Header.
            var header = Msg.GetMsg(Env.GetCtx(), "PrintScreen") + " - "
                         + DisplayType.GetDateFormat(DisplayType.DateTime).Format(DateTime.Now);
            var font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
            var y = (int)font.GetHeight(graphics); //	leading + ascent + descent
            using (var brush = new SolidBrush(Color.Black))
            {
                graphics.DrawString(header, font, brush, 0, y);
            }

            //	Leave one row free.
            graphics.TranslateTransform(0, 2 * y);

            if (m_element is null || m_element.Width <= 0 || m_element.Height <= 0)
            {
                return PAGE_EXISTS;
            }

            var xRatio = pageFormat.GetImageableWidth() / m_element.Width;
            var yRatio = (pageFormat.GetImageableHeight() - (2 * y)) / m_element.Height;
            //	Scale evenly, but don't inflate.
            var ratio = Math.Min(Math.Min(xRatio, yRatio), 1.0);
            graphics.ScaleTransform((float)ratio, (float)ratio);

            //	Print Element.
            using var bitmap = new Bitmap(m_element.Width, m_element.Height);
            m_element.DrawToBitmap(bitmap, new Rectangle(0, 0, m_element.Width, m_element.Height));
            graphics.DrawImage(bitmap, 0, 0, bitmap.Width, bitmap.Height);
        }
        finally
        {
            graphics.Restore(state);
        }

        return PAGE_EXISTS;
    }

    /// <summary>
    /// Builds a <see cref="CPaper"/> from the page geometry of a <see cref="PrintPageEventArgs"/> (the substitute for the
    /// <c>PageFormat</c> the Java <c>PrinterJob</c> handed to <c>print</c>).
    /// </summary>
    /// <param name="e">the print-page event.</param>
    /// <returns>the page format in 1/72 inch.</returns>
    private static CPaper CreatePageFormat(PrintPageEventArgs e)
    {
        var paper = new CPaper(false);
        paper.SetSize(e.PageBounds.Width * HundredthToPoint, e.PageBounds.Height * HundredthToPoint);
        paper.SetImageableArea(
            e.MarginBounds.X * HundredthToPoint,
            e.MarginBounds.Y * HundredthToPoint,
            e.MarginBounds.Width * HundredthToPoint,
            e.MarginBounds.Height * HundredthToPoint);
        return paper;
    }

    /// <summary>
    /// Static print start: prints the window on the default printer (Java <c>printScreen(Window)</c>).
    /// </summary>
    /// <param name="element">the window.</param>
    public static void PrintScreen(Form? element)
    {
        if (element is null)
        {
            return;
        }

        var painter = new PrintScreenPainter(element);
        using var document = new PrintDocument();
        //	Java: PrintUtil.print(..., "PrintScreen", 1, false) — job name "Adempiere_" + jobName, one copy, no dialog.
        document.DocumentName = "Adempiere_PrintScreen";
        document.PrinterSettings.Copies = 1;
        document.PrintPage += (_, e) =>
        {
            if (e.Graphics is null)
            {
                e.HasMorePages = false;
                return;
            }

            var pageFormat = CreatePageFormat(e);
            var result = painter.Print(e.Graphics, pageFormat, 0);
            e.HasMorePages = result == PAGE_EXISTS;
        };
        document.Print();
    }
}
