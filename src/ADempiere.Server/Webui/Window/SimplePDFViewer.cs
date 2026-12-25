using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.SimplePDFViewer</c> (59 J, partial): the PDF viewer window.</summary>
public class SimplePDFViewer : Component.Window
{
    /// <summary>The PDF input (Java InputStream -> Stream).</summary>
    public Stream? pdfInput { get; }

    /// <summary>Java ctor: title + pdf input.</summary>
    public SimplePDFViewer(string? title, Stream? pdfInput)
    {
        Title = title;
        this.pdfInput = pdfInput;
        Shadow = false;
    }
}
