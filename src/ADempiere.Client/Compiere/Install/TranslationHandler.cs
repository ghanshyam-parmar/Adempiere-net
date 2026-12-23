using System.Xml;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// XML handler that imports an Adempiere translation file: it builds one <c>UPDATE</c> per translated row and executes it.
/// Port of <c>org.compiere.install.TranslationHandler</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>org.xml.sax.helpers.DefaultHandler</c> and is handed to a <c>SAXParser</c>; the parser calls
/// <c>startElement</c>, <c>characters</c> and <c>endElement</c>. The port keeps that handler contract — the three callbacks
/// with the same state machine and the same generated SQL — and adds <see cref="Parse"/>, which drives them from a
/// <see cref="XmlReader"/>: .NET has no SAX parser, so the pull reader plays the role of the push parser.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>DefaultHandler</c> → no base type (the <c>ContentHandler</c>/<c>ErrorHandler</c> interfaces have no .NET
/// counterpart); the three callbacks are kept as public methods, so the class still is a handler whose calls come from the
/// parser loop.</item>
/// <item><c>SAXParser.parse(File, DefaultHandler)</c> → <see cref="Parse"/> over an <see cref="XmlReader"/>: elements,
/// attributes and character data are forwarded to the same callbacks. <c>Attributes.getValue(name)</c> → the
/// <see cref="IDictionary{TKey,TValue}"/> lookup; the reader is configured without DTD validation, as Java's factory has
/// <c>setValidating(true)</c> commented out.</item>
/// <item><c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>; <c>DB.TO_DATE</c>/<c>DB.TO_STRING</c>/<c>DB.executeUpdate</c> → the ported
/// <see cref="DB.To_Date(DateTime,bool)"/>/<see cref="DB.To_String(string)"/>/<see cref="DB.ExecuteUpdate(string,System.Collections.Generic.IReadOnlyList{object?}?,string?,int)"/>
/// (Java's <c>executeUpdate(sql, null)</c> passes no transaction, which is the port's default argument).</item>
/// <item><c>CLogMgt.isLevelFinest()</c> → <see cref="CLogMgt.IsLevelFinest"/>; <c>log.warning</c>/<c>log.severe</c> →
/// <see cref="CLogger.Warning"/>/<see cref="CLogger.Severe"/>.</item>
/// <item><c>throws SAXException</c> has no counterpart: the port callbacks cannot fail on their own (an XML error is raised by
/// <see cref="Parse"/> as an <see cref="XmlException"/>), so the Java <c>throws</c> clauses disappear.</item>
/// </list>
/// </remarks>
public class TranslationHandler
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(TranslationHandler));

    /// <summary>Client, or -1 for all clients (Java <c>m_AD_Client_ID</c>).</summary>
    private readonly int m_AD_Client_ID = -1;

    /// <summary>Language of the file (Java <c>m_AD_Language</c>).</summary>
    private string? m_AD_Language;

    /// <summary>Whether the language is the base language (Java <c>m_isBaseLanguage</c>).</summary>
    private bool m_isBaseLanguage;

    /// <summary>Table of the file (Java <c>m_TableName</c>).</summary>
    private string? m_TableName;

    /// <summary>The beginning of the current update statement (Java <c>m_updateSQL</c>).</summary>
    private string? m_updateSQL;

    /// <summary>Current row id (Java <c>m_curID</c>).</summary>
    private string? m_curID;

    /// <summary>Translated flag of the current row (Java <c>m_trl</c>).</summary>
    private string? m_trl;

    /// <summary>Current column name (Java <c>m_curColumnName</c>).</summary>
    private string? m_curColumnName;

    /// <summary>Current value buffer (Java <c>m_curValue</c>).</summary>
    private System.Text.StringBuilder m_curValue = new();

    /// <summary>SQL of the current row (Java <c>m_sql</c>).</summary>
    private System.Text.StringBuilder? m_sql;

    /// <summary>Timestamp written to <c>Updated</c> (Java <c>m_time</c>, taken once when the handler is created).</summary>
    private readonly DateTime m_time = DateTime.Now;

    /// <summary>Number of updated rows (Java <c>m_updateCount</c>).</summary>
    private int m_updateCount;

    /// <summary>
    /// Creates the handler (Java <c>TranslationHandler(int)</c>).
    /// </summary>
    /// <param name="AD_Client_ID">only that client when <c>&gt;= 0</c>, all clients otherwise.</param>
    public TranslationHandler(int AD_Client_ID)
    {
        m_AD_Client_ID = AD_Client_ID;
    }

    /// <summary>
    /// Parses a translation file and feeds its elements to a handler — the port's substitute for
    /// <c>SAXParser.parse(File, DefaultHandler)</c>.
    /// </summary>
    /// <param name="fileName">the XML file.</param>
    /// <param name="handler">the handler that receives the callbacks.</param>
    /// <exception cref="FileNotFoundException">when the file does not exist.</exception>
    /// <exception cref="XmlException">when the file is not well-formed.</exception>
    public static void Parse(string fileName, TranslationHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,	//	Java: factory.setValidating(true) is commented out
            IgnoreComments = true,
        };
        using var reader = XmlReader.Create(fileName, settings);
        while (reader.Read())
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.Element:
                {
                    var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
                    if (reader.HasAttributes)
                    {
                        while (reader.MoveToNextAttribute())
                        {
                            attributes[reader.Name] = reader.Value;
                        }

                        reader.MoveToElement();
                    }

                    handler.StartElement(reader.NamespaceURI, reader.LocalName, reader.Name, attributes);
                    break;
                }

                case XmlNodeType.EndElement:
                    handler.EndElement(reader.NamespaceURI, reader.LocalName, reader.Name);
                    break;
                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                case XmlNodeType.SignificantWhitespace:
                {
                    var text = reader.Value.ToCharArray();
                    handler.Characters(text, 0, text.Length);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Receive notification of the start of an element (Java <c>startElement</c>).
    /// </summary>
    /// <param name="uri">the namespace uri.</param>
    /// <param name="localName">the local name.</param>
    /// <param name="qName">the qualified name.</param>
    /// <param name="attributes">the attributes of the element.</param>
    public void StartElement(string? uri, string? localName, string? qName, IDictionary<string, string> attributes)
    {
        _ = uri;
        _ = localName;
        ArgumentNullException.ThrowIfNull(attributes);

        if (qName == Translation.XML_TAG || qName == Translation.XML_TAG2)
        {
            _ = attributes.TryGetValue(Translation.XML_ATTRIBUTE_LANGUAGE, out m_AD_Language);
            m_isBaseLanguage = Language.IsBaseLanguage(m_AD_Language);
            _ = attributes.TryGetValue(Translation.XML_ATTRIBUTE_TABLE, out m_TableName);
            m_updateSQL = "UPDATE " + m_TableName;
            if (!m_isBaseLanguage)
            {
                m_updateSQL += "_Trl";
            }

            m_updateSQL += " SET ";
            log.Fine("AD_Language=" + m_AD_Language + ", Base=" + m_isBaseLanguage + ", TableName=" + m_TableName);
        }
        else if (qName == Translation.XML_ROW_TAG)
        {
            _ = attributes.TryGetValue(Translation.XML_ROW_ATTRIBUTE_ID, out m_curID);
            _ = attributes.TryGetValue(Translation.XML_ROW_ATTRIBUTE_TRANSLATED, out m_trl);
            m_sql = new System.Text.StringBuilder();
        }
        else if (qName == Translation.XML_VALUE_TAG)
        {
            _ = attributes.TryGetValue(Translation.XML_VALUE_ATTRIBUTE_COLUMN, out m_curColumnName);
        }
        else
        {
            log.Severe("UNKNOWN TAG: " + qName);
        }

        m_curValue = new System.Text.StringBuilder();
    }

    /// <summary>
    /// Receive notification of character data inside an element (Java <c>characters</c>).
    /// </summary>
    /// <param name="ch">the buffer.</param>
    /// <param name="start">the start offset.</param>
    /// <param name="length">the length.</param>
    public void Characters(char[] ch, int start, int length)
    {
        ArgumentNullException.ThrowIfNull(ch);
        _ = m_curValue.Append(ch, start, length);
    }

    /// <summary>
    /// Receive notification of the end of an element (Java <c>endElement</c>): closes a value (appends <c>column=value</c>) or
    /// a row (appends the timestamp/flag and the where clause, then executes the update).
    /// </summary>
    /// <param name="uri">the namespace uri.</param>
    /// <param name="localName">the local name.</param>
    /// <param name="qName">the qualified name.</param>
    public void EndElement(string? uri, string? localName, string? qName)
    {
        _ = uri;
        _ = localName;

        if (qName == Translation.XML_TAG || qName == Translation.XML_TAG2)
        {
            //	Nothing to do, as in Java.
        }
        else if (qName == Translation.XML_ROW_TAG)
        {
            var sql = m_sql;
            if (sql is null)
            {
                return;
            }

            //	Set section
            if (sql.Length > 0)
            {
                _ = sql.Append(',');
            }

            _ = sql.Append("Updated=").Append(DB.To_Date(m_time, false));
            if (!m_isBaseLanguage)
            {
                if (m_trl is not null && (m_trl == "Y" || m_trl == "N"))
                {
                    _ = sql.Append(",IsTranslated='").Append(m_trl).Append('\'');
                }
                else
                {
                    _ = sql.Append(",IsTranslated='Y'");
                }
            }

            //	Where section
            _ = sql.Append(" WHERE ")
                .Append(m_TableName).Append("_ID=").Append(m_curID);
            if (!m_isBaseLanguage)
            {
                _ = sql.Append(" AND AD_Language='").Append(m_AD_Language).Append('\'');
            }

            if (m_AD_Client_ID >= 0)
            {
                _ = sql.Append(" AND AD_Client_ID=").Append(m_AD_Client_ID);
            }

            //	Update section
            _ = sql.Insert(0, m_updateSQL);

            //	Execute
            var no = DB.ExecuteUpdate(sql.ToString());
            if (no == 1)
            {
                if (CLogMgt.IsLevelFinest())
                {
                    log.Fine(sql.ToString());
                }

                m_updateCount++;
            }
            else if (no == 0)
            {
                log.Warning("Not Found - " + sql);
            }
            else
            {
                log.Severe("Update Rows=" + no + " (Should be 1) - " + sql);
            }
        }
        else if (qName == Translation.XML_VALUE_TAG)
        {
            var sql = m_sql;
            if (sql is null)
            {
                return;
            }

            if (sql.Length > 0)
            {
                _ = sql.Append(',');
            }

            _ = sql.Append(m_curColumnName).Append('=').Append(DB.To_String(m_curValue.ToString()));
        }
    }

    /// <summary>
    /// The number of updated rows (Java <c>getUpdateCount</c>).
    /// </summary>
    /// <returns>the update count.</returns>
    public int GetUpdateCount() => m_updateCount;
}
