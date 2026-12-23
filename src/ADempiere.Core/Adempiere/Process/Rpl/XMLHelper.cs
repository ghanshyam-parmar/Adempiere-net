using System.Globalization;
using System.Xml;
using System.Xml.XPath;
using Adempiere.Spin.Util;

namespace Adempiere.Process.Rpl;

/// <summary>
/// Utility class which helps with XML processing.
/// Port of <c>org.adempiere.process.rpl.XMLHelper</c> (144 Java lines); the Java package
/// <c>org.adempiere.process.rpl</c> maps to C# namespace <see cref="Adempiere.Process.Rpl"/> (the port's
/// <c>org.adempiere.*</c> → <c>Adempiere.*</c> convention).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>, the folder workers stage classes in before
/// integration; it is relocated to the folder that matches this namespace when the staged classes are integrated, and
/// the staging folder is excluded from compilation until then.</para>
/// <para><b>JAXP XPath → <see cref="System.Xml.XPath"/> mapping</b>: Java keeps one static
/// <c>javax.xml.xpath.XPath</c> and calls <c>evaluate(expression, node, XPathConstants.TYPE)</c>. .NET has no shared,
/// mutable <c>XPath</c> object and no typed <c>Evaluate</c>, so the same evaluation is requested from the context node's
/// <see cref="XPathNavigator"/> and the raw result is converted with the XPath 1.0 conversion rules that
/// <c>XPathConstants</c> applies. Every method keeps the Java signature:</para>
/// <list type="table">
/// <listheader>
/// <term>Java</term>
/// <description>Port</description>
/// </listheader>
/// <item>
/// <term><c>XPathConstants.NODE</c> / <c>getElement</c>, <c>getNode</c></term>
/// <description><see cref="XmlNode.SelectSingleNode(string)"/> (first matching node, or <see langword="null"/>)</description>
/// </item>
/// <item>
/// <term><c>XPathConstants.NODESET</c> / <c>getNodeList</c></term>
/// <description><see cref="XmlNode.SelectNodes(string)"/></description>
/// </item>
/// <item>
/// <term><c>XPathConstants.NUMBER</c>, <c>STRING</c>, <c>BOOLEAN</c></term>
/// <description><see cref="XPathNavigator.Evaluate(string)"/> on the navigator of the context node, then the XPath 1.0
/// conversion of the raw result: a node-set converts from the string-value of its first node, booleans print as
/// <c>true</c>/<c>false</c>, strings convert by length, numbers by the XPath number grammar.</description>
/// </item>
/// </list>
/// <para><b>Document construction</b>: Java uses <c>DocumentBuilderFactory</c> +
/// <c>DocumentBuilder.parse(File)</c> / <c>parse(InputSource)</c>. The port uses
/// <see cref="XmlReaderSettings"/> hardened by <see cref="XMLUtils.SetDefaultFeatures(XmlReaderSettings)"/>
/// (DTD processing prohibited, no resolver), <c>ValidationType.None</c> for
/// <c>documentBuilderFactory.setValidating(false)</c>, an <see cref="XmlDocument"/> hardened by
/// <see cref="XMLUtils.SetDefaultFeatures(XmlDocument)"/>, and then <see cref="XmlReader.Create(string, XmlReaderSettings)"/>
/// or <see cref="XmlReader.Create(TextReader, XmlReaderSettings)"/> over the file / the <see cref="StringReader"/>.</para>
/// <para><b>Gaps</b>:</para>
/// <list type="bullet">
/// <item><c>JAXP_SCHEMA_LANGUAGE</c> = <c>http://www.w3.org/2001/XMLSchema</c>: .NET's parser supports only XSD and has
/// no factory property to select the schema language, so the attribute has no counterpart. The factory also has
/// <c>setValidating(false)</c> in Java, so no schema is consulted in either implementation.</item>
/// <item>Java's <c>DocumentBuilderFactory</c> defaults to <c>namespaceAware=false</c> (the source only has the
/// <c>setNamespaceAware(true)</c> line commented out). .NET's DOM is always namespace-aware; XPath expressions over
/// non-namespaced documents behave identically, and an expression that relies on the namespace-unaware mode would
/// differ.</item>
/// <item>Java declares <c>ParserConfigurationException</c>, <c>SAXException</c> and <c>IOException</c>; C# has no checked
/// exceptions, so the parse failures surface as <see cref="XmlException"/> / <see cref="IOException"/>.</item>
/// <item>The XPath 1.0 string conversion of a number uses <see cref="XmlConvert.ToString(double)"/> (XSD lexical form)
/// for finite values; the only difference from the XPath grammar is for magnitudes that XSD writes in exponent notation,
/// where XPath writes plain decimal digits (for example <c>1.0E-7</c> versus <c>0.0000001</c>). NaN and the infinities
/// use the XPath spellings.</item>
/// <item>The XPath 1.0 string-to-number conversion accepts the .NET floating-point grammar (leading sign, exponent,
/// surrounding whitespace) where the strict XPath grammar takes digits and a decimal point; the only inputs that differ
/// are forms such as <c>+1</c> or <c>1e3</c>, which XPath 1.0 would convert to NaN.</item>
/// </list>
/// </remarks>
public static class XMLHelper
{
    /// <summary>
    /// Returns the first node selected by <paramref name="xPathExpression"/>, as an element.
    /// </summary>
    /// <param name="xPathExpression">XPath expression.</param>
    /// <param name="node">Context node.</param>
    /// <returns>The matching element, or <see langword="null"/>.</returns>
    /// <remarks>
    /// Java's <c>(Element)</c> cast throws <c>ClassCastException</c> when the selected node is not an element; the
    /// explicit cast here throws <see cref="InvalidCastException"/> in the same situation.
    /// </remarks>
    public static XmlElement? GetElement(string xPathExpression, XmlNode node)
        => (XmlElement?)node.SelectSingleNode(xPathExpression);

    /// <summary>
    /// Returns the first node selected by <paramref name="xPathExpression"/>.
    /// </summary>
    /// <param name="xPathExpression">XPath expression.</param>
    /// <param name="node">Context node.</param>
    /// <returns>The matching node, or <see langword="null"/>.</returns>
    public static XmlNode? GetNode(string xPathExpression, XmlNode node)
        => node.SelectSingleNode(xPathExpression);

    /// <summary>
    /// Returns all nodes selected by <paramref name="xPathExpression"/>.
    /// </summary>
    /// <param name="xPathExpression">XPath expression.</param>
    /// <param name="node">Context node.</param>
    /// <returns>The matching nodes (empty when nothing matches).</returns>
    public static XmlNodeList GetNodeList(string xPathExpression, XmlNode node)
        => node.SelectNodes(xPathExpression)!;

    /// <summary>
    /// Evaluates <paramref name="xPathExpression"/> as an XPath number.
    /// </summary>
    /// <param name="xPathExpression">XPath expression.</param>
    /// <param name="node">Context node.</param>
    /// <returns>The number result (NaN when the XPath string value is not a number).</returns>
    public static double GetNumber(string xPathExpression, XmlNode node)
        => ToXPathNumber(GetNavigator(node).Evaluate(xPathExpression));

    /// <summary>
    /// Evaluates <paramref name="xPathExpression"/> as an XPath string.
    /// </summary>
    /// <param name="xPathExpression">XPath expression.</param>
    /// <param name="node">Context node.</param>
    /// <returns>The string result.</returns>
    public static string GetString(string xPathExpression, XmlNode node)
        => ToXPathString(GetNavigator(node).Evaluate(xPathExpression));

    /// <summary>
    /// Evaluates <paramref name="xPathExpression"/> as an XPath boolean.
    /// </summary>
    /// <param name="xPathExpression">XPath expression.</param>
    /// <param name="node">Context node.</param>
    /// <returns>The boolean result.</returns>
    public static bool GetBoolean(string xPathExpression, XmlNode node)
        => ToXPathBoolean(GetNavigator(node).Evaluate(xPathExpression));

    /// <summary>
    /// Creates a document from an XML file.
    /// </summary>
    /// <param name="pathToXmlFile">Path to the XML file.</param>
    /// <returns>The parsed document.</returns>
    public static XmlDocument CreateDocumentFromFile(string pathToXmlFile)
    {
        // path to file is global
        var settings = new XmlReaderSettings();
        //	Add default features
        XMLUtils.SetDefaultFeatures(settings);
        // validate against XML Schema in dbsql2xml.xsd
        //INFO change validation to true. Someday when xsd file is complete...
        settings.ValidationType = ValidationType.None;
        //	Java's JAXP_SCHEMA_LANGUAGE = W3C_XML_SCHEMA property has no .NET counterpart: only XSD is supported.
        using var reader = XmlReader.Create(pathToXmlFile, settings);
        var document = new XmlDocument();
        XMLUtils.SetDefaultFeatures(document);
        document.Load(reader);

        return document;
    }

    /// <summary>
    /// Creates a document from an XML string.
    /// </summary>
    /// <param name="str">XML text.</param>
    /// <returns>The parsed document.</returns>
    public static XmlDocument CreateDocumentFromString(string str)
    {
        var settings = new XmlReaderSettings();
        //	Add default features
        XMLUtils.SetDefaultFeatures(settings);
        //INFO change validation to true. Someday when xsd file is complete...
        settings.ValidationType = ValidationType.None;
        using var reader = XmlReader.Create(new StringReader(str), settings);
        var document = new XmlDocument();
        XMLUtils.SetDefaultFeatures(document);
        document.Load(reader);

        return document;
    }

    /// <summary>
    /// Returns the XPath navigator of a context node.
    /// </summary>
    /// <param name="node">Context node.</param>
    /// <returns>The navigator positioned on the node.</returns>
    /// <remarks>Java evaluates through its static <c>XPath</c> object; the port evaluates through this navigator.</remarks>
    private static XPathNavigator GetNavigator(XmlNode node)
        => node.CreateNavigator()
           ?? throw new InvalidOperationException("Cannot create an XPath navigator for the XML node");

    /// <summary>XPath 1.0 string conversion of a raw XPath result.</summary>
    /// <param name="value">Raw result of <see cref="XPathNavigator.Evaluate(string)"/>.</param>
    /// <returns>The string value.</returns>
    private static string ToXPathString(object? value) => value switch
    {
        null => "",
        string result => result,
        bool result => result ? "true" : "false",
        double result => ToXPathNumberString(result),
        XPathNodeIterator nodes => nodes.MoveNext() ? nodes.Current?.Value ?? "" : "",
        _ => value.ToString() ?? "",
    };

    /// <summary>XPath 1.0 number conversion of a raw XPath result.</summary>
    /// <param name="value">Raw result of <see cref="XPathNavigator.Evaluate(string)"/>.</param>
    /// <returns>The number value.</returns>
    private static double ToXPathNumber(object? value) => value switch
    {
        null => double.NaN,
        double result => result,
        bool result => result ? 1d : 0d,
        string result => ParseXPathNumber(result),
        XPathNodeIterator nodes => ParseXPathNumber(nodes.MoveNext() ? nodes.Current?.Value ?? "" : ""),
        _ => double.NaN,
    };

    /// <summary>XPath 1.0 boolean conversion of a raw XPath result.</summary>
    /// <param name="value">Raw result of <see cref="XPathNavigator.Evaluate(string)"/>.</param>
    /// <returns>The boolean value.</returns>
    private static bool ToXPathBoolean(object? value) => value switch
    {
        null => false,
        bool result => result,
        double result => result != 0 && !double.IsNaN(result),
        string result => result.Length > 0,
        XPathNodeIterator nodes => nodes.MoveNext(),
        _ => false,
    };

    /// <summary>XPath 1.0 number-to-string conversion.</summary>
    /// <param name="number">Number value.</param>
    /// <returns>The string value.</returns>
    private static string ToXPathNumberString(double number)
    {
        if (double.IsNaN(number))
        {
            return "NaN";
        }

        if (double.IsPositiveInfinity(number))
        {
            return "Infinity";
        }

        if (double.IsNegativeInfinity(number))
        {
            return "-Infinity";
        }

        //	XmlConvert emits "2" for 2.0 and "2.5" for 2.5, matching the XPath 1.0 number-to-string form.
        return XmlConvert.ToString(number);
    }

    /// <summary>XPath 1.0 string-to-number conversion.</summary>
    /// <param name="value">String value (the string-value of the first node for a node-set).</param>
    /// <returns>The number value.</returns>
    private static double ParseXPathNumber(string value)
        => double.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number
            : double.NaN;
}
