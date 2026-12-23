using System.Data;
using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Db.Core;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Columns of Table or View.
/// Port of <c>org.compiere.process.TableCreateColumns</c> (380 Java lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.Connection</c> → <see cref="TransactionConnection"/>
/// (its <see cref="TransactionConnection.Connection"/> is the <see cref="DbConnection"/> Java walks);
/// <c>java.sql.DatabaseMetaData</c> → <see cref="DbConnection.GetSchema(string)"/> collections; <c>ResultSet</c> →
/// the metadata rows materialized as the private <see cref="TableMeta"/>/<see cref="ColumnMeta"/> lists and
/// <see cref="DbDataReader"/> for table rows; <c>DB.getConnectionRO()</c> → <see cref="DB.GetConnectionRO"/>.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>DB.getDatabase()</c> is not a static member of the port's <see cref="DB"/>; Java obtains the database from
/// the connection, so the port uses <see cref="CConnection.Get()"/>.<see cref="CConnection.GetDatabase"/> - the same
/// object Java's <c>DB.getDatabase()</c> returns.</item>
/// <item><c>DatabaseMetaData.getColumns(catalog, schema, tableName, null)</c> → the <c>"Columns"</c> schema collection of
/// <see cref="DbConnection.GetSchema(string)"/>. Providers name the result columns differently, so
/// <see cref="SchemaString"/>/<see cref="SchemaInt"/> accept the JDBC name first and then the ADO.NET common name.
/// Catalog/schema restrictions are applied only when the provider reports those columns.</item>
/// <item><c>DatabaseMetaData.getTables(catalog, schema, null, ...)</c> → the <c>"Tables"</c> schema collection. Java asks
/// PostgreSQL for only <c>TABLE</c>/<c>VIEW</c> and every other provider for all types; the port keeps that filter.</item>
/// <item>Java keeps one <c>ResultSet</c> open while opening a second metadata result set on the same connection. ADO.NET
/// permits a single active reader per connection, so the metadata is materialized first (in the same order), then the
/// per-table column rows are processed; the table rows are still read one row at a time from the <see cref="DbDataReader"/>
/// exactly like Java.</item>
/// <item><c>java.sql.Types</c> constants are not available in .NET; the same JDBC values are declared as private
/// constants below.</item>
/// <item><c>M_Element</c> (AD_Element) is not ported; the generated <see cref="X_AD_Element"/> row is used exactly where
/// Java uses <c>M_Element</c>. <c>M_Element.get(ctx, columnName)</c> is reproduced by <see cref="GetElement"/>
/// (<c>UPPER(ColumnName)=?</c> ordered by <c>AD_Element_ID</c>); a new element gets the same defaults as Java's
/// constructor (column name for name/print name, entity type) and is saved through the generated row.</item>
/// <item><c>MColumn(MTable)</c> is not ported; its body is reproduced inline in <see cref="AddTableColumn"/>:
/// a new <see cref="MColumn"/> with <c>setClientOrg(table)</c>, <c>AD_Table_ID</c> and entity type - the Java
/// constructor adds nothing else.</item>
/// <item>The ported <see cref="MColumn"/> derives from <see cref="PO"/>, not from the generated <c>X_AD_Column</c>, and
/// does not expose the generated typed properties. Java's <c>setXxx(...)</c> calls on the generated <c>X_AD_Column</c>
/// are therefore written through the public PO value layer
/// (<see cref="PO.Set_ValueOfColumn(string?, object?)"/>) with the same column names and the same <c>"Y"</c>/<c>"N"</c>
/// flag values; every value read back uses the PO getters or the <see cref="MColumn"/> accessors
/// (<see cref="MColumn.GetColumnName"/>, <see cref="MColumn.GetAD_Reference_ID"/>, <see cref="MColumn.IsUpdateable"/>).</item>
/// <item><c>MColumn.isSuggestSelectionColumn(columnName, caseSensitive)</c> is not ported as a member of
/// <see cref="MColumn"/>; <see cref="IsSuggestSelectionColumn"/> reproduces the Java logic unchanged.</item>
/// <item><c>AdempiereSystemError</c> is not ported as a separate type; the project convention uses
/// <see cref="AdempiereException"/> with the same message.</item>
/// </list>
/// </remarks>
public class TableCreateColumns : SvrProcess
{
    //	java.sql.Types values (the JDBC constants are not exposed by ADO.NET).
    private const int Types_DATE = 91;
    private const int Types_TIME = 92;
    private const int Types_TIMESTAMP = 93;
    private const int Types_CLOB = 2005;
    private const int Types_BLOB = 2004;
    private const int Types_CHAR = 1;
    private const int Types_VARCHAR = 12;
    private const int Types_INTEGER = 4;
    private const int Types_SMALLINT = 5;
    private const int Types_DECIMAL = 3;
    private const int Types_NUMERIC = 2;

    /// <summary>Entity Type.</summary>
    private string? p_EntityType = "C";	//	ENTITYTYPE_Customization

    /// <summary>Table.</summary>
    private int p_AD_Table_ID;

    /// <summary>CheckAllDBTables.</summary>
    private bool p_AllTables;

    /// <summary>Column Count.</summary>
    private int m_count;

    /// <summary>Prepare - e.g., get Parameters.</summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("EntityType".Equals(name))
            {
                p_EntityType = para[i].GetParameterAsString();
            }
            else if ("AllTables".Equals(name))
            {
                p_AllTables = "Y".Equals(para[i].GetParameter());
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_AD_Table_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>Process.</summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        if (p_AD_Table_ID == 0)
        {
            throw new AdempiereException("@NotFound@ @AD_Table_ID@ " + p_AD_Table_ID);
        }

        log.Info("EntityType=" + p_EntityType
                 + ", AllTables=" + p_AllTables
                 + ", AD_Table_ID=" + p_AD_Table_ID);
        //
        TransactionConnection? conn = null;

        try
        {
            conn = DB.GetConnectionRO();
            var db = CConnection.Get().GetDatabase();
            var md = conn.Connection;
            var catalog = db?.GetCatalog();
            var schema = db?.GetSchema();

            if (p_AllTables)
            {
                AddTable(md, catalog, schema);
            }
            else
            {
                var table = new MTable(GetCtx(), p_AD_Table_ID, Get_TrxName());
                if (table.GetID() == 0)
                {
                    throw new AdempiereException("@NotFound@ @AD_Table_ID@ " + p_AD_Table_ID);
                }

                log.Info(table.GetTableName() + ", EntityType=" + p_EntityType);
                var tableName = table.GetTableName();
                if (DB.IsOracle())
                {
                    tableName = tableName?.ToUpperInvariant();
                }

                //	globalqss 2005-10-24
                if (DB.IsPostgreSQL())
                {
                    tableName = tableName?.ToLowerInvariant();
                }
                //	end globalqss 2005-10-24
                var rs = GetColumns(md, catalog, schema, tableName);
                AddTableColumn(rs, table);
            }

            return "#" + m_count;
        }
        finally
        {
            conn?.Close();
        }
    }   //	doIt

    /// <summary>Add Table.</summary>
    /// <param name="md">Meta data.</param>
    /// <param name="catalog">Catalog.</param>
    /// <param name="schema">Schema.</param>
    private void AddTable(DbConnection md, string? catalog, string? schema)
    {
        //	globalqss 2005-10-25
        var tables = GetTables(md, catalog, schema);
        //	end globalqss 2005-10-25
        foreach (var tableInfo in tables)
        {
            var tableName = tableInfo.TableName;
            var tableType = tableInfo.TableType;

            //	Try to find
            var table = MTable.Get(GetCtx(), tableName);
            //	Create new ?
            if (table is null)
            {
                var tn = tableName.ToUpperInvariant();
                if (tn.StartsWith("T_SELECTION", StringComparison.Ordinal)	//	temp table
                    || tn.EndsWith("_VT", StringComparison.Ordinal)			//	print trl views
                    || tn.EndsWith("_V", StringComparison.Ordinal)			//	views
                    || tn.EndsWith("_V1", StringComparison.Ordinal)			//	views
                    || tn.StartsWith("A_A", StringComparison.Ordinal)		//	asset tables not yet
                    || tn.StartsWith("A_D", StringComparison.Ordinal)		//	asset tables not yet
                    || tn.IndexOf('$') != -1								//	oracle system tables
                    || tn.Contains("EXPLAIN", StringComparison.Ordinal)		//	explain plan
                   )
                {
                    log.Fine("Ignored: " + tableName + " - " + tableType);
                    continue;
                }

                //
                log.Info(tableName + " - " + tableType);

                //	Create New
                table = new MTable(GetCtx(), 0, Get_TrxName());
                table.Set_ValueOfColumn("EntityType", p_EntityType);
                table.Set_ValueOfColumn("Name", tableName);
                table.Set_ValueOfColumn("TableName", tableName);
                //	MTable hides the generated IsView property with IsView(), so the flag goes through the generated base.
                table.Set_ValueOfColumn("IsView", "VIEW".Equals(tableType) ? "Y" : "N");
                if (!table.Save())
                {
                    continue;
                }
            }

            //	Check Columns
            var physicalName = tableName;
            if (DB.IsOracle())
            {
                physicalName = physicalName.ToUpperInvariant();
            }

            //	globalqss 2005-10-24
            if (DB.IsPostgreSQL())
            {
                physicalName = physicalName.ToLowerInvariant();
            }
            //	end globalqss 2005-10-24
            var rsC = GetColumns(md, catalog, schema, physicalName);
            AddTableColumn(rsC, table);
        }
    }   //	addTable

    /// <summary>Add Table Column.</summary>
    /// <param name="columns">Result set with meta data.</param>
    /// <param name="table">Table.</param>
    private void AddTableColumn(List<ColumnMeta> columns, MTable table)
    {
        var tableName = table.GetTableName();
        if (DB.IsOracle())
        {
            tableName = tableName?.ToUpperInvariant();
        }

        //	globalqss 2005-10-24
        if (DB.IsPostgreSQL())
        {
            tableName = tableName?.ToLowerInvariant();
        }
        //	end globalqss 2005-10-24

        foreach (var columnMeta in columns)
        {
            var tn = columnMeta.TableName;
            if (!string.Equals(tableName, tn, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var columnName = columnMeta.ColumnName;
            if (columnName is null)
            {
                continue;
            }

            var existing = table.GetColumn(columnName);
            if (existing is not null)
            {
                continue;
            }

            var dataType = columnMeta.DataType;
            var typeName = columnMeta.TypeName ?? string.Empty;
            var nullable = columnMeta.IsNullable;
            var size = columnMeta.ColumnSize;
            var digits = columnMeta.DecimalDigits;
            //
            log.Config(columnName + " - DataType=" + dataType + " " + typeName
                       + ", Nullable=" + nullable + ", Size=" + size + ", Digits="
                       + digits);
            //
            var column = new MColumn(GetCtx(), 0, Get_TrxName());
            //	MColumn derives from PO (not the generated X_AD_Column), so its values are read and written through the
            //	PO value layer ("ColumnName" style keys); these calls are the same as the Java generated setters.
            //	Java: new MColumn(table) then column.set_TrxName(get_TrxName())
            column.SetClientOrg(table);
            column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_AD_Table_ID, table.GetTable_ID());
            column.Set_TrxName(Get_TrxName());	//	teo_sarca: bug [ 1640908 ]
            column.Set_ValueOfColumn("EntityType", p_EntityType);
            //
            var element = GetElement(columnName);
            if (element is null)
            {
                element = new X_AD_Element(GetCtx(), 0, Get_TrxName());
                element.ColumnName = columnName;
                element.Name = columnName;
                element.PrintName = columnName;
                element.EntityType = p_EntityType;
                //	contribution from teo_sarca, bug [ 1637912 ]
                //	create column and element using the same case as the table,
                //	and the name & description from table
                if (columnName.Equals(table.GetTableName() + "_ID", StringComparison.OrdinalIgnoreCase))
                {
                    element.ColumnName = table.GetTableName() + "_ID";
                    element.Name = table.Get_ValueAsString("Name");
                    element.PrintName = table.Get_ValueAsString("Name");
                }

                element.SaveEx();
            }

            column.Set_ValueOfColumn("ColumnName", element.ColumnName);
            column.Set_ValueOfColumn("Name", element.Name);
            column.Set_ValueOfColumn("Description", element.Description);
            column.Set_ValueOfColumn("Help", element.Help);
            column.Set_ValueOfColumn("AD_Element_ID", element.AD_Element_ID);
            //
            column.Set_ValueOfColumn("IsMandatory", "NO".Equals(nullable) ? "Y" : "N");
            //	Key
            if (columnName.Equals(tableName + "_ID", StringComparison.OrdinalIgnoreCase))
            {
                column.Set_ValueOfColumn("IsKey", "Y");
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.ID);
                column.Set_ValueOfColumn("IsUpdateable", "N");
            }
            //	Account
            //	bug [ 1637912 ]
            else if (columnName.ToUpperInvariant().EndsWith("_ACCT", StringComparison.Ordinal)
                     && size == 10)
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Account);
            }
            //	Account
            else if (columnName.Equals("C_Location_ID", StringComparison.OrdinalIgnoreCase))
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Location);
            }
            //	Product Attribute
            else if (columnName.Equals("M_AttributeSetInstance_ID", StringComparison.OrdinalIgnoreCase))
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.PAttribute);
            }
            //	SalesRep_ID (=User)
            else if (columnName.Equals("SalesRep_ID", StringComparison.OrdinalIgnoreCase))
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Table);
                column.Set_ValueOfColumn("AD_Reference_Value_ID", 190);
            }
            //	ID
            else if (columnName.ToUpperInvariant().EndsWith("_ID", StringComparison.Ordinal))
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.TableDir);
            }
            //	Date
            else if (dataType == Types_DATE || dataType == Types_TIME
                     || dataType == Types_TIMESTAMP
                     //	|| columnName.toUpperCase().indexOf("DATE") != -1
                     || columnName.Equals("Created", StringComparison.OrdinalIgnoreCase)
                     || columnName.Equals("Updated", StringComparison.OrdinalIgnoreCase))
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.DateTime);
            }
            //	CreatedBy/UpdatedBy (=User)
            else if (columnName.Equals("CreatedBy", StringComparison.OrdinalIgnoreCase)
                     || columnName.Equals("UpdatedBy", StringComparison.OrdinalIgnoreCase))
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Table);
                column.Set_ValueOfColumn("AD_Reference_Value_ID", 110);
                column.Set_ValueOfColumn("IsUpdateable", "N");
            }
            //	Entity Type
            else if (columnName.Equals("EntityType", StringComparison.OrdinalIgnoreCase))
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Table);
                column.Set_ValueOfColumn("AD_Reference_Value_ID", 389);
            }
            //	CLOB
            else if (dataType == Types_CLOB)
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.TextLong);
            }
            //	BLOB
            else if (dataType == Types_BLOB)
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Binary);
            }
            //	Amount
            else if (columnName.ToUpperInvariant().IndexOf("AMT", StringComparison.Ordinal) != -1)
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Amount);
            }
            //	Qty
            else if (columnName.ToUpperInvariant().IndexOf("QTY", StringComparison.Ordinal) != -1)
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Quantity);
            }
            //	Boolean
            else if (size == 1
                     && (columnName.ToUpperInvariant().StartsWith("IS", StringComparison.Ordinal)
                         || dataType == Types_CHAR))
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.YesNo);
            }
            //	List
            else if (size < 4 && dataType == Types_CHAR)
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.List);
            }
            //	Name, DocumentNo
            else if (columnName.Equals("Name", StringComparison.OrdinalIgnoreCase)
                     || columnName.Equals("DocumentNo", StringComparison.Ordinal))
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.StringType);
                column.Set_ValueOfColumn("IsIdentifier", "Y");
                column.Set_ValueOfColumn("SeqNo", 1);
            }
            //	String, Text
            else if (dataType == Types_CHAR || dataType == Types_VARCHAR
                     || typeName.StartsWith("NVAR", StringComparison.Ordinal)
                     || typeName.StartsWith("NCHAR", StringComparison.Ordinal))
            {
                if (typeName.StartsWith('N'))	//	MultiByte
                {
                    size /= 2;
                }

                if (size > 255)
                {
                    column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Text);
                }
                else
                {
                    column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.StringType);
                }
            }
            //	Number
            else if (dataType == Types_INTEGER || dataType == Types_SMALLINT
                     || dataType == Types_DECIMAL || dataType == Types_NUMERIC)
            {
                if (size == 10)
                {
                    column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Integer);
                }
                else
                {
                    column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.Number);
                }
            }
            //	??
            else
            {
                column.Set_ValueOfColumn("AD_Reference_ID", DisplayType.StringType);
            }

            column.Set_ValueOfColumn("FieldLength", size);
            if (column.IsUpdateable()
                && (table.IsView()
                    || columnName.Equals("AD_Client_ID", StringComparison.OrdinalIgnoreCase)
                    || columnName.Equals("AD_Org_ID", StringComparison.OrdinalIgnoreCase)
                    || columnName.ToUpperInvariant().StartsWith("CREATED", StringComparison.Ordinal)
                    || columnName.ToUpperInvariant().Equals("UPDATED", StringComparison.Ordinal)))
            {
                column.Set_ValueOfColumn("IsUpdateable", "N");
            }

            //	Check if is a possible selection column
            if (IsSuggestSelectionColumn(column.GetColumnName(), false))
            {
                column.Set_ValueOfColumn("IsSelectionColumn", "Y");
            }

            //	Done
            if (column.Save())
            {
                AddLog(0, null, null, table.GetTableName() + "." + column.GetColumnName());
                m_count++;
            }
        }	//	while columns
    }   //	addTableColumn

    /// <summary>
    /// Port of <c>MColumn.isSuggestSelectionColumn(columnName, caseSensitive)</c> (the static Java method is not a
    /// member of the ported <see cref="MColumn"/>).
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <param name="caseSensitive">Whether the comparison is case sensitive.</param>
    /// <returns>Whether the column is a suggested selection column.</returns>
    private static bool IsSuggestSelectionColumn(string? columnName, bool caseSensitive)
    {
        if (global::Compiere.Util.Util.IsEmpty(columnName, true))
        {
            return false;
        }

        //
        if (columnName == "Value" || (!caseSensitive && columnName!.Equals("Value", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        if (columnName == "Name" || (!caseSensitive && columnName!.Equals("Name", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        if (columnName == "DocumentNo"
            || (!caseSensitive && columnName!.Equals("DocumentNo", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        if (columnName == "Description"
            || (!caseSensitive && columnName!.Equals("Description", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        if (columnName!.IndexOf("Name", StringComparison.Ordinal) != -1
            || (!caseSensitive && columnName.ToUpperInvariant().IndexOf("NAME", StringComparison.Ordinal) != -1))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Java <c>M_Element.get(ctx, columnName)</c>: case-insensitive column-name lookup, first element id wins.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>The element, or <see langword="null"/>.</returns>
    private X_AD_Element? GetElement(string columnName)
        => new Query(GetCtx(), X_AD_Element.Table_Name, "UPPER(ColumnName)=?", Get_TrxName())
            .SetParameters(columnName.ToUpperInvariant())
            .SetOrderBy("AD_Element_ID")
            .First<X_AD_Element>();

    /// <summary>
    /// Materializes the <c>DatabaseMetaData.getTables(catalog, schema, null, ...)</c> rows.
    /// </summary>
    /// <param name="conn">Connection.</param>
    /// <param name="catalog">Catalog restriction.</param>
    /// <param name="schema">Schema restriction.</param>
    /// <returns>The table rows, in provider order.</returns>
    private static List<TableMeta> GetTables(DbConnection conn, string? catalog, string? schema)
    {
        var tables = new List<TableMeta>();
        var rows = conn.GetSchema("Tables");
        foreach (DataRow row in rows.Rows)
        {
            var tableName = SchemaString(row, "TABLE_NAME", "table_name");
            var tableType = SchemaString(row, "TABLE_TYPE", "table_type");
            if (tableName is null || !MatchesSchema(row, catalog, schema))
            {
                continue;
            }

            //	globalqss 2005-10-25: Java filters TABLE/VIEW only for PostgreSQL.
            if (DB.IsPostgreSQL()
                && !(string.Equals(tableType, "TABLE", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(tableType, "VIEW", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            tables.Add(new TableMeta(tableName, tableType));
        }

        return tables;
    }

    /// <summary>
    /// Materializes the <c>DatabaseMetaData.getColumns(catalog, schema, tableName, null)</c> rows.
    /// </summary>
    /// <param name="conn">Connection.</param>
    /// <param name="catalog">Catalog restriction.</param>
    /// <param name="schema">Schema restriction.</param>
    /// <param name="tableName">Table restriction.</param>
    /// <returns>The matching column rows, in provider order.</returns>
    private static List<ColumnMeta> GetColumns(DbConnection conn, string? catalog, string? schema, string? tableName)
    {
        var columns = new List<ColumnMeta>();
        var rows = conn.GetSchema("Columns");
        foreach (DataRow row in rows.Rows)
        {
            var rowTableName = SchemaString(row, "TABLE_NAME", "table_name");
            if (rowTableName is null)
            {
                continue;
            }

            if (tableName is not null
                && !string.Equals(rowTableName, tableName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!MatchesSchema(row, catalog, schema))
            {
                continue;
            }

            columns.Add(new ColumnMeta(
                rowTableName,
                SchemaString(row, "COLUMN_NAME", "column_name"),
                SchemaInt(row, "DATA_TYPE", "data_type"),
                SchemaString(row, "TYPE_NAME", "type_name"),
                SchemaString(row, "IS_NULLABLE", "is_nullable"),
                SchemaInt(row, "COLUMN_SIZE", "column_size"),
                SchemaInt(row, "DECIMAL_DIGITS", "decimal_digits")));
        }

        return columns;
    }

    /// <summary>Applies the catalog/schema restrictions when the provider reports those columns.</summary>
    /// <param name="row">Schema row.</param>
    /// <param name="catalog">Catalog restriction.</param>
    /// <param name="schema">Schema restriction.</param>
    /// <returns>Whether the row belongs to the requested catalog/schema.</returns>
    private static bool MatchesSchema(DataRow row, string? catalog, string? schema)
    {
        if (catalog is not null)
        {
            var value = SchemaString(row, "TABLE_CATALOG", "table_catalog");
            if (value is not null && !string.Equals(value, catalog, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        if (schema is not null)
        {
            var value = SchemaString(row, "TABLE_SCHEMA", "table_schema");
            if (value is not null && !string.Equals(value, schema, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Returns the item at <paramref name="row"/> for the first result column that exists.</summary>
    /// <param name="row">Schema row.</param>
    /// <param name="names">Candidate column names, in lookup order.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    private static object? SchemaValue(DataRow row, params string[] names)
    {
        foreach (var name in names)
        {
            if (!row.Table.Columns.Contains(name))
            {
                continue;
            }

            var value = row[name];
            return value is DBNull ? null : value;
        }

        return null;
    }

    /// <summary>Returns a schema value as a string, or <see langword="null"/>.</summary>
    /// <param name="row">Schema row.</param>
    /// <param name="names">Candidate column names, in lookup order.</param>
    /// <returns>The value as a string, or <see langword="null"/>.</returns>
    private static string? SchemaString(DataRow row, params string[] names)
    {
        var value = SchemaValue(row, names);
        return value is null ? null : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Returns a schema value as an integer, or 0.</summary>
    /// <param name="row">Schema row.</param>
    /// <param name="names">Candidate column names, in lookup order.</param>
    /// <returns>The value as an integer, or 0.</returns>
    private static int SchemaInt(DataRow row, params string[] names)
    {
        var value = SchemaValue(row, names);
        return value is null ? 0 : Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>A <c>getTables</c> row.</summary>
    private sealed class TableMeta
    {
        /// <summary>Creates a table row.</summary>
        /// <param name="tableName">Table name.</param>
        /// <param name="tableType">Table type.</param>
        public TableMeta(string tableName, string? tableType)
        {
            TableName = tableName;
            TableType = tableType;
        }

        /// <summary>Table name.</summary>
        public string TableName { get; }

        /// <summary>Table type.</summary>
        public string? TableType { get; }
    }

    /// <summary>A <c>getColumns</c> row.</summary>
    private sealed class ColumnMeta
    {
        /// <summary>Creates a column row.</summary>
        /// <param name="tableName">Table name.</param>
        /// <param name="columnName">Column name.</param>
        /// <param name="dataType">JDBC data type.</param>
        /// <param name="typeName">Provider type name.</param>
        /// <param name="isNullable">Nullability flag.</param>
        /// <param name="columnSize">Column size.</param>
        /// <param name="decimalDigits">Decimal digits.</param>
        public ColumnMeta(string tableName, string? columnName, int dataType, string? typeName,
            string? isNullable, int columnSize, int decimalDigits)
        {
            TableName = tableName;
            ColumnName = columnName;
            DataType = dataType;
            TypeName = typeName;
            IsNullable = isNullable;
            ColumnSize = columnSize;
            DecimalDigits = decimalDigits;
        }

        /// <summary>Table name.</summary>
        public string TableName { get; }

        /// <summary>Column name.</summary>
        public string? ColumnName { get; }

        /// <summary>JDBC data type.</summary>
        public int DataType { get; }

        /// <summary>Provider type name.</summary>
        public string? TypeName { get; }

        /// <summary>Nullability flag.</summary>
        public string? IsNullable { get; }

        /// <summary>Column size.</summary>
        public int ColumnSize { get; }

        /// <summary>Decimal digits.</summary>
        public int DecimalDigits { get; }
    }
}   //	TableCreateColumns
