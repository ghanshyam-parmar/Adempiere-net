using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Adempiere.Util;

/// <summary>
/// Generates the JPA entity source text from the AD dictionary.
/// Port of <c>org.adempiere.util.GenerateModelJPA</c>.
/// </summary>
/// <remarks>
/// The class only emits Java source text; the emitted text is the same text the Java generator writes.
/// Substitutions:
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>java.io.File</c>/<c>FileWriter</c> → <see cref="FileInfo"/> and <see cref="StreamWriter"/> over a
/// <see cref="FileStream"/>, UTF-8 without BOM. (Java's <c>FileWriter</c> uses the platform default charset, which is
/// UTF-8 on the generator's server; the generated text is ASCII apart from dictionary text.)</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>; the run stamp written into the header reproduces
/// <c>java.sql.Timestamp.toString()</c> in <see cref="ToJavaTimestampString"/>.</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, string?)"/> plus
/// <see cref="DbDataReader"/>; <c>ResultSet.getInt</c> → <see cref="Convert.ToInt32(object?, IFormatProvider)"/> (JDBC
/// converts the CHAR(1) <c>AccessLevel</c>); the <c>finally {{ DB.close(rs, pstmt); }}</c> blocks → <c>using</c>.
/// <c>RuntimeException</c> → <see cref="SystemException"/>.</item>
/// <item><c>Character.isJavaIdentifierPart</c> → letters/digits/<c>_</c>/<c>$</c> (the reflective identifier classes have
/// no managed equivalent); <c>Character.toUpperCase</c> → <see cref="char.ToUpperInvariant(char)"/>;
/// <c>String.toUpperCase()</c> → <see cref="string.ToUpperInvariant"/>.</item>
/// <item><c>org.compiere.Adempiere.MAIN_VERSION</c> is not part of the C# <c>Compiere.Adempiere</c> port; the Java field
/// default is kept in <see cref="MainVersion"/> so the generated header text is unchanged.</item>
/// <item><c>System.exit(1)</c> in <see cref="Main"/> → an error message plus <c>return</c>; the
/// <c>Adempiere.startupEnvironment(true)</c> bootstrap is not ported (the connection provider is configured outside of
/// the generator).</item>
/// </list>
/// </remarks>
public class GenerateModelJPA
{
    /// <summary>File header written at the top of every generated entity (Java <c>COPY</c>).</summary>
    public const string COPY =
        "/******************************************************************************\n"
        + " * Product: Adempiere ERP & CRM Smart Business Solution                       *\n"
        + " * Copyright (C) 2006-2008 Adempiere Bazaar. All Rights Reserved.             *\n"
        + " * This program is free software; you can redistribute it and/or modify it    *\n"
        + " * under the terms version 2 of the GNU General Public License as published   *\n"
        + " * by the Free Software Foundation. This program is distributed in the hope   *\n"
        + " * that it will be useful, but WITHOUT ANY WARRANTY; without even the implied *\n"
        + " * warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.           *\n"
        + " * See the GNU General Public License for more details.                       *\n"
        + " * You should have received a copy of the GNU General Public License along    *\n"
        + " * with this program; if not, write to the Free Software Foundation, Inc.,    *\n"
        + " * or via https://adempiere.io                                                *\n"
        + " * Contributor: ADempiere ERP (generated)                                     *\n"
        + " *****************************************************************************/\n";

    /// <summary>Generated on (Java <c>s_run</c>).</summary>
    private readonly DateTime s_run = DateTime.Now;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(GenerateModelJPA));

    /// <summary>Product version written into the generated header (Java <c>Adempiere.MAIN_VERSION</c>).</summary>
    private const string MainVersion = "Release 3.9.4";

    /// <summary>
    /// Generate the JPA entity for one table.
    /// </summary>
    /// <param name="adTableId">Table id.</param>
    /// <param name="directory">Directory with \ or / at the end.</param>
    /// <param name="packageName">Package name.</param>
    public GenerateModelJPA(int adTableId, string directory, string packageName)
    {
        //	create column access methods
        var mandatory = new StringBuilder();
        var sb = CreateColumns(adTableId, mandatory);
        // add header stuff
        var tableName = CreateHeader(adTableId, sb, mandatory, packageName);
        //	Save it
        WriteToFile(sb, directory + tableName + ".java");
    }	//	GenerateModel

    /// <summary>
    /// Add the header info to the buffer.
    /// </summary>
    /// <param name="adTableId">Table id.</param>
    /// <param name="sb">Buffer.</param>
    /// <param name="mandatory">Init call for mandatory columns.</param>
    /// <param name="packageName">Package name.</param>
    /// <returns>Class name.</returns>
    private string CreateHeader(int adTableId, StringBuilder sb, StringBuilder mandatory, string packageName)
    {
        string? tableName = "";
        var accessLevel = 0;
        const string sql = "SELECT TableName, AccessLevel FROM AD_Table WHERE AD_Table_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [adTableId]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                tableName = reader.IsDBNull(0) ? null : reader.GetString(0);
                accessLevel = Convert.ToInt32(reader.GetValue(1), CultureInfo.InvariantCulture);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        if (tableName is null)
        {
            throw new SystemException("TableName not found for ID=" + adTableId);
        }

        //
        var accessLevelInfo = accessLevel + " ";
        if (accessLevel >= 4)
        {
            accessLevelInfo += "- System ";
        }

        if (accessLevel is 2 or 3 or 6 or 7)
        {
            accessLevelInfo += "- Client ";
        }

        if (accessLevel is 1 or 3 or 5 or 7)
        {
            accessLevelInfo += "- Org ";
        }

        var keyColumn = tableName + "_ID";
        //String className = "X_" + tableName;
        var className = "" + tableName;
        //
        var start = new StringBuilder()
            .Append(COPY)
            .Append("package " + packageName + ";\n"
                    + "/** Generated Model JPA - DO NOT CHANGE */\n");
        if (packageName != "org.adempiere.model")
        {
            start.Append("import org.adempiere.model.*;");
        }

        start.Append("import java.util.*;"
                     + "import java.sql.*;"
                     + "import java.math.*;"
                     + "import javax.persistence.*;"
                     + "import org.compiere.util.*;"
                     + "import org.adempiere.util.*;"
                     //	Class
                     + "/** Generated Model for ").Append(tableName).Append("\n"
                     + " *  @author ADempiere ERP (generated) \n"
                     + " *  @version ").Append(MainVersion).Append(" - ").Append(ToJavaTimestampString(s_run)).Append(" */\n"
                     + " @Entity"
                     + "@Table(name=\"" + tableName + "\")"
                     + "public class ").Append(className).Append(" extends PO"
                     + " implements java.io.Serializable "
                     + "{"
                     //	Standard Constructor
                     + "/** Standard Constructor\n@param ctx context\n@param "
                     + keyColumn + " id\n@param trxName transaction\n*/\n"
                     + "public ").Append(className).Append(" (Properties ctx, int ").Append(keyColumn)
            .Append(", String trxName)")
            .Append("{")
            .Append("super (ctx, ").Append(keyColumn).Append(", trxName);")
            .Append("/** if (").Append(keyColumn).Append(" == 0)")
            .Append("{").Append(mandatory).Append("} */\n")
            .Append("}")	//	Constructor End
            //	Load Constructor
            .Append("/** Load Constructor \n@param ctx context\n@param rs result set \n@param trxName transaction\n*/\n"
                    + "public ").Append(className).Append(" (Properties ctx, ResultSet rs, String trxName)")
            .Append("{")
            .Append("super (ctx, rs, trxName);")
            .Append("}")	//	Load Constructor End
            //
            .Append("/** AD_Table_ID=").Append(adTableId).Append(" */\n")
            .Append("public static final int Table_ID=").Append(adTableId).Append(";\n")
            //
            .Append("/** TableName=").Append(tableName).Append(" */\n")
            .Append("public static final String Table_Name=\"").Append(tableName).Append("\";\n")
            .Append("protected static KeyNamePair Model = new KeyNamePair(").Append(adTableId).Append(",\"").Append(tableName).Append("\");\n")
            //
            .Append("protected BigDecimal accessLevel = new BigDecimal(").Append(accessLevel).Append(");")
            .Append("/** AccessLevel\n@return ").Append(accessLevelInfo).Append("\n*/\n")
            .Append("protected int get_AccessLevel()")
            .Append("{")
            .Append("return accessLevel.intValue();")
            .Append("}")
            //
            .Append("/** Load Meta Data\n@param ctx context\n@return PO Info\n*/\n"
                    + "protected POInfo initPO (Properties ctx)")
            .Append("{")
            .Append("POInfo poi = POInfo.getPOInfo (ctx, Table_ID);")
            .Append("return poi;")
            .Append("}")		//	initPO
            //
            .Append("/** Info\n@return info\n*/\n"
                    + "public String toString()")
            .Append("{")
            .Append("StringBuffer sb = new StringBuffer (\"").Append(className).Append("[\")")
            .Append(".append(get_ID()).append(\"]\");")
            .Append("return sb.toString();")
            .Append("}");

        var end = new StringBuilder("}");
        //
        sb.Insert(0, start.ToString());
        sb.Append(end);

        return className;
    }	//	createHeader


    /// <summary>
    /// Create the column access methods.
    /// </summary>
    /// <param name="adTableId">Table id.</param>
    /// <param name="mandatory">Init call for mandatory columns.</param>
    /// <returns>The set/get methods.</returns>
    private StringBuilder CreateColumns(int adTableId, StringBuilder mandatory)
    {
        var sb = new StringBuilder();
        const string sql = "SELECT c.ColumnName, c.IsUpdateable, c.IsMandatory,"		//	1..3
                           + " c.AD_Reference_ID, c.AD_Reference_Value_ID, DefaultValue, SeqNo, "	//	4..7
                           + " c.FieldLength, c.ValueMin, c.ValueMax, c.VFormat, c.Callout, "	//	8..12
                           + " c.Name, c.Description, c.ColumnSQL, c.IsEncrypted "
                           + "FROM AD_Column c "
                           + "WHERE c.AD_Table_ID=?"
                           + " AND c.IsActive='Y'"
                           + " AND c.ColumnName <> 'AD_Client_ID'"
                           + " AND c.ColumnName <> 'AD_Org_ID'"
                           + " AND c.ColumnName <> 'IsActive'"
                           + " AND c.ColumnName NOT LIKE 'Created%'"
                           + " AND c.ColumnName NOT LIKE 'Updated%' "
                           + "ORDER BY c.ColumnName";
        try
        {
            using var statement = DB.PrepareStatement(sql, [adTableId]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                string? columnName = reader.IsDBNull(0) ? null : reader.GetString(0);
                var isUpdateable = "Y" == (reader.IsDBNull(1) ? null : reader.GetString(1));
                var isMandatory = "Y" == (reader.IsDBNull(2) ? null : reader.GetString(2));
                var displayType = Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture);
                var adReferenceValueId = Convert.ToInt32(reader.GetValue(4), CultureInfo.InvariantCulture);
                string? defaultValue = reader.IsDBNull(5) ? null : reader.GetString(5);
                var seqNo = Convert.ToInt32(reader.GetValue(6), CultureInfo.InvariantCulture);
                var fieldLength = Convert.ToInt32(reader.GetValue(7), CultureInfo.InvariantCulture);
                string? valueMin = reader.IsDBNull(8) ? null : reader.GetString(8);
                string? valueMax = reader.IsDBNull(9) ? null : reader.GetString(9);
                string? vFormat = reader.IsDBNull(10) ? null : reader.GetString(10);
                string? callout = reader.IsDBNull(11) ? null : reader.GetString(11);
                string? name = reader.IsDBNull(12) ? null : reader.GetString(12);
                string? description = reader.IsDBNull(13) ? null : reader.GetString(13);
                string? columnSql = reader.IsDBNull(14) ? null : reader.GetString(14);
                var virtualColumn = columnSql is { Length: > 0 };
                var isEncrypted = "Y" == (reader.IsDBNull(15) ? null : reader.GetString(15));
                //
                sb.Append("@Column(name=\"" + name + "\") ");
                sb.Append(CreateColumnMethods(mandatory,
                    columnName!, isUpdateable, isMandatory,
                    displayType, adReferenceValueId, fieldLength,
                    defaultValue, valueMin, valueMax, vFormat,
                    callout, name, description, virtualColumn, isEncrypted));
                //
                if (seqNo == 1)
                {
                    sb.Append(CreateKeyNamePair(columnName!, displayType));
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return sb;
    }	//	createColumns

    /// <summary>
    /// Create the set/get methods for one column.
    /// </summary>
    /// <param name="mandatory">Init call for mandatory columns.</param>
    /// <param name="columnName">Column name.</param>
    /// <param name="isUpdateable">Updateable.</param>
    /// <param name="isMandatory">Mandatory.</param>
    /// <param name="displayType">Display type.</param>
    /// <param name="adReferenceId">Validation reference.</param>
    /// <param name="fieldLength">Field length.</param>
    /// <param name="defaultValue">Default value.</param>
    /// <param name="valueMin">Minimum value.</param>
    /// <param name="valueMax">Maximum value.</param>
    /// <param name="vFormat">Value format.</param>
    /// <param name="callout">Callout.</param>
    /// <param name="name">Name.</param>
    /// <param name="description">Description.</param>
    /// <param name="virtualColumn">Virtual column.</param>
    /// <param name="isEncrypted">Stored encrypted.</param>
    /// <returns>The set/get method.</returns>
    private string CreateColumnMethods(StringBuilder mandatory,
        string columnName, bool isUpdateable, bool isMandatory,
        int displayType, int adReferenceId, int fieldLength,
        string? defaultValue, string? valueMin, string? valueMax, string? vFormat,
        string? callout, string? name, string? description,
        bool virtualColumn, bool isEncrypted)
    {
        //	Clazz
        var clazz = DisplayType.GetClass(displayType, true);
        defaultValue ??= "";
        if (DisplayType.IsLOB(displayType))		//	No length check for LOBs
        {
            fieldLength = 0;
        }

        //	Handle Posted
        if (string.Equals(columnName, "Posted", StringComparison.OrdinalIgnoreCase)
            || string.Equals(columnName, "Processed", StringComparison.OrdinalIgnoreCase)
            || string.Equals(columnName, "Processing", StringComparison.OrdinalIgnoreCase))
        {
            clazz = typeof(bool);
            adReferenceId = 0;
        }
        //	Record_ID
        else if (string.Equals(columnName, "Record_ID", StringComparison.OrdinalIgnoreCase))
        {
            clazz = typeof(int);
            adReferenceId = 0;
        }
        //	String Key
        else if (string.Equals(columnName, "AD_Language", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(columnName, "EntityType", StringComparison.OrdinalIgnoreCase))
        {
            clazz = typeof(string);
        }

        //	Data Type
        // Java uses clazz.getName() and keeps the part after the last '.'; map the CLR types back to their Java names.
        var dataType = clazz == typeof(bool) ? "Boolean"
            : clazz == typeof(int) ? "Integer"
            : clazz == typeof(decimal) ? "BigDecimal"
            : clazz == typeof(DateTime) ? "Timestamp"
            : clazz == typeof(string) ? "String"
            : clazz == typeof(byte[]) ? "[B"
            : clazz == typeof(object) ? "Object"
            : clazz.Name;
        if (dataType == "Boolean")
        {
            dataType = "boolean";
        }
        else if (dataType == "Integer")
        {
            dataType = "int";
        }
        else if (displayType == DisplayType.Binary)
        {
            dataType = "byte[]";
        }


        var sb = new StringBuilder();
        //	****** Set Comment ******
        sb.Append("/** Set ").Append(name);
        sb.Append(".\n@param ").Append(columnName).Append(" ");
        if (description is { Length: > 0 })
        {
            sb.Append(description);
        }
        else
        {
            sb.Append(name);
        }

        sb.Append(" */\n");

        //	Set	********
        var setValue = "set_Value";
        if (isEncrypted)
        {
            setValue = "set_ValueE";
        }

        //	public void setColumn (xxx variable)
        sb.Append("public ");
        if (!isUpdateable)
        {
            setValue = "set_ValueNoCheck";
            if (isEncrypted)
            {
                setValue = "set_ValueNoCheckE";
            }
        }

        sb.Append("void set").Append(columnName).Append(" (").Append(dataType).Append(" ").Append(columnName).Append(")"
                + "{");
        //	List Validation
        if (adReferenceId != 0)
        {
            var staticVar = AddListValidation(sb, adReferenceId, columnName, !isMandatory);
            sb.Insert(0, staticVar);	//	first check
        }

        //	setValue ("ColumnName", xx);
        if (virtualColumn)
        {
            sb.Append("throw new IllegalArgumentException (\"").Append(columnName).Append(" is virtual column\");");
        }
        else if (clazz == typeof(int))
        {
            if (columnName.EndsWith("_ID", StringComparison.Ordinal))
            {
                if (isMandatory)	//	check mandatory ID
                {
                    var firstOK = 1;	//	Valid ID 0
                    if (columnName is "AD_Client_ID" or "AD_Org_ID"
                        or "Record_ID" or "C_DocType_ID"
                        or "Node_ID" or "AD_Role_ID"
                        or "M_AttributeSet_ID" or "M_AttributeSetInstance_ID")
                    {
                        firstOK = 0;
                    }

                    sb.Append("if (").Append(columnName)
                        .Append(" < ").Append(firstOK).Append(") throw new IllegalArgumentException (\"")
                        .Append(columnName).Append(" is mandatory.\");");
                }
                else				//	set optional _ID to null if 0
                {
                    sb.Append("if (").Append(columnName).Append(" <= 0) ")
                        .Append(setValue).Append(" (\"").Append(columnName).Append("\", null); else \n");
                }
            }

            sb.Append(setValue).Append(" (\"").Append(columnName).Append("\", new Integer(").Append(columnName).Append("));");
        }
        else if (clazz == typeof(bool))
        {
            sb.Append(setValue).Append(" (\"").Append(columnName).Append("\", new Boolean(").Append(columnName).Append("));");
        }
        else
        {
            if (isMandatory && adReferenceId == 0)	//	does not apply to int/boolean
            {
                sb.Append("if (")
                    .Append(columnName).Append(" == null)"
                            + " throw new IllegalArgumentException (\"")
                    .Append(columnName).Append(" is mandatory.\");");
            }

            // String length check
            if (clazz == typeof(string) && fieldLength > 0)
            {
                sb.Append("if (");
                if (!isMandatory)
                {
                    sb.Append(columnName).Append(" != null && ");
                }

                sb.Append(columnName).Append(".length() > ").Append(fieldLength)
                    .Append("){log.warning(\"Length > ")
                    .Append(fieldLength).Append(" - truncated\");")
                    .Append(columnName).Append(" = ")
                    .Append(columnName).Append(".substring(0,").Append(fieldLength - 1).Append(");}");
            }

            //
            sb.Append(setValue).Append(" (\"").Append(columnName).Append("\", ")
                .Append(columnName).Append(");");
        }

        sb.Append("}");

        //	Mandatory call in constructor
        if (isMandatory)
        {
            mandatory.Append("set").Append(columnName).Append(" (");
            if (clazz == typeof(int))
            {
                mandatory.Append("0");
            }
            else if (clazz == typeof(bool))
            {
                if (defaultValue.IndexOf('Y') != -1)
                {
                    // Java StringBuilder.append(boolean) writes "true" (capitalised in C#).
                    mandatory.Append("true");
                }
                else
                {
                    mandatory.Append("false");
                }
            }
            else if (clazz == typeof(decimal))
            {
                mandatory.Append("Env.ZERO");
            }
            else if (clazz == typeof(DateTime))
            {
                mandatory.Append("new Timestamp(System.currentTimeMillis())");
            }
            else
            {
                mandatory.Append("null");
            }

            mandatory.Append(");");
            if (defaultValue.Length > 0)
            {
                mandatory.Append("// ").Append(defaultValue).Append(Env.NL);
            }
        }


        //	****** Get Comment ******
        sb.Append("/** Get ").Append(name);
        if (description is { Length: > 0 })
        {
            sb.Append(".\n@return ").Append(description);
        }
        else
        {
            sb.Append(".\n@return ").Append(name);
        }

        sb.Append(" */\n");

        //	Get	********
        var getValue = "get_Value";
        if (isEncrypted)
        {
            getValue = "get_ValueE";
        }

        sb.Append("public ").Append(dataType);
        if (clazz == typeof(bool))
        {
            sb.Append(" is");
            if (columnName.ToLowerInvariant().StartsWith("is", StringComparison.Ordinal))
            {
                sb.Append(columnName[2..]);
            }
            else
            {
                sb.Append(columnName);
            }
        }
        else
        {
            sb.Append(" get").Append(columnName);
        }

        sb.Append("() {");
        if (clazz == typeof(int))
        {
            sb.Append("Integer ii = (Integer)")
                .Append(getValue).Append("(\"").Append(columnName).Append("\");"
                        + "if (ii == null)"
                        + " return 0;"
                        + "return ii.intValue();");
        }
        else if (clazz == typeof(decimal))
        {
            sb.Append("BigDecimal bd = (BigDecimal)").Append(getValue)
                .Append("(\"").Append(columnName).Append("\");"
                        + "if (bd == null)"
                        + " return Env.ZERO;"
                        + "return bd;");
        }
        else if (clazz == typeof(bool))
        {
            sb.Append("Object oo = ").Append(getValue)
                .Append("(\"").Append(columnName).Append("\");"
                        + "if (oo != null) { if (oo instanceof Boolean) return ((Boolean)oo).booleanValue(); return \"Y\".equals(oo);}"
                        + "return false;");
        }
        else if (dataType == "Object")
        {
            sb.Append("return ").Append(getValue)
                .Append("(\"").Append(columnName).Append("\");");
        }
        else
        {
            sb.Append("return (").Append(dataType).Append(")").Append(getValue)
                .Append("(\"").Append(columnName).Append("\");");
        }

        sb.Append("}");
        //
        return sb.ToString();
    }	//	createColumnMethods


    /// <summary>
    /// Add the list validation constants and the checked value assignment.
    /// </summary>
    /// <param name="sb">Buffer.</param>
    /// <param name="adReferenceId">Reference.</param>
    /// <param name="columnName">Column.</param>
    /// <param name="nullable">The validation must allow null values.</param>
    /// <returns>The static parameters.</returns>
    private string AddListValidation(StringBuilder sb, int adReferenceId,
        string columnName, bool nullable)
    {
        var retValue = new StringBuilder();
        retValue.Append("\n/** ").Append(columnName).Append(" AD_Reference_ID=").Append(adReferenceId).Append(" */\n")
            .Append("public static final int ").Append(columnName.ToUpperInvariant())
            .Append("_AD_Reference_ID=").Append(adReferenceId).Append(";");
        //
        var found = false;
        var values = new StringBuilder("Reference_ID=")
            .Append(adReferenceId);
        var statement = new StringBuilder();
        if (nullable)
        {
            statement.Append("if (").Append(columnName).Append(" == null");
        }

        //
        const string sql = "SELECT Value, Name FROM AD_Ref_List WHERE AD_Reference_ID=?";
        try
        {
            using var statementHandle = DB.PrepareStatement(sql, [adReferenceId]);
            using var reader = statementHandle.ExecuteReader();
            while (reader.Read())
            {
                string? value = reader.IsDBNull(0) ? null : reader.GetString(0);
                values.Append(" - ").Append(value);
                if (statement.Length == 0)
                {
                    statement.Append("if (").Append(columnName)
                        .Append(".equals(\"").Append(value).Append("\")");
                }
                else
                {
                    statement.Append(" || ").Append(columnName)
                        .Append(".equals(\"").Append(value).Append("\")");
                }

                if (!found)
                {
                    found = true;
                    sb.Append("if (")
                        .Append(columnName).Append(" == null)"
                                + " throw new IllegalArgumentException (\"")
                        .Append(columnName).Append(" is mandatory\");");
                }

                //	Name (SmallTalkNotation)
                // Java: name.toCharArray() throws when the name is null; keep the same assumption.
                string name = (reader.IsDBNull(1) ? null : reader.GetString(1))!;
                var nameArray = name.ToCharArray();
                var nameClean = new StringBuilder();
                var initCap = true;
                for (var i = 0; i < nameArray.Length; i++)
                {
                    var c = nameArray[i];
                    if (char.IsLetterOrDigit(c) || c is '_' or '$')
                    {
                        if (initCap)
                        {
                            nameClean.Append(char.ToUpperInvariant(c));
                        }
                        else
                        {
                            nameClean.Append(c);
                        }

                        initCap = false;
                    }
                    else
                    {
                        if (c == '+')
                        {
                            nameClean.Append("Plus");
                        }
                        else if (c == '-')
                        {
                            nameClean.Append("_");
                        }
                        else if (c == '>')
                        {
                            if (!name.Contains('<'))	//	ignore <xx>
                            {
                                nameClean.Append("Gt");
                            }
                        }
                        else if (c == '<')
                        {
                            if (!name.Contains('>'))	//	ignore <xx>
                            {
                                nameClean.Append("Le");
                            }
                        }
                        else if (c == '!')
                        {
                            nameClean.Append("Not");
                        }
                        else if (c == '=')
                        {
                            nameClean.Append("Eq");
                        }
                        else if (c == '~')
                        {
                            nameClean.Append("Like");
                        }

                        initCap = true;
                    }
                }

                retValue.Append("/** ").Append(name).Append(" = ").Append(value).Append(" */\n");
                retValue.Append("public static final String ").Append(columnName.ToUpperInvariant())
                    .Append("_").Append(nameClean)
                    .Append(" = \"").Append(value).Append("\";");
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
            found = false;
        }

        statement.Append(")"
            + "; "
            + "else "
            + "throw new IllegalArgumentException (\"").Append(columnName)
            .Append(" Invalid value - \" + ").Append(columnName)
            .Append(" + \" - ").Append(values).Append("\");");
        //
        if (found && columnName != "EntityType")
        {
            sb.Append(statement);
        }

        return retValue.ToString();
    }	//	addListValidation

    /// <summary>
    /// Create the <c>getKeyNamePair()</c> method for the first identifier.
    /// </summary>
    /// <param name="columnName">Name.</param>
    /// <param name="displayType">Display type.</param>
    /// <returns>Method code.</returns>
    private StringBuilder CreateKeyNamePair(string columnName, int displayType)
    {
        var method = "get" + columnName + "()";
        if (displayType != DisplayType.StringType)
        {
            method = "String.valueOf(" + method + ")";
        }

        var sb = new StringBuilder("/** Get Record ID/ColumnName\n@return ID/ColumnName pair\n*/"
            + "public KeyNamePair getKeyNamePair() "
            + "{return new KeyNamePair(get_ID(), ").Append(method).Append(");}");
        return sb;
    }	//	createKeyNamePair


    /// <summary>
    /// Write the buffer to the file.
    /// </summary>
    /// <param name="sb">Buffer.</param>
    /// <param name="fileName">File name.</param>
    private void WriteToFile(StringBuilder sb, string fileName)
    {
        try
        {
            var outFile = new FileInfo(fileName);
            using (var fw = new StreamWriter(
                       new FileStream(outFile.FullName, FileMode.Create, FileAccess.Write),
                       new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
            {
                for (var i = 0; i < sb.Length; i++)
                {
                    var c = sb[i];
                    //	after
                    if (c is ';' or '}')
                    {
                        fw.Write(c);
                        if (sb.ToString(i + 1, sb.Length - (i + 1)).StartsWith("//", StringComparison.Ordinal))
                        {
                            fw.Write('\t');
                        }
                        else
                        {
                            fw.Write(Env.NL);
                        }
                    }
                    //	before & after
                    else if (c == '{')
                    {
                        fw.Write(Env.NL);
                        fw.Write(c);
                        fw.Write(Env.NL);
                    }
                    else
                    {
                        fw.Write(c);
                    }
                }

                fw.Flush();
            }

            outFile.Refresh();
            var size = outFile.Length / 1024f;
            log.Info(outFile.FullName + " - " + size + " kB");
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, fileName, ex);
        }
    }	//	writeToFile

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>String representation.</returns>
    public override string ToString() => "GenerateModel[]";

    /// <summary>
    /// Reproduces <c>java.sql.Timestamp.toString()</c>: <c>yyyy-mm-dd hh:mm:ss.fffffffff</c> with trailing zero digits
    /// of the nanosecond fraction removed (at least one digit is always written).
    /// </summary>
    /// <remarks>
    /// The Java stamp is built from <c>System.currentTimeMillis()</c>, i.e. it has millisecond resolution; the
    /// sub-millisecond ticks of <see cref="DateTime"/> are dropped so the text is the same.
    /// </remarks>
    /// <param name="value">Timestamp value.</param>
    /// <returns>The Java timestamp text.</returns>
    private static string ToJavaTimestampString(DateTime value)
    {
        var millis = (int)(value.Ticks % TimeSpan.TicksPerSecond / TimeSpan.TicksPerMillisecond);
        var nanos = millis * 1_000_000;
        var fraction = nanos.ToString("D9", CultureInfo.InvariantCulture).TrimEnd('0');
        return value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
               + "." + (fraction.Length == 0 ? "0" : fraction);
    }


    /// <summary>
    /// Generate the JPA entities for the dictionary tables.
    /// </summary>
    /// <param name="args">Directory, package, entity type.</param>
    public static void Main(string[] args)
    {
        // Java: org.compiere.Adempiere.startupEnvironment(true) — the connection provider is configured outside the generator.
        CLogMgt.SetLevel(LogLevel.Fine);
        log.Info("Generate Model   $Revision: 1.5 $");
        log.Info("----------------------------------");
        //	first parameter
        var directory = "/app/adempiere/adempiere_branch_3.1.1/dbPort/src/org/adempiere/model/";
        if (args.Length > 0)
        {
            directory = args[0];
        }

        if (string.IsNullOrEmpty(directory))
        {
            Console.Error.WriteLine("No Directory");
            return; // Java: System.exit(1)
        }

        log.Info("Directory: " + directory);

        //	second parameter
        var packageName = "adempiere.model";
        if (args.Length > 1)
        {
            packageName = args[1];
        }

        if (string.IsNullOrEmpty(packageName))
        {
            Console.Error.WriteLine("No package");
            return; // Java: System.exit(1)
        }

        log.Info("Package:   " + packageName);

        //	third parameter
        var entityType = "'U','A','D'";	//	User, Application
        if (args.Length > 2)
        {
            entityType = args[2];
        }

        if (string.IsNullOrEmpty(entityType))
        {
            Console.Error.WriteLine("No EntityType");
            return; // Java: System.exit(1)
        }

        var sql = new StringBuilder("EntityType IN (")
            .Append(entityType).Append(")");
        log.Info(sql.ToString());
        log.Info("----------------------------------");

        //	complete sql
        sql.Insert(0, "SELECT AD_Table_ID "
                      + "FROM AD_Table "
                      + "WHERE (TableName IN ('RV_WarehousePrice','RV_BPartner')"	//	special views
                      + " OR IsView='N')"
                      + " AND TableName NOT LIKE '%_Trl' AND ");
        sql.Append(" ORDER BY TableName");

        //
        var count = 0;
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                // Java: rs.getInt(1) — JDBC coerces the numeric AD_Table_ID to int.
                new GenerateModelJPA(Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture), directory, packageName);
                count++;
            }
        }
        catch (Exception e)
        {
            log.Severe("main - " + e);
        }

        log.Info("Generated = " + count);
    }	//	main
}	//	GenerateModel
