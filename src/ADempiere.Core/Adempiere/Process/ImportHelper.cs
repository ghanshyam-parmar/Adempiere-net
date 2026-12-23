using System.Globalization;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Import helper of the XML replication (RPL).
/// Port of <c>org.adempiere.process.rpl.imp.ImportHelper</c> (801 lines).
/// </summary>
/// <remarks>
/// Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> →
/// <see cref="DateTime"/>; <c>PreparedStatement</c> → <see cref="SqlStatement"/> through
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>org.w3c.dom.Document</c>/<c>Element</c>/<c>Node</c>/<c>NodeList</c>
/// → <see cref="XmlDocument"/>/<see cref="XmlElement"/>/<see cref="XmlNode"/>/<see cref="XmlNodeList"/>. Java's checked
/// <c>SQLException</c>, <c>XPathExpressionException</c> and <c>throws Exception</c> have no C# counterpart, so they are not
/// declared and the failures propagate unchecked.
/// <para>
/// Substitutions for classes/members that are not on disk:
/// <list type="bullet">
/// <item><c>org.adempiere.process.rpl.XMLHelper</c> is not ported. The three members used here are reproduced in the
/// private nested <see cref="XMLHelper"/> class over <see cref="XmlNode.SelectSingleNode(string)"/> /
/// <see cref="XmlNode.SelectNodes(string)"/>, with Java's <c>XPathConstants</c> conversions (see its remarks).</item>
/// <item><c>MColumn.getAD_Table()</c> is not on disk; <c>MTable.get(ctx, column.getAD_Table_ID())</c> loads the same
/// <c>AD_Table</c> record.</item>
/// <item><c>MEXPFormat.getAD_Table()</c> (a generated helper of the Java model) is not on disk; the same record is loaded
/// with <c>MTable.get(ctx, format.getAD_Table_ID())</c>.</item>
/// <item><c>Query.firstOnly()</c> is not ported; <see cref="GetAD_ClientByValue"/> lists the same query and reports Java's
/// <c>DBException("QueryMoreThanOneRecordsFound")</c> when more than one row matches.</item>
/// <item><c>Query.list()</c> over a table whose PO class is only known at run time cannot use the port's generic
/// <c>Query.List&lt;T&gt;</c> (<c>T</c> would be the abstract <see cref="PO"/>); <see cref="GetPOList"/> executes the same
/// SELECT and materializes each row with <see cref="MTable.GetPO(System.Data.Common.DbDataReader, string?)"/>.</item>
/// <item><c>PO.saveReplica(boolean)</c> is not ported. Java's body is exactly <c>setReplication(isFromReplication)</c>
/// followed by <c>saveEx()</c>, so the port calls those two existing members in that order.</item>
/// <item><c>Env.setContext(ctx, "#AD_Client_ID", value)</c> has no port equivalent (<c>Env</c> declares no
/// <c>SetContext</c>); the value is written into the context dictionary under the same key, which is the substitution used
/// by <c>CConnection</c> and <c>MRole</c> in this port.</item>
/// <item>The generated <c>X_EXP_FormatLine.TYPE_*</c> and <c>X_AD_ReplicationTable.REPLICATIONTYPE_*</c> constants are not
/// declared by the ported generated classes; they are declared here with the same values ("E", "A", "M", "R") and
/// ("L", "M", "R", "B").</item>
/// <item><c>Integer.valueOf(String)</c> → <see cref="int.Parse(string, IFormatProvider)"/> (a malformed attribute fails with
/// <see cref="FormatException"/> where Java fails with <c>NumberFormatException</c>);
/// <c>Timestamp.valueOf(String)</c> → <see cref="DateTime.Parse(string, IFormatProvider)"/> (Java's conversion accepts only
/// the JDBC form <c>yyyy-MM-dd HH:mm:ss[.f]</c>, while <see cref="DateTime.Parse(string, IFormatProvider)"/> is lenient);
/// <c>SimpleDateFormat</c> is the ported class in <c>Compiere.Util</c>.</item>
/// <item><c>DisplayType.String</c> → <see cref="DisplayType.StringType"/> (the port renames that constant because
/// <c>String</c> is a language keyword).</item>
/// <item><c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>;
/// <c>BigDecimal.setScale(2, HALF_UP)</c> → <see cref="Math.Round(decimal, int, MidpointRounding)"/>.</item>
/// <item><c>ex.printStackTrace()</c> → the exception recorded through <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// <item>Java's <c>Class.cast(Object)</c> is reproduced by <see cref="CastTo"/>.</item>
/// </list>
/// </para>
/// </remarks>
public class ImportHelper
{
    /// <summary>Replication type: local (Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Local</c>).</summary>
    private const string REPLICATIONTYPE_Local = "L";

    /// <summary>Replication type: merge (Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Merge</c>).</summary>
    private const string REPLICATIONTYPE_Merge = "M";

    /// <summary>Replication type: reference (Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Reference</c>).</summary>
    private const string REPLICATIONTYPE_Reference = "R";

    /// <summary>Replication type: broadcast (Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Broadcast</c>).</summary>
    private const string REPLICATIONTYPE_Broadcast = "B";

    /// <summary>Format line type: XML element (Java <c>X_EXP_FormatLine.TYPE_XMLElement</c>).</summary>
    private const string TYPE_XMLElement = "E";

    /// <summary>Format line type: XML attribute (Java <c>X_EXP_FormatLine.TYPE_XMLAttribute</c>).</summary>
    private const string TYPE_XMLAttribute = "A";

    /// <summary>Format line type: embedded export format (Java <c>X_EXP_FormatLine.TYPE_EmbeddedEXPFormat</c>).</summary>
    private const string TYPE_EmbeddedEXPFormat = "M";

    /// <summary>Format line type: referenced export format (Java <c>X_EXP_FormatLine.TYPE_ReferencedEXPFormat</c>).</summary>
    private const string TYPE_ReferencedEXPFormat = "R";

    /// <summary>Instance Logger.</summary>
    private readonly CLogger log = CLogger.GetCLogger(typeof(ImportHelper));

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(ImportHelper));

    /// <summary>Custom Date Format.</summary>
    private SimpleDateFormat? customDateFormat;

    /// <summary>Set change PO.</summary>
    private bool isChanged;

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> ctx;

    /// <summary>Result log.</summary>
    private readonly StringBuilder resultBuff;

    /// <summary>
    /// Creates the helper for <paramref name="ctx"/>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    public ImportHelper(IDictionary<string, object?> ctx)
    {
        this.ctx = ctx;
        resultBuff = new StringBuilder("");
    }

    /// <summary>The accumulated result log.</summary>
    /// <returns>The log text.</returns>
    public string GetResultLog() => resultBuff.ToString();

    /// <summary>
    /// Import XML Document.
    /// </summary>
    /// <param name="documentToBeImported">Document to be imported.</param>
    /// <param name="trxName">Transaction.</param>
    public void ImportXMLDocument(XmlDocument documentToBeImported, string? trxName)
    {
        var rootElement = documentToBeImported.DocumentElement!;

        // Find which Export format to Load...
        string? adClientValue;
        adClientValue = rootElement.GetAttribute("AD_Client_Value");
        log.Info("AD_Client_Value = " + adClientValue);
        if (adClientValue is null || global::Compiere.Util.Util.IsEmpty(adClientValue))
        {
            throw new Exception(Msg.GetMsg(ctx, "XMLClientValueMandatory"));
        }

        string? version;
        version = rootElement.GetAttribute("Version");
        log.Info("Version = " + version);
        if (version is null || global::Compiere.Util.Util.IsEmpty(version))
        {
            throw new Exception(Msg.GetMsg(ctx, "XMLVersionAttributeMandatory"));
        }

        //Getting Attributes.
        var replicationMode = int.Parse(rootElement.GetAttribute("ReplicationMode"), CultureInfo.InvariantCulture);
        var replicationType = rootElement.GetAttribute("ReplicationType"); // Why we read it from the XML??? This is wrong!
        var replicationEvent = int.Parse(rootElement.GetAttribute("ReplicationEvent"), CultureInfo.InvariantCulture);

        MClient? client;
        client = GetAD_ClientByValue(ctx, adClientValue, trxName);
        if (client is null)
        {
            throw new Exception(Msg.GetMsg(ctx, "XMLClientNotFound"));
        }

        log.Info("XML ROOT AD_Client = " + client.ToString());

        string? expFormatValue;
        expFormatValue = rootElement.Name;
        log.Info("EXP_Format_Value = " + expFormatValue);

        MEXPFormat? expFormat;
        expFormat = MEXPFormat.GetFormatByValueAD_Client_IDAndVersion(ctx, expFormatValue, client.GetAD_Client_ID(),
            version, trxName);
        if (expFormat is null || expFormat.EXP_Format_ID == 0)
        {
            // Fall back to SYSTEM Client.
            // Try to search Export format defined for SYSTEM Client!!!
            MClient? systemClient;
            systemClient = MClient.Get(ctx, 0);
            if (systemClient is null)
            {
                throw new Exception(Msg.GetMsg(ctx, "XMLClientNotFound"));
            }

            log.Info("SYSTEM Client = " + systemClient.ToString());
            expFormat = MEXPFormat.GetFormatByValueAD_Client_IDAndVersion(ctx, expFormatValue,
                systemClient.GetAD_Client_ID(), version, trxName);
        }

        if (expFormat is null || expFormat.EXP_Format_ID == 0)
        {
            throw new Exception(Msg.GetMsg(ctx, "EXPFormatNotFound"));
        }

        log.Info("expFormat = " + expFormat.ToString());
        isChanged = false;
        var po = ImportElement(ctx, rootElement, expFormat, replicationType, trxName);
        if (ModelValidator.TYPE_BEFORE_DELETE == replicationEvent
            || ModelValidator.TYPE_BEFORE_DELETE_REPLICATION == replicationEvent
            || ModelValidator.TYPE_DELETE == replicationEvent)
        {
            //	Java's empty statement; the delete case is handled in the block below.
        }
        else if (!po!.Is_Changed() && !isChanged)
        {
            log.Info("Object not changed = " + po.ToString());
            return;
        }

        if (po is not null)
        {
            //	Java: Env.setContext(po.getCtx(), "#AD_Client_ID", po.getAD_Client_ID());
            //	Env has no SetContext in this port, so the value is written into the context dictionary (see remarks).
            po.GetCtx()["#AD_Client_ID"] = po.GetAD_Client_ID().ToString(CultureInfo.InvariantCulture);

            if (MReplicationStrategy.REPLICATION_TABLE == replicationMode)
            {
                // Here must invoke other method else we get cycle...
                if (ModelValidator.TYPE_BEFORE_DELETE == replicationEvent
                    || ModelValidator.TYPE_BEFORE_DELETE_REPLICATION == replicationEvent
                    || ModelValidator.TYPE_DELETE == replicationEvent)
                {
                    po.DeleteEx(true, po.Get_TrxName());
                }
                else
                {
                    if (REPLICATIONTYPE_Broadcast == replicationType)
                    {
                        var rplStrategy = new MReplicationStrategy(client.GetCtx(), client.AD_ReplicationStrategy_ID,
                            po.Get_TrxName());
                        var expHelper = new ExportHelper(client, rplStrategy);
                        expHelper.ExportRecord(po,
                            MReplicationStrategy.REPLICATION_TABLE,
                            REPLICATIONTYPE_Merge,
                            ModelValidator.TYPE_AFTER_CHANGE);
                        //	Java: po.saveReplica(true); — setReplication + saveEx, see remarks.
                        po.SetReplication(true);
                        po.SaveEx();
                    }
                    else if (REPLICATIONTYPE_Merge == replicationType
                             || REPLICATIONTYPE_Reference == replicationType)
                    {
                        //	Java: po.saveReplica(true); — setReplication + saveEx, see remarks.
                        po.SetReplication(true);
                        po.SaveEx();
                    }
                    else if (REPLICATIONTYPE_Local == replicationType)
                    {
                        //Do nothing??
                    }
                    else
                    {
                        // Replication Type is not one of the possible values...ERROR
                        throw new Exception(Msg.GetMsg(ctx, "EXPReplicationTypeNonValidType"));
                    }
                }
            }
            else if (MReplicationStrategy.REPLICATION_DOCUMENT == replicationMode
                     && REPLICATIONTYPE_Merge == replicationType
                     && po is DocAction document)
            {
                var action = document.GetDocAction();
                var status = document.GetDocStatus();
                log.Info("Document:" + document.ToString() + " DocStauts:" + status + " DocAction:" + action);

                if (ModelValidator.TIMING_AFTER_REVERSECORRECT == replicationEvent)
                {
                    if (DocAction.STATUS_Reversed.Equals(status, StringComparison.Ordinal)
                        && DocAction.ACTION_None.Equals(action, StringComparison.Ordinal))
                    {
                        po.SaveEx();
                        return;
                    }
                }

                if ((DocAction.ACTION_Complete.Equals(action, StringComparison.Ordinal)
                     && DocAction.STATUS_InProgress.Equals(status, StringComparison.Ordinal))
                    || (DocAction.ACTION_Close.Equals(action, StringComparison.Ordinal)
                        && DocAction.STATUS_Completed.Equals(status, StringComparison.Ordinal)))
                {
                    if (!document.ProcessIt(action!))
                    {
                        log.Info("PO.toString() = can not " + po.Get_Value("DocAction"));
                    }

                    po.SaveEx();
                }
                else
                {
                    po.SaveEx();
                    return;
                }
            }
        }

        resultBuff.Append("PO Saved Successfully;");
    }

    /// <summary>
    /// Imports one element of the document.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rootElement">Root element.</param>
    /// <param name="expFormat">Export format.</param>
    /// <param name="replicationType">Replication type.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The imported PO, or <see langword="null"/> for a reference that has no record on this side.</returns>
    private PO? ImportElement(IDictionary<string, object?> ctx, XmlElement rootElement, MEXPFormat expFormat,
        string replicationType, string? trxName)
    {
        //Getting the Object for the replicate
        var po = GetObjectFromFormat(ctx, expFormat, rootElement, replicationType, trxName);

        if (po is null)
        {
            throw new Exception(Msg.GetMsg(ctx, "Can't Load PO Object"));
        }

        // If this is just for push and exists we do nothing
        if (REPLICATIONTYPE_Reference == replicationType)
        {
            if (po.GetID() == 0)
            {
                return null;
            }
        }

        log.Info("PO.toString() = " + po.ToString());

        if (po.Get_KeyColumns().Length < 1)
        {
            throw new Exception(Msg.GetMsg(ctx, "EDIMultiColumnNotSupported"));
        }

        ICollection<MEXPFormatLine> formatLines = expFormat.GetFormatLinesOrderedBy(MEXPFormatLine.COLUMNNAME_IsMandatory
            + " , " + MEXPFormatLine.COLUMNNAME_Position);
        if (formatLines is null || formatLines.Count < 1)
        {
            throw new Exception(Msg.GetMsg(ctx, "EXPFormatNoLines"));
        }

        // Iterate all Export Format Lines (even this marked as part of unique index)
        //  and set value of column!
        foreach (var formatLine in formatLines)
        {
            log.Info("=================== Beginnig of Format Line ===============================");
            log.Info("formatLine: [" + formatLine.ToString() + "]");
            // Get the value
            var value = GetValueFromFormat(formatLine, po, rootElement, replicationType);
            if (value is null) // @Trifon - If XML document contains XML element then even if value is EMPTY we will update the DB record! - OLD: || value.toString().equals("")
            {
                continue;
            }

            //Set the value
            SetReplicaValues(value, formatLine, po);
        }

        return po;
    }

    /// <summary>
    /// Gets the value of a format line from the XML document.
    /// </summary>
    /// <param name="line">Format line.</param>
    /// <param name="po">PO being imported.</param>
    /// <param name="rootElement">Root element.</param>
    /// <param name="replicationType">Replication type.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    private object? GetValueFromFormat(MEXPFormatLine line, PO po, XmlElement rootElement, string replicationType)
    {
        object? value = null;

        if (TYPE_XMLElement.Equals(line.Type, StringComparison.Ordinal))
        {
            // XML Element
            value = XMLHelper.GetString(line.Value, rootElement);
            log.Info("value=[" + value + "]");
        }
        else if (TYPE_ReferencedEXPFormat.Equals(line.Type, StringComparison.Ordinal))
        {
            // Referenced Export Format. Get it from cache
            var referencedExpFormat = MEXPFormat.Get(ctx, line.EXP_EmbeddedFormat_ID, po.Get_TrxName());
            log.Info("referencedExpFormat = " + referencedExpFormat);

            var refRecord_ID = 0;
            // Find Record_ID by ???Value??? In fact by Columns set as Part Of Unique Index in Export Format!
            string? xPath;
            xPath = "" + line.Value + "";

            log.Info("Seach for XML Element = " + xPath);
            var referencedNode = XMLHelper.GetElement(xPath, rootElement);

            log.Info("referencedNode = " + referencedNode);
            if (referencedNode is not null)
            {
                // SPECIAL HANDLING of C_Location !!!
                // In Case of C_Location. Try to save C_Location First, similar to Embedded code
                if (MTable.Get(ctx, referencedExpFormat.AD_Table_ID)!.GetTableName() == MLocation.Table_Name)
                {
                    PO? embeddedPo;
                    // Import embedded PO
                    log.Info("=== BEGIN RECURSION CALL ===");
                    embeddedPo = ImportElement(ctx, referencedNode, referencedExpFormat, replicationType,
                        po.Get_TrxName());
                    log.Info("embeddedPo = " + embeddedPo);
                    if (!embeddedPo!.Is_Changed())
                    {
                        log.Info("Object not changed = " + po.ToString());
                    }
                    else
                    {
                        //	Java: embeddedPo.saveReplica(true);
                        embeddedPo.SetReplication(true);
                        embeddedPo.SaveEx();
                        isChanged = true;
                    }

                    resultBuff.Append(" !!! C_Location !!! Saved Successfully; ");
                    refRecord_ID = embeddedPo.GetID();
                }
                else
                {
                    refRecord_ID = GetID(ctx, referencedExpFormat, referencedNode, line.Value, replicationType,
                        po.Get_TrxName());
                }

                log.Info("refRecord_ID = " + refRecord_ID);
                value = refRecord_ID;
            }
            else
            {
                log.Info("NULL VALUE FOR " + xPath);
                value = null;
            }

            log.Info("value=[" + value + "]");
        }
        else if (TYPE_EmbeddedEXPFormat.Equals(line.Type, StringComparison.Ordinal))
        {
            if (po.Is_Changed())
            {
                isChanged = true;
                //	Java: po.saveReplica(true);
                po.SetReplication(true);
                po.SaveEx();
            }
            else
            {
                return value;
            }

            // Embedded Export Format It is used for Parent-Son records like Order&OrderLine
            //get from cache
            var referencedExpFormat = MEXPFormat.Get(ctx, line.EXP_EmbeddedFormat_ID, po.Get_TrxName());
            log.Info("embeddedExpFormat = " + referencedExpFormat);

            // Skip View tables!
            if (MTable.Get(ctx, referencedExpFormat.AD_Table_ID)!.IsView())
            {
                // SKIP
            }
            else
            {
                var nodeList = XMLHelper.GetNodeList(line.Value, rootElement);
//				NodeList nodeList = XMLHelper.getNodeList("/"+rootElement.getNodeName() + "/" + line.getValue(), rootElement);
                for (var j = 0; j < nodeList.Count; j++)
                {
                    var referencedElement = (XmlElement)nodeList.Item(j)!;
                    log.Info("EmbeddedEXPFormat - referencedElement.getNodeName = " + referencedElement.Name);

                    PO? embeddedPo;
                    // Import embedded PO
                    log.Info("=== BEGIN RECURSION CALL ===");
                    embeddedPo = ImportElement(ctx, referencedElement, referencedExpFormat, replicationType,
                        po.Get_TrxName());
                    log.Info("embeddedPo = " + embeddedPo);
                    if (!embeddedPo!.Is_Changed())
                    {
                        log.Info("Object not changed = " + po.ToString());
                        continue;
                    }
                    else
                    {
                        //	Java: embeddedPo.saveReplica(true);
                        embeddedPo.SetReplication(true);
                        embeddedPo.SaveEx();
                        isChanged = true;
                    }

                    resultBuff.Append(" Embedded Saved Successfully; ");
                }
            }
        }
        else if (TYPE_XMLAttribute.Equals(line.Type, StringComparison.Ordinal))
        {
            // XML Attribute
            value = XMLHelper.GetString("@" + line.Value, rootElement);
            log.Info("value=[" + value + "]");
        }
        else
        {
            // Export Format Line is not one of the possible values...ERROR
            throw new Exception(Msg.GetMsg(ctx, "EXPFormatLineNonValidType"));
        }

        return value;
    }

    /// <summary>
    /// Sets the imported values on the PO.
    /// </summary>
    /// <param name="value">Value.</param>
    /// <param name="line">Format line.</param>
    /// <param name="po">PO.</param>
    private void SetReplicaValues(object? value, MEXPFormatLine line, PO po)
    {
        var column = MColumn.Get(ctx, line.AD_Column_ID);
        log.Info("column=[" + column + "]");

        if (value is not null)
        {
            if (!TYPE_EmbeddedEXPFormat.Equals(line.Type, StringComparison.Ordinal))
            {
                // Clazz
                var clazz = DisplayType.GetClass(column.GetAD_Reference_ID(), true);

                //	Handle Posted
                if (string.Equals(column.GetColumnName(), "Posted", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(column.GetColumnName(), "Processed", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(column.GetColumnName(), "Processing", StringComparison.OrdinalIgnoreCase))
                {
                    clazz = typeof(bool);
                }
                else if (string.Equals(column.GetColumnName(), "Record_ID", StringComparison.OrdinalIgnoreCase))
                {
                    clazz = typeof(int);
                }
                else if (string.Equals(column.GetColumnName(), "AD_Language", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(column.GetColumnName(), "EntityType", StringComparison.OrdinalIgnoreCase))
                {
                    clazz = typeof(string);
                }

                log.Info("clazz = " + clazz.Name);

                // Handle Date and Time
                value = HandleDateTime(value, column, line);
                log.Info("formatLinesType = " + line.Type);

                if (TYPE_EmbeddedEXPFormat.Equals(line.Type, StringComparison.Ordinal))
                {
                    // DO NOTHING
                    throw new Exception("We can't be here!!!");
                }
                else
                {
                    if (DisplayType.DateTime == column.GetAD_Reference_ID()
                        || DisplayType.Date == column.GetAD_Reference_ID())
                    {
                        //
                        po.Set_ValueOfColumn(column.GetColumnName(), value);
                        log.Info("Set value of column [" + column.GetColumnName() + "]=[" + value + "]");
                    }
                    else if (DisplayType.IsID(column.GetAD_Reference_ID())
                             || DisplayType.Integer == column.GetAD_Reference_ID())
                    {
                        //
                        if (!global::Compiere.Util.Util.IsEmpty(value.ToString()))
                        {
                            var intValue = int.Parse(value.ToString()!, CultureInfo.InvariantCulture);
                            value = intValue;
                        }
                        else
                        {
                            value = null;
                        }

                        log.Info("About to set int value of column [" + column.GetColumnName() + "]=[" + value + "]");
                        po.Set_ValueOfColumn(column.GetColumnName(), value);
                        log.Info("Set int value of column [" + column.GetColumnName() + "]=[" + value + "]");
                    }
                    else if (DisplayType.IsNumeric(column.GetAD_Reference_ID())
                             && column.GetAD_Reference_ID() != DisplayType.Integer)
                    {
                        //
                        if (!global::Compiere.Util.Util.IsEmpty(value.ToString()))
                        {
                            value = decimal.Parse(value.ToString()!, CultureInfo.InvariantCulture);
                            //value = new Double( doubleValue );
                        }
                        else
                        {
                            value = null;
                        }

                        log.Info("About to set BigDecimal value of column [" + column.GetColumnName() + "]=[" + value + "]");
                        po.Set_ValueOfColumn(column.GetColumnName(), value);
                        log.Info("Set BigDecimal value of column [" + column.GetColumnName() + "]=[" + value + "]");
                    }
                    else if (DisplayType.YesNo == column.GetAD_Reference_ID())
                    {
                        if (clazz == typeof(bool))
                        {
                            var v = value.ToString() == "true" ? "Y" : "N";
                            po.Set_ValueOfColumn(column.GetColumnName(), v);
                        }
                    }
                    else
                    {
                        //
                        try
                        {
                            log.Info("About to set value of column [" + column.GetColumnName() + "]=[" + value + "]");

                            if (clazz == typeof(bool))
                            {
                                var v = value.ToString() == "true" ? "Y" : "N";
                                po.Set_ValueOfColumn(column.GetColumnName(), v);
                            }
                            else
                            {
                                po.Set_ValueOfColumn(column.GetColumnName(), CastTo(clazz, value));
                            }

                            log.Info("Set value of column [" + column.GetColumnName() + "]=[" + value + "]");
                        }
                        catch (InvalidCastException ex)
                        {
                            //	Java: ex.printStackTrace();
                            log.Log(LogLevel.Severe, ex.ToString());
                            throw new Exception(ex.Message, ex);
                        }
                    }

                    resultBuff.Append(column.GetColumnName()).Append("=").Append(value).Append("; ");
                }//end else
            }//end if TYPE_EmbeddedEXPFormat
        }//end if value !=null
    }

    /// <summary>
    /// Gets the client with the given value.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="value">Client value.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The client, or <see langword="null"/>.</returns>
    /// <remarks>
    /// Substitution for Java's <c>Query.firstOnly()</c>: the same query is listed and more than one match reports the same
    /// <see cref="DBException"/> message Java's implementation throws.
    /// </remarks>
    public static MClient? GetAD_ClientByValue(IDictionary<string, object?> ctx, string value, string? trxName)
    {
        const string whereClause = I_AD_Client.COLUMNNAME_Value + "= ? ";
        var results = new Query(ctx, I_AD_Client.Table_Name, whereClause, trxName)
            .SetParameters(value)
            .List<MClient>();
        if (results.Count > 1)
        {
            throw new DBException("QueryMoreThanOneRecordsFound"); // TODO : translate
        }

        var result = results.Count == 0 ? null : results[0];

        s_log.Info("Client_Value =[" + value + "]");
        if (result is not null)
        {
            s_log.Info("AD_Client_ID = " + result.GetAD_Client_ID());
        }

        return result;
    }

    /// <summary>
    /// Gets the PO record from the export format.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="expFormat">Export format.</param>
    /// <param name="rootElement">Root element.</param>
    /// <param name="replicationType">Replication type.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The PO, or <see langword="null"/>.</returns>
    private PO? GetObjectFromFormat(IDictionary<string, object?> ctx, MEXPFormat expFormat, XmlElement rootElement,
        string replicationType, string? trxName)
    {
        List<PO>? values;

        if (expFormat is null || rootElement is null)
        {
            throw new ArgumentException("expFormat, and rootElement can't be null!");
        }

        log.Info("expFormat = " + expFormat);
        log.Info("rootElement.getNodeName() = " + rootElement.Name);

        if (rootElement.ParentNode is not null)
        {
            log.Info("rootElement.ParentName = " + rootElement.ParentNode.Name);
        }

        // Get list with all Unique columns!
        var uniqueFormatLines = expFormat.GetUniqueColumns();
        if (uniqueFormatLines is null || uniqueFormatLines.Count < 1)
        {
            throw new AdempiereException(Msg.GetMsg(ctx, "EXPFormatLineNoUniqueColumns"));
        }

        var replication_id = 0;
        var cols = new object?[uniqueFormatLines.Count];
        var parameters = new object?[uniqueFormatLines.Count];
        var whereClause = new StringBuilder("");
        var col = 0;
        var formatLines = "";
        foreach (var uniqueFormatLine in uniqueFormatLines)
        {
            var column = MColumn.Get(ctx, uniqueFormatLine.AD_Column_ID);
            log.Info("UNIQUE column = [" + MTable.Get(ctx, column.GetAD_Table_ID())!.GetTableName() + "."
                     + column.GetColumnName() + "]");
            string? valuecol;
            valuecol = column.GetColumnName();

            formatLines = formatLines + "|" + valuecol;

            if (TYPE_XMLElement.Equals(uniqueFormatLine.Type, StringComparison.Ordinal))
            {
                // XML Element
                string? xPath;
                xPath = "" + uniqueFormatLine.Value;
                cols[col] = XMLHelper.GetString(xPath, rootElement);
                log.Info("values[" + col + "]=" + cols[col]);
            }
            else if (TYPE_XMLAttribute.Equals(uniqueFormatLine.Type, StringComparison.Ordinal))
            {
                // XML Attribute
                string? xPath;
                xPath = "@" + uniqueFormatLine.Value;
                cols[col] = XMLHelper.GetString(xPath, rootElement);
                log.Info("values[" + col + "]=" + cols[col]);
            }
            else if (TYPE_ReferencedEXPFormat.Equals(uniqueFormatLine.Type, StringComparison.Ordinal))
            {
                // Referenced Export Format
                log.Info("referencedExpFormat.EXP_EmbeddedFormat_ID = " + uniqueFormatLine.EXP_EmbeddedFormat_ID);
                //get from cache
                var referencedExpFormat = MEXPFormat.Get(ctx, uniqueFormatLine.EXP_EmbeddedFormat_ID, trxName);
                log.Info("referencedExpFormat = " + referencedExpFormat);

                var record_ID = 0;
                // Find Record_ID by ???Value??? In fact by Columns set as Part Of Unique Index in Export Format!
                var referencedNode =
                    (XmlElement?)rootElement.GetElementsByTagName(uniqueFormatLine.Value!).Item(0);
                log.Info("referencedNode = " + referencedNode);
                if (referencedNode is null)
                {
                    throw new ArgumentException("referencedNode can't be found!");
                }

                record_ID = GetID(ctx, referencedExpFormat, referencedNode, uniqueFormatLine.Value, replicationType,
                    trxName);

                // If ReferencedExport format has checkbox "CreateNonExisting" marked then NON existing record MUST be created!!!
                // Add new column to EXP_FormatLine "IsCreateNonExisting"
                //boolean createNonExistingRecords = uniqueFormatLine.getValue().equalsIgnoreCase("C_BPartner");
                var createNonExistingRecords = uniqueFormatLine.Get_ValueAsBoolean("IsCreateNonExisting");
                if (createNonExistingRecords && record_ID <= 0)
                {
                    var po = ImportElement(ctx, referencedNode, referencedExpFormat, replicationType, trxName);
                    log.Info("Embeded - po = " + po);
                    if (!po!.Is_Changed())
                    {
                        log.Info("Object not changed = " + po.ToString());
                    }
                    else
                    {
                        //	Java: po.saveReplica(true);
                        po.SetReplication(true);
                        po.SaveEx();
                        isChanged = true;
                    }

                    resultBuff.Append(" !!! Created NEW NON existing REFERENCE record and saved successfully; ");
                    record_ID = po.GetID();
                }

                log.Info("record_ID = " + record_ID);

                cols[col] = record_ID;
            }
            else
            {
                // Export Format Line is not one of two possible values...ERROR
                throw new Exception(Msg.GetMsg(ctx, "EXPFormatLineNonValidType"));
            }

            if (DisplayType.DateTime == column.GetAD_Reference_ID()
                || DisplayType.Date == column.GetAD_Reference_ID())
            {
                DateTime? value = (DateTime)HandleDateTime(cols[col]!, column, uniqueFormatLine);
                parameters[col] = value;
            }
            else if (column.GetAD_Reference_ID() == DisplayType.StringType)
            {
                parameters[col] = (string?)cols[col];
            }
            else if (DisplayType.IsID(column.GetAD_Reference_ID())
                     || DisplayType.Integer == column.GetAD_Reference_ID())
            {
                var value = cols[col];
                var valueText = value!.ToString()!;
                if (!global::Compiere.Util.Util.IsEmpty(valueText))
                {
                    //double doubleValue = Double.parseDouble(value.toString());
                    var intValue = int.Parse(valueText, CultureInfo.InvariantCulture);
                    if (DisplayType.ID == column.GetAD_Reference_ID())
                    {
                        replication_id = intValue;
                    }

                    value = intValue;
                }
                else
                {
                    value = null;
                }

                parameters[col] = value;
            }
            else if (DisplayType.IsNumeric(column.GetAD_Reference_ID()))
            {
                valuecol = "Round(" + valuecol + ",2)";
                parameters[col] = Math.Round(decimal.Parse((string)cols[col]!, CultureInfo.InvariantCulture), 2,
                    MidpointRounding.AwayFromZero);
            }
            else
            {
                parameters[col] = cols[col];
            }

            if (col == 0)
            {
                whereClause.Append(' ').Append(valuecol).Append(" = ? ");
            }
            else
            {
                whereClause.Append(" AND ").Append(valuecol).Append(" = ? ");
            }

            col++;
        }

        //	Java: values = new Query(ctx, MTable.get(ctx, expFormat.getAD_Table_ID()), whereClause.toString(), trxName)
        //		.setParameters(params).list(); — see GetPOList for the substitution.
        var table = MTable.Get(ctx, expFormat.AD_Table_ID)!;
        values = GetPOList(table, whereClause.ToString(), parameters, trxName);

        if (values.Count > 1) //The Return Object must be always one
        {
            throw new AdempiereException(Msg.GetMsg(ctx, "EXPFormatLineNoUniqueColumns") + " : " + expFormat.Name + "("
                                         + formatLines + ")");
        }

        if (values.Count <= 0) //Means that is a new record
        {
            var po = table.GetPO(0, trxName)!;

            if (replication_id > 0)
            {
                po.Set_CustomColumn(po.Get_KeyColumns()[0], replication_id);
            }

            return po;
        }

        return values[0];//Return the first (unique) record.
    }

    /// <summary>
    /// Gets the ID value of the current referenced element to put in the imported Object.
    /// Exp: AD_Org_ID of the Product. Must be allays one result.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="expFormat">Export format.</param>
    /// <param name="rootElement">Root element.</param>
    /// <param name="rootNodeName">Root node name (unused in Java as well).</param>
    /// <param name="replicationType">Replication type.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The record ID, or 0.</returns>
    private int GetID(IDictionary<string, object?> ctx, MEXPFormat expFormat, XmlElement rootElement,
        string? rootNodeName, string replicationType, string? trxName)
    {
        var record_id = 0;
        var po = GetObjectFromFormat(ctx, expFormat, rootElement, replicationType, trxName);
        if (po is not null)
        {
            record_id = po.GetID();
        }

        log.Info("record_id = " + record_id);

        return record_id;
    }

    /// <summary>
    /// Handle Date Time.
    /// </summary>
    /// <param name="value">Value (never <see langword="null"/>).</param>
    /// <param name="column">Column.</param>
    /// <param name="formatLine">Format line.</param>
    /// <returns>The value, or the parsed date.</returns>
    /// <remarks>
    /// Java's signature returns <c>Object</c> and can theoretically return <see langword="null"/>; every path here returns
    /// its non-null input or a parsed date, so the return type is non-nullable.
    /// </remarks>
    private object HandleDateTime(object value, MColumn column, MEXPFormatLine formatLine)
    {
        string? valueString;
        valueString = value.ToString(); // We are sure that value is not null
        object result = value;

        if (DisplayType.Date == column.GetAD_Reference_ID())
        {
            if (valueString is not null)
            {
                if (formatLine.DateFormat is not null
                    && !global::Compiere.Util.Util.IsEmpty(formatLine.DateFormat))
                {
                    customDateFormat = new SimpleDateFormat(formatLine.DateFormat!); // "MM/dd/yyyy"; MM/dd/yyyy hh:mm:ss
                    result = customDateFormat!.Parse(valueString);
                    log.Info("Custom Date Format; Parsed value = " + result);
                }
                else
                {
                    result = DateTime.Parse(valueString, CultureInfo.InvariantCulture);
                }
            }
        }
        else if (DisplayType.DateTime == column.GetAD_Reference_ID())
        {
            if (valueString is not null)
            {
                if (formatLine.DateFormat is not null
                    && !global::Compiere.Util.Util.IsEmpty(formatLine.DateFormat))
                {
                    customDateFormat = new SimpleDateFormat(formatLine.DateFormat!); // "MM/dd/yyyy"
                    result = customDateFormat!.Parse(valueString);
                    log.Info("Custom Date Format; Parsed value = " + result);
                }
                else
                {
                    //NOW Using Standard Japanese Format yyyy-mm-dd hh:mi:ss.mil so don't care about formats....
                    result = DateTime.Parse(valueString, CultureInfo.InvariantCulture);
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Reproduces <c>Query.list()</c> for a table whose PO class is only known at run time.
    /// </summary>
    /// <remarks>
    /// Java's <c>Query.list()</c> instantiates the rows through <c>MTable.getPO(ResultSet, trxName)</c>. The port's
    /// <c>Query.List&lt;T&gt;</c> requires a static PO type and cannot build the abstract <see cref="PO"/>, so the same
    /// <c>SELECT *</c> is executed here and each row is materialized with
    /// <see cref="MTable.GetPO(System.Data.Common.DbDataReader, string?)"/>. Java's access/role filter
    /// (<c>setApplyAccessFilter</c>) is not implemented by the ported <c>Query</c> either, so both versions issue the
    /// unfiltered statement.
    /// </remarks>
    /// <param name="table">Table.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="parameters">Bind parameters.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching records, in query order.</returns>
    private static List<PO> GetPOList(MTable table, string? whereClause, object?[]? parameters, string? trxName)
    {
        var sql = new StringBuilder("SELECT * FROM ").Append(table.GetTableName());
        if (!global::Compiere.Util.Util.IsEmpty(whereClause))
        {
            sql.Append(" WHERE (").Append(whereClause).Append(')');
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
    /// Reproduces <c>Class.cast(Object)</c>.
    /// </summary>
    /// <param name="clazz">Target class.</param>
    /// <param name="value">Value.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidCastException">The value is not an instance of <paramref name="clazz"/>.</exception>
    private static object CastTo(Type clazz, object value)
        => clazz.IsInstanceOfType(value)
            ? value
            : throw new InvalidCastException("Cannot cast " + value.GetType() + " to " + clazz);

    /// <summary>
    /// The members of the unported <c>org.adempiere.process.rpl.XMLHelper</c> that this class uses.
    /// </summary>
    /// <remarks>
    /// Java evaluates the expression with <c>XPath.evaluate(expr, node, XPathConstants.*)</c>. The port evaluates the same
    /// expressions with <see cref="XmlNode.SelectSingleNode(string)"/> / <see cref="XmlNode.SelectNodes(string)"/>:
    /// <c>STRING</c> is the string value of the first matching node (<see cref="XmlNode.InnerText"/>), or "" when nothing
    /// matches; <c>NODE</c> is the first matching element, or <see langword="null"/>; <c>NODESET</c> is the matching node
    /// list (empty when nothing matches). An invalid expression fails with <c>System.Xml.XPath.XPathException</c>, where
    /// Java throws <c>XPathExpressionException</c>.
    /// </remarks>
    private static class XMLHelper
    {
        /// <summary>Java <c>XMLHelper.getString(String, Node)</c>.</summary>
        /// <param name="xPathExpression">XPath expression.</param>
        /// <param name="node">Context node.</param>
        /// <returns>The string value, or "".</returns>
        public static string GetString(string? xPathExpression, XmlNode node)
            => node.SelectSingleNode(xPathExpression!)?.InnerText ?? "";

        /// <summary>Java <c>XMLHelper.getElement(String, Node)</c>.</summary>
        /// <param name="xPathExpression">XPath expression.</param>
        /// <param name="node">Context node.</param>
        /// <returns>The element, or <see langword="null"/>.</returns>
        public static XmlElement? GetElement(string? xPathExpression, XmlNode node)
            => node.SelectSingleNode(xPathExpression!) as XmlElement;

        /// <summary>Java <c>XMLHelper.getNodeList(String, Node)</c>.</summary>
        /// <param name="xPathExpression">XPath expression.</param>
        /// <param name="node">Context node.</param>
        /// <returns>The matching nodes (empty when nothing matches).</returns>
        /// <remarks>
        /// <see cref="XmlNode.SelectNodes(string)"/> is annotated nullable although it returns an empty list when nothing
        /// matches; the null-forgiving operator keeps Java's non-null <c>NodeList</c> contract.
        /// </remarks>
        public static XmlNodeList GetNodeList(string? xPathExpression, XmlNode node)
            => node.SelectNodes(xPathExpression!)!;
    }
}
