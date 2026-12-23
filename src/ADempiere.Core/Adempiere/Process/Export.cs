using System.Data.Common;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Export an XML document built from the export format of a record.
/// Port of <c>org.adempiere.process.Export</c> (410 lines).
/// </summary>
/// <remarks>
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>HashMap&lt;String,Integer&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of
/// string/int; <c>PreparedStatement</c> → <see cref="SqlStatement"/>; <c>ResultSet</c> →
/// <see cref="DbDataReader"/>.</item>
/// <item><c>org.w3c.dom.Document</c>/<c>Element</c>/<c>Text</c> → <see cref="XmlDocument"/>/
/// <see cref="XmlElement"/>/<see cref="XmlText"/>; <c>javax.xml.parsers.DocumentBuilderFactory</c>/
/// <c>DocumentBuilder.newDocument()</c> → an empty <see cref="XmlDocument"/> (the same empty DOM document the JAXP
/// factory produces, and <see cref="XmlDocument"/> preserves insignificant whitespace by default like JAXP does).</item>
/// <item><c>throws Exception</c>/<c>throws ParserConfigurationException</c>/<c>throws SQLException</c> have no C#
/// counterpart and are not declared; the Java code throws plain <see cref="Exception"/> objects with a message, which
/// is kept.</item>
/// <item><see cref="SqlStatement"/> binds its parameters when it is prepared, so Java's
/// <c>pstmt = DB.prepareStatement(sql, trxName); pstmt.setInt(1, value)</c> becomes one
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> call with the parameter array.</item>
/// <item><c>ResultSet.getObject(String)</c> is <see cref="GetObject"/>: the column ordinal is resolved with
/// <see cref="DbDataReader.GetOrdinal(string)"/> (which throws for an unknown column, as JDBC does) and
/// <see cref="DbDataReader.IsDBNull(int)"/> turns a SQL NULL into <see langword="null"/>, which is what JDBC returns.</item>
/// <item><c>ResultSet.getInt(String)</c> is <see cref="DbDataReader.GetInt32(int)"/> over the same resolved ordinal.</item>
/// <item>Java's DOM writes a <see langword="null"/> comment/description as an exception; the port keeps the dereference
/// with the null-forgiving operator at the same points (<c>createComment(exportFormat.getDescription())</c>,
/// <c>createElement(formatLine.getValue())</c>).</item>
/// <item>The generated <c>X_EXP_FormatLine.TYPE_*</c> constants are not declared by the ported generated class; they are
/// declared here with the same values ("E", "A", "M") - the same substitution the sibling port
/// <c>Adempiere.Process.ExportHelper</c> documents. <c>MEXPFormatLine.isMandatory()</c> is likewise not declared by the
/// ported generated class, so <c>Get_ValueAsBoolean(X_EXP_FormatLine.COLUMNNAME_IsMandatory)</c> reproduces its body.</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</item>
/// </list>
/// <para>Omitted members:</para>
/// <list type="bullet">
/// <item>The three commented-out <c>SimpleDateFormat</c> fields (<c>m_dateTimeFormat</c>, <c>m_dateFormat</c>,
/// <c>m_customDateFormat</c>) and the commented-out date/date-time conversion blocks inside
/// <see cref="GenerateExportFormat"/>: they are Java comments, not code.</item>
/// <item><c>increaseVariable(HashMap, String)</c>: it is annotated <c>@SuppressWarnings("unused")</c> and is never
/// called, so no caller exists to keep it alive. The <c>variableMap</c> parameter it would use is kept on
/// <see cref="GenerateExportFormat"/> because it is part of the recursive signature (Java never reads or writes it
/// either, apart from the commented-out calls).</item>
/// <item>The <c>elementHasValue</c> local: Java declares it <c>@SuppressWarnings("unused")</c> and only ever assigns it.</item>
/// <item>The <c>p_AD_Table_ID</c> field: Java copies the <c>AD_Table_ID</c> process parameter into it and never reads
/// it, so the field and its assignment are omitted; the parameter branch is kept (as an empty statement) so the
/// parameter is still recognized and not reported as unknown.</item>
/// <item>The large commented-out EDI processor blocks and the commented-out date conversion blocks: Java comments.</item>
/// </list>
/// </remarks>
public class Export : SvrProcess
{
    /// <summary>Total segments variable name (Java's <c>TOTAL_SEGMENTS</c>).</summary>
    private const string TOTAL_SEGMENTS = "${totalSegments}";

    /// <summary>Format line type: XML element (Java <c>X_EXP_FormatLine.TYPE_XMLElement</c>).</summary>
    private const string TYPE_XMLElement = "E";

    /// <summary>Format line type: XML attribute (Java <c>X_EXP_FormatLine.TYPE_XMLAttribute</c>).</summary>
    private const string TYPE_XMLAttribute = "A";

    /// <summary>Format line type: embedded export format (Java <c>X_EXP_FormatLine.TYPE_EmbeddedEXPFormat</c>).</summary>
    private const string TYPE_EmbeddedEXPFormat = "M";

    /// <summary>Client Parameter.</summary>
    private int p_AD_Client_ID;

    /// <summary>Record ID.</summary>
    private int p_Record_ID;

    /// <summary>
    /// XML Document.
    /// </summary>
    /// <remarks>
    /// Java initializes the field to <see langword="null"/> and only dereferences it after
    /// <see cref="CreateNewDocument"/> assigned it; it is declared with a <c>null!</c> initializer (the port convention,
    /// see <c>Adempiere.Process.ExportHelper</c>) so the Java state is kept without nullable-dereference noise.
    /// </remarks>
    private XmlDocument outDocument = null!;

    /// <summary>Table ID.</summary>
    private int AD_Table_ID;

    /// <summary>
    /// Get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        p_Record_ID = GetRecord_ID();
        if (p_AD_Client_ID == 0)
        {
            p_AD_Client_ID = Env.GetAD_Client_ID(GetCtx());
        }

        AD_Table_ID = GetTable_ID();

        // C_Invoice; AD_Table_ID = 318
        var sb = new StringBuilder("AD_Table_ID=").Append(AD_Table_ID);
        sb.Append("; Record_ID=").Append(GetRecord_ID());
        //	Parameter
        ProcessInfoParameter[] parameterList = GetParameter();
        foreach (var parameter in parameterList)
        {
            var name = parameter.GetParameterName();
            if (parameter.GetParameter() is null)
            {
                //  Java has an empty statement here.
            }
            else if (string.Equals(name, "AD_Table_ID", StringComparison.Ordinal))
            {
                //  Java stores the parameter in p_AD_Table_ID and never reads it; the field is omitted (see remarks).
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        //
        log.Info(sb.ToString());
    }

    /// <summary>
    /// Create new Document.
    /// </summary>
    /// <returns>The empty DOM document.</returns>
    /// <remarks>
    /// Java declares <c>throws ParserConfigurationException</c>; the platform XML document has no counterpart exception,
    /// so none is declared (the same substitution the sibling port <c>Adempiere.Process.ExportHelper</c> documents).
    /// </remarks>
    private XmlDocument CreateNewDocument()
    {
        return new XmlDocument();
    }

    /// <summary>
    /// Process - Generate Export Format.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        outDocument = CreateNewDocument();

        var client = MClient.Get(GetCtx(), p_AD_Client_ID);
        log.Info(client.ToString());
        // TODO - get proper Export Format!
        const int EXP_Format_ID = 1000000;

        var table = MTable.Get(GetCtx(), AD_Table_ID)!;
        log.Info("Table = " + table);
        //  Java dereferences table.getPO(...) immediately (a NullPointerException when the table has no PO class).
        var po = table.GetPO(p_Record_ID, Get_TrxName())!;

        if (po.Get_KeyColumns().Length > 1 || po.Get_KeyColumns().Length < 1)
        {
            throw new Exception(Msg.GetMsg(GetCtx(), "ExportMultiColumnNotSupported"));
        }

        var exportFormat = new MEXPFormat(GetCtx(), EXP_Format_ID, Get_TrxName());

        var sql = new StringBuilder("SELECT * ")
            .Append("FROM ").Append(table.GetTableName()).Append(" ")
            .Append("WHERE ").Append(po.Get_KeyColumns()[0]).Append("=?");

        //  Java uses the non-short-circuit & operator; both sides are evaluated the same way here.
        if (exportFormat.WhereClause is not null & !"".Equals(exportFormat.WhereClause))
        {
            sql.Append(" AND ").Append(exportFormat.WhereClause);
        }

        DbDataReader? rs = null;
        SqlStatement? pstmt = null;
        try
        {
            pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { p_Record_ID }, Get_TrxName());
            rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                var variableMap = new Dictionary<string, int> { { TOTAL_SEGMENTS, 1 } };

                var rootElement = outDocument.CreateElement(exportFormat.Value!);
                rootElement.AppendChild(outDocument.CreateComment(exportFormat.Description!));
                outDocument.AppendChild(rootElement);
                GenerateExportFormat(rootElement, exportFormat, rs, po, p_Record_ID, variableMap);
            }
        }
        finally
        {
            //  Java's finally closes both and swallows the SQLException of the close calls.
            rs?.Dispose();
            pstmt?.Dispose();
        }

        AddLog(0, null, null, Msg.GetMsg(GetCtx(), "ExportProcessResult") + "\n" + outDocument.ToString());
        return outDocument.ToString();
    }

    /*
     * Trifon Generate Export Format process; RESULT =
     * <C_Invoice>
     *   <DocumentNo>101</DocumentNo>
     * </C_Invoice>
     */

    /// <summary>
    /// Generate the export format of one record.
    /// </summary>
    /// <param name="rootElement">Root element.</param>
    /// <param name="exportFormat">Export format.</param>
    /// <param name="rs">Record being exported.</param>
    /// <param name="masterPO">Master PO.</param>
    /// <param name="masterID">Master record ID.</param>
    /// <param name="variableMap">Variable map (never read or written, as in Java).</param>
    /// <remarks>Java declares <c>throws SQLException, Exception</c>; C# declares neither.</remarks>
    private void GenerateExportFormat(XmlElement rootElement, MEXPFormat exportFormat, DbDataReader rs, PO masterPO,
        int masterID, Dictionary<string, int> variableMap)
    {
        var formatLines = exportFormat.GetFormatLines();

        foreach (var formatLine in formatLines)
        {
            if (TYPE_XMLElement.Equals(formatLine.Type, StringComparison.Ordinal))
            {
                // process single XML Attribute
                // Create new element
                var newElement = outDocument.CreateElement(formatLine.Value!);

                if (formatLine.AD_Column_ID == 0)
                {
                    throw new Exception(Msg.GetMsg(GetCtx(), "EXPColumnMandatory"));
                }

                var column = MColumn.Get(GetCtx(), formatLine.AD_Column_ID);
                if (column is null)
                {
                    throw new Exception(Msg.GetMsg(GetCtx(), "EXPColumnMandatory"));
                }

                if (column.IsVirtualColumn())
                {
                    log.Info("This is Virtual Column!");
                }
                else
                {
                    //  Java has an empty statement here.
                }

                //log.info("["+column.getColumnName()+"]");

                object? value = GetObject(rs, column.GetColumnName()!);
                string? valueString = null;
                if (value is not null)
                {
                    valueString = value.ToString();
                }
                else
                {
                    if (formatLine.Get_ValueAsBoolean(X_EXP_FormatLine.COLUMNNAME_IsMandatory))
                    {
                        throw new Exception(Msg.GetMsg(GetCtx(), "EXPFieldMandatory"));
                    }
                }

                log.Info("EXP Field - column=[" + column.GetColumnName() + "]; value=" + value);
                if (valueString is not null && !"".Equals(valueString) && !"null".Equals(valueString))
                {
                    XmlText newText = outDocument.CreateTextNode(valueString);
                    newElement.AppendChild(newText);
                    rootElement.AppendChild(newElement);
                }
                else
                {
                    // Empty field.
                }
            }
            else if (TYPE_XMLAttribute.Equals(formatLine.Type, StringComparison.Ordinal))
            {
                // process single XML Attribute
                if (formatLine.AD_Column_ID == 0)
                {
                    throw new Exception(Msg.GetMsg(GetCtx(), "EXPColumnMandatory"));
                }

                var column = MColumn.Get(GetCtx(), formatLine.AD_Column_ID);
                if (column is null)
                {
                    throw new Exception(Msg.GetMsg(GetCtx(), "EXPColumnMandatory"));
                }

                if (column.IsVirtualColumn())
                {
                    log.Info("This is Virtual Column!");
                }
                else
                {
                    //  Java has an empty statement here.
                }

                //log.info("["+column.getColumnName()+"]");

                object? value = GetObject(rs, column.GetColumnName()!);
                string? valueString = null;
                if (value is not null)
                {
                    valueString = value.ToString();
                }
                else
                {
                    if (formatLine.Get_ValueAsBoolean(X_EXP_FormatLine.COLUMNNAME_IsMandatory))
                    {
                        throw new Exception(Msg.GetMsg(GetCtx(), "EXPFieldMandatory"));
                    }
                }

                log.Info("EXP Field - column=[" + column.GetColumnName() + "]; value=" + value);
                if (valueString is not null && !"".Equals(valueString) && !"null".Equals(valueString))
                {
                    rootElement.SetAttribute(formatLine.Value!, valueString);
                }
                else
                {
                    // Empty field.
                }
            }
            else if (TYPE_EmbeddedEXPFormat.Equals(formatLine.Type, StringComparison.Ordinal))
            {
                // process Embedded Export Format

                var embeddedFormat_ID = formatLine.EXP_EmbeddedFormat_ID;
                var embeddedFormat = new MEXPFormat(GetCtx(), embeddedFormat_ID, Get_TrxName());

                var tableEmbedded = MTable.Get(GetCtx(), embeddedFormat.AD_Table_ID)!;
                log.Info("Table Embedded = " + tableEmbedded);
                var sql = new StringBuilder("SELECT * ")
                    .Append("FROM ").Append(tableEmbedded.GetTableName()).Append(" ")
                    .Append("WHERE ").Append(masterPO.Get_KeyColumns()[0]).Append("=?");
                //+ "WHERE " + po.get_WhereClause(false)
                if (embeddedFormat.WhereClause is not null & !"".Equals(embeddedFormat.WhereClause))
                {
                    sql.Append(" AND ").Append(embeddedFormat.WhereClause);
                }

                DbDataReader? rsEmbedded = null;
                SqlStatement? pstmt = null;
                try
                {
                    pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { masterID }, Get_TrxName());
                    rsEmbedded = pstmt.ExecuteReader();
                    var idColumnName = tableEmbedded.GetTableName()! + "_ID";
                    while (rsEmbedded.Read())
                    {
                        //System.out.println("Trifon - tableEmbedded.getTableName()_ID = "+ tableEmbedded.getTableName() + "_ID");
                        var embeddedID = rsEmbedded.GetInt32(rsEmbedded.GetOrdinal(idColumnName));
                        //  Java dereferences getPO(...) immediately.
                        PO poEmbedded = tableEmbedded.GetPO(embeddedID, Get_TrxName())!;

                        var embeddedElement = outDocument.CreateElement(formatLine.Value!);
                        embeddedElement.AppendChild(outDocument.CreateComment(formatLine.Description!));
                        GenerateExportFormat(embeddedElement, embeddedFormat, rsEmbedded, poEmbedded, embeddedID,
                            variableMap);
                        rootElement.AppendChild(embeddedElement);
                    }
                }
                finally
                {
                    //  Java's finally closes both and swallows the SQLException of the close calls.
                    rsEmbedded?.Dispose();
                    pstmt?.Dispose();
                }
            }
            else
            {
                throw new Exception(Msg.GetMsg(GetCtx(), "EXPUnknownLineType"));
            }
        }
    }

    /// <summary>
    /// Java's <c>ResultSet.getObject(String)</c>: reads a column by name and maps SQL NULL to <see langword="null"/>.
    /// </summary>
    /// <param name="rs">Result set.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The column value, or <see langword="null"/>.</returns>
    /// <remarks>
    /// <see cref="DbDataReader.GetOrdinal(string)"/> throws for an unknown column name, which is where JDBC throws as
    /// well; Java's <c>getObject(null)</c> exception has the same fate through the ordinal lookup.
    /// </remarks>
    private static object? GetObject(DbDataReader rs, string columnName)
    {
        var ordinal = rs.GetOrdinal(columnName);
        return rs.IsDBNull(ordinal) ? null : rs.GetValue(ordinal);
    }
}
