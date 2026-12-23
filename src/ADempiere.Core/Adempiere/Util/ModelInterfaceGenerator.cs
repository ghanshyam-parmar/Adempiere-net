using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Util;

/// <summary>
/// Generates the <c>I_&lt;TableName&gt;</c> model interface source text from the AD dictionary.
/// Port of <c>org.adempiere.util.ModelInterfaceGenerator</c>.
/// </summary>
/// <remarks>
/// The class only emits Java source text; the emitted text is the same text the Java generator writes.
/// Substitutions:
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.util.Collection</c>/<c>TreeSet</c> →
/// <see cref="SortedSet{T}"/> ordered with <see cref="StringComparer.Ordinal"/> (Java's <c>TreeSet</c> iterates in
/// <c>String.compareTo</c> order, so the generated import order is unchanged).</item>
/// <item><c>java.io.File</c>/<c>FileOutputStream</c>/<c>OutputStreamWriter</c> → <see cref="FileInfo"/> and
/// <see cref="StreamWriter"/> over a <see cref="FileStream"/>, UTF-8 without BOM (the Java code forces UTF-8).
/// <c>RuntimeException</c> → <see cref="SystemException"/>; <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/>.</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, string?)"/> plus
/// <see cref="DbDataReader"/>; <c>SQLException</c> → <see cref="DbException"/>; <c>ResultSet.getInt</c> →
/// <see cref="Convert.ToInt32(object?, IFormatProvider)"/> (JDBC converts the CHAR(1) <c>AccessLevel</c>); the
/// <c>finally {{ DB.close(rs, pstmt); }}</c> blocks → <c>using</c>.</item>
/// <item><c>Character.isJavaIdentifierPart</c> → letters/digits/<c>_</c>/<c>$</c> (the reflective identifier classes have
/// no managed equivalent); <c>Character.toUpperCase</c> → <see cref="char.ToUpperInvariant(char)"/>;
/// <c>String.toUpperCase()</c> → <see cref="string.ToUpperInvariant"/>.</item>
/// <item><c>org.compiere.Adempiere.MAIN_VERSION</c> is not part of the C# <c>Compiere.Adempiere</c> port; the Java field
/// default is kept in <see cref="MainVersion"/> so the generated header text is unchanged.</item>
/// <item><c>System.exit(1)</c> in <see cref="Main"/> → an error message plus <c>return</c>; the
/// <c>Adempiere.startupEnvironment(true)</c> bootstrap is not ported (the connection provider is configured outside of
/// the generator).</item>
/// </list>
/// <para>
/// Omitted: the private <c>isCoreModelpackage</c> method. Its only call sites are commented out in the Java source, so
/// it is unreachable dead code.
/// </para>
/// </remarks>
public class ModelInterfaceGenerator
{
    /// <summary>Package name of the generated interface.</summary>
    private readonly string packageName;

    /// <summary>New-line literal used by the generated source (Java <c>ModelInterfaceGenerator.NL</c>).</summary>
    public const string NL = "\n";

    /// <summary>File header written at the top of every generated interface.</summary>
    public const string COPY =
        "/******************************************************************************\n"
        + " * Product: ADempiere ERP & CRM Smart Business Solution                       *\n"
        + " * Copyright (C) 2006-2017 ADempiere Foundation, All Rights Reserved.         *\n"
        + " * This program is free software, you can redistribute it and/or modify it    *\n"
        + " * under the terms version 2 of the GNU General Public License as published   *\n"
        + " * or (at your option) any later version.                                     *\n"
        + " * by the Free Software Foundation. This program is distributed in the hope   *\n"
        + " * that it will be useful, but WITHOUT ANY WARRANTY, without even the implied *\n"
        + " * warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.           *\n"
        + " * See the GNU General Public License for more details.                       *\n"
        + " * You should have received a copy of the GNU General Public License along    *\n"
        + " * with this program, if not, write to the Free Software Foundation, Inc.,    *\n"
        + " * 59 Temple Place, Suite 330, Boston, MA 02111-1307 USA.                     *\n"
        + " * For the text or an alternative of this public license, you may reach us    *\n"
        + " * or via info@adempiere.net                                                  *\n"
        + " * or https://github.com/adempiere/adempiere/blob/develop/license.html        *\n"
        + " *****************************************************************************/\n";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ModelInterfaceGenerator));

    /// <summary>Product version written into the generated header (Java <c>Adempiere.MAIN_VERSION</c>).</summary>
    private const string MainVersion = "Release 3.9.4";

    /// <summary>Import classes, kept ordered like the Java <c>TreeSet</c>.</summary>
    private readonly SortedSet<string> s_importClasses = new(StringComparer.Ordinal);

    /// <summary>
    /// Generate the interface for one table.
    /// </summary>
    /// <param name="adTableId">Table id.</param>
    /// <param name="directory">Directory the generated file is written to.</param>
    /// <param name="packageName">Package name of the generated interface.</param>
    public ModelInterfaceGenerator(int adTableId, string directory, string packageName)
    {
        this.packageName = packageName;
        // create column access methods
        var mandatory = new StringBuilder();
        var sb = CreateColumns(adTableId, mandatory);

        // Header
        var tableName = CreateHeader(adTableId, sb, mandatory);

        // Save
        if (directory.EndsWith("/", StringComparison.Ordinal) || directory.EndsWith("\\", StringComparison.Ordinal))
        {
        }
        else
        {
            directory += "/";
        }

        WriteToFile(sb, directory + tableName + ".java");
    }

    /// <summary>
    /// Add the header info to the buffer.
    /// </summary>
    /// <param name="adTableId">Table id.</param>
    /// <param name="sb">Buffer.</param>
    /// <param name="mandatory">Init call for mandatory columns.</param>
    /// <returns>Class name.</returns>
    private string CreateHeader(int adTableId, StringBuilder sb, StringBuilder mandatory)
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
        catch (DbException e)
        {
            throw new DBException(e, sql);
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

        //
        var className = "I_" + tableName;
        //
        var start = new StringBuilder()
            .Append(COPY)
            .Append("package ").Append(packageName).Append(";").Append(NL);

        if (packageName != "org.adempiere.core.domains.models")
        {
            AddImportClass("org.adempiere.core.domains.models.*");
        }

        AddImportClass("java.math.BigDecimal");
        AddImportClass("org.compiere.util.KeyNamePair");
        AddImportClass("org.compiere.model.MTable");

        CreateImports(start);
        // Interface
        start.Append("/** Generated Interface for ").Append(tableName).Append("\n")
            .Append(" *  @author Adempiere (generated) \n")
            .Append(" *  @version ").Append(MainVersion).Append(NL)
            .Append(" */\n")
            .Append("public interface ").Append(className).Append(" {\n")

            .Append("    /** TableName=").Append(tableName).Append(" */\n")
            .Append("    public static final String Table_Name = \"").Append(tableName).Append("\";\n")

            .Append("    /** AD_Table_ID=").Append(adTableId).Append(" */\n")
            .Append("    public static final int Table_ID = MTable.getTable_ID(Table_Name);\n")

            .Append("    KeyNamePair Model = new KeyNamePair(Table_ID, Table_Name);\n")

            .Append("    /** AccessLevel = ").Append(accessLevelInfo).Append("\n")
            .Append("     */\n")
            .Append("    BigDecimal accessLevel = BigDecimal.valueOf(").Append(accessLevel).Append(");\n")

            .Append("    /** Load Meta Data */\n")
        ;

        var end = new StringBuilder("}");
        //
        sb.Insert(0, start.ToString());
        sb.Append(end);

        return className;
    }

    /// <summary>
    /// Create the column access methods.
    /// </summary>
    /// <param name="adTableId">Table id.</param>
    /// <param name="mandatory">Init call for mandatory columns.</param>
    /// <returns>The set/get methods.</returns>
    private StringBuilder CreateColumns(int adTableId, StringBuilder mandatory)
    {
        var sb = new StringBuilder();
        const string sql = "SELECT c.ColumnName, c.IsUpdateable, c.IsMandatory," // 1..3
                           + " c.AD_Reference_ID, c.AD_Reference_Value_ID, DefaultValue, SeqNo, " // 4..7
                           + " c.FieldLength, c.ValueMin, c.ValueMax, c.VFormat, c.Callout, " // 8..12
                           + " c.Name, c.Description, c.ColumnSQL, c.IsEncrypted, c.IsKey "   // 13..17
                           + "FROM AD_Column c "
                           + "WHERE c.AD_Table_ID=?"
                           + " AND c.IsActive='Y'"
                           + " ORDER BY c.ColumnName";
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
                //int seqNo = rs.getInt(7);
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
                var isKey = "Y" == (reader.IsDBNull(16) ? null : reader.GetString(16));

                // Create COLUMNNAME_ property (teo_sarca, [ 1662447 ])
                sb.Append("\n")
                  .Append("    /** Column name ").Append(columnName).Append(" */\n")
                  .Append("    public static final String COLUMNNAME_").Append(columnName)
                  .Append(" = \"").Append(columnName).Append("\";");

                //
                sb.Append(CreateColumnMethods(mandatory, columnName!, isUpdateable, isMandatory, displayType,
                        adReferenceValueId, fieldLength, defaultValue,
                        valueMin, valueMax, vFormat, callout, name,
                        description, virtualColumn, isEncrypted, isKey, adTableId));
            }
        }
        catch (DbException e)
        {
            throw new DBException(e, sql);
        }

        return sb;
    }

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
    /// <param name="isKey">Key column.</param>
    /// <param name="adTableId">Table id.</param>
    /// <returns>The set/get method.</returns>
    private string CreateColumnMethods(StringBuilder mandatory,
        string columnName, bool isUpdateable, bool isMandatory,
        int displayType, int adReferenceId, int fieldLength,
        string? defaultValue, string? valueMin, string? valueMax,
        string? vFormat, string? callout, string? name, string? description,
        bool virtualColumn, bool isEncrypted, bool isKey, int adTableId)
    {
        var clazz = GetClass(columnName, displayType, adReferenceId);
        var dataType = GetDataTypeName(clazz, displayType);
        defaultValue ??= "";

        var sb = new StringBuilder();

        if (IsGenerateSetter(columnName))
        {
            // Create Java Comment
            GenerateJavaComment("Set", name, description, sb);
            // public void setColumn (xxx variable)
            sb.Append("\tpublic void set").Append(columnName).Append(" (")
                .Append(dataType).Append(" ").Append(columnName).Append(");");
        }

        // ****** Get Comment ******
        GenerateJavaComment("Get", name, description, sb);

        sb.Append("\tpublic ").Append(dataType);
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

        sb.Append("();");
        //

        if (IsGenerateModelGetter(columnName) && DisplayType.IsID(displayType) && !isKey)
        {
            var fieldName = GetFieldName(columnName);
            var referenceClassName = GetReferenceClassName(adTableId, columnName, displayType, adReferenceId);
            //
            if (fieldName is not null && referenceClassName is not null)
            {
                sb.Append("\n")
                  .Append("\tpublic " + referenceClassName + " get").Append(fieldName).Append("() throws RuntimeException;");
            }
        }

        AddImportClass(clazz);
        return sb.ToString();
    }

    // ****** Set/Get Comment ******
    /// <summary>Adds the generated set/get comment.</summary>
    /// <param name="startOfComment">"Set" or "Get".</param>
    /// <param name="propertyName">Property name.</param>
    /// <param name="description">Description.</param>
    /// <param name="result">Buffer.</param>
    public void GenerateJavaComment(string startOfComment, string? propertyName, string? description, StringBuilder result)
    {
        result.Append("\n")
              .Append("\t/** ").Append(startOfComment).Append(" ")
              .Append(propertyName);

        if (description is { Length: > 0 })
        {
            result.Append(".\n\t  * ").Append(description).Append(NL);
        }

        result.Append("\t  */\n");
    }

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
                    // after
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
                    // before & after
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
            throw new SystemException(fileName, ex);
        }
    }

    /// <summary>
    /// Add a class name to the class import list.
    /// </summary>
    /// <param name="className">Class name.</param>
    private void AddImportClass(string? className)
    {
        if (className is null
            || (className.StartsWith("java.lang.", StringComparison.Ordinal) && !className.StartsWith("java.lang.reflect.", StringComparison.Ordinal))
            || className.StartsWith(packageName + ".", StringComparison.Ordinal))
        {
            return;
        }

        if (className == "byte[]")
        {
            log.Warning("Invalid type - " + className);
            return;
        }

        // TreeSet.add ignores duplicates, so the Java duplicate scan is not needed.
        s_importClasses.Add(className);
    }

    /// <summary>
    /// Add a class to the class import list.
    /// </summary>
    /// <param name="cl">Class.</param>
    private void AddImportClass(Type cl)
    {
        // Java: an array is reduced to its component type and primitives are not imported, i.e. byte[] adds nothing.
        if (cl == typeof(byte[]))
        {
            return;
        }

        AddImportClass(JavaCanonicalName(cl));
    }

    /// <summary>Returns the Java canonical name of the CLR type, or <see langword="null"/> when there is none.</summary>
    /// <param name="cl">CLR type.</param>
    /// <returns>Java canonical name.</returns>
    private static string? JavaCanonicalName(Type cl)
    {
        if (cl == typeof(bool))
        {
            return "java.lang.Boolean";
        }

        if (cl == typeof(int))
        {
            return "java.lang.Integer";
        }

        if (cl == typeof(decimal))
        {
            return "java.math.BigDecimal";
        }

        if (cl == typeof(DateTime))
        {
            return "java.sql.Timestamp";
        }

        if (cl == typeof(string))
        {
            return "java.lang.String";
        }

        if (cl == typeof(object))
        {
            return "java.lang.Object";
        }

        return cl.FullName?.Replace('+', '.');
    }

    /// <summary>
    /// Generate the Java imports.
    /// </summary>
    /// <param name="sb">Buffer.</param>
    private void CreateImports(StringBuilder sb)
    {
        foreach (var name in s_importClasses)
        {
            sb.Append("import ").Append(name).Append(";"); //.append(NL);
        }

        sb.Append(NL);
    }


    /// <summary>
    /// Get the class for the given display type and reference.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <param name="displayType">Display type.</param>
    /// <param name="adReferenceId">Reference.</param>
    /// <returns>Class.</returns>
    public static Type GetClass(string columnName, int displayType, int adReferenceId)
    {
        // Handle Posted
        // TODO: hardcoded
        if (string.Equals(columnName, "Posted", StringComparison.OrdinalIgnoreCase)
            || string.Equals(columnName, "Processed", StringComparison.OrdinalIgnoreCase)
            || string.Equals(columnName, "Processing", StringComparison.OrdinalIgnoreCase))
        {
            return typeof(bool);
        }
        // Record_ID
        // TODO: hardcoded
        else if (string.Equals(columnName, "Record_ID", StringComparison.OrdinalIgnoreCase))
        {
            return typeof(int);
        }
        // Reference Table
        else if ((displayType == DisplayType.Table || displayType == DisplayType.Search)
                 && adReferenceId > 0)
        {
            const string sql = "SELECT c.AD_Reference_ID, c.AD_Reference_Value_ID"
                               + " FROM AD_Ref_Table rt"
                               + " INNER JOIN AD_Column c ON (c.AD_Column_ID=rt.AD_Key)"
                               + " WHERE rt.AD_Reference_ID=?";
            try
            {
                using var statement = DB.PrepareStatement(sql, [adReferenceId]);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    displayType = Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture);
                    adReferenceId = Convert.ToInt32(reader.GetValue(1), CultureInfo.InvariantCulture);
                }
                else
                {
                    throw new InvalidOperationException("Not found AD_Ref_Table/AD_Column - DisplayType=" + displayType + ", AD_Reference_ID=" + adReferenceId);
                }
            }
            catch (DbException e)
            {
                throw new DBException(e, sql);
            }

            //
            return GetClass(columnName, displayType, adReferenceId); // recursive call with new parameters
        }
        else
        {
            return DisplayType.GetClass(displayType, true);
        }
    }

    /// <summary>
    /// Returns the Java data type name of the class.
    /// </summary>
    /// <param name="cl">Class.</param>
    /// <param name="displayType">Display type.</param>
    /// <returns>Data type name.</returns>
    public static string GetDataTypeName(Type cl, int displayType)
    {
        // Java uses cl.getName() and keeps the part after the last '.'; map the CLR types back to their Java names.
        var dataType = cl == typeof(bool) ? "Boolean"
            : cl == typeof(int) ? "Integer"
            : cl == typeof(decimal) ? "BigDecimal"
            : cl == typeof(DateTime) ? "Timestamp"
            : cl == typeof(string) ? "String"
            : cl == typeof(byte[]) ? "[B"
            : cl == typeof(object) ? "Object"
            : cl.Name;
        if (dataType == "Boolean")
        {
            dataType = "boolean";
        }
        else if (dataType == "Integer")
        {
            dataType = "int";
        }
        else if (displayType == DisplayType.Binary || displayType == DisplayType.Image)
        {
            dataType = "byte[]";
        }

        return dataType;
    }

    /// <summary>
    /// Returns true if a setter method should be generated.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>True when the setter is generated.</returns>
    public static bool IsGenerateSetter(string columnName)
    {
        return
            columnName != "AD_Client_ID"
            //&& !"AD_Org_ID".equals(columnName)
            //&& !"IsActive".equals(columnName)
            && columnName != "Created"
            && columnName != "CreatedBy"
            && columnName != "Updated"
            && columnName != "UpdatedBy"
        ;
    }

    /// <summary>
    /// Returns true if a model getter (a method returning the referenced PO) should be generated.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>True when the model getter is generated.</returns>
    public static bool IsGenerateModelGetter(string columnName)
    {
        return
            columnName != "AD_Client_ID"
            && columnName != "AD_Org_ID"
            && columnName != "CreatedBy"
            && columnName != "UpdatedBy"
        ;
    }

    /// <summary>
    /// Returns true if a model getter (a method returning the referenced PO) should be generated for the entity.
    /// </summary>
    /// <param name="adTableId">Table id.</param>
    /// <param name="toEntityType">Target entity type.</param>
    /// <returns>True when the model getter is generated.</returns>
    public static bool IsGenerateModelGetterForEntity(int adTableId, string toEntityType)
    {
        // Java dereferences both entity types without a null check.
        string fromEntityType = DB.GetSQLValueStringEx(null, "SELECT EntityType FROM AD_Table where AD_Table_ID=?", adTableId)!;
        var fromEntity = MEntityType.Get(Env.GetCtx(), fromEntityType)!;
        var toEntity = MEntityType.Get(Env.GetCtx(), toEntityType)!;
        return
            // Same entities
            fromEntityType == toEntityType
            // Both are system entities
            || (fromEntity.IsSystemMaintained() && toEntity.IsSystemMaintained())
            // Not Sys Entity referencing a Sys Entity
            || (!fromEntity.IsSystemMaintained() && toEntity.IsSystemMaintained());
    }

    /// <summary>
    /// Get the entity type model package.
    /// </summary>
    /// <param name="entityType">Entity type.</param>
    /// <returns>Model package.</returns>
    public static string? GetModelPackage(string? entityType) => "org.adempiere.core.domains.models";

    /// <summary>
    /// Returns the field name for a column name.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>Field name.</returns>
    public static string GetFieldName(string columnName)
    {
        string fieldName;
        if (columnName.EndsWith("_ID_To", StringComparison.Ordinal))
        {
            fieldName = columnName[..^6] + "_To";
        }
        else
        {
            fieldName = columnName[..^3];
        }

        return fieldName;
    }

    /// <summary>
    /// Get the reference class name for a column.
    /// </summary>
    /// <param name="adTableId">Table id.</param>
    /// <param name="columnName">Column name.</param>
    /// <param name="displayType">Display type.</param>
    /// <param name="adReferenceId">Reference.</param>
    /// <returns>Reference class name, or <see langword="null"/> when no model getter is generated.</returns>
    public static string? GetReferenceClassName(int adTableId, string columnName, int displayType, int adReferenceId)
    {
        string? referenceClassName = null;
        //
        if (displayType == DisplayType.TableDir
            || (displayType == DisplayType.Search && adReferenceId == 0))
        {
            var refTableName = MQuery.GetZoomTableName(columnName); // teo_sarca: BF [ 1817768 ] Isolate hardcoded table direct columns
            // Java concatenates a null table name as "null"; keep the same generated text.
            referenceClassName = "I_" + (refTableName ?? "null");

            var table = MTable.Get(Env.GetCtx(), refTableName);
            if (table is not null)
            {
                var entityType = table.GetEntityType();
                var modelpackage = GetModelPackage(entityType);
                if (modelpackage is not null)
                {
                    referenceClassName = modelpackage + "." + referenceClassName;
                }
            }
            else
            {
                throw new SystemException("No table found for " + refTableName);
            }
        }
        else if (displayType == DisplayType.Table
                 || (displayType == DisplayType.Search && adReferenceId > 0))
        {
            // TODO: HARDCODED: do not generate model getter for Fact_Acct.Account_ID
            if (adTableId == 270 && columnName == "Account_ID")
            {
                return null;
            }

            // TODO: HARDCODED: do not generate model getter for GL_DistributionLine.Account_ID
            if (adTableId == 707 && columnName == "Account_ID")
            {
                return null;
            }

            //
            const string sql = "SELECT t.TableName, t.EntityType, ck.AD_Reference_ID"
                               + " FROM AD_Ref_Table rt"
                               + " INNER JOIN AD_Table t ON (t.AD_Table_ID=rt.AD_Table_ID)"
                               + " INNER JOIN AD_Column ck ON (ck.AD_Table_ID=rt.AD_Table_ID AND ck.AD_Column_ID=rt.AD_Key)"
                               + " WHERE rt.AD_Reference_ID=?";
            try
            {
                using var statement = DB.PrepareStatement(sql, [adTableId]);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    var refTableName = reader.IsDBNull(0) ? null : reader.GetString(0);
                    var entityType = reader.IsDBNull(1) ? null : reader.GetString(1);
                    var refDisplayType = Convert.ToInt32(reader.GetValue(2), CultureInfo.InvariantCulture);
                    if (refDisplayType == DisplayType.ID)
                    {
                        referenceClassName = "I_" + (refTableName ?? "null");
                        var modelpackage = GetModelPackage(entityType);
                        if (modelpackage is not null)
                        {
                            referenceClassName = modelpackage + "." + referenceClassName;
                        }
                    }
                }
            }
            catch (DbException e)
            {
                throw new DBException(e, sql);
            }
        }
        else if (displayType == DisplayType.Location)
        {
            referenceClassName = "I_C_Location";
        }
        else if (displayType == DisplayType.Locator)
        {
            referenceClassName = "I_M_Locator";
        }
        else if (displayType == DisplayType.Account)
        {
            referenceClassName = "I_C_ValidCombination";
        }
        else if (displayType == DisplayType.PAttribute)
        {
            referenceClassName = "I_M_AttributeSetInstance";
        }
        else
        {
            // TODO - Handle other types
        }

        //
        return referenceClassName;
    }


    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>String representation.</returns>
    public override string ToString() => "GenerateModel[]";

    /// <summary>
    /// Generate the interfaces for the dictionary tables.
    /// </summary>
    /// <param name="args">Directory, package, entity type, table like.</param>
    public static void Main(string[] args)
    {
        // Java: Adempiere.startupEnvironment(true) — the connection provider is configured outside the generator.
        CLogMgt.SetLevel(LogLevel.Fine);
        log.Info("Generate Interface   $Revision: 1.0 $");
        log.Info("----------------------------------");
        // first parameter
        var directory = "C:\\Adempiere\\adempiere-all\\extend\\src\\compiere\\model\\";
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

        // second parameter
        var packageName = "compiere.model";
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

        // third parameter
        var entityType = "'U','A'"; // User, Application
        if (args.Length > 2)
        {
            entityType = args[2];
        }

        if (string.IsNullOrEmpty(entityType))
        {
            Console.Error.WriteLine("No EntityType");
            return; // Java: System.exit(1)
        }

        var sql = new StringBuilder("EntityType IN (").Append(
            entityType).Append(")");
        log.Info(sql.ToString());
        log.Info("----------------------------------");

        // Table name like
        var tableLike = "'%'";	//	All tables
        //tableLike = "'AD_OrgInfo', 'AD_Role', 'C_CashLine', 'C_Currency', 'C_Invoice', 'C_Order', 'C_Payment', 'M_InventoryLine', 'M_PriceList', 'M_Product', 'U_POSTerminal'"; // only specific tables
        if (args.Length > 3)
        {
            tableLike = args[3];
        }

        log.Info("Table Like: " + tableLike);

        // complete sql
        sql.Insert(0, "SELECT AD_Table_ID " + "FROM AD_Table "
                      + "WHERE (TableName IN ('RV_WarehousePrice','RV_BPartner')" // special views
                      + " OR IsView='N') AND IsActive = 'Y' AND TableName NOT LIKE '%_Trl' AND ");
        sql.Append(" AND TableName LIKE ").Append(tableLike);
        //sql.append(" AND TableName IN (").append( tableLike ).append(")");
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
                new ModelInterfaceGenerator(Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture), directory, packageName);
                count++;
            }
        }
        catch (DbException e)
        {
            throw new DBException(e, sql.ToString());
        }

        log.Info("Generated = " + count);
    }
}
