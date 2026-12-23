using System.Xml.Linq;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Rebuilds <see cref="PrintData"/> from its XML representation.
/// Port of <c>org.compiere.print.PrintDataHandler</c>.
/// </summary>
/// <remarks>
/// Java extends <c>DefaultHandler</c> and fills the tree through the SAX callbacks; the port keeps the same stack-based
/// construction but walks an <see cref="XDocument"/> instead (the SAX parser is not available in .NET).
/// </remarks>
public class PrintDataHandler
{
    private readonly IDictionary<string, object?> m_ctx;
    private PrintData? m_pd;
    private PrintData? m_curPD;
    private readonly List<PrintData> m_stack = [];

    /// <summary>Creates a handler for a context.</summary>
    public PrintDataHandler(IDictionary<string, object?> ctx)
    {
        m_ctx = ctx;
    }

    /// <summary>The parsed print data, or <see langword="null"/>.</summary>
    public PrintData? GetPrintData() => m_pd;

    /// <summary>Parses an XML file into print data.</summary>
    public void Parse(FileInfo input)
    {
        var document = XDocument.Load(input.FullName);
        Parse(document);
    }

    /// <summary>Parses an XML stream into print data.</summary>
    public void Parse(Stream input)
    {
        var document = XDocument.Load(input);
        Parse(document);
    }

    /// <summary>Walks a parsed document and rebuilds the print-data tree.</summary>
    public void Parse(XDocument document)
    {
        var root = document.Root;
        if (root is null)
        {
            return;
        }

        StartElement(root);
        WalkChildren(root);
        EndElement(root);
    }

    private void WalkChildren(XElement parent)
    {
        foreach (var child in parent.Elements())
        {
            StartElement(child);
            if (child.HasElements)
            {
                WalkChildren(child);
            }
            else if (child.Name.LocalName == PrintDataElement.XML_TAG)
            {
                Characters(child.Value);
            }

            EndElement(child);
        }
    }

    private void StartElement(XElement element)
    {
        var qName = element.Name.LocalName;
        if (qName == PrintData.XML_TAG)
        {
            var name = (string?)element.Attribute(PrintData.XML_ATTRIBUTE_NAME);
            if (m_pd is null)
            {
                m_pd = new PrintData(m_ctx, name ?? "");
                Push(m_pd);
            }
            else
            {
                var temp = new PrintData(m_ctx, name ?? "");
                m_curPD!.AddNode(temp);
                Push(temp);
            }
        }
        else if (qName == PrintData.XML_ROW_TAG)
        {
            m_curPD!.AddRow(false, 0);
        }
    }

    private void Characters(string value)
    {
        m_curPD?.AddNode(new PrintDataElement(m_curPDEname ?? "", value, 0, null));
    }

    private void EndElement(XElement element)
    {
        var qName = element.Name.LocalName;
        if (qName == PrintData.XML_TAG)
        {
            Pop();
        }
        else if (qName == PrintDataElement.XML_TAG)
        {
            m_curPDEname = (string?)element.Attribute(PrintDataElement.XML_ATTRIBUTE_NAME);
        }
    }

    private string? m_curPDEname;

    private void Push(PrintData newPData)
    {
        // Add.
        m_stack.Add(newPData);
        m_curPD = newPData;
    }

    private void Pop()
    {
        // Remove last.
        if (m_stack.Count > 0)
        {
            m_stack.RemoveAt(m_stack.Count - 1);
        }

        // Get previous.
        if (m_stack.Count > 0)
        {
            m_curPD = m_stack[^1];
        }
    }
}
