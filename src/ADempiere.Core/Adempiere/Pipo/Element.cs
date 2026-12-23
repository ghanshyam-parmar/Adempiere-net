using System.Xml;

namespace Adempiere.Pipo;

/// <summary>
/// XML element structure passed from the parser to the element handlers: the element name, its attributes and the
/// mutable control state the import handlers set while resolving it (defer, parent, resolved id, pass number, skip).
/// Port of <c>org.adempiere.pipo.Element</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>org.xml.sax.Attributes</c> → <see cref="XmlElement"/>: the port's parser keeps the DOM, so the element
/// itself is the attribute source (<c>atts.getValue(name)</c> reads <see cref="XmlElement.GetAttribute(string)"/>; the
/// import helpers in <see cref="AbstractElementHandler"/> normalize the missing/empty attribute cases exactly like
/// Java). Java's field can hold <see langword="null"/> in theory; every construction in this port supplies the DOM
/// element, so the property is non-nullable.</item>
/// <item>Java's public mutable fields are exposed as C# properties with the same state and the Java names in
/// PascalCase (<c>defer</c>→<see cref="Defer"/>, <c>parent</c>→<see cref="Parent"/>, <c>recordId</c>→
/// <see cref="RecordId"/>, <c>unresolved</c>→<see cref="Unresolved"/>, <c>pass</c>→<see cref="Pass"/>,
/// <c>skip</c>→<see cref="Skip"/>, <c>deferEnd</c>→<see cref="DeferEnd"/>). The handler callbacks mutate them, which
/// is why they are not get-only.</item>
/// <item><c>getElementValue()</c> keeps the Java spelling of the rule: an empty namespace makes the qualified name the
/// element value, otherwise the namespace plus the local name.</item>
/// </list>
/// </remarks>
public class Element
{
    /// <summary>Creates an element wrapper.</summary>
    /// <param name="uri">Namespace.</param>
    /// <param name="localName">Simple name.</param>
    /// <param name="qName">Qualified name.</param>
    /// <param name="attributes">Attributes (the parsed DOM element).</param>
    public Element(string uri, string localName, string qName, XmlElement attributes)
    {
        Uri = uri;
        LocalName = localName;
        QName = qName;
        Attributes = attributes;
    }

    /// <summary>Namespace.</summary>
    public string Uri { get; set; }

    /// <summary>Simple name.</summary>
    public string LocalName { get; set; }

    /// <summary>Qualified name.</summary>
    public string QName { get; set; }

    /// <summary>Element attributes (the DOM element built by the parser).</summary>
    public XmlElement Attributes { get; set; }

    /// <summary>Defer the element for later reprocessing.</summary>
    public bool Defer { get; set; }

    /// <summary>Parent element.</summary>
    public Element? Parent { get; set; }

    /// <summary>Resolved database record id, stored for reference by child elements.</summary>
    public int RecordId { get; set; }

    /// <summary>Unresolved dependency.</summary>
    public string Unresolved { get; set; } = "";

    /// <summary>Number of the resolving pass.</summary>
    public int Pass { get; set; } = 1;

    /// <summary>Skip this node.</summary>
    public bool Skip { get; set; }

    /// <summary>Defer the closing callback of the element.</summary>
    public bool DeferEnd { get; set; }

    /// <summary>Element value: the qualified name when the namespace is empty, otherwise namespace plus local name.</summary>
    /// <returns>The element value.</returns>
    public string GetElementValue()
    {
        return string.Equals(Uri, "", StringComparison.Ordinal) ? QName : Uri + LocalName;
    }

    /// <inheritdoc />
    public override string ToString() => "Element[" + GetElementValue() + "]";
}
