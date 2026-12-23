using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Util;
using Compiere.Util;

namespace Compiere.Impexp;

/// <summary>
/// Import Format a Row.
/// Port of <c>org.compiere.impexp.ImpFormat</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object; <c>ArrayList</c> → <see cref="List{T}"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>PreparedStatement</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/> (read through
/// <see cref="JdbcRead"/>, which keeps JDBC's NULL→0/null coercion); <c>File</c> → <see cref="FileInfo"/>;
/// <c>Class&lt;?&gt;</c> → <see cref="Type"/>.
/// <para>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item>The generated <c>X_AD_ImpFormat</c> of this port does not emit the Java list constants
/// (<c>FORMATTYPE_FixedPosition</c>, …). They are reproduced as private constants with the values of
/// <c>org.adempiere.core.domains.models.X_AD_ImpFormat</c> (<c>F</c>/<c>C</c>/<c>T</c>/<c>X</c>/<c>U</c>).</item>
/// <item><c>Class.forName</c> in <see cref="GetConnectionClass"/> → <see cref="Type.GetType(string, bool)"/> with a
/// lookup in this assembly and in the assembly of <see cref="AbstractBatchImport"/> (the port's
/// <c>org.adempiere.util.AbstractBatchImport</c>); the superclass walk and the <c>AbstractBatchImport</c> check are
/// unchanged.</item>
/// <item><c>Ini.getCharset()</c> is not ported (see <c>NaturalAccountMap</c>), so <see cref="LoadFile"/> reads the file
/// as UTF-8. Java would use the configured/default JVM charset.</item>
/// <item>Java's <see cref="LoadRows"/> SQL concatenates <c>IsActive='Y'</c> and <c>ORDER BY</c> without a space
/// (<c>'Y'ORDER BY</c>, a syntax error on every database). The port adds the missing space; this is the only
/// deliberate correction of a Java defect in this class.</item>
/// <item><c>SQLException</c> catch blocks → <see cref="Exception"/> (no checked exceptions); <c>java.util.logging.Level</c>
/// → <see cref="LogLevel"/>.</item>
/// <item>Null-safety: where Java calls <c>x.equals(...)</c> on a possibly null x (<see cref="SetFormatType"/>,
/// <see cref="ParseFlexFormat"/>), the port compares the constant first and takes the invalid-value branch instead of
/// throwing <c>NullPointerException</c>. <see cref="ParseLine"/> likewise returns no field value for a null line where
/// Java would throw on <c>line.length()</c>; <see cref="GetConnectionClass"/> reports the same "not found" result as
/// Java's caught <c>ClassNotFoundException</c>.</item>
/// </list>
/// </para>
/// </remarks>
public sealed class ImpFormat
{
    private const string FORMATTYPE_FixedPosition = "F";
    private const string FORMATTYPE_CommaSeparated = "C";
    private const string FORMATTYPE_TabSeparated = "T";
    private const string FORMATTYPE_XML = "X";
    private const string FORMATTYPE_CustomSeparatorChar = "U";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ImpFormat));

    private string? m_name;
    private string? m_formatType;

    /// <summary>The Table to be imported.</summary>
    private int m_AD_Table_ID;
    private string? m_tableName;
    private string? m_tablePK;
    private string m_tableUnique1 = "";
    private string m_tableUnique2 = "";
    private string m_tableUniqueParent = "";
    private string m_tableUniqueChild = "";
    private string? connectionClass;
    //
    private string? m_BPartner;
    private readonly List<ImpFormatRow> m_rows = [];
    //
    private string? separatorChar;

    private int m_AD_Client_ID;
    private int m_AD_Org_ID;

    /// <summary>
    /// Format.
    /// </summary>
    /// <param name="name">Name.</param>
    /// <param name="tableId">Table.</param>
    /// <param name="formatType">Format type.</param>
    /// <param name="connectionClass">Optional connection class.</param>
    public ImpFormat(string? name, int tableId, string? formatType, string? connectionClass)
    {
        SetName(name);
        SetTable(tableId);
        SetFormatType(formatType);
        SetConnectionClassName(connectionClass);
    }	//	ImpFormat

    /// <summary>
    /// Get instance class for connection.
    /// </summary>
    /// <returns>The class, or <see langword="null"/>.</returns>
    public Type? GetConnectionClass()
    {
        var className = GetConnectionClassName();
        try
        {
            var clazz = ResolveType(className);
            //	Make sure that it is a PO class
            var superClazz = clazz.BaseType;
            //	Validate super class
            while (superClazz is not null)
            {
                if (superClazz == typeof(AbstractBatchImport))
                {
                    Log.Fine("Use: " + className);
                    return clazz;
                }

                //	Get Supert Class
                superClazz = superClazz.BaseType;
            }
        }
        catch (Exception e)
        {
            Log.Severe(e.Message);
        }

        //
        Log.Finest("Not found: " + className);
        return null;
    }	//	GetConnectionClass

    /// <summary>
    /// Resolves a class name for <c>Class.forName</c>.
    /// </summary>
    /// <param name="className">Java-style (namespace-qualified) class name.</param>
    /// <returns>The type.</returns>
    /// <remarks>
    /// The lookup order mirrors the port's usual substitution (see <c>SvrProcess</c>): the running assembly first, then
    /// this class's assembly, then the assembly that defines <see cref="AbstractBatchImport"/>. A missing class throws
    /// <see cref="TypeLoadException"/> so that the caller's catch logs it like Java's <c>ClassNotFoundException</c>.
    /// </remarks>
    private static Type ResolveType(string? className)
    {
        if (className is null)
        {
            throw new TypeLoadException("class name is null");
        }

        return global::Adempiere.Util.JavaClassNameMapper.Resolve(className)
               ?? typeof(ImpFormat).Assembly.GetType(className, throwOnError: false)
               ?? typeof(AbstractBatchImport).Assembly.GetType(className, throwOnError: false)
               ?? throw new TypeLoadException("Class not found: " + className);
    }	//	ResolveType

    /// <summary>
    /// Set Name.
    /// </summary>
    /// <param name="newName">New name.</param>
    public void SetName(string? newName)
    {
        if (global::Compiere.Util.Util.IsEmpty(newName))
        {
            throw new ArgumentException("Name must be at least 1 char");
        }

        m_name = newName;
    }	//	SetName

    /// <summary>
    /// Set Connection Class.
    /// </summary>
    /// <param name="connectionClass">Connection class.</param>
    public void SetConnectionClassName(string? connectionClass) => this.connectionClass = connectionClass;

    /// <summary>
    /// Get Connection class for external.
    /// </summary>
    /// <returns>Connection class name.</returns>
    public string? GetConnectionClassName() => connectionClass;

    /// <summary>
    /// Verify if it have a class name.
    /// </summary>
    /// <returns>Whether a connection class is configured.</returns>
    public bool IsFromConnection() => !global::Compiere.Util.Util.IsEmpty(GetConnectionClassName());

    /// <summary>
    /// Get Name.
    /// </summary>
    /// <returns>Name.</returns>
    public string? GetName() => m_name;

    /// <summary>
    /// Set separator character.
    /// </summary>
    /// <param name="newChar">Separator character.</param>
    public void SetSeparatorChar(string? newChar)
    {
        if (global::Compiere.Util.Util.IsEmpty(newChar))
        {
            throw new ArgumentException("Separator Character must be 1 char");
        }

        separatorChar = newChar;
    }

    /// <summary>
    /// Get separator character.
    /// </summary>
    /// <returns>Separator character.</returns>
    public string? GetSeparatorChar() => separatorChar;

    /// <summary>
    /// Import Table.
    /// </summary>
    /// <param name="AD_Table_ID">Table.</param>
    public void SetTable(int AD_Table_ID)
    {
        m_AD_Table_ID = AD_Table_ID;
        m_tableName = null;
        m_tablePK = null;
        const string Sql = "SELECT t.TableName,c.ColumnName "
                           + "FROM AD_Table t INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID AND c.IsKey='Y') "
                           + "WHERE t.AD_Table_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { AD_Table_ID });
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                m_tableName = JdbcRead.GetString(rs, 0);
                m_tablePK = JdbcRead.GetString(rs, 1);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "ImpFormat.setTable", e);
        }

        if (m_tableName is null || m_tablePK is null)
        {
            Log.Log(LogLevel.Severe, "Data not found for AD_Table_ID=" + AD_Table_ID);
        }

        //	Set Additional Table Info
        m_tableUnique1 = "";
        m_tableUnique2 = "";
        m_tableUniqueParent = "";
        m_tableUniqueChild = "";

        if (m_AD_Table_ID == 311)			//	I_061_SyncItem
        {
            m_tableUnique1 = "H_UPC";					//	UPC = unique
            m_tableUnique2 = "Value";
            m_tableUniqueChild = "H_Commodity1";		//	Vendor No may not be unique !
            m_tableUniqueParent = "H_PartnrID";			//			Makes it unique
        }
        else if (m_AD_Table_ID == 532)		//	I_Product
        {
            m_tableUnique1 = "UPC";						//	UPC = unique
            m_tableUnique2 = "Value";
            m_tableUniqueChild = "VendorProductNo";		//	Vendor No may not be unique !
            m_tableUniqueParent = "BPartner_Value";		//			Makes it unique
        }
        else if (m_AD_Table_ID == 533)		//	I_BPartner
        {
            // gody: 20070113 to allow multiple contacts per BP
            // m_tableUnique1 = "Value";				//	the key
        }
        else if (m_AD_Table_ID == 534)		//	I_ElementValue
        {
            m_tableUniqueParent = "ElementName";			//	the parent key
            m_tableUniqueChild = "Value";					//	the key
        }
    }   //  SetTable

    /// <summary>
    /// Get Import Table Name.
    /// </summary>
    /// <returns>AD_Table_ID.</returns>
    public int GetAD_Table_ID() => m_AD_Table_ID;

    /// <summary>
    /// Set Format Type.
    /// </summary>
    /// <param name="newFormatType">Format type - F/C/T/X/U.</param>
    public void SetFormatType(string? newFormatType)
    {
        if (FORMATTYPE_FixedPosition.Equals(newFormatType)
            || FORMATTYPE_CommaSeparated.Equals(newFormatType)
            || FORMATTYPE_TabSeparated.Equals(newFormatType)
            || FORMATTYPE_XML.Equals(newFormatType)
            || FORMATTYPE_CustomSeparatorChar.Equals(newFormatType))
        {
            m_formatType = newFormatType;
        }
        else
        {
            throw new ArgumentException("FormatType must be F/C/T/X/U");
        }
    }   //  SetFormatType

    /// <summary>
    /// Set Format Type.
    /// </summary>
    /// <returns>Format type - F/C/T/X/U.</returns>
    public string? GetFormatType() => m_formatType;

    /// <summary>
    /// Set Business Partner.
    /// </summary>
    /// <param name="newBPartner">Business partner (value).</param>
    /// <remarks>Deprecated in Java.</remarks>
    public void SetBPartner(string? newBPartner) => m_BPartner = newBPartner;

    /// <summary>
    /// Get Business Partner.
    /// </summary>
    /// <returns>BPartner (value).</returns>
    /// <remarks>Deprecated in Java.</remarks>
    public string? GetBPartner() => m_BPartner;

    /// <summary>
    /// Add Format Row.
    /// </summary>
    /// <param name="row">Row.</param>
    public void AddRow(ImpFormatRow row) => m_rows.Add(row);

    /// <summary>
    /// Get Row.
    /// </summary>
    /// <param name="index">Index.</param>
    /// <returns>Import Format Row, or <see langword="null"/>.</returns>
    public ImpFormatRow? GetRow(int index)
    {
        if (index >= 0 && index < m_rows.Count)
        {
            return m_rows[index];
        }

        return null;
    }

    /// <summary>
    /// Get Row Count.
    /// </summary>
    /// <returns>Row count.</returns>
    public int GetRowCount() => m_rows.Count;

    /// <summary>
    /// Factory load.
    /// </summary>
    /// <param name="name">Name.</param>
    /// <returns>Import Format, or <see langword="null"/>.</returns>
    public static ImpFormat? Load(string? name)
    {
        Log.Config(name ?? "");
        if (global::Compiere.Util.Util.IsEmpty(name, true))
        {
            return null;
        }

        ImpFormat? retValue = null;
        const string Sql = "SELECT * FROM AD_ImpFormat WHERE Name=?";
        var id = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { name });
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new ImpFormat(name, JdbcRead.GetInt(rs, "AD_Table_ID"),
                    JdbcRead.GetString(rs, "FormatType"), JdbcRead.GetString(rs, "Classname"));
                id = JdbcRead.GetInt(rs, "AD_ImpFormat_ID");
                if (FORMATTYPE_CustomSeparatorChar.Equals(
                        JdbcRead.GetString(rs, I_AD_ImpFormat.COLUMNNAME_FormatType)))
                {
                    retValue.SetSeparatorChar(
                        JdbcRead.GetString(rs, I_AD_ImpFormat.COLUMNNAME_SeparatorChar));
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return null;
        }

        if (retValue is null)
        {
            return null;
        }

        LoadRows(retValue, id);
        return retValue;
    }	//	Load

    /// <summary>
    /// Load Import Format from Identifier.
    /// </summary>
    /// <param name="impFormatId">AD_ImpFormat_ID.</param>
    /// <returns>Import Format, or <see langword="null"/>.</returns>
    public static ImpFormat? Load(int impFormatId)
    {
        Log.Config("AD_ImpFormat_ID = " + impFormatId);
        if (impFormatId <= 0)
        {
            return null;
        }

        ImpFormat? retValue = null;
        const string Sql = "SELECT * FROM AD_ImpFormat WHERE AD_ImpFormat_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { impFormatId });
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new ImpFormat(JdbcRead.GetString(rs, "Name"),
                    JdbcRead.GetInt(rs, "AD_Table_ID"), JdbcRead.GetString(rs, "FormatType"),
                    JdbcRead.GetString(rs, "Classname"));
                if (FORMATTYPE_CustomSeparatorChar.Equals(
                        JdbcRead.GetString(rs, I_AD_ImpFormat.COLUMNNAME_FormatType)))
                {
                    retValue.SetSeparatorChar(
                        JdbcRead.GetString(rs, I_AD_ImpFormat.COLUMNNAME_SeparatorChar));
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return null;
        }

        if (retValue is null)
        {
            return null;
        }

        LoadRows(retValue, impFormatId);
        return retValue;
    }	//	Load

    /// <summary>
    /// Load Format Rows with ID.
    /// </summary>
    /// <param name="format">Format.</param>
    /// <param name="ID">ID.</param>
    private static void LoadRows(ImpFormat format, int ID)
    {
        //	NOTE: Java's SQL has no space between "IsActive='Y'" and "ORDER BY" (a syntax error); the port adds it.
        const string Sql = "SELECT f.SeqNo,c.ColumnName,f.StartNo,f.EndNo,f.DataType,c.FieldLength,"		//	1..6
                           + "f.DataFormat,f.DecimalPoint,f.DivideBy100,f.ConstantValue,f.Callout, f.DefaultValue "	//	7..12
                           + "FROM AD_ImpFormat_Row f,AD_Column c "
                           + "WHERE f.AD_ImpFormat_ID=? AND f.AD_Column_ID=c.AD_Column_ID AND f.IsActive='Y' "
                           + "ORDER BY f.SeqNo";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { ID });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var row = new ImpFormatRow(JdbcRead.GetInt(rs, 0),
                    JdbcRead.GetString(rs, 1), JdbcRead.GetInt(rs, 2), JdbcRead.GetInt(rs, 3),
                    JdbcRead.GetString(rs, 4), JdbcRead.GetInt(rs, 5));
                //
                row.SetFormatInfo(JdbcRead.GetString(rs, 6), JdbcRead.GetString(rs, 7),
                    "Y".Equals(JdbcRead.GetString(rs, 8), StringComparison.Ordinal),
                    JdbcRead.GetString(rs, 9), JdbcRead.GetString(rs, 10), JdbcRead.GetString(rs, 11));
                //
                format.AddRow(row);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }
    }	//	LoadRows

    /// <summary>
    /// Parse Line.
    /// </summary>
    /// <param name="line">Line.</param>
    /// <param name="withLabel">True if with label.</param>
    /// <param name="trace">Create trace info.</param>
    /// <param name="ignoreEmpty">Ignore empty fields.</param>
    /// <returns>Array of values.</returns>
    public string[] ParseLine(string? line, bool withLabel, bool trace, bool ignoreEmpty)
    {
        if (trace)
        {
            Log.Config("" + line);
        }

        var list = new List<string>();
        //	for all columns
        for (var i = 0; i < m_rows.Count; i++)
        {
            var row = m_rows[i];
            var entry = new StringBuilder();
            //	Label-Start
            if (withLabel)
            {
                entry.Append(row.GetColumnName());
                entry.Append('=');
                if (row.IsString())
                {
                    entry.Append('\'');
                }
                else if (row.IsDate())
                {
                    entry.Append("TO_DATE('");
                }
            }

            //	Get Data
            string? info = null;
            if (row.IsConstant())
            {
                info = "Constant";
            }
            else if (FORMATTYPE_FixedPosition.Equals(m_formatType))
            {
                //	check length (Java would throw a NullReferenceException on a null line)
                if (line is not null && row.GetStartNo() > 0 && row.GetEndNo() <= line.Length)
                {
                    info = line.Substring(row.GetStartNo() - 1, row.GetEndNo() - (row.GetStartNo() - 1));
                }
            }
            else
            {
                info = ParseFlexFormat(line, m_formatType, row.GetStartNo());
            }

            if (global::Compiere.Util.Util.IsEmpty(info, true))
            {
                info = row.GetDefaultValue() ?? "";
            }

            //	Java has no null analysis; the column's default value is the only nullable source and it was replaced above.
            info ??= "";

            //	Interpret Data
            entry.Append(row.Parse(info));

            //	Label-End
            if (withLabel)
            {
                if (row.IsString())
                {
                    entry.Append('\'');
                }
                else if (row.IsDate())
                {
                    entry.Append("','YYYY-MM-DD HH24:MI:SS')");		//	JDBC Timestamp format w/o miliseconds
                }
            }

            if (!ignoreEmpty || (ignoreEmpty && info.Length != 0))
            {
                list.Add(entry.ToString());
            }

            if (trace)
            {
                Log.Fine(info + "=>" + entry + " (Length=" + info.Length + ")");
            }
        }	//	for all columns

        return [.. list];
    }	//	ParseLine

    /// <summary>
    /// Parse flexible line format. A bit inefficient as it always starts from the start.
    /// </summary>
    /// <param name="line">The line to be parsed.</param>
    /// <param name="formatType">Comma or Tab.</param>
    /// <param name="fieldNo">Number of field to be returned.</param>
    /// <returns>Field in line or "".</returns>
    /// <exception cref="ArgumentException">If format unknown.</exception>
    public string ParseFlexFormat(string? line, string? formatType, int fieldNo)
    {
        const char QUOTE = '"';
        //  check input
        var delimiter = ' ';
        if (FORMATTYPE_CommaSeparated.Equals(formatType))
        {
            delimiter = ',';
        }
        else if (FORMATTYPE_TabSeparated.Equals(formatType))
        {
            delimiter = '\t';
        }
        else if (FORMATTYPE_CustomSeparatorChar.Equals(formatType))
        {
            //	Java: getSeparatorChar().charAt(0) - throws NullReferenceException when the char was not configured.
            delimiter = GetSeparatorChar()![0];
        }
        else
        {
            throw new ArgumentException("ImpFormat.parseFlexFormat - unknown format: " + formatType);
        }

        if (line is null || line.Length == 0 || fieldNo < 0)
        {
            return "";
        }

        //  We need to read line sequentially as the fields may be delimited
        //  with quotes (") when fields contain the delimiter
        //  Example:    "Artikel,bez","Artikel,""nr""",DEM,EUR
        //  needs to result in - Artikel,bez - Artikel,"nr" - DEM - EUR
        var pos = 0;
        var length = line.Length;
        for (var field = 1; field <= fieldNo && pos < length; field++)
        {
            var content = new StringBuilder();
            //  two delimiter directly after each other
            if (line[pos] == delimiter)
            {
                pos++;
                continue;
            }

            //  Handle quotes
            if (line[pos] == QUOTE)
            {
                pos++;  //  move over beginning quote
                while (pos < length)
                {
                    //  double quote
                    if (line[pos] == QUOTE && pos + 1 < length && line[pos + 1] == QUOTE)
                    {
                        content.Append(line[pos]);
                        pos++;
                        pos++;
                    }
                    //  end quote
                    else if (line[pos] == QUOTE)
                    {
                        pos++;
                        break;
                    }
                    //  normal character
                    else
                    {
                        content.Append(line[pos]);
                        pos++;
                    }
                }

                //  we should be at end of line or a delimiter
                if (pos < length && line[pos] != delimiter)
                {
                    Log.Info("Did not find delimiter at pos " + pos + " " + line);
                }

                pos++;  //  move over delimiter
            }
            else // plain copy
            {
                while (pos < length && line[pos] != delimiter)
                {
                    content.Append(line[pos]);
                    pos++;
                }

                pos++;  //  move over delimiter
            }

            if (field == fieldNo)
            {
                return content.ToString();
            }
        }

        //  nothing found
        return "";
    }   //  ParseFlexFormat

    /// <summary>
    /// Insert/Update Database.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="line">Line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>True if inserted/updated.</returns>
    /// <remarks>
    /// The generated SQL is assembled from the parsed <c>column=value</c> tokens exactly as in Java (that is, the values
    /// are embedded as SQL literals rather than bound parameters; <see cref="ParseLine"/> quotes strings and dates for
    /// JDBC). The design is preserved deliberately.
    /// </remarks>
    public bool UpdateDB(IDictionary<string, object?> ctx, string? line, string? trxName)
    {
        if (line is null || line.Trim().Length == 0)
        {
            Log.Finest("No Line");
            return false;
        }

        var nodes = ParseLine(line, true, false, true);	//	with label, no trace, ignore empty
        if (nodes.Length == 0)
        {
            Log.Finest("Nothing parsed from: " + line);
            return false;
        }
        //	Log.Config( "ImpFormat.updateDB - listSize=" + nodes.length);

        //  Standard Fields
        var AD_Client_ID = m_AD_Client_ID == 0 ? Env.GetAD_Client_ID(ctx) : m_AD_Client_ID;
        var AD_Org_ID = m_AD_Org_ID == 0 ? Env.GetAD_Org_ID(ctx) : m_AD_Org_ID;
        if (GetAD_Table_ID() == X_I_GLJournal.Table_ID)
        {
            AD_Org_ID = 0;
        }

        var UpdatedBy = Env.GetAD_User_ID(ctx);

        //	Check if the record is already there ------------------------------
        var sql = new StringBuilder("SELECT COUNT(*), MAX(")
            .Append(m_tablePK).Append(") FROM ").Append(m_tableName)
            .Append(" WHERE AD_Client_ID=").Append(AD_Client_ID).Append(" AND (");
        //
        string? where1 = null;
        string? where2 = null;
        string? whereParentChild = null;
        for (var i = 0; i < nodes.Length; i++)
        {
            if (nodes[i].EndsWith("=''", StringComparison.Ordinal)
                || nodes[i].EndsWith("=0", StringComparison.Ordinal))
            {
                //	Java: empty statement
            }
            else if (nodes[i].StartsWith(m_tableUnique1 + "=", StringComparison.Ordinal))
            {
                where1 = nodes[i];
            }
            else if (nodes[i].StartsWith(m_tableUnique2 + "=", StringComparison.Ordinal))
            {
                where2 = nodes[i];
            }
            else if (nodes[i].StartsWith(m_tableUniqueParent + "=", StringComparison.Ordinal)
                     || nodes[i].StartsWith(m_tableUniqueChild + "=", StringComparison.Ordinal))
            {
                if (whereParentChild is null)
                {
                    whereParentChild = nodes[i];
                }
                else
                {
                    whereParentChild += " AND " + nodes[i];
                }
            }
        }

        var find = new StringBuilder();
        if (where1 is not null)
        {
            find.Append(where1);
        }

        if (where2 is not null)
        {
            if (find.Length > 0)
            {
                find.Append(" OR ");
            }

            find.Append(where2);
        }

        if (whereParentChild is not null
            && whereParentChild.IndexOf(" AND ", StringComparison.Ordinal) != -1)	//	need to have both criteria
        {
            if (find.Length > 0)
            {
                find.Append(" OR (").Append(whereParentChild).Append(")");	//	may have only one
            }
            else
            {
                find.Append(whereParentChild);
            }
        }

        sql.Append(find).Append(")");
        var count = 0;
        var ID = 0;
        try
        {
            if (find.Length > 0)
            {
                using var pstmt = DB.PrepareStatement(sql.ToString(), trxName: trxName);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    count = JdbcRead.GetInt(rs, 0);
                    if (count == 1)
                    {
                        ID = JdbcRead.GetInt(rs, 1);
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql.ToString(), e);
            return false;
        }

        //	Insert Basic Record -----------------------------------------------
        if (ID == 0)
        {
            ID = DB.GetNextID(ctx, m_tableName!, null);		//	get ID
            sql = new StringBuilder("INSERT INTO ")
                .Append(m_tableName).Append("(").Append(m_tablePK).Append(",")
                .Append("AD_Client_ID,AD_Org_ID,Created,CreatedBy,Updated,UpdatedBy,IsActive")	//	StdFields
                .Append(") VALUES (").Append(ID).Append(",")
                .Append(AD_Client_ID).Append(",").Append(AD_Org_ID)
                .Append(",SysDate,").Append(UpdatedBy).Append(",SysDate,").Append(UpdatedBy).Append(",'Y'")
                .Append(")");
            //
            var inserted = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (inserted != 1)
            {
                Log.Log(LogLevel.Severe, "Insert records=" + inserted + "; SQL=" + sql);
                return false;
            }

            Log.Finer("New ID=" + ID + " " + find);
        }
        else
        {
            Log.Finer("Old ID=" + ID + " " + find);
        }

        //	Update Info -------------------------------------------------------
        sql = new StringBuilder("UPDATE ")
            .Append(m_tableName).Append(" SET ");
        foreach (var node in nodes)
        {
            sql.Append(node).Append(",");		//	column=value
        }

        sql.Append("IsActive='Y',Processed='N',I_IsImported='N',Updated=SysDate,UpdatedBy=").Append(UpdatedBy);
        sql.Append(" WHERE ").Append(m_tablePK).Append("=").Append(ID);
        //  Update Cmd
        var updated = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
        if (updated != 1)
        {
            Log.Log(LogLevel.Severe, m_tablePK + "=" + ID + " - rows updated=" + updated);
            return false;
        }

        return true;
    }	//	UpdateDB

    /// <summary>
    /// Load a file line by line into the database.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="file">File.</param>
    /// <param name="trxName">Transaction.</param>
    /// <param name="AD_Client_ID">Client to import to.</param>
    /// <param name="AD_Org_ID">Organization to import to.</param>
    /// <param name="excludeHeaderRow">Whether the first line is a header.</param>
    public void LoadFile(IDictionary<string, object?> ctx, FileInfo? file, string? trxName,
        int AD_Client_ID, int AD_Org_ID, bool excludeHeaderRow)
    {
        m_AD_Client_ID = AD_Client_ID;
        m_AD_Org_ID = AD_Org_ID;

        if (file is null)
        {
            throw new AdempiereException("No file");
        }

        try
        {
            //	Java: Ini.getCharset(); Ini.getCharset() is not ported (see NaturalAccountMap) → UTF-8.
            var charset = Encoding.UTF8;
            using var input = new StreamReader(file.FullName, charset,
                detectEncodingFromByteOrderMarks: false, bufferSize: 10240);
            var first = true;
            string? s;
            while ((s = input.ReadLine()) is not null)
            {
                if (first && excludeHeaderRow)
                {
                    first = false;
                    continue;
                }

                first = false;

                UpdateDB(ctx, s, trxName);
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException("Load error", e);
        }
    }	//	LoadFile

}	//	ImpFormat
