using System.Data;
using System.Data.Common;
using System.Text;
using Compiere.Util;

namespace Compiere.Db;

/// <summary>
/// Dumps JDBC/ADO.NET metadata (catalogs, schemas, data types).
/// Port of <c>org.compiere.db.JDBCInfo</c>.
/// </summary>
/// <remarks>
/// Deviation: Java reads <c>java.sql.DatabaseMetaData</c>; the port uses <see cref="DbConnection.GetSchema(string)"/>
/// and the connection's own properties, which is the ADO.NET equivalent. Java's <c>main</c> (a developer tool that calls
/// <c>Adempiere.startup</c>) is not ported.
/// </remarks>
public class JDBCInfo
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(JDBCInfo));

    private readonly DbConnection m_conn;

    /// <summary>Creates the info dumper for a connection.</summary>
    public JDBCInfo(DbConnection conn)
    {
        m_conn = conn;
        Log.Info(conn.Database);
        Log.Config(conn.ServerVersion);
        Log.Info(conn.GetType().FullName ?? "");
        Log.Config(conn.DataSource);
    }

    /// <summary>Lists schemas, catalogs and types.</summary>
    public void ListAll()
    {
        try
        {
            ListSchemas();
        }
        catch (Exception e)
        {
            Log.Severe(e.Message);
        }

        try
        {
            ListCatalogs();
        }
        catch (Exception e)
        {
            Log.Severe(e.Message);
        }

        try
        {
            ListTypes();
        }
        catch (Exception e)
        {
            Log.Severe(e.Message);
        }
    }

    /// <summary>Lists the catalogs.</summary>
    public void ListCatalogs()
    {
        Log.Info("Catalogs");
        DumpTable(m_conn.GetSchema("Catalogs"));
    }

    /// <summary>Lists the schemas.</summary>
    public void ListSchemas()
    {
        Log.Info("Schemas");
        DumpTable(m_conn.GetSchema("Schemas"));
    }

    /// <summary>Lists the data types.</summary>
    public void ListTypes()
    {
        DumpTable(m_conn.GetSchema("DataTypes"));
    }

    /// <summary>Dumps the rows of a schema table.</summary>
    public static void DumpTable(DataTable? table)
    {
        if (table is null)
        {
            return;
        }

        foreach (DataRow row in table.Rows)
        {
            var info = new StringBuilder();
            for (var i = 0; i < table.Columns.Count; i++)
            {
                var column = table.Columns[i];
                var value = row[i] is DBNull ? null : row[i]?.ToString();
                if (i > 0)
                {
                    info.Append(", ");
                }

                info.Append(column.ColumnName).Append(" = ").Append(value);
                info.Append(" [").Append(column.DataType.Name);
                info.Append(']');
            }

            Log.Fine(info.ToString());
        }
    }

    /// <summary>Dumps a reader row (Java's <c>dump(ResultSet)</c>).</summary>
    public static void Dump(DbDataReader reader)
    {
        for (var i = 0; i < reader.FieldCount; i++)
        {
            var info = new StringBuilder();
            var name = reader.GetName(i);
            info.Append(name).Append(" = ")
                .Append(reader.IsDBNull(i) ? null : reader.GetValue(i)?.ToString());
            info.Append(" [").Append(reader.GetDataTypeName(i)).Append(']');
            Log.Fine(info.ToString());
        }
    }
}
