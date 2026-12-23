using System.Text;
using System.Xml;
using System.Xml.Linq;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Translation table import and export: reads/writes the <c>&lt;table&gt;_&lt;language&gt;.xml</c> translation files of
/// Adempiere, imports them through a <see cref="TranslationHandler"/> and validates that a language can be maintained.
/// Port of <c>org.compiere.install.Translation</c>.
/// </summary>
/// <remarks>
/// <para>The Java class is a plain helper (no widget): every constant of the translation file format, the import
/// (<see cref="ImportTrl"/>), the export (<see cref="ExportTrl"/>), the translated-column discovery
/// (<see cref="GetTrlColumns"/>) and the language validation (<see cref="ValidateLanguage"/>) are ported with the same SQL and
/// the same element/attribute names.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="object"/>? (the port's context type).</item>
/// <item><c>SAXParser</c>/<c>SAXParserFactory</c> → <see cref="TranslationHandler.Parse"/>, which drives the same handler
/// callbacks from an <see cref="XmlReader"/> (.NET has no SAX parser). The Java comment shows validation was already
/// disabled, so the reader runs without DTD validation.</item>
/// <item><c>DocumentBuilder</c>/<c>Document</c>/<c>Element</c>/<c>createCDATASection</c> → <see cref="XDocument"/>/
/// <see cref="XElement"/>/<see cref="XCData"/>; the Java comments (summary, DTD) are kept as
/// <see cref="XComment"/>s and the element/attribute names are the Java constants.</item>
/// <item><c>Transformer</c> with <c>OutputKeys.INDENT</c> and <c>indent-number = 1</c> → <see cref="XmlWriter"/> with
/// <see cref="XmlWriterSettings.Indent"/> (one space per level, the smallest indent the Java <c>indent-number</c> produced);
/// <c>new OutputStreamWriter(new FileOutputStream(out), "utf-8")</c> → the writer's UTF-8 encoding without BOM.</item>
/// <item><c>File(separator)</c> → <see cref="Path.Combine(string,string)"/>; <c>out.createNewFile()</c> is implied by the
/// writer; <c>File.exists()</c>/<c>isDirectory()</c> → <see cref="File.Exists(string)"/>/
/// <see cref="Directory.Exists(string)"/>; <c>mkdir()</c> → <see cref="Directory.CreateDirectory(string)"/>.</item>
/// <item><c>PreparedStatement</c> + <c>ResultSet</c> → <see cref="DB.PrepareStatement(string,string?)"/> and the JDBC accessors
/// of <see cref="JdbcRead"/> (the Java positional <c>rs.getString(1)</c>/<c>getInt(2)</c> stay ordinals); <c>pstmt.setString</c>
/// → the positional parameter list of <see cref="DB.PrepareStatement(string,System.Collections.Generic.IReadOnlyList{object?}?,string?,int)"/>
/// (the client-id filter of the export is appended to the SQL as in Java).</item>
/// <item><c>Language.isBaseLanguage(String)</c> → <see cref="Language.IsBaseLanguage"/>; <c>MLanguage</c> and its
/// <c>isActive()</c>/<c>isBaseLanguage()</c>/<c>maintain(boolean)</c> → <see cref="MLanguage"/>, the <c>IsActive</c>
/// <c>"Y"</c>/<c>"N"</c> column, <see cref="Language.IsBaseLanguage"/> and <see cref="MLanguage.Maintain(bool)"/>.</item>
/// <item><c>ArrayList</c> → <see cref="List{T}"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>System.exit</c> in the
/// batch helper is not reachable from the GUI and stays in <see cref="Process"/> as an early return with the same message
/// (documented deviation: a library must not exit the client).</item>
/// <item><c>main(String[])</c> is the Java batch interface (<c>Login.initTest</c> and three arguments); it is omitted because
    /// the port's entry point is <c>Adempiere.Main</c> and the ported <see cref="Login"/> has no <c>initTest</c> (the same omission
/// as the other ported classes).</item>
/// </list>
/// </remarks>
public class Translation
{
    /// <summary>DOCTYPE line of the translation file (Java <c>DTD</c>).</summary>
    public const string DTD =
        "<!DOCTYPE adempiereTrl PUBLIC \"-//ComPiere, Inc.//DTD Adempiere Translation 1.0//EN\" "
        + "\"http://www.adempiere.net/dtd/adempiereTrl.dtd\">";

    /// <summary>XML element tag (Java <c>XML_TAG</c>).</summary>
    public const string XML_TAG = "adempiereTrl";

    /// <summary>Second XML element tag of older files (Java <c>XML_TAG2</c>).</summary>
    public const string XML_TAG2 = "compiereTrl";

    /// <summary>XML attribute: table (Java <c>XML_ATTRIBUTE_TABLE</c>).</summary>
    public const string XML_ATTRIBUTE_TABLE = "table";

    /// <summary>XML attribute: language (Java <c>XML_ATTRIBUTE_LANGUAGE</c>).</summary>
    public const string XML_ATTRIBUTE_LANGUAGE = "language";

    /// <summary>XML row tag (Java <c>XML_ROW_TAG</c>).</summary>
    public const string XML_ROW_TAG = "row";

    /// <summary>XML row attribute: id (Java <c>XML_ROW_ATTRIBUTE_ID</c>).</summary>
    public const string XML_ROW_ATTRIBUTE_ID = "id";

    /// <summary>XML row attribute: translated (Java <c>XML_ROW_ATTRIBUTE_TRANSLATED</c>).</summary>
    public const string XML_ROW_ATTRIBUTE_TRANSLATED = "trl";

    /// <summary>XML value tag (Java <c>XML_VALUE_TAG</c>).</summary>
    public const string XML_VALUE_TAG = "value";

    /// <summary>XML value attribute: column (Java <c>XML_VALUE_ATTRIBUTE_COLUMN</c>).</summary>
    public const string XML_VALUE_ATTRIBUTE_COLUMN = "column";

    /// <summary>XML value attribute: original (Java <c>XML_VALUE_ATTRIBUTE_ORIGINAL</c>).</summary>
    public const string XML_VALUE_ATTRIBUTE_ORIGINAL = "original";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(Translation));

    /// <summary>Whether the table is centrally maintained (Java <c>m_IsCentrallyMaintained</c>).</summary>
    private bool m_IsCentrallyMaintained;

    /// <summary>Context (Java <c>m_ctx</c>).</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>
    /// Creates the translation helper (Java <c>Translation(Properties)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    public Translation(IDictionary<string, object?> ctx)
    {
        m_ctx = ctx;
    }

    /// <summary>
    /// Imports a translation file through a <see cref="TranslationHandler"/> (Java <c>importTrl</c>).
    /// </summary>
    /// <param name="directory">the file directory.</param>
    /// <param name="AD_Client_ID">only that client when <c>&gt;= 0</c>.</param>
    /// <param name="AD_Language">the language.</param>
    /// <param name="Trl_Table">the translation table.</param>
    /// <returns>the status message.</returns>
    public string ImportTrl(string directory, int AD_Client_ID, string AD_Language, string Trl_Table)
    {
        var fileName = Path.Combine(directory, Trl_Table + "_" + AD_Language + ".xml");
        log.Info(fileName);
        if (!File.Exists(fileName))
        {
            var msg = "File does not exist: " + fileName;
            log.Log(LogLevel.Severe, msg);
            return msg;
        }

        try
        {
            var handler = new TranslationHandler(AD_Client_ID);
            TranslationHandler.Parse(fileName, handler);
            log.Info("Updated=" + handler.GetUpdateCount());
            return Msg.GetMsg(m_ctx, "Updated") + "=" + handler.GetUpdateCount();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "importTrl", e);
            return e.ToString();
        }
    }

    /// <summary>
    /// Exports a translation file (Java <c>exportTrl</c>).
    /// </summary>
    /// <param name="directory">the file directory.</param>
    /// <param name="AD_Client_ID">only that client when <c>&gt;= 0</c>.</param>
    /// <param name="AD_Language">the language.</param>
    /// <param name="Trl_Table">the translation table (<c>_Trl</c>).</param>
    /// <returns>the status message; empty on success.</returns>
    public string ExportTrl(string directory, int AD_Client_ID, string AD_Language, string Trl_Table)
    {
        var fileName = Path.Combine(directory, Trl_Table + "_" + AD_Language + ".xml");
        log.Info(fileName);

        var isBaseLanguage = Language.IsBaseLanguage(AD_Language);
        var tableName = Trl_Table;
        var pos = tableName.IndexOf("_Trl", StringComparison.Ordinal);
        var Base_Table = Trl_Table[..pos];
        if (isBaseLanguage)
        {
            tableName = Base_Table;
        }

        var keyColumn = Base_Table + "_ID";
        var trlColumns = GetTrlColumns(Base_Table);
        //
        StringBuilder? sql = null;
        try
        {
            //	<!DOCTYPE adempiereTrl PUBLIC "-//ComPiere, Inc.//DTD Adempiere Translation 1.0//EN" "...">
            var document = new XDocument();
            document.Add(new XComment(global::Compiere.Adempiere.GetSummaryAscii()));
            document.Add(new XComment(DTD));

            //	Root
            var root = new XElement(XML_TAG);
            root.SetAttributeValue(XML_ATTRIBUTE_LANGUAGE, AD_Language);
            root.SetAttributeValue(XML_ATTRIBUTE_TABLE, Base_Table);
            document.Add(root);
            //
            sql = new StringBuilder("SELECT ");
            if (isBaseLanguage)
            {
                _ = sql.Append("'Y',");							//	1
            }
            else
            {
                _ = sql.Append("t.IsTranslated,");
            }

            _ = sql.Append("t.").Append(keyColumn);				//	2
            //
            foreach (var trlColumn in trlColumns)
            {
                _ = sql.Append(", t.").Append(trlColumn)
                    .Append(",o.").Append(trlColumn).Append(" AS ").Append(trlColumn).Append('O');
            }

            //
            _ = sql.Append(" FROM ").Append(tableName).Append(" t")
                .Append(" INNER JOIN ").Append(Base_Table)
                .Append(" o ON (t.").Append(keyColumn).Append("=o.").Append(keyColumn).Append(')');
            var haveWhere = false;
            if (!isBaseLanguage)
            {
                _ = sql.Append(" WHERE t.AD_Language=?");
                haveWhere = true;
            }

            if (m_IsCentrallyMaintained)
            {
                _ = sql.Append(haveWhere ? " AND " : " WHERE ").Append("o.IsCentrallyMaintained='N'");
                haveWhere = true;
            }

            if (AD_Client_ID >= 0)
            {
                _ = sql.Append(haveWhere ? " AND " : " WHERE ").Append("o.AD_Client_ID=").Append(AD_Client_ID);
            }

            _ = sql.Append(" ORDER BY t.").Append(keyColumn);
            //
            var parameters = new List<object?>();
            if (!isBaseLanguage)
            {
                parameters.Add(AD_Language);
            }

            var rows = 0;
            using (var pstmt = DB.PrepareStatement(sql.ToString(), parameters))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    var row = new XElement(XML_ROW_TAG);
                    row.SetAttributeValue(XML_ROW_ATTRIBUTE_ID, JdbcRead.GetInt(rs, 2).ToString());	//	KeyColumn
                    row.SetAttributeValue(XML_ROW_ATTRIBUTE_TRANSLATED, JdbcRead.GetString(rs, 1));	//	IsTranslated
                    foreach (var trlColumn in trlColumns)
                    {
                        var value = new XElement(XML_VALUE_TAG);
                        value.SetAttributeValue(XML_VALUE_ATTRIBUTE_COLUMN, trlColumn);
                        var origString = JdbcRead.GetString(rs, trlColumn + "O");			//	Original Value
                        origString ??= string.Empty;
                        var valueString = JdbcRead.GetString(rs, trlColumn);				//	Value
                        valueString ??= string.Empty;
                        value.SetAttributeValue(XML_VALUE_ATTRIBUTE_ORIGINAL, origString);
                        if (valueString.Contains('<') || valueString.Contains('>') || valueString.Contains('&'))
                        {
                            value.Add(new XCData(valueString));
                        }
                        else
                        {
                            value.Add(new XText(valueString));
                        }

                        row.Add(value);
                    }

                    root.Add(row);
                    rows++;
                }
            }

            log.Info("Records=" + rows
                + ", DTD=" + document.DocumentType
                + " - " + Trl_Table);
            //
            //	Output, wrapped with a writer (Java: OutputStreamWriter with "utf-8").
            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = " ",
                Encoding = new UTF8Encoding(false),
            };
            using (var writer = XmlWriter.Create(fileName, settings))
            {
                document.Save(writer);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql?.ToString() ?? "", e);
            return e.ToString();
        }

        return "";
    }

    /// <summary>
    /// The translated columns of a table (Java <c>getTrlColumns</c>): also decides whether the table is centrally maintained.
    /// </summary>
    /// <param name="Base_Table">the base table.</param>
    /// <returns>the column names.</returns>
    private string[] GetTrlColumns(string Base_Table)
    {
        m_IsCentrallyMaintained = false;
        var sql = "SELECT TableName FROM AD_Table t"
            + " INNER JOIN AD_Column c ON (c.AD_Table_ID=t.AD_Table_ID AND c.ColumnName='IsCentrallyMaintained') "
            + "WHERE t.TableName=? AND c.IsActive='Y'";
        var parameters = new List<object?> { Base_Table };
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                m_IsCentrallyMaintained = true;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        sql = "SELECT ColumnName "
            + "FROM AD_Column c"
            + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID) "
            + "WHERE t.TableName=?"
            + " AND c.AD_Reference_ID IN (10,14) "
            + "ORDER BY IsMandatory DESC, ColumnName";
        var list = new List<string>();
        parameters = [Base_Table + "_Trl"];
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var s = JdbcRead.GetString(rs, 1);
                if (s is not null)
                {
                    list.Add(s);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return list.ToArray();
    }

    /// <summary>
    /// Validates a language: the <c>AD_Language</c> record must exist, be active and be the base/system language, and the
    /// translation records are then maintained (Java <c>validateLanguage</c>).
    /// </summary>
    /// <param name="AD_Language">the language.</param>
    /// <returns><c>""</c> when validated, else the error message.</returns>
    public string ValidateLanguage(string AD_Language)
    {
        var sql = "SELECT * "
            + "FROM AD_Language "
            + "WHERE AD_Language=?";
        MLanguage? language = null;
        try
        {
            var parameters = new List<object?> { AD_Language };
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                language = new MLanguage(m_ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
            return e.ToString();
        }

        //	No AD_Language Record
        if (language is null)
        {
            log.Log(LogLevel.Severe, "Language does not exist: " + AD_Language);
            return "Language does not exist: " + AD_Language;
        }

        //	Language exists
        if (string.Equals(language.IsActive, "Y", StringComparison.Ordinal))
        {
            if (Language.IsBaseLanguage(language.AD_Language))
            {
                return "";
            }
        }
        else
        {
            log.Log(LogLevel.Severe, "Language not active or not system language: " + AD_Language);
            return "Language not active or not system language: " + AD_Language;
        }

        //	Validate Translation
        log.Info("Start Validating ... " + language);
        _ = language.Maintain(true);
        return "";
    }

    /// <summary>
    /// Imports or exports every <c>_Trl</c> table (Java <c>process</c>).
    /// </summary>
    /// <param name="directory">the directory.</param>
    /// <param name="AD_Language">the language.</param>
    /// <param name="mode"><c>import</c> or <c>export</c>.</param>
    private void Process(string directory, string AD_Language, string mode)
    {
        var sql = "SELECT Name, TableName "
            + "FROM AD_Table "
            + "WHERE TableName LIKE '%_Trl' "
            + "ORDER BY Name";
        var trlTables = new List<string>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var s = JdbcRead.GetString(rs, 2);
                if (s is not null)
                {
                    trlTables.Add(s);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        foreach (var table in trlTables)
        {
            if (mode == "import")
            {
                if (!Directory.Exists(directory))
                {
                    Console.WriteLine("The language cannot be imported from " + directory
                        + " as this directory does not exist.");
                    //	Java: System.exit(1) — the port returns instead of ending the client (see the class remarks).
                    return;
                }

                ImportTrl(directory, -1, AD_Language, table);
            }
            else if (mode == "export")
            {
                if (!Directory.Exists(directory))
                {
                    _ = Directory.CreateDirectory(directory);
                }

                if (!Directory.Exists(directory))
                {
                    Console.WriteLine("Cannot create directory " + directory + " to export the language to it.");
                    //	Java: System.exit(1) — the port returns instead of ending the client.
                    return;
                }

                ExportTrl(directory, -1, AD_Language, table);
            }
            else
            {
                Console.WriteLine("Just import and export are supported as modes.");
            }
        }
    }
}
