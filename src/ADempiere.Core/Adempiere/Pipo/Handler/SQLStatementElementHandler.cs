using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Execute the SQL statement of a package detail on import and export it as a <c>SQLStatement</c> element.
/// Port of <c>org.adempiere.pipo.handler.SQLStatementElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>;
/// <c>org.xml.sax.helpers.AttributesImpl</c> → <see cref="Dictionary{TKey,TValue}"/> of attribute name to value;
/// <c>org.xml.sax.SAXException</c> has no C# counterpart (no checked exceptions).</item>
/// <item><c>java.sql.PreparedStatement</c> → the port's <see cref="SqlStatement"/> (a wrapper over
/// <c>DbCommand</c>); <c>executeUpdate()</c> → <see cref="SqlStatement.ExecuteUpdate"/>. The statement is created
/// through <see cref="DB.PrepareStatement(string, string?)"/>, the port's prepared-statement factory.</item>
/// <item><c>java.sql.Connection</c> → <see cref="TransactionConnection"/>; <c>createStatement()</c> is
/// <see cref="TransactionConnection.CreateCommand"/> followed by <c>ExecuteNonQuery</c>, <c>getAutoCommit()</c> is
/// <see cref="TransactionConnection.AutoCommit"/>, <c>commit()</c> is <see cref="TransactionConnection.Commit"/> and
/// <c>close()</c> is <see cref="IDisposable.Dispose"/>.</item>
/// <item>Java's <c>int n = ...</c> results are assigned but never read; the port calls the update method without
/// storing the value (the log line, which is the observable effect, is kept).</item>
/// <item><c>String.trim()</c> keeps the .NET <see cref="string.Trim()"/>; <c>endsWith</c> →
/// <see cref="string.EndsWith(string, StringComparison)"/> with ordinal comparison.</item>
/// </list>
/// </remarks>
public class SQLStatementElementHandler : AbstractElementHandler
{
    /// <summary>Execute the statement of a parsed <c>SQLStatement</c> element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void StartElement(IDictionary<string, object?> ctx, Element element)
    {
        var elementValue = element.GetElementValue();
        log.Info(elementValue);
        var atts = element.Attributes;
        var dbType = GetStringValue(atts, "DBType");
        //	Java: atts.getValue("statement").trim() - a missing attribute throws a NullPointerException.
        var sql = GetStringValue(atts, "statement")!.Trim();
        if (sql.EndsWith(";", StringComparison.Ordinal))
        {
            sql = sql[..^1];
        }

        using var pstmt = DB.PrepareStatement(sql, GetTrxName(ctx));
        try
        {
            if (dbType == "ALL")
            {
                pstmt.ExecuteUpdate();
                log.Info("Executed SQL Statement: " + GetStringValue(atts, "statement"));
            }
            else if (DB.IsOracle() && dbType == "Oracle")
            {
                pstmt.ExecuteUpdate();
                log.Info("Executed SQL Statement for Oracle: " + GetStringValue(atts, "statement"));
            }
            else if (DB.IsPostgreSQL()
                     && (dbType == "Postgres"
                         || dbType == "PostgreSQL")) // backward compatibility with old packages developed by hand
            {
                //	Avoid convert layer - command specific for postgresql
                var connection = DB.GetConnectionRW(true);
                try
                {
                    using var stmt = connection.CreateCommand(GetStringValue(atts, "statement")!);
                    stmt.ExecuteNonQuery();
                    log.Info("Executed SQL Statement for PostgreSQL: " + GetStringValue(atts, "statement"));
                    //	Postgres needs to commit DDL statements
                    if (!connection.AutoCommit)
                    {
                        connection.Commit();
                    }
                }
                finally
                {
                    connection.Dispose();
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "SQLSatement", e);
        }
    }

    /// <summary>Handle the end of the element (nothing to do).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void EndElement(IDictionary<string, object?> ctx, Element element)
    {
    }

    /// <summary>Write the <c>SQLStatement</c> element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public override void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var sqlStatement = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_SQLStatement);
        var dbType = Env.GetContext(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_DBType);
        var atts = CreateSQLStatmentBinding(new Dictionary<string, string>(StringComparer.Ordinal), sqlStatement,
            dbType);
        StartElement(document, "SQLStatement", atts);
        document.WriteEndElement();
    }

    /// <summary>Fill the attributes of the element (Java's <c>createSQLStatmentBinding</c>).</summary>
    /// <param name="atts">Attribute bag to fill.</param>
    /// <param name="sqlStatement">SQL statement.</param>
    /// <param name="dbType">Database type.</param>
    /// <returns>The filled attribute bag.</returns>
    private static Dictionary<string, string> CreateSQLStatmentBinding(Dictionary<string, string> atts,
        string sqlStatement, string dbType)
    {
        atts.Clear();
        atts["DBType"] = dbType;
        atts["statement"] = sqlStatement;
        return atts;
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
}
