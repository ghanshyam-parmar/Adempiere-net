using System.Text;
using Compiere.Util;

namespace Compiere.Model.Lookup;

/// <summary>
/// Info Class for Lookup SQL (ValueObject).
/// Port of <c>org.compiere.model.MLookupInfo</c>.
/// </summary>
/// <remarks>
/// Substitutions from Java:
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of the context; the field is only a
/// carrier for the context and this class never reads it.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c> and
/// <see cref="System.Data.Common.DbDataReader"/>, released by <c>using</c> instead of <c>close()</c>; the Java
/// <c>setString(1, …)</c> bind is passed as the statement's positional parameter array.</item>
/// <item>JDBC <c>getInt</c>/<c>getString</c>/<c>equals("Y")</c> → the <see cref="JdbcRead"/> accessors, which reproduce
/// JDBC's NULL coercion.</item>
/// <item><c>SQLException</c> → <see cref="Exception"/>: the database layer does not surface a JDBC exception type.</item>
/// <item><c>CLogger.get()</c> → <see cref="CLogger.Get()"/>, the same default logger as in Java.</item>
/// <item><c>implements Serializable, Cloneable</c> and <c>serialVersionUID</c> are not carried over: .NET 8 formatter
/// serialization is unavailable and no serialized form of this object exists in the port.
/// <see cref="CloneIt"/> uses <see cref="object.MemberwiseClone"/> (Java's <c>super.clone()</c>).</item>
/// <item>The Java public fields are kept as public fields with the same names (only the reference nullability is
/// annotated); <c>MLookupFactory</c> assigns the fields the constructor leaves unset (ctx, QueryDirect, DisplayColumn,
/// …) exactly as in Java.</item>
/// </list>
/// </remarks>
public class MLookupInfo
{
    /// <summary>
    /// Get first AD_Reference_ID of a matching Reference Name. Can have SQL LIKE placeholders.
    /// (This is more a development tool than used for production)
    /// </summary>
    /// <param name="referenceName">Reference name, with SQL LIKE placeholders.</param>
    /// <returns>AD_Reference_ID.</returns>
    /// <remarks>
    /// Java's local row counter <c>i</c> is never incremented, so <c>retValue</c> is overwritten for every matching row
    /// and the method actually returns the <em>last</em> match; that behaviour is preserved deliberately.
    /// </remarks>
    public static int GetAD_Reference_ID(string? referenceName)
    {
        var retValue = 0;
        var sql = "SELECT AD_Reference_ID,Name,ValidationType,IsActive "
            + "FROM AD_Reference WHERE Name LIKE ?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [referenceName], null);
            using var rs = pstmt.ExecuteReader();
            //
            var i = 0; // never incremented in Java - kept to preserve the "last match wins" outcome
            var id = 0;
            string? refName = "";
            string? validationType = "";
            var isActive = false;
            while (rs.Read())
            {
                id = JdbcRead.GetInt(rs, 0);
                if (i == 0)
                {
                    retValue = id;
                }

                refName = JdbcRead.GetString(rs, 1);
                validationType = JdbcRead.GetString(rs, 2);
                isActive = JdbcRead.GetYesNo(rs, 3);
                CLogger.Get().Config("AD_Reference Name=" + refName + ", ID=" + id + ", Type=" + validationType
                    + ", Active=" + isActive);
            }
        }
        catch (Exception e)
        {
            CLogger.Get().Log(LogLevel.Severe, sql, e);
        }

        return retValue;
    } //  getAD_Reference_ID

    /// <summary>
    /// Get first AD_Column_ID of matching ColumnName. Can have SQL LIKE placeholders.
    /// (This is more a development tool than used for production)
    /// </summary>
    /// <param name="columnName">Column name, with SQL LIKE placeholders.</param>
    /// <returns>AD_Column_ID.</returns>
    /// <remarks>
    /// As in <see cref="GetAD_Reference_ID"/>, Java's row counter is never incremented, so the last matching row wins.
    /// </remarks>
    public static int GetAD_Column_ID(string? columnName)
    {
        var retValue = 0;
        var sql = "SELECT c.AD_Column_ID,c.ColumnName,t.TableName "
            + "FROM AD_Column c, AD_Table t "
            + "WHERE c.ColumnName LIKE ? AND c.AD_Table_ID=t.AD_Table_ID";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [columnName], null);
            //
            var i = 0; // never incremented in Java - kept to preserve the "last match wins" outcome
            var id = 0;
            string? colName = "";
            string? tabName = "";
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                id = JdbcRead.GetInt(rs, 0);
                if (i == 0)
                {
                    retValue = id;
                }

                colName = JdbcRead.GetString(rs, 1);
                tabName = JdbcRead.GetString(rs, 2);
                CLogger.Get().Config("Name=" + colName + ", ID=" + id + ", Table=" + tabName);
            }
        }
        catch (Exception e)
        {
            CLogger.Get().Log(LogLevel.Severe, sql, e);
        }

        return retValue;
    } //  getAD_Column_ID

    /**************************************************************************
     *  Constructor.
     *  (called from MLookupFactory)
     */

    /// <summary>Creates lookup info; called from <c>MLookupFactory</c>.</summary>
    /// <param name="sqlQuery">SQL query; must not be <see langword="null"/>.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="keyColumn">Key column; must not be <see langword="null"/>.</param>
    /// <param name="zoomWindow">Zoom window.</param>
    /// <param name="zoomWindowPO">PO zoom window.</param>
    /// <param name="zoomQuery">Zoom query.</param>
    /// <param name="isAlert">Alert flag.</param>
    /// <exception cref="ArgumentException">When <paramref name="sqlQuery"/> or <paramref name="keyColumn"/> is
    /// <see langword="null"/> (Java's <c>IllegalArgumentException</c>).</exception>
    public MLookupInfo(string? sqlQuery, string? tableName, string? keyColumn,
        int zoomWindow, int zoomWindowPO, MQuery? zoomQuery, bool isAlert)
    {
        if (sqlQuery is null)
        {
            throw new ArgumentException("SqlQuery is null");
        }

        Query = sqlQuery;
        if (keyColumn is null)
        {
            throw new ArgumentException("KeyColumn is null");
        }

        TableName = tableName;
        KeyColumn = keyColumn;
        ZoomWindow = zoomWindow;
        ZoomWindowPO = zoomWindowPO;
        ZoomQuery = zoomQuery;
        IsAlert = isAlert;
    } //  MLookupInfo

    /// <summary>SQL Query.</summary>
    public string Query;

    /// <summary>Table Name.</summary>
    public string? TableName = "";

    /// <summary>Key Column.</summary>
    public string KeyColumn;

    /// <summary>Zoom Window.</summary>
    public int ZoomWindow;

    /// <summary>Zoom Window (PO).</summary>
    public int ZoomWindowPO;

    /// <summary>Zoom Query.</summary>
    public MQuery? ZoomQuery = null;

    /// <summary>Direct Access Query.</summary>
    public string QueryDirect = "";

    /// <summary>Parent Flag.</summary>
    public bool IsParent = false;

    /// <summary>Key Flag.</summary>
    public bool IsKey = false;

    /// <summary>Validation code.</summary>
    public string ValidationCode = "";

    /// <summary>Validation flag.</summary>
    public bool IsValidated = true;

    /// <summary>Context.</summary>
    public IDictionary<string, object?>? ctx = null;

    /// <summary>WindowNo.</summary>
    public int WindowNo;

    /// <summary>AD_Column_Info or AD_Process_Para.</summary>
    public int Column_ID;

    /// <summary>AD_Reference_ID.</summary>
    public int DisplayType;

    /// <summary>Real AD_Reference_ID.</summary>
    public int AD_Reference_Value_ID;

    /// <summary>CreatedBy? UpdatedBy.</summary>
    public bool IsCreadedUpdatedBy = false;

    /// <summary>Parsed validation code.</summary>
    public string parsedValidationCode = "";

    /// <summary>Info factory class.</summary>
    public string? InfoFactoryClass = null;

    /// <summary>Alert flag.</summary>
    public bool IsAlert = false;

    /// <summary>Display column.</summary>
    public string? DisplayColumn;

    /// <summary>String representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MLookupInfo[")
            .Append(KeyColumn)
            .Append("-Direct=").Append(QueryDirect)
            .Append(']');
        return sb.ToString();
    } //	toString

    /// <summary>Clone.</summary>
    /// <returns>Deep copy of the value object, or <see langword="null"/> if cloning fails (as in Java).</returns>
    /// <remarks>The copy is a shallow <see cref="object.MemberwiseClone"/>, exactly like Java's <c>super.clone()</c>;
    /// the mutable reference members (ctx, ZoomQuery) therefore stay shared with the original.</remarks>
    public MLookupInfo? CloneIt()
    {
        try
        {
            var clone = (MLookupInfo)MemberwiseClone();
            return clone;
        }
        catch (Exception e)
        {
            CLogger.Get().Log(LogLevel.Severe, "", e);
        }

        return null;
    } //	clone
} //  MLookupInfo
