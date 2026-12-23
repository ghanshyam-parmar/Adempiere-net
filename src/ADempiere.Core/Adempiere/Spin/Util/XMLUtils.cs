using System.Xml;
using System.Xml.Schema;

namespace Adempiere.Spin.Util;

/// <summary>
/// XML security hardening helpers: applies the XML parser defaults that disable DTDs, external entities and external
/// schema/stylesheet resolution (see adempiere issue 2169).
/// Port of <c>org.spin.util.XMLUtils</c> (134 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Overload mapping (precise gap)</b>. The Java class has eight <c>setDefaultFeatures</c> overloads, one per
/// JAXP factory type, and applies SAX/JAXP <i>feature URIs</i> and <i>properties</i> to them
/// (<c>http://apache.org/xml/features/disallow-doctype-decl</c>,
/// <c>http://xml.org/sax/features/external-general-entities</c>,
/// <c>http://xml.org/sax/features/external-parameter-entities</c>,
/// <c>http://apache.org/xml/features/nonvalidating/load-external-dtd</c>, <c>XMLConstants.ACCESS_EXTERNAL_DTD</c>,
/// <c>ACCESS_EXTERNAL_STYLESHEET</c>, <c>ACCESS_EXTERNAL_SCHEMA</c>, <c>SUPPORT_DTD</c>). .NET has no feature-URI API:
/// the same hardening is expressed with typed properties, so the eight overloads collapse onto the three .NET objects
/// that carry them:</para>
/// <list type="table">
/// <listheader>
/// <term>Java factory type</term>
/// <description>Port overload</description>
/// </listheader>
/// <item>
/// <term><c>DocumentBuilderFactory</c>, <c>SAXParserFactory</c>, <c>XMLReader</c>, StAX <c>XMLInputFactory</c></term>
/// <description><see cref="SetDefaultFeatures(XmlReaderSettings)"/></description>
/// </item>
/// <item>
/// <term><c>TransformerFactory</c> (used over a DOM document)</term>
/// <description><see cref="SetDefaultFeatures(XmlDocument)"/></description>
/// </item>
/// <item>
/// <term><c>SchemaFactory</c>, <c>Validator</c></term>
/// <description><see cref="SetDefaultFeatures(XmlSchemaSet)"/></description>
/// </item>
/// </list>
/// <para><b>XSLT transformers</b> (<c>TransformerFactory</c>/<c>SAXTransformerFactory</c> used for a transform): .NET has
/// no mutable settings object to harden after construction, so there is no overload. The equivalent call is
/// <c>XslCompiledTransform.Load(stylesheet, XsltSettings.Default, xmlResolver: null)</c>:
/// <c>XsltSettings.Default</c> already denies the <c>document()</c> function and embedded scripts, and the null resolver
/// is the <c>ACCESS_EXTERNAL_DTD</c>/<c>ACCESS_EXTERNAL_STYLESHEET</c> equivalent.</para>
/// <para><b>Property mapping details</b>: Java's DTD/entity features map onto
/// <see cref="XmlReaderSettings.DtdProcessing"/> = <see cref="DtdProcessing.Prohibit"/>, which both rejects a document
/// type declaration and makes external general/parameter entity and external DTD loading impossible;
/// <c>XmlResolver = null</c> additionally blocks every external resource lookup. Java's
/// <c>setXIncludeAware(false)</c> and <c>setExpandEntityReferences(false)</c> have no <see cref="XmlReaderSettings"/>
/// counterpart: .NET never expands XInclude implicitly (only an explicit <c>XDocument</c>/<c>XmlDocument</c> XInclude
/// pass does, which this class does not enable) and DTD processing is prohibited here.</para>
/// </remarks>
public static class XMLUtils
{
    /// <summary>
    /// Default features for a DOM/SAX/StAX parser (Java's <c>DocumentBuilderFactory</c>, <c>SAXParserFactory</c>,
    /// <c>XMLReader</c> and <c>XMLInputFactory</c> overloads).
    /// </summary>
    /// <param name="settings">Reader settings to harden.</param>
    public static void SetDefaultFeatures(XmlReaderSettings settings)
    {
        //	Disable external DTDs as well: this rejects the document type declaration and therefore also the external
        //	general/parameter entity and external DTD features Java clears below.
        settings.DtdProcessing = DtdProcessing.Prohibit;
        //	Equivalent of Java's setExpandEntityReferences(false) in that no entity can be expanded at all.
        settings.XmlResolver = null;
    }

    /// <summary>
    /// Default features for a DOM document (Java's <c>TransformerFactory</c> overload: <c>ACCESS_EXTERNAL_DTD</c> and
    /// <c>ACCESS_EXTERNAL_STYLESHEET</c> cleared).
    /// </summary>
    /// <param name="document">Document to harden.</param>
    public static void SetDefaultFeatures(XmlDocument document)
    {
        //	A null resolver is how .NET expresses "no external DTD/stylesheet access".
        document.XmlResolver = null;
    }

    /// <summary>
    /// Default features for a schema set (Java's <c>SchemaFactory</c>/<c>Validator</c> overloads:
    /// <c>ACCESS_EXTERNAL_DTD</c> and <c>ACCESS_EXTERNAL_SCHEMA</c> cleared).
    /// </summary>
    /// <param name="schemaSet">Schema set to harden.</param>
    public static void SetDefaultFeatures(XmlSchemaSet schemaSet)
    {
        //	A null resolver is how .NET expresses "no external DTD/schema access".
        schemaSet.XmlResolver = null;
    }
}
