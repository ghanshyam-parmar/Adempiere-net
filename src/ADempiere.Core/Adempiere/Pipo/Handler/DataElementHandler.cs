using System.Globalization;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Import the <c>adempieredata</c> data blocks (<c>data</c>/<c>dtable</c>/<c>drow</c>/<c>dcolumn</c>) and export a data
/// block (<c>data</c>) for a SQL statement over one table.
/// Port of <c>org.adempiere.pipo.handler.DataElementHandler</c> (with its two inner handlers
/// <c>DataRowElementHandler</c> and <c>DataColumnElementHandler</c>).
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>;
/// <c>org.xml.sax.Attributes</c>/<c>AttributesImpl</c> → <see cref="XmlElement"/> (readers) and
/// <see cref="Dictionary{TKey,TValue}"/> (writers); <c>org.xml.sax.SAXException</c> has no C# counterpart, so the
/// places that threw it throw <see cref="InvalidOperationException"/> instead.</item>
/// <item>Java's non-static inner classes cannot be expressed directly; they are nested classes that keep an explicit
/// reference to the outer handler and read/write the outer state (<c>genericPO</c>, <c>objectStatus</c>,
/// <c>AD_Backup_ID</c>, <c>d_tablename</c>) through it. The Java fields keep their roles with C# names.</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c>/<c>ResultSetMetaData</c> → the port's
/// <see cref="SqlStatement"/> with <c>ExecuteReader</c> and <see cref="System.Data.Common.DbDataReader"/>
/// (<c>FieldCount</c>/<c>GetName</c>/<c>GetValue</c>/indexer). Java's one-based JDBC indexes become zero-based reader
/// indexes; <c>rs.getObject("name")</c> is read from the column position of the <c>NAME</c> column.</item>
/// <item><c>DB.createStatement()</c> → <see cref="DB.PrepareStatement(string, string?)"/> (the port has no plain
/// statement factory); the SELECT of a data export therefore runs on the import transaction. Nested selects are
/// executed while the outer reader is open, exactly as Java does on one connection.</item>
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp.valueOf</c> →
/// <see cref="DateTime.Parse(string, IFormatProvider)"/> with the invariant culture; <c>Boolean.valueOf</c> keeps the
/// Java rule (only "true", ignoring case) instead of .NET's wider <see cref="bool.Parse(string)"/>;
/// <c>StringBuilder</c> → <see cref="StringBuilder"/>.</item>
/// <item>Java's <c>System.err.println(line)</c> in the code-snippet helper has no counterpart here; the data handler
/// itself only logs through <see cref="CLogger"/>.</item>
/// <item>The Java <c>if (false)</c> debug loop that prints the POInfo columns and the hard-coded defaults map (empty in
/// Java, so its body is unreachable) are omitted as dead code; no behavior is lost.</item>
/// <item><c>POSaveFailedException</c> is not ported; its ancestor <see cref="AdempiereException"/> is thrown, which is
/// what the import caller catches.</item>
/// </list>
/// </remarks>
public class DataElementHandler : AbstractElementHandler
{
    private PO? genericPO;
    private int adBackupId = -1;
    private string? objectStatus;
    private string? dTableName;

    private readonly DataRowElementHandler rowHandler;
    private readonly DataColumnElementHandler columnHandler;

    /// <summary>Creates the handler and its inner row/column handlers.</summary>
    public DataElementHandler()
    {
        rowHandler = new DataRowElementHandler(this);
        columnHandler = new DataColumnElementHandler(this);
    }

    /// <summary>Handle the start of a data block element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void StartElement(IDictionary<string, object?> ctx, Element element)
    {
        var elementValue = element.GetElementValue();
        var atts = element.Attributes;
        if (elementValue is "adempieredata" or "data")
        {
            log.Info(elementValue);
            if (atts.HasAttribute("clientname"))
            {
                var adClientId = IDFinder.Get_ID("AD_Client", GetStringValue(atts, "clientname"), GetClientId(ctx),
                    GetTrxName(ctx));
                //	Java: Env.setContext(ctx, "AD_Client_ID", AD_Client_ID) - the port's Env has no setter.
                ctx["AD_Client_ID"] = adClientId;
                log.Info("adempieredata: client set to " + adClientId + " " + GetStringValue(atts, "clientname"));
            }
        }
        else if (elementValue == "dtable")
        {
            log.Info(elementValue + " " + GetStringValue(atts, "name"));
            dTableName = GetStringValue(atts, "name");
        }
        // row element, adempieredata
        else if (elementValue == "drow")
        {
            rowHandler.StartElement(ctx, element);
        }
        // column element, adempieredata
        else if (elementValue == "dcolumn")
        {
            columnHandler.StartElement(ctx, element);
        }
    }

    /// <summary>Handle the end of a data block element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void EndElement(IDictionary<string, object?> ctx, Element element)
    {
        var elementValue = element.GetElementValue();
        if (elementValue == "drow")
        {
            rowHandler.EndElement(ctx, element);
        }
    }

    /// <summary>Export a data block for the SQL statement of the package detail.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public override void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var sql = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_SQLStatement);
        var tableId = Env.GetContextAsInt(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_Table_ID);
        var atts = new Dictionary<string, string>(StringComparer.Ordinal);
        StartElement(document, "data", atts);
        try
        {
            using var stmt = DB.PrepareStatement(sql, GetTrxName(ctx));
            using var rs = stmt.ExecuteReader();
            var columns = rs.FieldCount;
            var sql1 = "SELECT TableName FROM AD_Table WHERE AD_Table_ID=?";
            var tableName = DB.GetSQLValueStringEx(null, sql1, tableId);
            atts.Clear();
            atts["name"] = tableName ?? "";
            StartElement(document, "dtable", atts);
            while (rs.Read())
            {
                atts.Clear();
                var key1 = 0;
                var nameatts = "";
                for (var i = 0; i < columns; i++)
                {
                    var colName = rs.GetName(i).ToUpperInvariant();
                    if (string.Equals(colName, "NAME", StringComparison.Ordinal) && rs.GetValue(i) is not DBNull)
                    {
                        nameatts = "" + rs.GetValue(i);
                    }

                    var sql2 = "SELECT ColumnName FROM AD_Column "
                               + "WHERE isKey = 'Y' AND "
                               + "AD_Table_ID = ? AND "
                               + "Upper(ColumnName)= '" + colName + "'";
                    var cName = DB.GetSQLValueStringEx(null, sql2, tableId);
                    if (cName is not null)
                    {
                        if (string.Equals(cName.ToUpperInvariant(), colName, StringComparison.Ordinal) && key1 == 0)
                        {
                            atts["key1name"] = cName;
                            atts["lookupkey1name"] = "" + rs.GetValue(i);
                            key1 = 1;
                        }
                        else if (string.Equals(cName.ToUpperInvariant(), colName, StringComparison.Ordinal) && key1 == 1)
                        {
                            atts["key2name"] = cName;
                            atts["lookupkey2name"] = "" + rs.GetValue(i);
                            key1 = 2;
                        }
                    }
                }

                atts["name"] = nameatts;
                if (key1 == 0)
                {
                    atts["key1name"] = "";
                    atts["lookupkey1name"] = "";
                    key1 = 1;
                }

                if (key1 == 1)
                {
                    atts["key2name"] = "";
                    atts["lookupkey2name"] = "";
                }

                StartElement(document, "drow", atts);
                for (var i = 0; i < columns; i++)
                {
                    atts.Clear();
                    var colName = rs.GetName(i).ToUpperInvariant();
                    var sql2 = "Select A.ColumnName, B.Name "
                               + "From AD_Column A, AD_Reference B "
                               + "Where Upper(A.columnname) = ? and "
                               + "A.AD_TABLE_ID = ? and "
                               + "A.AD_Reference_ID = B.AD_Reference_ID";
                    try
                    {
                        using var pstmt = DB.PrepareStatement(sql2, [colName, tableId], GetTrxName(ctx));
                        using var rs1 = pstmt.ExecuteReader();
                        while (rs1.Read())
                        {
                            // added 9/3/05
                            atts.Clear();
                            var columnName = Convert.ToString(rs1["ColumnName"], CultureInfo.InvariantCulture);
                            var className = Convert.ToString(rs1["Name"], CultureInfo.InvariantCulture);
                            atts["name"] = columnName ?? "";
                            atts["class"] = className ?? "";
                            if (className is "Date" or "Date+Time" or "Time")
                            {
                                //	Java: "" + rs.getTimestamp(i) - java.sql.Timestamp.toString() shape.
                                atts["value"] = rs.IsDBNull(i)
                                    ? "null"
                                    : ToTimestampString(rs.GetDateTime(i));
                            }
                            else
                            {
                                atts["value"] = ObjectToString(rs.GetValue(i));
                            }

                            if (!string.Equals(columnName, "Created", StringComparison.Ordinal)
                                && !string.Equals(columnName, "CreatedBy", StringComparison.Ordinal)
                                && !string.Equals(columnName, "Updated", StringComparison.Ordinal)
                                && !string.Equals(columnName, "UpdatedBy", StringComparison.Ordinal))
                            {
                                StartElement(document, "dcolumn", atts);
                                document.WriteEndElement();
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        log.Log(LogLevel.Severe, "getData", e);
                    }
                }

                document.WriteEndElement(); //	drow
            }

            document.WriteEndElement(); //	dtable
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "getData", e);
        }

        document.WriteEndElement(); //	data
    }

    /// <summary>Write an element with its attributes (Java's <c>startElement("", "", name, atts)</c>).</summary>
    /// <param name="document">Output writer.</param>
    /// <param name="name">Element name.</param>
    /// <param name="atts">Attribute name/value pairs.</param>
    private static void StartElement(XmlWriter document, string name, Dictionary<string, string> atts)
    {
        document.WriteStartElement(name);
        foreach (var attribute in atts)
        {
            document.WriteAttributeString(attribute.Key, attribute.Value);
        }
    }

    /// <summary>Render a value like Java's string concatenation (<c>"" + object</c>, where <c>null</c> prints
    /// <c>"null"</c>).</summary>
    /// <param name="value">Value to render.</param>
    /// <returns>The rendered value.</returns>
    private static string ObjectToString(object? value)
        => value is null or DBNull ? "null" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

    /// <summary>Render a timestamp like <c>java.sql.Timestamp.toString()</c>.</summary>
    /// <param name="value">Timestamp.</param>
    /// <returns>The formatted value.</returns>
    private static string ToTimestampString(DateTime value)
        => value.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture);

    /// <summary>
    /// Import the <c>drow</c> element: load or create the row, then (on the closing tag) save it and log the result.
    /// Port of the Java inner class <c>DataRowElementHandler</c>.
    /// </summary>
    private sealed class DataRowElementHandler : AbstractElementHandler
    {
        private readonly DataElementHandler owner;

        /// <summary>Creates the inner handler for its outer handler.</summary>
        /// <param name="owner">Outer data handler.</param>
        public DataRowElementHandler(DataElementHandler owner) => this.owner = owner;

        /// <summary>Handle the start of a <c>drow</c> element.</summary>
        /// <param name="ctx">Context.</param>
        /// <param name="element">Parsed element.</param>
        public override void StartElement(IDictionary<string, object?> ctx, Element element)
        {
            var elementValue = element.GetElementValue();
            var atts = element.Attributes;
            log.Info(elementValue + " " + GetStringValue(atts, "name"));
            var table = MTable.Get(ctx, owner.dTableName)!;

            var dRowName = GetStringValue(atts, "name");

            // name can be null if there are keyXname attributes.
            if (dRowName is not null && !string.Equals(dRowName, "", StringComparison.Ordinal))
            {
                var id = Get_ID(ctx, owner.dTableName!, dRowName);
                var entity = table.GetPO(id, GetTrxName(ctx));
                owner.genericPO = entity;
                if (id > 0)
                {
                    if (entity is null || entity.GetID() != id)
                    {
                        //	Java: throw new SAXException("id not found")
                        throw new InvalidOperationException("id not found");
                    }

                    owner.adBackupId = CopyRecord(ctx, owner.dTableName!, entity);
                    owner.objectStatus = "Update";
                }
                else
                {
                    owner.objectStatus = "New";
                    owner.adBackupId = 0;
                }
            }
            // keyXname and lookupkeyXname.
            else
            {
                var sql = "select * from " + owner.dTableName;
                var whereand = " where";
                var currentKey = "key1name";
                if (GetStringValue(atts, currentKey) is { Length: > 0 } key1)
                {
                    sql = sql + whereand + " " + key1 + "=" + GetStringValue(atts, "lookup" + currentKey);
                    whereand = " and";
                }

                currentKey = "key2name";
                if (GetStringValue(atts, currentKey) is { Length: > 0 } key2)
                {
                    sql = sql + whereand + " " + key2 + "=" + GetStringValue(atts, "lookup" + currentKey);
                    whereand = " and";
                }

                if (string.Equals(whereand, " where", StringComparison.Ordinal))
                {
                    log.Warning("no name or keyXname attribute defined.");
                }

                sql = sql + whereand + " AD_Client_ID=" + GetClientId(ctx);
                // Load GenericPO from rs, in fact ID could not exist e.g. Attribute Value
                try
                {
                    using var pstmt = DB.PrepareStatement(sql, GetTrxName(ctx));
                    using var rs = pstmt.ExecuteReader();
                    if (rs.Read())
                    {
                        owner.objectStatus = "Update";
                        owner.genericPO = table.GetPO(rs, GetTrxName(ctx));
                    }
                    else
                    {
                        owner.objectStatus = "New";
                        var entity = table.GetPO(0, GetTrxName(ctx))!;
                        owner.genericPO = entity;
                        // set keyXname.
                        currentKey = "key1name";
                        if (GetStringValue(atts, currentKey) is { Length: > 0 } colName)
                        {
                            var valueObject = GetStringValue(atts, "lookup" + currentKey);
                            if (colName.EndsWith("_ID", StringComparison.Ordinal)
                                && valueObject is not null
                                && valueObject.Contains("SELECT", StringComparison.Ordinal))
                            {
                                valueObject = DB.GetSQLValueStringEx(GetTrxName(ctx), valueObject);
                            }

                            entity.Set_ValueOfColumn(colName, valueObject);
                        }

                        currentKey = "key2name";
                        if (GetStringValue(atts, currentKey) is { Length: > 0 } colName2)
                        {
                            var valueObject = GetStringValue(atts, "lookup" + currentKey);
                            if (colName2.EndsWith("_ID", StringComparison.Ordinal)
                                && valueObject is not null
                                && valueObject.Contains("SELECT", StringComparison.Ordinal))
                            {
                                valueObject = DB.GetSQLValueStringEx(GetTrxName(ctx), valueObject);
                            }

                            entity.Set_ValueOfColumn(colName2, valueObject);
                        }
                    }
                }
                catch (Exception e)
                {
                    log.Warning("keyXname attribute. init from rs error." + e);
                    //	Java: throw new SAXException(e.getMessage())
                    throw new InvalidOperationException(e.Message, e);
                }
            }

            // globalqss: set AD_Client_ID to the client setted in adempieredata
            var rowEntity = owner.genericPO!;
            if (GetClientId(ctx) > 0 && rowEntity.GetAD_Client_ID() != GetClientId(ctx))
            {
                rowEntity.Set_ValueOfColumn("AD_Client_ID", GetClientId(ctx));
            }

            // if new. TODO: no defaults for keyXname.
            if (dRowName is not null && !string.Equals(dRowName, "", StringComparison.Ordinal)
                && rowEntity.Get_ValueAsInt(rowEntity.GetColumnIndex(owner.dTableName + "_ID")) == 0)
            {
                log.Info("new genericPO, table: " + owner.dTableName + " name:" + dRowName);
                rowEntity.Set_ValueOfColumn("Name", dRowName);
                rowEntity.SetIsDirectLoad(true);
                //	Set defaults. Java's defaults map is empty (hard-coded, never filled), so the branch is dead.
            }
        }

        /// <summary>Handle the closing <c>drow</c> element: save the row and record the log entry.</summary>
        /// <param name="ctx">Context.</param>
        /// <param name="element">Parsed element.</param>
        public override void EndElement(IDictionary<string, object?> ctx, Element element)
        {
            if (owner.genericPO is { } entity)
            {
                var tableId = Get_IDWithColumn(ctx, "AD_Table", "TableName", owner.dTableName);
                if (entity.Save(GetTrxName(ctx)))
                {
                    RecordLog(ctx, 1, entity.Get_TableName(), "Data", entity.GetID(),
                        owner.adBackupId, owner.objectStatus, owner.dTableName, tableId);
                }
                else
                {
                    RecordLog(ctx, 0, entity.Get_TableName(), "Data", entity.GetID(),
                        owner.adBackupId, owner.objectStatus, owner.dTableName, tableId);
                    //	Java: throw new POSaveFailedException("GenericPO") - its ancestor is thrown (see remarks).
                    throw new AdempiereException("GenericPO");
                }

                owner.genericPO = null;
            }
        }

        /// <summary>Export is handled by the outer handler (nothing to do).</summary>
        /// <param name="ctx">Context.</param>
        /// <param name="document">Output writer.</param>
        public override void Create(IDictionary<string, object?> ctx, XmlWriter document)
        {
        }
    }

    /// <summary>
    /// Import the <c>dcolumn</c> element: set the column value on the current row.
    /// Port of the Java inner class <c>DataColumnElementHandler</c>.
    /// </summary>
    private sealed class DataColumnElementHandler : AbstractElementHandler
    {
        private readonly DataElementHandler owner;

        /// <summary>Creates the inner handler for its outer handler.</summary>
        /// <param name="owner">Outer data handler.</param>
        public DataColumnElementHandler(DataElementHandler owner) => this.owner = owner;

        /// <summary>Handle the start of a <c>dcolumn</c> element.</summary>
        /// <param name="ctx">Context.</param>
        /// <param name="element">Parsed element.</param>
        public override void StartElement(IDictionary<string, object?> ctx, Element element)
        {
            var elementValue = element.GetElementValue();
            var atts = element.Attributes;
            log.Info(elementValue + " " + GetStringValue(atts, "name"));
            var columnName = GetStringValue(atts, "name");
            var tableId = Get_IDWithColumn(ctx, "AD_Table", "TableName", owner.dTableName);
            var id = Get_IDWithMasterAndColumn(ctx, "AD_Column", "ColumnName", columnName, "AD_Table", tableId);
            var sql = new StringBuilder("SELECT IsUpdateable FROM AD_column WHERE AD_Column_ID = ?");
            var isUpdateable = DB.GetSQLValueStringEx(GetTrxName(ctx), sql.ToString(), id);
            sql = new StringBuilder("SELECT IsKey FROM AD_column WHERE AD_Column_ID = ?");
            var isKey = DB.GetSQLValueStringEx(GetTrxName(ctx), sql.ToString(), id);
            if (owner.objectStatus == "New" || (isKey == "N" &&
                                                isUpdateable == "Y" &&
                                                (!string.Equals(GetStringValue(atts, "name"), "CreatedBy",
                                                     StringComparison.Ordinal)
                                                 || !string.Equals(GetStringValue(atts, "name"), "UpdatedBy",
                                                     StringComparison.Ordinal))))
            {
                var name = GetStringValue(atts, "name");
                var value = GetStringValue(atts, "value");
                if (value is not null && !string.Equals(value, "null", StringComparison.Ordinal))
                {
                    var className = GetStringValue(atts, "class");
                    if (className is "String" or "Text" or "List" or "Yes-No" or "Button" or "Memo" or "Text Long"
                        || name is "AD_Language" or "EntityType")
                    {
                        owner.genericPO!.Set_ValueOfColumn(name, value);
                    }
                    else if (className is "Number" or "Amount" or "Quantity" or "Costs+Prices")
                    {
                        owner.genericPO!.Set_ValueOfColumn(name, decimal.Parse(value, CultureInfo.InvariantCulture));
                    }
                    else if (className is "Integer" or "ID" or "Table Direct" or "Table" or "Location (Address)"
                             or "Account" or "Color)" or "Search" or "Locator (WH)" or "Product Attribute")
                    {
                        owner.genericPO!.Set_ValueOfColumn(name, int.Parse(value, CultureInfo.InvariantCulture));
                    }
                    else if (className == "Boolean")
                    {
                        //	Java: Boolean.valueOf(value) - only the literal "true", ignoring case.
                        owner.genericPO!.Set_ValueOfColumn(name,
                            string.Equals(value, "true", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (className is "Date" or "Date+Time" or "Time")
                    {
                        owner.genericPO!.Set_ValueOfColumn(name,
                            DateTime.Parse(value, CultureInfo.InvariantCulture));
                    } //Binary,  Radio, RowID, Image not supported
                }
                else
                {
                    // value is null
                    var lookupName = GetStringValue(atts, "lookupname");
                    if (lookupName is { Length: > 0 } && name is { Length: > 3 } lookupColumnName)
                    {
                        // globalqss - bring support from XML2AD to lookupname
                        var mTableName = lookupColumnName.Substring(0, lookupColumnName.Length - 3);
                        owner.genericPO!.Set_ValueOfColumn(name,
                            GetIDbyName(ctx, mTableName, lookupName));
                    }
                    else
                    {
                        var lookupValue = GetStringValue(atts, "lookupvalue");
                        if (lookupValue is { Length: > 0 } && name is { Length: > 3 } columnName2)
                        {
                            // globalqss - bring support from XML2AD to lookupvalue
                            var mTableName = columnName2.Substring(0, columnName2.Length - 3);
                            owner.genericPO!.Set_ValueOfColumn(name,
                                GetIDbyValue(ctx, mTableName, lookupValue));
                        }
                    }
                }
            }
        }

        /// <summary>Handle the end of the element (nothing to do).</summary>
        /// <param name="ctx">Context.</param>
        /// <param name="element">Parsed element.</param>
        public override void EndElement(IDictionary<string, object?> ctx, Element element)
        {
        }

        /// <summary>Export is handled by the outer handler (nothing to do).</summary>
        /// <param name="ctx">Context.</param>
        /// <param name="document">Output writer.</param>
        public override void Create(IDictionary<string, object?> ctx, XmlWriter document)
        {
        }
    }
}
