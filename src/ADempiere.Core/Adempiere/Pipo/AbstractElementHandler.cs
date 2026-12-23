using System.Globalization;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Pipo.Handler;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo;

/// <summary>
/// Base class of the 2pack (PIPO) element handlers: id/uuid resolution, import logging, record backup and the
/// attribute readers used while importing an XML package.
/// Port of <c>org.adempiere.pipo.AbstractElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/> (the context convention of this port).</item>
/// <item><c>org.xml.sax.Attributes</c> → <see cref="XmlElement"/>: Java passes the SAX attribute view around and reads
/// values by qualified name; the port passes the DOM element built from the same attributes and reads them with
/// <see cref="XmlElement.GetAttribute(string)"/>. A name that the parser did not supply reads as <see langword="null"/>
/// (Java's <c>Attributes.getValue</c>), which the helpers below normalize exactly like Java.</item>
/// <item><c>javax.xml.transform.sax.TransformerHandler</c> (the import log writer carried in the context under
/// <c>LogDocument</c>) → <see cref="XmlWriter"/>: <c>startElement</c>/<c>characters</c>/<c>endElement</c> map one to one
/// to <see cref="XmlWriter.WriteStartElement(string)"/>/<see cref="XmlWriter.WriteString(string)"/>/
/// <see cref="XmlWriter.WriteEndElement"/>.</item>
/// <item><c>org.xml.sax.SAXException</c> has no C# counterpart; the members are not declared to throw it (C# has no
/// checked exceptions).</item>
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>;
/// a <c>Timestamp</c> built from epoch milliseconds becomes <see cref="DateTimeOffset.FromUnixTimeMilliseconds(long)"/>
/// read in local time, which is how Java's <c>new Timestamp(long)</c> renders in the default time zone.</item>
/// <item><c>java.io.FileInputStream</c>/<c>FileOutputStream</c> → <see cref="FileStream"/> /
/// <see cref="File.Create(string)"/> streams; <c>System.out.println</c> stays <see cref="Console.WriteLine(object?)"/>.</item>
/// <item><c>AttributeFiller.getUUIDAttribute</c> / <c>getLastUpdatedTimeAttribute</c> are reused through the
/// <see cref="GetUUIDAttribute"/> / <see cref="GetLastUpdatedTimeAttribute"/> wrappers, so the attribute-name formulas
/// live in the ported <see cref="AttributeFiller"/> only.</item>
/// <item><c>ElementHandler</c> is implemented as in Java. This class stays abstract because the three interface members
/// (<c>StartElement</c>, <c>EndElement</c>, <c>Create</c>) are left to the concrete handlers, exactly as in Java.</item>
/// <item><c>X_AD_Package_Imp_Detail.setAD_Package_Imp_ID</c> / <c>setAD_Org_ID</c>: the generated port class exposes
/// <c>AD_Package_Imp_ID</c> and <c>AD_Org_ID</c> as read-only properties, so the parent link is written with the public
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> and the organization assignment is dropped because the
/// constructor's <c>SetStandardDefaults</c> already stores the context organization (the value Java assigns).</item>
/// </list>
/// </remarks>
public abstract class AbstractElementHandler : ElementHandler
{
    /// <summary>Logger (Java initializes it as <c>CLogger.getCLogger("PackIn")</c>).</summary>
    protected readonly CLogger log = CLogger.GetCLogger("PackIn");

    /// <summary>
    /// Get ID from Name for a table.
    /// TODO: substitute with PO.getAllIDs.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="name">Record name.</param>
    /// <returns>The record id, or 0.</returns>
    public int Get_ID(IDictionary<string, object?> ctx, string tableName, string? name)
        => IDFinder.Get_ID(tableName, name, GetClientId(ctx), GetTrxName(ctx));

    /// <summary>Get ID from UUID for a table.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="uuid">Record UUID.</param>
    /// <returns>The record id, or 0.</returns>
    public int GetIdFromUUID(IDictionary<string, object?> ctx, string tableName, string? uuid)
        => IDFinder.GetIdFromUUID(ctx, tableName, uuid, GetClientId(ctx), GetTrxName(ctx));

    /// <summary>Get Id from Node UUID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="uuid">Node UUID.</param>
    /// <returns>The node id, or 0.</returns>
    public int GetIdFromNodeUUID(IDictionary<string, object?> ctx, string tableName, string? uuid)
        => IDFinder.GetIdFromNodeUUID(tableName, uuid, GetTrxName(ctx));

    /// <summary>Get UUID from id.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="value">Record id.</param>
    /// <returns>The UUID, or <see langword="null"/>.</returns>
    public string? GetUUIDFromId(IDictionary<string, object?> ctx, string tableName, int value)
        => IDFinder.GetUUIDFromId(tableName, value, GetClientId(ctx), GetTrxName(ctx));

    /// <summary>Get Node UUID from Node ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="treeId">Tree id.</param>
    /// <param name="nodeId">Node id.</param>
    /// <returns>The node UUID, or <see langword="null"/>.</returns>
    public string? GetUUIDFromNodeId(IDictionary<string, object?> ctx, string tableName, int treeId, int nodeId)
        => IDFinder.GetUUIDFromNodeId(tableName, treeId, nodeId, GetTrxName(ctx));

    /// <summary>Get ID from column value for a table.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="columnName">Column name.</param>
    /// <param name="value">Column value.</param>
    /// <returns>The record id, or 0.</returns>
    public int Get_IDWithColumn(IDictionary<string, object?> ctx, string tableName, string columnName, object? value)
        => IDFinder.Get_IDWithColumn(tableName, columnName, value, GetClientId(ctx), GetTrxName(ctx));

    /// <summary>
    /// Write results to log and records in history table.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="success">1 for success, anything else for failure.</param>
    /// <param name="objectName">Object name (UUID in the generic handler).</param>
    /// <param name="objectType">Object type (tag name).</param>
    /// <param name="objectID">Original record id.</param>
    /// <param name="objectIDBackup">Backup record id.</param>
    /// <param name="objectStatus">Action ("New"/"Update").</param>
    /// <param name="tableName">Table name of the import detail.</param>
    /// <param name="adTableId">AD_Table_ID of the import detail.</param>
    /// <returns>The id of the written <c>AD_Package_Imp_Detail</c> row.</returns>
    public int RecordLog(IDictionary<string, object?> ctx, int success, string? objectName, string? objectType,
        int objectID, int objectIDBackup, string? objectStatus, string? tableName, int adTableId)
    {
        var recordLayout = new StringBuilder();
        var id = 0;
        var hdDocument = GetLogDocument(ctx)!;
        var result = success == 1 ? "Success" : "Failure";

        recordLayout.Append("Type:")
            .Append(objectType)
            .Append("  -   Name:")
            .Append(objectName)
            .Append("  -  ID:")
            .Append(objectID)
            .Append("  -  Action:")
            .Append(objectStatus)
            .Append("  -  ").Append(result);

        hdDocument.WriteStartElement(result);
        hdDocument.WriteString(recordLayout.ToString());
        hdDocument.WriteEndElement();

        var detail = new X_AD_Package_Imp_Detail(ctx, 0, GetTrxName(ctx));
        //	Java: detail.setAD_Package_Imp_ID(...) uses set_ValueNoCheck; the generated property is read-only here.
        detail.Set_ValueOfColumn(X_AD_Package_Imp_Detail.COLUMNNAME_AD_Package_Imp_ID, GetPackageImpId(ctx));
        //	Java: detail.setAD_Org_ID(Env.getAD_Org_ID(ctx)) - the constructor already set that context value.
        detail.Type = objectType;
        detail.Name = objectName;
        detail.Action = objectStatus;
        detail.Success = result;
        detail.AD_Original_ID = objectID;
        detail.AD_Backup_ID = objectIDBackup;
        detail.TableName = tableName;
        detail.AD_Table_ID = adTableId;
        detail.SaveEx(GetTrxName(ctx));
        id = detail.GetID();

        return id;
    }

    /// <summary>Get ID from Name for a table with a Master reference.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="name">Record name.</param>
    /// <param name="tableNameMaster">Master table name.</param>
    /// <param name="nameMaster">Master record name.</param>
    /// <returns>The record id, or 0.</returns>
    public int Get_IDWithMaster(IDictionary<string, object?> ctx, string tableName, string? name,
        string tableNameMaster, string? nameMaster)
        => IDFinder.Get_IDWithMaster(tableName, name, tableNameMaster, nameMaster, GetTrxName(ctx));

    /// <summary>Get ID from Name for a table with a Master reference and a master column.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="columnName">Column name.</param>
    /// <param name="name">Record name.</param>
    /// <param name="tableNameMaster">Master table name.</param>
    /// <param name="masterId">Master record id.</param>
    /// <returns>The record id, or 0.</returns>
    public int Get_IDWithMasterAndColumn(IDictionary<string, object?> ctx, string tableName, string columnName,
        string? name, string tableNameMaster, int masterId)
        => IDFinder.Get_IDWithMasterAndColumn(tableName, columnName, name, tableNameMaster, masterId,
            GetTrxName(ctx));

    /// <summary>Get ID from Name for a table with a Master reference ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="name">Record name.</param>
    /// <param name="tableNameMaster">Master table name.</param>
    /// <param name="masterId">Master record id.</param>
    /// <returns>The record id, or 0.</returns>
    public int Get_IDWithMaster(IDictionary<string, object?> ctx, string tableName, string? name,
        string tableNameMaster, int masterId)
        => IDFinder.Get_IDWithMaster(tableName, name, tableNameMaster, masterId, GetTrxName(ctx));

    /// <summary>Get ID from Name for a table.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="name">Record name.</param>
    /// <returns>The record id, or 0.</returns>
    public int GetIDbyName(IDictionary<string, object?> ctx, string tableName, string? name)
        => IDFinder.GetIDbyName(tableName, name, GetClientId(ctx), GetTrxName(ctx));

    /// <summary>Get ID from Value for a table.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="value">Record value.</param>
    /// <returns>The record id, or 0.</returns>
    public int GetIDbyValue(IDictionary<string, object?> ctx, string tableName, string? value)
        => IDFinder.GetIDbyValue(tableName, value, GetClientId(ctx), GetTrxName(ctx));

    /// <summary>
    /// Make a backup copy of a record into <c>AD_Package_Imp_Backup</c>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="from">Record to back up.</param>
    /// <returns>The id of the last backup row written (0 when nothing was written).</returns>
    /// <remarks>
    /// The Java if/else chain has no braces, so its <c>else if (referenceId == 20 || referenceId == 28)</c> binds to the
    /// inner <c>if (from != null &amp;&amp; from.get_Value(i) != null)</c>; the same nesting is kept here.
    /// Only display types 10/14/34/17 and 20/28 are backed up, as in Java.
    /// </remarks>
    public int CopyRecord(IDictionary<string, object?> ctx, string tableName, PO? from)
    {
        var idBackup = 0;
        string? colValue = null;
        var tableId = Get_IDWithColumn(ctx, "AD_Table", "TableName", tableName);
        var poInfo = POInfo.GetPOInfo(ctx, tableId, GetTrxName(ctx));
        for (var i = 0; i < poInfo.GetColumnCount(); i++)
        {
            colValue = null;
            var columnId = poInfo.GetAD_Column_ID(poInfo.GetColumnName(i));
            var referenceId = poInfo.GetColumnDisplayType(i);

            idBackup = DB.GetNextID(GetClientId(ctx), "AD_Package_Imp_Backup", GetTrxName(ctx));

            const string SqlDetail = "SELECT MAX(AD_PACKAGE_IMP_DETAIL_ID) FROM AD_PACKAGE_IMP_DETAIL";
            var idDetail = DB.GetSQLValue(GetTrxName(ctx), SqlDetail) + 1;

            if (referenceId is 10 or 14 or 34 or 17)
            {
                if (from is not null && from.Get_Value(i) is not null)
                {
                    colValue = from.Get_Value(i)!.ToString()!.Replace("'", "''", StringComparison.Ordinal);
                }
                else if (referenceId is 20 or 28)
                {
                    if (from is not null && from.Get_Value(i) is not null)
                    {
                        colValue = from.Get_Value(i)!.ToString()!.Replace("'", "''", StringComparison.Ordinal);
                    }
                }
            }

            var sqlB = new StringBuilder("INSERT INTO AD_Package_Imp_Backup")
                .Append("(AD_Client_ID, AD_Org_ID, CreatedBy, UpdatedBy, ")
                .Append("AD_PACKAGE_IMP_BACKUP_ID, AD_PACKAGE_IMP_DETAIL_ID, AD_PACKAGE_IMP_ID,")
                .Append(" AD_TABLE_ID, AD_COLUMN_ID, AD_REFERENCE_ID, COLVALUE)")
                .Append("VALUES(")
                .Append(' ').Append(Env.GetAD_Client_ID(ctx))
                .Append(", ").Append(Env.GetAD_Org_ID(ctx))
                .Append(", ").Append(Env.GetAD_User_ID(ctx))
                .Append(", ").Append(Env.GetAD_User_ID(ctx))
                .Append(", ").Append(idBackup)
                .Append(", ").Append(idDetail)
                .Append(", ").Append(GetPackageImpId(ctx))
                .Append(", ").Append(tableId)
                .Append(", ").Append(columnId == -1 ? "null" : columnId)
                .Append(", ").Append(referenceId == -1 ? "null" : referenceId)
                .Append(", '")
                .Append(colValue ?? (from is not null ? from.Get_Value(i) : "null"))
                .Append("')");

            var no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: GetTrxName(ctx));
            if (no == -1)
            {
                log.Info("Insert to import backup failed");
            }
        }

        return idBackup;
    }

    /// <summary>Open an input file for processing.</summary>
    /// <param name="filePath">File with path.</param>
    /// <returns>The stream, or <see langword="null"/> when the file does not exist.</returns>
    public FileStream? OpenInputfile(string filePath)
    {
        try
        {
            return new FileStream(filePath, FileMode.Open, FileAccess.Read);
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine("File not found: " + filePath);
            return null;
        }
    }

    /// <summary>Open an output file for processing.</summary>
    /// <param name="filePath">File with path.</param>
    /// <returns>The stream, or <see langword="null"/> when the file cannot be created.</returns>
    public FileStream? OpenOutputfile(string filePath)
    {
        try
        {
            return new FileStream(filePath, FileMode.Create, FileAccess.Write);
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine("File not found: " + filePath);
            return null;
        }
    }

    /// <summary>Copy one stream into another byte by byte.</summary>
    /// <param name="source">Source stream.</param>
    /// <param name="target">Target stream.</param>
    /// <returns>0 on success, -1 when the copy failed.</returns>
    public int CopyFile(Stream source, Stream target)
    {
        var byteCount = 0;
        var success = 0;
        try
        {
            while (true)
            {
                var data = source.ReadByte();
                if (data < 0)
                {
                    break;
                }

                target.WriteByte((byte)data);
                byteCount++;
            }

            source.Close();
            target.Close();
        }
        catch (Exception e)
        {
            Console.WriteLine("Error occurred while copying.  " + byteCount + " bytes copied.");
            log.Log(LogLevel.Severe, e.Message, e);
            success = -1;
        }

        return success;
    }

    /// <summary>Get client id.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>The context client id.</returns>
    protected int GetClientId(IDictionary<string, object?> ctx) => Env.GetContextAsInt(ctx, "AD_Client_ID");

    /// <summary>Get AD_Package_Imp_ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>The package import id from the context.</returns>
    protected int GetPackageImpId(IDictionary<string, object?> ctx) => Env.GetContextAsInt(ctx, "AD_Package_Imp_ID");

    /// <summary>Get update system maintained dictionary flag.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>The update mode, or <c>""</c>.</returns>
    protected string GetUpdateMode(IDictionary<string, object?> ctx) => Env.GetContext(ctx, "UpdateMode");

    /// <summary>Get current transaction name.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>The transaction name, or <c>""</c>.</returns>
    protected string GetTrxName(IDictionary<string, object?> ctx) => Env.GetContext(ctx, "TrxName");

    /// <summary>Get shared import-log document.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>The log writer, or <see langword="null"/> when the context has none.</returns>
    protected XmlWriter? GetLogDocument(IDictionary<string, object?> ctx)
        => ctx.TryGetValue("LogDocument", out var value) ? value as XmlWriter : null;

    /// <summary>Get package directory.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>The package directory, or <c>""</c>.</returns>
    protected string GetPackageDirectory(IDictionary<string, object?> ctx)
        => Env.GetContext(ctx, "PackageDirectory");

    /// <summary>Process element by entity type and user setting.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="entityType">Entity type of the element.</param>
    /// <returns>Whether the element should be processed.</returns>
    protected bool IsProcessElement(IDictionary<string, object?> ctx, string? entityType)
        => entityType is "D" or "C"
            ? string.Equals(GetUpdateMode(ctx), "true", StringComparison.OrdinalIgnoreCase)
            : true;

    /// <summary>Return <see langword="null"/> for the empty string.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="qName">Qualified attribute name.</param>
    /// <returns>The attribute value, or <see langword="null"/> when absent or empty.</returns>
    protected string? GetStringValue(XmlElement element, string qName)
    {
        var s = element.HasAttribute(qName) ? element.GetAttribute(qName) : null;
        return string.Equals(s, "", StringComparison.Ordinal) ? null : s;
    }

    /// <summary>Get Boolean value from attributes.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="columnName">Attribute name.</param>
    /// <returns>The boolean value, or <see langword="false"/>.</returns>
    protected bool GetBooleanValue(XmlElement element, string columnName)
    {
        var value = element.HasAttribute(columnName) ? element.GetAttribute(columnName) : null;
        if (!global::Compiere.Util.Util.IsEmpty(value))
        {
            //	Java: Boolean.valueOf(value).booleanValue() - only the literal "true", ignoring case.
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }

        //	Default
        return false;
    }

    /// <summary>Get UUID value from attributes.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="columnName">Column name whose UUID attribute is read.</param>
    /// <returns>The UUID attribute, or <see langword="null"/>.</returns>
    protected string? GetUUIDValue(XmlElement element, string columnName)
        => GetStringValue(element, GetUUIDAttribute(columnName));

    /// <summary>Get Integer Value with default value.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="name">Attribute name.</param>
    /// <param name="defaultValue">Value used when the attribute is empty.</param>
    /// <returns>The parsed value.</returns>
    protected int GetIntValue(XmlElement element, string name, int defaultValue)
    {
        var value = element.HasAttribute(name) ? element.GetAttribute(name) : null;
        if (global::Compiere.Util.Util.IsEmpty(value, true))
        {
            return defaultValue;
        }

        return int.Parse(value!.Trim(), CultureInfo.InvariantCulture);
    }

    /// <summary>Get Long Value.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="name">Attribute name.</param>
    /// <param name="defaultValue">Value used when the attribute is empty.</param>
    /// <returns>The parsed value.</returns>
    protected long GetLongValue(XmlElement element, string name, int defaultValue)
    {
        var value = element.HasAttribute(name) ? element.GetAttribute(name) : null;
        if (global::Compiere.Util.Util.IsEmpty(value, true))
        {
            return defaultValue;
        }

        return long.Parse(value!.Trim(), CultureInfo.InvariantCulture);
    }

    /// <summary>Get Double Value.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="name">Attribute name.</param>
    /// <param name="defaultValue">Value used when the attribute is empty.</param>
    /// <returns>The parsed value.</returns>
    protected double GetDoubleValue(XmlElement element, string name, double defaultValue)
    {
        var value = element.HasAttribute(name) ? element.GetAttribute(name) : null;
        if (global::Compiere.Util.Util.IsEmpty(value, true))
        {
            return defaultValue;
        }

        return double.Parse(value!.Trim(), CultureInfo.InvariantCulture);
    }

    /// <summary>Get Timestamp Value.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="name">Attribute name (epoch milliseconds).</param>
    /// <returns>The date, or <see langword="null"/>.</returns>
    protected DateTime? GetTimestampValue(XmlElement element, string name)
    {
        var time = GetLongValue(element, name, 0);
        if (time > 0)
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(time).LocalDateTime;
        }

        // default
        return null;
    }

    /// <summary>Get Integer value with 0 as default.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="name">Attribute name.</param>
    /// <returns>The parsed value.</returns>
    protected int GetIntValue(XmlElement element, string name) => GetIntValue(element, name, 0);

    /// <summary>Get large decimal value.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="name">Attribute name.</param>
    /// <returns>The value as a decimal.</returns>
    protected decimal GetBigDecimalValue(XmlElement element, string name)
        => (decimal)GetDoubleValue(element, name, 0.0);

    /// <summary>Get value for the long attribute of a PO.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <returns>The epoch-millisecond value, or 0.</returns>
    protected long GetLastUpdatedTime(XmlElement element)
        => GetLongValue(element, GetLastUpdatedTimeAttribute(), 0);

    /// <summary>UUID attribute name of a column (Java's <c>AttributeFiller.getUUIDAttribute</c>).</summary>
    /// <param name="name">Column name.</param>
    /// <returns>The column name followed by <c>UUID</c>.</returns>
    protected static string GetUUIDAttribute(string name) => AttributeFiller.GetUUIDAttribute(name);

    /// <summary>Last-updated attribute name (Java's <c>AttributeFiller.getLastUpdatedTimeAttribute</c>).</summary>
    /// <returns><c>Last_</c> followed by <c>Updated</c>.</returns>
    protected static string GetLastUpdatedTimeAttribute() => AttributeFiller.GetLastUpdatedTimeAttribute();



    /// <summary>Handles the start of an XML element during import (virtual no-op; concrete handlers override).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public virtual void StartElement(IDictionary<string, object?> ctx, Element element)
    {
    }

    /// <summary>Handles the closing of an XML element during import (virtual no-op; concrete handlers override).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public virtual void EndElement(IDictionary<string, object?> ctx, Element element)
    {
    }

    /// <summary>Writes the XML element during export (virtual no-op; concrete handlers override).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public virtual void Create(IDictionary<string, object?> ctx, System.Xml.XmlWriter document)
    {
    }
}
