using System.Globalization;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Export helper of the XML replication (RPL).
/// Port of <c>org.adempiere.process.rpl.exp.ExportHelper</c> (595 lines).
/// </summary>
/// <remarks>
/// Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?;
/// <c>HashMap&lt;String,Integer&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of string/int; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>java.sql.SQLException</c> and
/// <c>throws Exception</c> have no C# counterpart and are not declared; <c>org.w3c.dom.Document</c>/<c>Element</c>/
/// <c>Text</c> → <see cref="XmlDocument"/>/<see cref="XmlElement"/>/<see cref="XmlText"/>; Java's boxed
/// <c>Integer</c> parameters are non-null at every call site and are ported as <see cref="int"/>.
/// <para>
/// Substitutions for classes/members that are not on disk:
/// <list type="bullet">
/// <item><c>javax.xml.parsers.DocumentBuilderFactory</c>/<c>DocumentBuilder</c> → <see cref="XmlDocument"/>: a JAXP
/// <c>newDocument()</c> and <see cref="XmlDocument"/> are both the empty DOM document of the platform (neither preserves
/// insignificant whitespace by default).</item>
/// <item><c>org.adempiere.process.rpl.WrapperUtil</c>, <c>IExportProcessor</c> and <c>IExportProcessorAsWrapper</c> are not
/// ported (only the marker <c>IExportProcessorDefinition</c> exists). The two <c>isAssignableFrom</c> branches of
/// <see cref="ExportRecord(PO, int, string?, int, int)"/> are therefore omitted: the wrapper delegation
/// (<c>WrapperUtil.exportRecord(...)</c>) and the final <c>IExportProcessor.process(ctx, processor, document, trx)</c> call.
/// The processor instance is still created, so a misconfigured <c>EXP_Processor_Type</c> fails at the same point Java does.</item>
/// <item><c>Adempiere.getImplementationVersion()</c> is not ported; the executing assembly's informational version is used
/// instead (the substitution established by <c>SignDatabaseBuild</c>).</item>
/// <item><c>Query.list()</c> over a table whose PO class is only known at run time cannot use the port's generic
/// <c>Query.List&lt;T&gt;</c> (<c>T</c> would be the abstract <see cref="PO"/>); <see cref="GetPOList"/> executes the same
/// SELECT and materializes each row with <see cref="MTable.GetPO(System.Data.Common.DbDataReader, string?)"/>.</item>
/// <item><c>Query.setApplyAccessFilter(true)</c> is not implemented by the ported <c>Query</c> (documented gap of that
/// class), so the affected statements are issued without the access filter — the same SQL the Java code asks for when the
/// filter is disabled.</item>
/// <item><c>MEXPFormatLine.isMandatory()</c> (a generated helper of the Java model) is not declared by the ported generated
/// class; <c>Get_ValueAsBoolean(X_EXP_FormatLine.COLUMNNAME_IsMandatory)</c> reproduces its body.</item>
/// <item>The generated <c>X_EXP_FormatLine.TYPE_*</c> constants are not declared by the ported generated class; they are
/// declared here with the same values ("E", "A", "M", "R").</item>
/// <item><c>java.text.SimpleDateFormat</c> → the ported <see cref="SimpleDateFormat"/>; <c>Timestamp.valueOf(String)</c> →
/// <see cref="DateTime.Parse(string, IFormatProvider)"/> (Java's conversion accepts only the JDBC form
/// <c>yyyy-MM-dd HH:mm:ss[.f]</c>, while <see cref="DateTime.Parse(string, IFormatProvider)"/> is lenient);
/// <c>Base64.encodeBase64</c> (commons-codec) →
/// <see cref="Convert.ToBase64String(byte[])"/> and <c>new String(bytes)</c> → the base64 text itself (that method returns
/// ASCII base64, which is what the Java conversion produced for the default charset).</item>
/// <item>Java's <c>Document.toString()</c> is <c>Object.toString()</c> (the DOM implementations do not override it), so the
/// String returned by the export overloads is an implementation identity string, not markup. <see cref="object.ToString"/>
/// on <see cref="XmlDocument"/> keeps that same non-XML shape.</item>
/// <item>Java's unused locals are not reproduced: <c>elementHasValue</c> (declared <c>@SuppressWarnings("unused")</c> and
/// only ever assigned) is omitted, and the <c>variableMap</c> parameter is kept because it is part of the recursive
/// signature but is never read or written in Java either. The <c>where</c> argument of
/// <see cref="ExportRecord(MEXPFormat, string?, int, string?, int)"/> is likewise ignored by Java (it queries
/// <c>exportFormat.getWhereClause()</c>).</item>
/// </list>
/// </para>
/// </remarks>
public class ExportHelper
{
    /// <summary>Format line type: XML element (Java <c>X_EXP_FormatLine.TYPE_XMLElement</c>).</summary>
    private const string TYPE_XMLElement = "E";

    /// <summary>Format line type: XML attribute (Java <c>X_EXP_FormatLine.TYPE_XMLAttribute</c>).</summary>
    private const string TYPE_XMLAttribute = "A";

    /// <summary>Format line type: embedded export format (Java <c>X_EXP_FormatLine.TYPE_EmbeddedEXPFormat</c>).</summary>
    private const string TYPE_EmbeddedEXPFormat = "M";

    /// <summary>Format line type: referenced export format (Java <c>X_EXP_FormatLine.TYPE_ReferencedEXPFormat</c>).</summary>
    private const string TYPE_ReferencedEXPFormat = "R";

    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(ExportHelper));

    /// <summary>XML Document.</summary>
    /// <remarks>
    /// Java initializes this field to <see langword="null"/> and only dereferences it after
    /// <see cref="CreateNewDocument"/> assigned it; it is declared non-nullable with a <c>null!</c> initializer (the
    /// <c>SvrProcess</c> convention), so the Java state is kept without nullable-dereference noise.
    /// </remarks>
    private XmlDocument outDocument = null!;

    /// <summary>Custom Date Format.</summary>
    private SimpleDateFormat? customDateFormat;

    /// <summary>Client.</summary>
    private readonly int clientId = -1;

    /// <summary>Replication Strategy.</summary>
    private readonly MReplicationStrategy? replicationStrategy;

    /// <summary>
    /// Creates the helper for a client and replication strategy.
    /// </summary>
    /// <param name="client">Client.</param>
    /// <param name="replicationStrategy">Replication strategy.</param>
    public ExportHelper(MClient client, MReplicationStrategy replicationStrategy)
    {
        clientId = client.GetAD_Client_ID();
        this.replicationStrategy = replicationStrategy;
    }

    /// <summary>
    /// Export Helper constructor.
    /// </summary>
    /// <param name="ctx">Context (unused in Java as well).</param>
    /// <param name="clientId">Client id.</param>
    public ExportHelper(IDictionary<string, object?> ctx, int clientId)
    {
        this.clientId = clientId;
    }

    /// <summary>
    /// Process - Generate Export Format from document event.
    /// </summary>
    /// <param name="po">PO.</param>
    /// <param name="document">Replication document.</param>
    /// <param name="replicationEvent">Replication event.</param>
    /// <returns>Info.</returns>
    public string ExportRecord(PO po, MReplicationDocument document, int replicationEvent)
        => ExportRecord(po, MReplicationStrategy.REPLICATION_DOCUMENT, document.ReplicationType, replicationEvent,
            document.EXP_Format_ID);

    /// <summary>
    /// Process - Generate Export Format from document event.
    /// </summary>
    /// <param name="po">PO.</param>
    /// <param name="table">Replication table.</param>
    /// <param name="replicationEvent">Replication event.</param>
    /// <returns>Info.</returns>
    public string ExportRecord(PO po, MReplicationTable table, int replicationEvent)
        => ExportRecord(po, MReplicationStrategy.REPLICATION_TABLE, table.ReplicationType, replicationEvent,
            table.EXP_Format_ID);

    /// <summary>
    /// Process - Generate Export Format. Old Compatibility.
    /// </summary>
    /// <param name="po">PO.</param>
    /// <param name="replicationMode">Replication mode.</param>
    /// <param name="replicationType">Replication type.</param>
    /// <param name="replicationEvent">Replication event.</param>
    /// <returns>Info.</returns>
    public string ExportRecord(PO po, int replicationMode, string? replicationType, int replicationEvent)
        => ExportRecord(po, replicationMode, replicationType, replicationEvent, 0);

    /// <summary>
    /// Process - Generate Export Format.
    /// </summary>
    /// <param name="po">PO.</param>
    /// <param name="replicationMode">Replication mode.</param>
    /// <param name="replicationType">Replication type.</param>
    /// <param name="replicationEvent">Replication event.</param>
    /// <param name="optionalExportFormatId">Optional export format.</param>
    /// <returns>Info.</returns>
    public string ExportRecord(PO po, int replicationMode, string? replicationType, int replicationEvent,
        int optionalExportFormatId)
    {
        var client = MClient.Get(po.GetCtx(), clientId);
        s_log.Info("Client = " + client.ToString());

        s_log.Info("po.getAD_Org_ID() = " + po.GetAD_Org_ID());

        s_log.Info("po.get_TrxName() = " + po.Get_TrxName());
        if (po.Get_TrxName() is null || po.Get_TrxName()!.Length == 0)
        {
            po.Set_TrxName("exportRecord");
        }

        s_log.Info("Table = " + po.Get_TableName());

        if (po.Get_KeyColumns().Length < 1)
        {
            throw new Exception(Msg.GetMsg(po.GetCtx(), "ExportNoneColumnKeyNotSupported")); //TODO: Create Message.
        }
        //
        var version = GetImplementationVersion();
        MEXPFormat? exportFormat = null;
        if (optionalExportFormatId != 0)
        {
            exportFormat = MEXPFormat.Get(po.GetCtx(), optionalExportFormatId, po.Get_TrxName());
        }

        //	Validate null
        if (exportFormat is null
            || exportFormat.EXP_Format_ID == 0)
        {
            exportFormat = MEXPFormat.GetFormatByAD_Client_IDAD_Table_IDAndVersion(po.GetCtx(), clientId,
                po.Get_Table_ID(), version, po.Get_TrxName());
        }

        s_log.Fine("exportFormat = " + exportFormat);
        if (exportFormat is null
            || exportFormat.EXP_Format_ID == 0)
        {
            // Fall back to System Client
            var systemClient = MClient.Get(po.GetCtx(), 0);
            s_log.Log(LogLevel.All, "SYSTEM client = " + systemClient.ToString());
            exportFormat = MEXPFormat.GetFormatByAD_Client_IDAD_Table_IDAndVersion(po.GetCtx(), 0, po.Get_Table_ID(),
                version, po.Get_TrxName());

            if (exportFormat is null || exportFormat.EXP_Format_ID == 0)
            {
                throw new Exception(Msg.GetMsg(po.GetCtx(), "EXPFormatNotFound"));
            }
        }

        var mExportProcessor = new MEXPProcessor(po.GetCtx(), replicationStrategy!.EXP_Processor_ID, po.Get_TrxName());
        s_log.Fine("ExportProcessor = " + mExportProcessor);
        var expProcessorType = new MEXPProcessorType(po.GetCtx(), mExportProcessor.EXP_Processor_Type_ID,
            po.Get_TrxName());
        //	Java: IExportProcessorDefinition processorInstance = expProcessorType.getProcessorInstance(); followed by the
        //	IExportProcessorAsWrapper / IExportProcessor branches (see the gap note below). The instance is still created.
        expProcessorType.GetProcessorInstance();
        //	Export based on wrapper
        //	Documented gap: Java returns WrapperUtil.exportRecord(po, client, replicationMode, replicationType,
        //	replicationEvent, replicationStrategy, exportFormat) when the instance is an IExportProcessorAsWrapper;
        //	WrapperUtil and that interface are not on disk.
        //	else
        outDocument = CreateNewDocument();

        var variableMap = new Dictionary<string, int>();

        var rootElement = outDocument.CreateElement(exportFormat.Value!);
        if (exportFormat.Description is not null && !"".Equals(exportFormat.Description))
        {
            rootElement.AppendChild(outDocument.CreateComment(exportFormat.Description!));
        }

        rootElement.SetAttribute("AD_Client_Value", client.Value!);
        rootElement.SetAttribute("Version", exportFormat.Version!);
        rootElement.SetAttribute("ReplicationMode", replicationMode.ToString(CultureInfo.InvariantCulture));
        rootElement.SetAttribute("ReplicationType", replicationType!);
        rootElement.SetAttribute("ReplicationEvent", replicationEvent.ToString(CultureInfo.InvariantCulture));
        outDocument.AppendChild(rootElement);
        GenerateExportFormat(rootElement, exportFormat, po, po.GetID(), variableMap);
        //	Export
        //	Documented gap: Java calls
        //	((IExportProcessor)processorInstance).process(po.getCtx(), mExportProcessor, outDocument,
        //	Trx.get(po.get_TrxName(), false)) when the instance is an IExportProcessor; that interface is not on disk.
        //	Java's Object.toString() never returns null, hence the null-forgiving operator.
        return outDocument.ToString()!;
    }

    /// <summary>
    /// Process - Generate Export Format.
    /// </summary>
    /// <param name="exportFormat">Export format.</param>
    /// <param name="where">Where clause (ignored by Java, which uses <c>exportFormat.getWhereClause()</c>).</param>
    /// <param name="replicationMode">Replication mode.</param>
    /// <param name="replicationType">Replication type.</param>
    /// <param name="replicationEvent">Replication event.</param>
    /// <returns>The document of the last exported record (Java's field semantics), or <see langword="null"/> when no record
    /// matches.</returns>
    public XmlDocument? ExportRecord(MEXPFormat exportFormat, string? where, int replicationMode, string? replicationType,
        int replicationEvent)
    {
        var client = MClient.Get(exportFormat.GetCtx(), clientId);
        var table = MTable.Get(exportFormat.GetCtx(), exportFormat.AD_Table_ID)!;
        s_log.Info("Table = " + table);

        //	Java: new Query(exportFormat.getCtx(), table.getTableName(), exportFormat.getWhereClause(), ...)
        //		.setOnlyActiveRecords(true).list();
        var records = GetPOList(table, exportFormat.WhereClause, null, true, exportFormat.Get_TrxName());

        foreach (var po in records)
        {
            s_log.Info("Client = " + client.ToString());
            s_log.Finest("po.getAD_Org_ID() = " + po.GetAD_Org_ID());
            s_log.Finest("po.get_TrxName() = " + po.Get_TrxName());
            if (po.Get_TrxName() is null || po.Get_TrxName()!.Length == 0)
            {
                po.Set_TrxName("exportRecord");
            }

            if (po.Get_KeyColumns().Length < 1)
            {
                throw new Exception(Msg.GetMsg(po.GetCtx(), "ExportNoneColumnKeyNotSupported")); //TODO: Create Message.
            }

            outDocument = CreateNewDocument();

            var variableMap = new Dictionary<string, int>();
            var rootElement = outDocument.CreateElement(exportFormat.Value!);
            if (exportFormat.Description is not null && !"".Equals(exportFormat.Description))
            {
                rootElement.AppendChild(outDocument.CreateComment(exportFormat.Description!));
            }

            rootElement.SetAttribute("AD_Client_Value", client.Value!);
            rootElement.SetAttribute("Version", exportFormat.Version!);
            rootElement.SetAttribute("ReplicationMode", replicationMode.ToString(CultureInfo.InvariantCulture));
            rootElement.SetAttribute("ReplicationType", replicationType!);
            rootElement.SetAttribute("ReplicationEvent", replicationEvent.ToString(CultureInfo.InvariantCulture));
            outDocument.AppendChild(rootElement);
            GenerateExportFormat(rootElement, exportFormat, po, po.GetID(), variableMap);
        }// finish record read

        return outDocument;
    }

    /// <summary>
    /// Trifon Generate Export Format process; result =
    /// &lt;C_Invoice&gt;
    ///   &lt;DocumentNo&gt;101&lt;/DocumentNo&gt;
    /// &lt;/C_Invoice&gt;
    /// </summary>
    /// <param name="rootElement">Root element.</param>
    /// <param name="exportFormat">Export format.</param>
    /// <param name="masterPO">Master PO.</param>
    /// <param name="masterID">Master record id.</param>
    /// <param name="variableMap">Variable map (never read or written, as in Java).</param>
    private void GenerateExportFormat(XmlElement rootElement, MEXPFormat exportFormat, PO masterPO, int masterID,
        Dictionary<string, int> variableMap)
    {
        ICollection<MEXPFormatLine> formatLines = exportFormat.GetFormatLines();

        foreach (var formatLine in formatLines)
        {
            if (TYPE_XMLElement.Equals(formatLine.Type, StringComparison.Ordinal))
            {
                // process single XML Attribute
                // Create new element
                var newElement = outDocument.CreateElement(formatLine.Value!);
                s_log.Info("Format Line Search key: " + formatLine.Value);
                if (formatLine.AD_Column_ID == 0)
                {
                    throw new Exception(Msg.GetMsg(masterPO.GetCtx(), "EXPColumnMandatory"));
                }

                var column = MColumn.Get(masterPO.GetCtx(), formatLine.AD_Column_ID);
                if (column is null)
                {
                    throw new Exception(Msg.GetMsg(masterPO.GetCtx(), "EXPColumnMandatory"));
                }

                if (column.IsVirtualColumn())
                {
                    s_log.Info("This is Virtual Column!");
                }

                //s_log.Info("["+column.getColumnName()+"]");

                var value = masterPO.Get_Value(column.GetColumnName());
                string? valueString = null;
                if (value is not null)
                {
                    valueString = value.ToString();
                }
                else
                {
                    //  Could remove this exception and create empty XML Element when column do not have value.
                    //if (formatLine.isMandatory())
                    //{
                    //    throw new Exception(Msg.getMsg (masterPO.getCtx(), "EXPFieldMandatory"));
                    //}
                }

                if (column.GetAD_Reference_ID() == DisplayType.Date)
                {
                    if (valueString is not null)
                    {
                        if (formatLine.DateFormat is not null && !"".Equals(formatLine.DateFormat))
                        {
                            customDateFormat = new SimpleDateFormat(formatLine.DateFormat!); // "MM/dd/yyyy"

                            valueString = customDateFormat!.Format(DateTime.Parse(valueString, CultureInfo.InvariantCulture));
                            newElement.SetAttribute("DateFormat", customDateFormat!.ToPattern()); // Add "DateForamt attribute"
                        }
                        else
                        {
                            newElement.SetAttribute("DateFormat", valueString);
                        }
                    }
                }
                else if (column.GetAD_Reference_ID() == DisplayType.DateTime)
                {
                    if (valueString is not null)
                    {
                        if (formatLine.DateFormat is not null && !"".Equals(formatLine.DateFormat))
                        {
                            customDateFormat = new SimpleDateFormat(formatLine.DateFormat!); // "MM/dd/yyyy"
                            valueString = customDateFormat!.Format(DateTime.Parse(valueString, CultureInfo.InvariantCulture));
                            newElement.SetAttribute("DateFormat", customDateFormat!.ToPattern()); // Add "DateForamt attribute"
                        }
                        else
                        {
                            newElement.SetAttribute("DateFormat", valueString);
                        }
                    }
                }
                else if (column.GetAD_Reference_ID() == DisplayType.Image     // TODO - Trifon - Handle Binary and Image data
                         //	|| column.getAD_Reference_ID() == DisplayType.Binary
                        )
                {
                    if (value is not null)
                    {
                        var imageId = (int)value;
                        // Read AD_Image
                        MImage? image;
                        image = new MImage(masterPO.GetCtx(), imageId, null); //image = MImage.get(masterPO.getCtx(), imageId);

                        if (image.AD_Image_ID > 0)
                        {
                            newElement.SetAttribute("id", image.AD_Image_ID.ToString(CultureInfo.InvariantCulture));

                            var nameElement = outDocument.CreateElement("Name");
                            var nameText = outDocument.CreateTextNode(image.Name!);
                            nameElement.AppendChild(nameText);
                            newElement.AppendChild(nameElement);

                            if (image.Description is not null && image.Description.Length > 0)
                            {
                                var descriptionElement = outDocument.CreateElement("Description");
                                var newDesc = outDocument.CreateTextNode(image.Description!);
                                descriptionElement.AppendChild(newDesc);
                                newElement.AppendChild(descriptionElement);
                            }

                            if (image.ImageURL is not null && image.ImageURL.Length > 0)
                            {
                                var imageURLElement = outDocument.CreateElement("ImageURL");
                                var newImageUrl = outDocument.CreateTextNode(image.ImageURL!);
                                imageURLElement.AppendChild(newImageUrl);
                                newElement.AppendChild(imageURLElement);
                            }

                            if (image.GetBinaryData() is not null && image.GetBinaryData()!.Length > 0)
                            {
                                var binaryDataElement = outDocument.CreateElement("BinaryData");
                                var encodedString = Convert.ToBase64String(image.GetBinaryData()!);
                                //System.out.println("encodedBytes " + valueString);
                                //byte[] decodedBytes = Base64.decodeBase64(encodedBytes);
                                //System.out.println("decodedBytes " + new String(decodedBytes));

                                var encodedText = outDocument.CreateTextNode(encodedString);
                                binaryDataElement.AppendChild(encodedText);
                                newElement.AppendChild(binaryDataElement);
                            }
                        }
                    }
                }

                s_log.Info("EXP Field - column=[" + column.GetColumnName() + "]; value=" + value);
                if (valueString is not null && !"".Equals(valueString) && !"null".Equals(valueString))
                {
                    if (column.GetAD_Reference_ID() == DisplayType.Image)
                    {
                        // already added
                    }
                    else
                    {
                        var newText = outDocument.CreateTextNode(valueString);
                        newElement.AppendChild(newText);
                    }

                    rootElement.AppendChild(newElement);
                }
                else
                {
                    // Empty field.
                    if (formatLine.Get_ValueAsBoolean(X_EXP_FormatLine.COLUMNNAME_IsMandatory))
                    {
                        var newText = outDocument.CreateTextNode("");
                        newElement.AppendChild(newText);
                        rootElement.AppendChild(newElement);
                    }
                }
            }
            else if (TYPE_XMLAttribute.Equals(formatLine.Type, StringComparison.Ordinal))
            {
                // process single XML Attribute
                if (formatLine.AD_Column_ID == 0)
                {
                    throw new Exception(Msg.GetMsg(masterPO.GetCtx(), "EXPColumnMandatory"));
                }

                var column = MColumn.Get(masterPO.GetCtx(), formatLine.AD_Column_ID);
                if (column is null)
                {
                    throw new Exception(Msg.GetMsg(masterPO.GetCtx(), "EXPColumnMandatory"));
                }

                if (column.IsVirtualColumn())
                {
                    s_log.Info("This is Virtual Column!");
                }

                //s_log.Info("["+column.getColumnName()+"]");

                var value = masterPO.Get_Value(column.GetColumnName());
                string? valueString = null;
                if (value is not null)
                {
                    valueString = value.ToString();
                }
                else
                {
                    if (formatLine.Get_ValueAsBoolean(X_EXP_FormatLine.COLUMNNAME_IsMandatory))
                    {
                        throw new Exception(Msg.GetMsg(masterPO.GetCtx(), "EXPFieldMandatory"));
                    }
                }

                s_log.Info("EXP Field - column=[" + column.GetColumnName() + "]; value=" + value);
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
                //get from cache
                var embeddedFormat = MEXPFormat.Get(masterPO.GetCtx(), embeddedFormat_ID, masterPO.Get_TrxName());

                var tableEmbedded = MTable.Get(masterPO.GetCtx(), embeddedFormat.AD_Table_ID)!;
                s_log.Info("Table Embedded = " + tableEmbedded);

                var whereClause = new StringBuilder(masterPO.Get_KeyColumns()[0] + "=?");

                if (embeddedFormat.WhereClause is not null & !"".Equals(embeddedFormat.WhereClause))
                {
                    whereClause.Append(" AND ").Append(embeddedFormat.WhereClause!);
                }

                //	Java adds .setApplyAccessFilter(true); the ported Query has no access filter (see remarks), so the
                //	statement is the unfiltered one Java issues when the filter is off.
                var instances = GetPOList(tableEmbedded, whereClause.ToString(), new object?[] { masterID }, false,
                    masterPO.Get_TrxName());

                foreach (var instance in instances)
                {
                    var embeddedElement = outDocument.CreateElement(formatLine.Value!);
                    if (formatLine.Description is not null && !"".Equals(formatLine.Description))
                    {
                        embeddedElement.AppendChild(outDocument.CreateComment(formatLine.Description!));
                    }

                    GenerateExportFormat(embeddedElement, embeddedFormat, instance, instance.GetID(), variableMap);
                    rootElement.AppendChild(embeddedElement);
                }
            }
            else if (TYPE_ReferencedEXPFormat.Equals(formatLine.Type, StringComparison.Ordinal))
            {
                // process Referenced Export Format

                var embeddedFormat_ID = formatLine.EXP_EmbeddedFormat_ID;
                //get from cache
                var embeddedFormat = MEXPFormat.Get(masterPO.GetCtx(), embeddedFormat_ID, masterPO.Get_TrxName());

                var tableEmbedded = MTable.Get(masterPO.GetCtx(), embeddedFormat.AD_Table_ID)!;
                s_log.Info("Table Embedded = " + tableEmbedded);

                var whereClause = new StringBuilder(tableEmbedded.GetTableName() + "_ID =?");
                if (embeddedFormat.WhereClause is not null & !"".Equals(embeddedFormat.WhereClause))
                {
                    whereClause.Append(" AND ").Append(embeddedFormat.WhereClause!);
                }

                string? columnName;
                if (formatLine.AD_Reference_ID == DisplayType.Table | formatLine.AD_Reference_ID == DisplayType.Search)
                {
                    var column = MColumn.Get(masterPO.GetCtx(), formatLine.AD_Column_ID);
                    columnName = column.GetColumnName();
                }
                else
                {
                    columnName = tableEmbedded.GetTableName() + "_ID";
                }

                var value = masterPO.Get_Value(columnName);
                if (value is null)
                {
                    continue;
                }

                List<PO> instances;
                if (tableEmbedded.GetTableName() == "C_Country" || tableEmbedded.GetTableName() == "C_UOM"
//						|| tableEmbedded.getTableName().equals("AD_Client") NOT - lead to duplication!
//						|| tableEmbedded.getAccessLevel()
                   )
                {
                    // SYSTEM records
                    instances = GetPOList(tableEmbedded, whereClause.ToString(), new object?[] { value }, false,
                        masterPO.Get_TrxName());
                    // Tenant specific records
                    var tenantSpecificInstances = GetPOList(tableEmbedded, whereClause.ToString(),
                        new object?[] { value }, false, masterPO.Get_TrxName());

                    instances.AddRange(tenantSpecificInstances);
                }
                else
                {
                    instances = GetPOList(tableEmbedded, whereClause.ToString(), new object?[] { value }, false,
                        masterPO.Get_TrxName());
                }

                foreach (var instance in instances)
                {
                    var embeddedElement = outDocument.CreateElement(formatLine.Value!);
                    if (formatLine.Description is not null && !"".Equals(formatLine.Description))
                    {
                        embeddedElement.AppendChild(outDocument.CreateComment(formatLine.Description!));
                    }

                    GenerateExportFormat(embeddedElement, embeddedFormat, instance, instance.GetID(), variableMap);
                    rootElement.AppendChild(embeddedElement);
                }
            }
            else
            {
                throw new Exception(Msg.GetMsg(masterPO.GetCtx(), "EXPUnknownLineType"));
            }
        }
    }

    /// <summary>
    /// Utility method which is responsible to create new XML Document.
    /// </summary>
    /// <returns>A new, empty document.</returns>
    /// <remarks>
    /// Substitution for the JAXP <c>DocumentBuilderFactory.newInstance().newDocumentBuilder().newDocument()</c>; see the
    /// type remarks.
    /// </remarks>
    internal XmlDocument CreateNewDocument()
    {
        XmlDocument result;
        result = new XmlDocument();
        return result;
    }

    /// <summary>
    /// Reproduces <c>Query.list()</c> for a table whose PO class is only known at run time.
    /// </summary>
    /// <remarks>
    /// Java's <c>Query.list()</c> instantiates the rows through <c>MTable.getPO(ResultSet, trxName)</c>. The port's
    /// <c>Query.List&lt;T&gt;</c> requires a static PO type and cannot build the abstract <see cref="PO"/>, so the same
    /// <c>SELECT *</c> (including the active-record and where filters of <c>Query</c>) is executed here and each row is
    /// materialized with <see cref="MTable.GetPO(System.Data.Common.DbDataReader, string?)"/>.
    /// </remarks>
    /// <param name="table">Table.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="parameters">Bind parameters.</param>
    /// <param name="onlyActiveRecords">Restrict to <c>IsActive='Y'</c>.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching records, in query order.</returns>
    private static List<PO> GetPOList(MTable table, string? whereClause, object?[]? parameters, bool onlyActiveRecords,
        string? trxName)
    {
        var sql = new StringBuilder("SELECT * FROM ").Append(table.GetTableName());
        var hasWhere = false;
        if (!global::Compiere.Util.Util.IsEmpty(whereClause))
        {
            sql.Append(" WHERE (").Append(whereClause).Append(')');
            hasWhere = true;
        }

        if (onlyActiveRecords && table.GetColumnIndex("IsActive") >= 0)
        {
            sql.Append(hasWhere ? " AND " : " WHERE ").Append("IsActive='Y'");
        }

        var list = new List<PO>();
        using var statement = DB.PrepareStatement(sql.ToString(), parameters, trxName);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            var po = table.GetPO(reader, trxName);
            if (po is not null)
            {
                list.Add(po);
            }
        }

        return list;
    }

    /// <summary>
    /// Reads the implementation version of the executing assembly.
    /// </summary>
    /// <returns>The informational version, or "unknown".</returns>
    /// <remarks>
    /// Substitution for <c>org.compiere.Adempiere.getImplementationVersion()</c> (the bootstrap class member is not
    /// ported), following the substitution used by <c>SignDatabaseBuild</c>.
    /// </remarks>
    private static string GetImplementationVersion()
        => typeof(ExportHelper).Assembly
               .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
               .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
               .FirstOrDefault()?.InformationalVersion
           ?? "unknown";
}
