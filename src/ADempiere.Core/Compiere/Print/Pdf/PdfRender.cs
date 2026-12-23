using Compiere.Model;
using Compiere.Print.Layout;

namespace Compiere.Print.Pdf;

/// <summary>
/// Renders a <see cref="LayoutEngine"/> (the port's <c>Pageable</c>/<c>Printable</c> substitute) into a PDF.
/// </summary>
/// <remarks>
/// <para>This replaces the Java <c>writePDF(Pageable, OutputStream)</c> helper that lived in
/// <c>org.adempiere.pdf.ITextDocument</c>/<c>Document</c>: for every page of the layout it creates a
/// <see cref="PdfPrintSurface"/> sized from the layout's <see cref="CPaper"/>, calls
/// <see cref="LayoutEngine.Print(PrintSurface,int)"/> (which is the ported <c>Printable.print(Graphics, PageFormat, int)</c>)
/// and then serialises the recorded pages with <see cref="PdfWriter"/>.</para>
/// <para>Java's page geometry comes from <c>PageFormat</c>; the port takes the same numbers from
/// <see cref="CPaper.GetWidth(bool)"/>/<see cref="CPaper.GetHeight(bool)"/> (points, 1/72 inch), which is exactly what
/// <see cref="LayoutEngine.Print"/> already uses for its content rectangle.</para>
/// </remarks>
public static class PdfRender
{
    /// <summary>Renders all pages of a layout to PDF bytes.</summary>
    /// <param name="layout">the layout.</param>
    /// <returns>the PDF bytes.</returns>
    public static byte[] ToArray(LayoutEngine layout) => PdfWriter.ToArray(RenderPages(layout));

    /// <summary>Renders all pages of a layout into a stream.</summary>
    /// <param name="layout">the layout.</param>
    /// <param name="output">target stream (not disposed).</param>
    public static void WriteTo(LayoutEngine layout, Stream output) => PdfWriter.WriteTo(output, RenderPages(layout));

    /// <summary>Records every page of the layout.</summary>
    /// <param name="layout">the layout.</param>
    /// <returns>the recorded pages.</returns>
    public static List<PdfPage> RenderPages(LayoutEngine layout)
    {
        var paper = layout.GetPaper();
        var width = (float)(paper?.GetWidth(true) ?? 595d);
        var height = (float)(paper?.GetHeight(true) ?? 842d);
        var pageCount = Math.Max(1, layout.GetNumberOfPages());
        var pages = new List<PdfPage>(pageCount);
        for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            var page = new PdfPage(width, height);
            var surface = new PdfPrintSurface(page);
            layout.Print(surface, pageIndex);
            pages.Add(page);
        }

        return pages;
    }
}
