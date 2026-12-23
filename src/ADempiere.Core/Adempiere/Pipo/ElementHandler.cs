using System.Xml;

namespace Adempiere.Pipo;

/// <summary>
/// Interface for handling import and export of table data to XML: the import callbacks receive the parsed element, the
/// export callback writes into the shared document writer.
/// Port of <c>org.adempiere.pipo.ElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>;
/// <c>org.xml.sax.SAXException</c> has no C# counterpart (no checked exceptions), so the members do not declare it.
/// </remarks>
public interface ElementHandler
{
    /// <summary>Handle the start of an XML element (import).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    void StartElement(IDictionary<string, object?> ctx, Element element);

    /// <summary>Handle the closing of an XML element (import).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    void EndElement(IDictionary<string, object?> ctx, Element element);

    /// <summary>Create the XML element (export).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    void Create(IDictionary<string, object?> ctx, XmlWriter document);
}
