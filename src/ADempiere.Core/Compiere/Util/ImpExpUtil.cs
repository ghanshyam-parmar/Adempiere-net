using System.Globalization;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Pipo;
using Adempiere.Pipo.Handler;
using Adempiere.Util;
using Compiere.Print;

namespace Compiere.Util;

/// <summary>
/// Utility to import/export System related records.
/// Port of <c>org.compiere.util.ImpExpUtil</c> (122 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// XML serialization substitution (the same approach as the ported <c>PackOut</c>): Java builds a
/// <c>javax.xml.transform.sax.SAXTransformerFactory</c> + <c>TransformerHandler</c> and writes the package through SAX.
/// The port writes with <see cref="XmlWriter"/>; <c>serializer.setOutputProperty(OutputKeys.ENCODING, "ISO-8859-1")</c>
/// / <c>INDENT</c> and <c>tf.setAttribute("indent-number", 4)</c> become <see cref="CreateTransformerSettings"/>
/// (<see cref="Encoding.Latin1"/> = Java ISO-8859-1, indentation of four spaces). <c>XMLUtils.setDefaultFeatures(tf_menu)</c>
/// has no counterpart (it takes a JAXP factory) and is not ported; <c>AttributesImpl</c>/<c>startElement</c>/
/// <c>endElement</c> become the <see cref="StartElement"/>/<see cref="EndElement"/> helpers over
/// <see cref="XmlWriter"/>, exactly as <c>PackOut</c> does.
/// </para>
/// <para>
/// Other substitutions: <c>java.io.File</c> -&gt; <see cref="FileInfo"/>; <c>FileOutputStream</c>/<c>OutputStreamWriter</c>
/// -&gt; <see cref="FileStream"/> + <see cref="XmlWriter"/>; <c>Env.setContext</c> -&gt; a direct context-dictionary write
/// (the ported <c>Env</c> has no setter; same as <c>PackOut</c>); <c>MPrintFormat.get_ID()</c> -&gt;
/// <see cref="Compiere.Model.PO.GetID"/>; <c>File.createNewFile</c>-style <c>mkdir()</c> -&gt;
/// <see cref="DirectoryInfo.Create"/>.
/// </para>
/// <para>
/// Java's empty <c>catch (Exception)</c> in <see cref="ExportPrintFormat"/> is preserved; the Java method still closes
/// the transaction and returns the file afterwards.
/// </para>
/// </remarks>
public class ImpExpUtil
{
    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ImpExpUtil));

    /// <summary>
    /// Export a print format to an XML archive.
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <param name="reportEngine">Report engine holding the print format.</param>
    /// <returns>The target file.</returns>
    public static FileInfo ExportPrintFormat(FileInfo file, ReportEngine reportEngine)
    {
        var adPrintFormatId = reportEngine.GetPrintFormat().GetID();
        var trxName = Trx.CreateTrxName();
        SetContext(Env.GetCtx(), MPrintFormat.COLUMNNAME_AD_PrintFormat_ID, adPrintFormatId);
        SetContext(Env.GetCtx(), "TrxName", trxName);

        try
        {
            using var fos = new FileStream(file.FullName, FileMode.Create, FileAccess.Write);
            using var streamResultDocument = XmlWriter.Create(fos, CreateTransformerSettings(Encoding.Latin1));
            var printFormatHandler = new PrintFormatElementHandler();
            //	Java: SAXTransformerFactory tf_menu = (SAXTransformerFactory) SAXTransformerFactory.newInstance();
            //	Java: XMLUtils.setDefaultFeatures(tf_menu); (no JAXP factory in the port)
            streamResultDocument.WriteStartDocument();
            var atts = new Dictionary<string, string>(StringComparer.Ordinal);
            atts.Clear();
            AddAttribute(atts, "", "", "Name", "CDATA", "PrintFormat");
            AddAttribute(atts, "", "", "Version", "CDATA", "1");
            AddAttribute(atts, "", "", "CompVer", "CDATA", "all");
            AddAttribute(atts, "", "", "DataBase", "CDATA", "all");
            AddAttribute(atts, "", "", "Description", "CDATA", "Created from Print Format Import/Export");
            AddAttribute(atts, "", "", "creator", "CDATA", "PrintFormat Importer");
            AddAttribute(atts, "", "", "creatorcontact", "CDATA", "PrintFormat Importer");
            AddAttribute(atts, "", "", "createddate", "CDATA", DateUtil.GetDateString());
            AddAttribute(atts, "", "", "updateddate", "CDATA", DateUtil.GetDateString());
            AddAttribute(atts, "", "", "PackOutVer", "CDATA", "1");

            StartElement(streamResultDocument, "", "", "adempiereAD", atts);
            printFormatHandler.Create(Env.GetCtx(), streamResultDocument);
            EndElement(streamResultDocument, "", "", "adempiereAD");
            streamResultDocument.WriteEndDocument();
        }
        catch (Exception)
        {
            //	Java: empty catch block.
        }

        Env.GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_PrintFormat_ID);
        Env.GetCtx().Remove("TrxName");
        var x = Trx.Get(trxName, false);
        x?.Close();
        return file;
    }

    /// <summary>
    /// Import a print format from an XML archive.
    /// </summary>
    /// <param name="arxml">The XML archive.</param>
    /// <returns><see langword="true"/> when the import succeeded.</returns>
    public static bool ImportPrintFormat(FileInfo arxml)
    {
        PackIn.updateMode = false;
        PackIn.packageDirectory = arxml.DirectoryName;

        var doc = new DirectoryInfo(Path.Combine(PackIn.packageDirectory ?? "", "doc"));
        doc.Create();

        if (DB.IsOracle())
        {
            PackIn.database = "Oracle";
        }
        else if (DB.IsPostgreSQL())
        {
            PackIn.database = "PostgreSQL";
        }

        // call XML Handler
        var trxName = Trx.CreateTrxName();
        SetContext(Env.GetCtx(), "TrxName", trxName);
        // clear cache of previous runs
        IDFinder.ClearIDCache();
        var packIn = new PackIn();
        try
        {
            var msg = packIn.ImportXML(arxml.FullName, Env.GetCtx(), trxName);
            log.Fine(msg ?? "");
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
            return false;
        }

        Env.GetCtx().Remove("TrxName");
        try
        {
            DB.Commit(true, trxName);
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }

        var x = Trx.Get(trxName, false);
        x?.Close();
        return true;
    }

    /// <summary>Write a context value as Java's <c>Env.setContext(ctx, key, int)</c> does.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="key">Context key.</param>
    /// <param name="value">Context value.</param>
    private static void SetContext(IDictionary<string, object?> ctx, string key, int value)
        => ctx[key] = value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Write a context value as Java's <c>Env.setContext(ctx, key, String)</c> does.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="key">Context key.</param>
    /// <param name="value">Context value.</param>
    private static void SetContext(IDictionary<string, object?> ctx, string key, string? value)
        => ctx[key] = value;

    /// <summary>Add an attribute the way Java's <c>AttributesImpl.addAttribute</c> does.</summary>
    /// <param name="atts">Attribute bag.</param>
    /// <param name="uri">Namespace (unused; Java's SAX handler takes it).</param>
    /// <param name="localName">Simple name (unused; Java's SAX handler takes it).</param>
    /// <param name="qName">Qualified name.</param>
    /// <param name="type">Attribute type (unused; Java's SAX handler takes it).</param>
    /// <param name="value">Attribute value; <see langword="null"/> is written as an empty string.</param>
    private static void AddAttribute(Dictionary<string, string> atts, string uri, string localName, string qName,
        string type, string? value)
        => atts[qName] = value ?? "";

    /// <summary>Write an element together with its attributes (Java's SAX <c>startElement</c>).</summary>
    /// <param name="document">Output writer.</param>
    /// <param name="uri">Namespace.</param>
    /// <param name="localName">Simple name.</param>
    /// <param name="name">Qualified name.</param>
    /// <param name="atts">Attributes.</param>
    private static void StartElement(XmlWriter document, string uri, string localName, string name,
        Dictionary<string, string> atts)
    {
        document.WriteStartElement(name);
        foreach (var attribute in atts)
        {
            document.WriteAttributeString(attribute.Key, attribute.Value);
        }
    }

    /// <summary>Write an element end tag (Java's SAX <c>endElement</c>).</summary>
    /// <param name="document">Output writer.</param>
    /// <param name="uri">Namespace (unused; Java's SAX handler takes it).</param>
    /// <param name="localName">Simple name (unused; Java's SAX handler takes it).</param>
    /// <param name="name">Qualified name (unused; the writer closes the element Java named).</param>
    private static void EndElement(XmlWriter document, string uri, string localName, string name)
        => document.WriteEndElement();

    /// <summary>Transformer settings equivalent to the Java serializer properties (ISO-8859-1, indentation of 4).</summary>
    /// <param name="encoding">Output encoding.</param>
    /// <returns>The writer settings.</returns>
    private static XmlWriterSettings CreateTransformerSettings(Encoding encoding) => new()
    {
        Encoding = encoding,
        Indent = true,
        IndentChars = "    ",	//	Java: tf_menu.setAttribute("indent-number", Integer.valueOf(4))
        NewLineHandling = NewLineHandling.None,
    };
}
