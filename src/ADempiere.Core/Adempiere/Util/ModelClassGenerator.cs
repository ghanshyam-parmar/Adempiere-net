using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Util;

/// <summary>
/// Generates the <c>X_&lt;TableName&gt;</c> model class source text from the AD dictionary.
/// Port of <c>org.adempiere.util.ModelClassGenerator</c>.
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
/// <c>RuntimeException</c> → <see cref="SystemException"/>.</item>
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
/// Omitted: the private <c>createHeaderDocument</c> method. Its only call site is commented out in the Java source
/// (dead code) and it needs <c>org.adempiere.util.DocumentTemplate</c>, which is not ported.
/// </para>
/// </remarks>
public class ModelClassGenerator
{
    /// <summary>New-line literal used by the generated source (Java <c>ModelClassGenerator.NL</c>).</summary>
    public const string NL = "\n";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ModelClassGenerator));

    /// <summary>Product version written into the generated header (Java <c>Adempiere.MAIN_VERSION</c>).</summary>
    private const string MainVersion = "Release 3.9.4";

    /// <summary>Package name of the generated class.</summary>
    private readonly string packageName;

    /// <summary>Import classes, kept ordered like the Java <c>TreeSet</c>.</summary>
    private readonly SortedSet<string> s_importClasses = new(StringComparer.Ordinal);

    /// <summary>
    /// Generate the PO class for one table.
    /// </summary>
    /// <param name="adTableId">Table id.</param>
    /// <param name="directory">Directory the generated file is written to.</param>
    /// <param name="packageName">Package name of the generated class.</param>
    public ModelClassGenerator(int adTableId, string directory, string packageName)
    {
        this.packageName = packageName;
        //	Yamel Senih, FR[ 94 ] 2015-11-16
        //	Add Support to document class
        var table = MTable.Get(Env.GetCtx(), adTableId);
        //	Valid Null Class
        if (table is null)
        {
            throw new SystemException("TableName not found for ID=" + adTableId);
        }

        //	create column access methods
        var mandatory = new StringBuilder();
        var sb = CreateColumns(adTableId, mandatory);
        // Header
        var className = CreateHeader(table, sb, mandatory, packageName);
        // Save
        if (!directory.EndsWith(Path.DirectorySeparatorChar))
        {
            directory += Path.DirectorySeparatorChar;
        }

        //	Write to file "X_" class
        WriteToFile(sb, directory + className + ".java");
        //	Create Document Class
        //	Java: the block that creates the "M" document class is commented out, so no document class is written.
        //	(The helper itself needs DocumentTemplate, which is not ported.)
    }

    /// <summary>
    /// Add the header info to the buffer.
    /// </summary>
    /// <param name="pTable">Table.</param>
    /// <param name="sb">Buffer.</param>
    /// <param name="mandatory">Init call for mandatory columns.</param>
    /// <param name="packageName">Package name.</param>
    /// <returns>Class name.</returns>
    private string CreateHeader(MTable pTable, StringBuilder sb, StringBuilder mandatory, string packageName)
    {
        var tableName = pTable.GetTableName();
        var accessLevel = int.Parse(pTable.GetAccessLevel()!, CultureInfo.InvariantCulture);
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
        var keyColumn = tableName + "_ID";
        var className = "X_" + tableName;
        //
        var start = new StringBuilder()
            .Append(ModelInterfaceGenerator.COPY)
            .Append("/** Generated Model - DO NOT CHANGE */").Append(NL)
            .Append("package " + packageName + ";").Append(NL)
            .Append(NL)
        ;

        AddImportClass("java.util.Properties");
        AddImportClass("java.sql.ResultSet");
        AddImportClass("org.compiere.model.PO");
        AddImportClass("org.compiere.model.I_Persistent");
        AddImportClass("org.compiere.model.POInfo");
        AddImportClass("org.compiere.model.MTable");

        if (packageName != "org.adempiere.core.domains.models")
        {
            AddImportClass("org.adempiere.core.domains.models.*");
        }

        CreateImports(start);
        //	Class
        start.Append("/** Generated Model for ").Append(tableName).Append(NL)
             .Append(" *  @author Adempiere (generated) ").Append(NL)
             .Append(" *  @version ").Append(MainVersion).Append(" - $Id$ */").Append(NL)
             .Append("public class ").Append(className)
                 .Append(" extends PO")
                 .Append(" implements I_").Append(tableName)
                 .Append(", I_Persistent ")
                 .Append(NL)
             .Append("{").Append(NL)

             // serialVersionUID
             .Append(NL)
             .Append("\t/**").Append(NL)
             .Append("\t *").Append(NL)
             .Append("\t */").Append(NL)
             .Append("\tprivate static final long serialVersionUID = ")
             .Append(DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture))
             .Append("L;").Append(NL)

            //	Standard Constructor
             .Append(NL)
             .Append("    /** Standard Constructor */").Append(NL)
             .Append("    public ").Append(className).Append(" (Properties ctx, int ").Append(keyColumn).Append(", String trxName)").Append(NL)
             .Append("    {").Append(NL)
             .Append("      super (ctx, ").Append(keyColumn).Append(", trxName);").Append(NL)
             .Append("      /** if (").Append(keyColumn).Append(" == 0)").Append(NL)
             .Append("        {").Append(NL)
             .Append(mandatory)
             .Append("        } */").Append(NL)
             .Append("    }").Append(NL)
            //	Constructor End

            //	Load Constructor
             .Append(NL)
             .Append("    /** Load Constructor */").Append(NL)
             .Append("    public ").Append(className).Append(" (Properties ctx, ResultSet rs, String trxName)").Append(NL)
             .Append("    {").Append(NL)
             .Append("      super (ctx, rs, trxName);").Append(NL)
             .Append("    }").Append(NL)
            //	Load Constructor End

             .Append(NL)
             .Append("    /** AccessLevel").Append(NL)
             .Append("      * @return ").Append(accessLevelInfo).Append(NL)
             .Append("      */").Append(NL)
             .Append("    protected int get_AccessLevel()").Append(NL)
             .Append("    {").Append(NL)
             .Append("      return accessLevel.intValue();").Append(NL)
             .Append("    }").Append(NL)

             // initPO
             .Append(NL)
             .Append("    /** Load Meta Data */").Append(NL)
             .Append("    protected POInfo initPO (Properties ctx)").Append(NL)
             .Append("    {").Append(NL)
             .Append("      POInfo poi = POInfo.getPOInfo (ctx, Table_ID, get_TrxName());").Append(NL)
             .Append("      return poi;").Append(NL)
             .Append("    }").Append(NL)
            // initPO

            // toString()
             .Append(NL)
             .Append("    public String toString()").Append(NL)
             .Append("    {").Append(NL)
             .Append("      StringBuffer sb = new StringBuffer (\"").Append(className).Append("[\")").Append(NL)
             .Append("        .append(get_ID()).append(\"]\");").Append(NL)
             .Append("      return sb.toString();").Append(NL)
             .Append("    }").Append(NL)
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
        const string sql = "SELECT c.ColumnName, c.IsUpdateable, c.IsMandatory,"        //	1..3
                           + " c.AD_Reference_ID, c.AD_Reference_Value_ID, DefaultValue, SeqNo, "    //	4..7
                           + " c.FieldLength, c.ValueMin, c.ValueMax, c.VFormat, c.Callout, "    //	8..12
                           + " c.Name, c.Description, c.ColumnSQL, c.IsEncrypted, c.IsKey, c.IsIdentifier "  // 13..18
                           + "FROM AD_Column c "
                           + "WHERE c.AD_Table_ID=?"
                           + " AND c.ColumnName NOT IN ('AD_Client_ID', 'AD_Org_ID', 'IsActive', 'Created', 'CreatedBy', 'Updated', 'UpdatedBy')"
                           + " AND c.IsActive='Y'"
                           + " ORDER BY c.ColumnName";
        var isKeyNamePairCreated = false; // true if the method "getKeyNamePair" is already generated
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
                var isKey = "Y" == (reader.IsDBNull(16) ? null : reader.GetString(16));
                var isIdentifier = "Y" == (reader.IsDBNull(17) ? null : reader.GetString(17));
                //
                sb.Append(
                    CreateColumnMethods(mandatory,
                            columnName!, isUpdateable, isMandatory,
                            displayType, adReferenceValueId, fieldLength,
                            defaultValue, valueMin, valueMax, vFormat,
                            callout, name, description, virtualColumn, isEncrypted, isKey,
                            adTableId)
                );
                //
                if (seqNo == 1 && isIdentifier)
                {
                    if (!isKeyNamePairCreated)
                    {
                        sb.Append(CreateKeyNamePair(columnName!, displayType));
                        isKeyNamePairCreated = true;
                    }
                    else
                    {
                        throw new SystemException("More than one primary identifier found "
                                + " (AD_Table_ID=" + adTableId + ", ColumnName=" + columnName + ")");
                    }
                }
            }
        }
        catch (DbException e)
        {
            throw new DBException(e, sql);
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
    /// <param name="isKey">Key column.</param>
    /// <param name="adTableId">Table id.</param>
    /// <returns>The set/get method.</returns>
    private string CreateColumnMethods(StringBuilder mandatory,
        string columnName, bool isUpdateable, bool isMandatory,
        int displayType, int adReferenceId, int fieldLength,
        string? defaultValue, string? valueMin, string? valueMax, string? vFormat,
        string? callout, string? name, string? description,
        bool virtualColumn, bool isEncrypted, bool isKey,
        int adTableId)
    {
        var clazz = ModelInterfaceGenerator.GetClass(columnName, displayType, adReferenceId);
        var dataType = ModelInterfaceGenerator.GetDataTypeName(clazz, displayType);
        defaultValue ??= "";
        if (DisplayType.IsLOB(displayType))		//	No length check for LOBs
        {
            fieldLength = 0;
        }

        //	Set	********
        var setValue = "\t\tset_Value";
        if (isEncrypted)
        {
            setValue = "\t\tset_ValueE";
        }

        // Handle isUpdateable
        if (!isUpdateable)
        {
            setValue = "\t\tset_ValueNoCheck";
            if (isEncrypted)
            {
                setValue = "\t\tset_ValueNoCheckE";
            }
        }

        var sb = new StringBuilder();

        // TODO - New functionality
        // 1) Must understand which class to reference
        if (DisplayType.IsID(displayType) && !isKey)
        {
            var fieldName = ModelInterfaceGenerator.GetFieldName(columnName);
            var referenceClassName = ModelInterfaceGenerator.GetReferenceClassName(adTableId, columnName, displayType, adReferenceId);
            //
            if (fieldName is not null && referenceClassName is not null)
            {
                sb.Append(NL)
                    .Append("\tpublic " + referenceClassName + " get").Append(fieldName).Append("() throws RuntimeException").Append(NL)
                    .Append("    {").Append(NL)
                    .Append("\t\treturn (" + referenceClassName + ")MTable.get(getCtx(), " + referenceClassName + ".Table_Name)").Append(NL)
                    .Append("\t\t\t.getPO(get" + columnName + "(), get_TrxName());")
                    .Append("\t}").Append(NL)
                ;
                // Add imports:
                AddImportClass(clazz);
            }
        }

        // Create Java Comment
        GenerateJavaSetComment(columnName, name, description, sb);

        //	public void setColumn (xxx variable)
        sb.Append("\tpublic void set").Append(columnName).Append(" (").Append(dataType).Append(" ").Append(columnName).Append(")").Append(NL)
            .Append("\t{").Append(NL)
        ;
        //	List Validation
        if (adReferenceId != 0 && clazz == typeof(string))
        {
            var staticVar = AddListValidation(sb, adReferenceId, columnName);
            sb.Insert(0, staticVar);
        }

        //	setValue ("ColumnName", xx);
        if (virtualColumn)
        {
            sb.Append("\t\tthrow new IllegalArgumentException (\"").Append(columnName).Append(" is virtual column\");");
        }
        //	Integer
        else if (clazz == typeof(int))
        {
            if (columnName.EndsWith("_ID", StringComparison.Ordinal))
            {
                var firstOK = 1;
                //	check special column
                if (columnName is "AD_Client_ID" or "AD_Org_ID"
                    or "Record_ID" or "C_DocType_ID"
                    or "Node_ID" or "AD_Role_ID"
                    or "M_AttributeSet_ID" or "M_AttributeSetInstance_ID"
                    or "M_Warehouse_ID")
                {
                    firstOK = 0;
                }

                //	set _ID to null if < 0 for special column or < 1 for others
                sb.Append("\t\tif (").Append(columnName).Append(" < ").Append(firstOK).Append(") ").Append(NL)
                    .Append("\t").Append(setValue).Append(" (").Append("COLUMNNAME_").Append(columnName).Append(", null);").Append(NL)
                    .Append("\t\telse ").Append(NL).Append("\t");
            }

            sb.Append(setValue).Append(" (").Append("COLUMNNAME_").Append(columnName).Append(", Integer.valueOf(").Append(columnName).Append("));").Append(NL);
        }
        //		Boolean
        else if (clazz == typeof(bool))
        {
            sb.Append(setValue).Append(" (").Append("COLUMNNAME_").Append(columnName).Append(", Boolean.valueOf(").Append(columnName).Append("));").Append(NL);
        }
        else
        {
            sb.Append(setValue).Append(" (").Append("COLUMNNAME_").Append(columnName).Append(", ")
                .Append(columnName).Append(");").Append(NL);
        }

        sb.Append("\t}").Append(NL);

        //	Mandatory call in constructor
        if (isMandatory)
        {
            mandatory.Append("\t\t\tset").Append(columnName).Append(" (");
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
                mandatory.Append("new Timestamp( System.currentTimeMillis() )");
            }
            else
            {
                mandatory.Append("null");
            }

            mandatory.Append(");").Append(NL);
            if (defaultValue.Length > 0)
            {
                mandatory.Append("// ").Append(defaultValue).Append(NL);
            }
        }


        //	****** Get Comment ******
        GenerateJavaGetComment(name, description, sb);

        //	Get	********
        var getValue = "get_Value";
        if (isEncrypted)
        {
            getValue = "get_ValueE";
        }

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

        sb.Append(" () ").Append(NL)
            .Append("\t{").Append(NL)
            .Append("\t\t");
        if (clazz == typeof(int))
        {
            sb.Append("Integer ii = (Integer)").Append(getValue).Append("(").Append("COLUMNNAME_").Append(columnName).Append(");").Append(NL)
                .Append("\t\tif (ii == null)").Append(NL)
                .Append("\t\t\t return 0;").Append(NL)
                .Append("\t\treturn ii.intValue();").Append(NL);
        }
        else if (clazz == typeof(decimal))
        {
            sb.Append("BigDecimal bd = (BigDecimal)").Append(getValue).Append("(").Append("COLUMNNAME_").Append(columnName).Append(");").Append(NL)
                .Append("\t\tif (bd == null)").Append(NL)
                .Append("\t\t\t return Env.ZERO;").Append(NL)
                .Append("\t\treturn bd;").Append(NL);
            AddImportClass("java.math.BigDecimal");
            AddImportClass("org.compiere.util.Env");
        }
        else if (clazz == typeof(bool))
        {
            sb.Append("Object oo = ").Append(getValue).Append("(").Append("COLUMNNAME_").Append(columnName).Append(");").Append(NL)
                .Append("\t\tif (oo != null) ").Append(NL)
                .Append("\t\t{").Append(NL)
                .Append("\t\t\t if (oo instanceof Boolean) ").Append(NL)
                .Append("\t\t\t\t return ((Boolean)oo).booleanValue(); ").Append(NL)
                .Append("\t\t\treturn \"Y\".equals(oo);").Append(NL)
                .Append("\t\t}").Append(NL)
                .Append("\t\treturn false;").Append(NL);
        }
        else if (dataType == "Object")
        {
            sb.Append("\t\treturn ").Append(getValue)
                .Append("(").Append("COLUMNNAME_").Append(columnName).Append(");").Append(NL);
        }
        else
        {
            sb.Append("return (").Append(dataType).Append(")").Append(getValue)
                .Append("(").Append("COLUMNNAME_").Append(columnName).Append(");").Append(NL);
            AddImportClass(clazz);
        }

        sb.Append("\t}").Append(NL);
        //
        return sb.ToString();
    }	//	createColumnMethods


    //	****** Set Comment ******
    /// <summary>Adds the generated "Set" comment.</summary>
    /// <param name="columnName">Column name.</param>
    /// <param name="propertyName">Property name.</param>
    /// <param name="description">Description.</param>
    /// <param name="result">Buffer.</param>
    public void GenerateJavaSetComment(string columnName, string? propertyName, string? description, StringBuilder result)
    {
        result.Append(NL)
            .Append("\t/** Set ").Append(propertyName).Append(".").Append(NL)
            .Append("\t\t@param ").Append(columnName).Append(" ")
        ;
        if (description is { Length: > 0 })
        {
            result.Append(NL)
                .Append("\t\t").Append(description).Append(NL);
        }
        else
        {
            result.Append(propertyName);
        }

        result.Append("\t  */").Append(NL);
    }

    //	****** Get Comment ******
    /// <summary>Adds the generated "Get" comment.</summary>
    /// <param name="propertyName">Property name.</param>
    /// <param name="description">Description.</param>
    /// <param name="result">Buffer.</param>
    public void GenerateJavaGetComment(string? propertyName, string? description, StringBuilder result)
    {
        result.Append(NL)
            .Append("\t/** Get ").Append(propertyName);
        if (description is { Length: > 0 })
        {
            result.Append(".").Append(NL)
                .Append("\t\t@return ").Append(description).Append(NL);
        }
        else
        {
            result.Append(".\n\t\t@return ").Append(propertyName);
        }

        result.Append("\t  */").Append(NL);
    }


    /// <summary>
    /// Add the list validation, i.e. the <c>COLUMNNAME_AD_Reference_ID</c> constant and the reference list constants.
    /// </summary>
    /// <param name="sb">Buffer.</param>
    /// <param name="adReferenceId">Reference.</param>
    /// <param name="columnName">Column.</param>
    /// <returns>The static parameters.</returns>
    private string AddListValidation(StringBuilder sb, int adReferenceId, string columnName)
    {
        var retValue = new StringBuilder();
        retValue.Append("\n\t/** ").Append(columnName).Append(" AD_Reference_ID=").Append(adReferenceId).Append(" */")
            .Append("\n\tpublic static final int ").Append(columnName.ToUpperInvariant())
            .Append("_AD_Reference_ID=").Append(adReferenceId).Append(";");
        //
        var found = false;
        var values = new StringBuilder("Reference_ID=")
            .Append(adReferenceId);
        var statement = new StringBuilder();
        //
        const string sql = "SELECT Value, Name FROM AD_Ref_List WHERE AD_Reference_ID=? ORDER BY AD_Ref_List_ID";
        try
        {
            using var statementHandle = DB.PrepareStatement(sql, [adReferenceId]);
            using var reader = statementHandle.ExecuteReader();
            while (reader.Read())
            {
                var value = reader.IsDBNull(0) ? null : reader.GetString(0);
                values.Append(" - ").Append(value);
                if (statement.Length == 0)
                {
                    statement.Append("\n\t\tif (").Append(columnName)
                        .Append(".equals(\"").Append(value).Append("\")");
                }
                else
                {
                    statement.Append(" || ").Append(columnName)
                        .Append(".equals(\"").Append(value).Append("\")");
                }

                //
                if (!found)
                {
                    found = true;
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

                retValue.Append("\n\t/** ").Append(name).Append(" = ").Append(value).Append(" */");
                retValue.Append("\n\tpublic static final String ").Append(columnName.ToUpperInvariant())
                    .Append("_").Append(nameClean)
                    .Append(" = \"").Append(value).Append("\";");
            }
        }
        catch (DbException e)
        {
            throw new DBException(e, sql);
        }

        statement.Append(")"
            + "; "
            + "else "
            + "throw new IllegalArgumentException (\"").Append(columnName)
            .Append(" Invalid value - \" + ").Append(columnName)
            .Append(" + \" - ").Append(values).Append("\");");
        // [1762461] - Remove hardcoded list items checking in generated models
        // Java keeps building `statement` but never appends it (the `sb.append (statement)` call is commented out).
        sb.Append("\n");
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

        var sb = new StringBuilder(NL)
            .Append("    /** Get Record ID/ColumnName").Append(NL)
            .Append("        @return ID/ColumnName pair").Append(NL)
            .Append("      */").Append(NL)
            .Append("    public KeyNamePair getKeyNamePair() ").Append(NL)
            .Append("    {").Append(NL)
            .Append("        return new KeyNamePair(get_ID(), ").Append(method).Append(");").Append(NL)
            .Append("    }").Append(NL)
        ;
        AddImportClass("org.compiere.util.KeyNamePair");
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
                        // Java looks ahead for "//" here, but both the tab and the new-line writes are commented out.
                    }
                    //	before & after
                    else if (c == '{')
                    {
                        // Java writes the new lines before/after the brace only in comments here.
                        fw.Write(c);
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
            sb.Append("import ").Append(name).Append(";").Append(NL);
        }

        sb.Append(NL);
    }

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>String representation.</returns>
    public override string ToString() => "GenerateModel[]";


    /// <summary>
    /// Generate the PO model classes for the dictionary tables.
    /// </summary>
    /// <param name="args">Directory, package, entity type, table like.</param>
    public static void Main(string[] args)
    {
        // Java: Adempiere.startupEnvironment(true) — the connection provider is configured outside the generator.
        CLogMgt.SetLevel(LogLevel.Fine);
        log.Info("Generate Model   $Revision: 1.42 $");
        log.Info("----------------------------------");
        //	first parameter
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

        //	second parameter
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

        //	third parameter
        var entityType = "'U','A'";	//	User, Application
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

        var tableLike = "'%'";	//	All tables
        //tableLike = "'AD_OrgInfo', 'AD_Role', 'C_CashLine', 'C_Currency', 'C_Invoice', 'C_Order', 'C_Payment', 'M_InventoryLine', 'M_PriceList', 'M_Product', 'U_POSTerminal'";
        if (args.Length > 3)
        {
            tableLike = args[3];
        }

        log.Info("Table Like: " + tableLike);

        //	complete sql
        sql.Insert(0, "SELECT AD_Table_ID "
                      + "FROM AD_Table "
                      + "WHERE (TableName IN ('RV_WarehousePrice','RV_BPartner')"	//	special views
                      + " OR IsView='N')"
                      + " AND IsActive = 'Y' AND TableName NOT LIKE '%_Trl' AND ");
        sql.Append(" AND TableName LIKE ").Append(tableLike);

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
                new ModelClassGenerator(Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture), directory, packageName);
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
