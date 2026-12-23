using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Create a Export Format from a Window.
/// Port of <c>org.eevolution.process.ExportFormatGenerator</c> (289 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class extends the generated <c>ExportFormatGeneratorAbstract</c>, which is on disk as
/// <see cref="ExportFormatGeneratorAbstract"/> (Java package <c>org.eevolution.process</c> → C# namespace
/// <c>Adempiere.Eevolution.Process</c>), so only <c>prepare()</c> is delegated to the base and <see cref="DoIt"/> is added
/// here.</para>
/// <para>Language mappings: <c>Hashtable&lt;String, MEXPFormat&gt;</c> →
/// <see cref="System.Collections.Generic.Dictionary{TKey,TValue}"/> (Java's <c>get</c>/<c>put</c> are
/// <c>TryGetValue</c> and the indexer); <c>String</c>/<c>int</c> stay; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>log.info</c> → <see cref="CLogger.Info"/>; the checked <c>SQLException</c> has no C# counterpart and is not
/// declared.</para>
/// <para>Substitutions for members that are not on disk (the generated <c>MColumn</c>/<c>MTable</c> of this port are plain
/// <see cref="Compiere.Model.PO"/> classes without the Java model's generated helpers):</para>
/// <list type="bullet">
/// <item><c>MColumn.isIdentifier()</c>/<c>getSeqNo()</c> are not emitted; <see cref="IsIdentifier"/> and
/// <see cref="GetSeqNo"/> read the same <c>AD_Column</c> values through
/// <see cref="PO.Get_ValueAsString(string)"/>/<see cref="PO.Get_Value(string)"/> with the generated
/// <see cref="X_AD_Column"/> column names.</item>
/// <item><c>MColumn.getDescription()</c>/<c>getHelp()</c> and <c>MTable.getName()</c>/<c>getDescription()</c>/<c>getHelp()</c>
/// are not declared; the same values are read with <see cref="PO.Get_ValueAsString(string)"/> and the generated
/// <see cref="X_AD_Column"/>/<see cref="X_AD_Table"/> column names (helpers below).</item>
/// <item><c>column.getAD_Column_ID()</c>/<c>table.getAD_Table_ID()</c> are the record ids in this port:
/// <see cref="PO.GetID"/>.</item>
/// <item><c>MTab.isInsertRecord()</c> is the generated string property <see cref="X_AD_Tab.IsInsertRecord"/>, so it is
/// compared with <c>"Y"</c>; <c>MTab.getTabLevel()</c> is <see cref="X_AD_Tab.TabLevel"/> (the ported
/// <see cref="MWindow.GetTabs(bool, string?)"/> returns the generated <see cref="X_AD_Tab"/> rows).</item>
/// <item><c>X_EXP_FormatLine.TYPE_EmbeddedEXPFormat</c>/<c>TYPE_ReferencedEXPFormat</c> are not declared by the ported
/// generated class (the same gap the sibling ports <c>Adempiere.Process.ExportHelper</c>,
/// <c>Adempiere.Process.ImportHelper</c> and <c>Adempiere.Process.Export</c> document), so two private constants keep the
/// Java values <c>"M"</c> and <c>"R"</c>. The Java <c>TYPE_XMLElement</c> is only referenced by a commented-out line and by
/// the dead <c>else</c> branch of the <c>tabledir != null</c> test, so no constant is needed for it.</item>
/// <item><c>MEXPFormatLine.setEXP_Format_ID</c>/<c>setAD_Org_ID</c>, <c>MEXPFormat.setAD_Org_ID</c> and the boolean setters
/// <c>setIsMandatory(boolean)</c>/<c>setIsPartUniqueIndex(boolean)</c> are getter-only generated properties (or string
/// Y/N columns) in this port; the ids are written with <see cref="PO.Set_ValueOfColumn(string, object?)"/> on the records
/// this process creates, and the flags are assigned the strings <c>"Y"</c>/<c>"N"</c>.</item>
/// <item><c>Query.match()</c>/<c>first()</c> → <see cref="Query.Match"/> and the generic
/// <see cref="Query.First{T}"/>; <c>DB.getSQLValue</c> → <see cref="DB.GetSQLValue(string?, string, object?[])"/>.</item>
/// <item>Java's local <c>isFieldName</c> in <see cref="CreateFormat"/> is assigned but never read; it is dropped here (an
/// unused local is not allowed in this port). Java's dead <c>tableName == null</c> check after
/// <c>substring(...)</c> is kept as the equivalent empty-string check, and the dead <c>else</c> branch of the
/// <c>tabledir != null</c> test (it follows an early <c>return 0</c>) is folded. The ported
/// <see cref="MTable.Get(IDictionary{string, object}, int)"/> / <see cref="MTable.Get(IDictionary{string, object}, string?)"/>
/// return <see langword="null"/> instead of Java's not-found record, so the two lookups are null-guarded; the guarded
/// branches are unreachable for existing dictionary rows.</item>
/// <item><c>table.getTableName()</c> can be null here; the dictionary lookups that key on it are guarded so that a missing
/// name behaves like Java's empty-key miss instead of a <see cref="NullReferenceException"/>.</item>
/// </list>
/// </remarks>
public class ExportFormatGenerator : ExportFormatGeneratorAbstract
{
    /// <summary>Format line type: embedded export format (Java <c>X_EXP_FormatLine.TYPE_EmbeddedEXPFormat</c>).</summary>
    private const string TYPE_EmbeddedEXPFormat = "M";

    /// <summary>Format line type: referenced export format (Java <c>X_EXP_FormatLine.TYPE_ReferencedEXPFormat</c>).</summary>
    private const string TYPE_ReferencedEXPFormat = "R";

    /// <summary>Created export formats by format value (Java <c>Hashtable exportFormats</c>).</summary>
    private readonly Dictionary<string, MEXPFormat> exportFormats = new();

    /// <summary>Format version.</summary>
    private readonly string version = "3.8.2";

    /// <summary>Parent table name.</summary>
    private string? parentTable;

    /// <summary>Current format value.</summary>
    private string? formatValue;

    /// <summary>Current tab level.</summary>
    private int level = -1;

    /// <summary>
    /// Generate Export Format.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        var window = new MWindow(GetCtx(), GetWindowId(), Get_TrxName());
        var tabs = window.GetTabs(true, Get_TrxName());
        foreach (var tab in tabs)
        {
            MTable? table = null;
            string? format = null;
            if (IsInsertRecord() && tab.IsInsertRecord == "Y")
            {
                table = new MTable(GetCtx(), tab.AD_Table_ID, Get_TrxName());
                format = CreateFormat(table);
            }
            else if (!IsInsertRecord())
            {
                table = new MTable(GetCtx(), tab.AD_Table_ID, Get_TrxName());
                format = CreateFormat(table);
            }
            if (tab.TabLevel > level)
            {
                parentTable = table?.GetTableName();
                formatValue = format;
            }
        }
        return "ok";
    }    //	doIt

    /// <summary>
    /// Create the export format of one table.
    /// </summary>
    /// <param name="table">Table to export.</param>
    /// <returns>The format value.</returns>
    private string CreateFormat(MTable table)
    {
        log.Info("Table Name:" + table.GetTableName());
        var columns = table.GetColumns(true);
        string? unique = null;
        foreach (var column in columns)
        {
            if (IsIdentifier(column) && GetSeqNo(column) == 1)
            {
                unique = column.GetColumnName();
                if ("Name".Equals(unique, StringComparison.Ordinal))
                {
                    //	Java sets the unused local isFieldName here (dropped, see the type remarks).
                }
                log.Info("Unique Key" + unique);
                break;
            }
        }

        if (unique is null)
        {
            unique = "Name";
        }

        MEXPFormat? format = null;
        //String formatValue = table.getTableName()+"_"+unique;
        var formatValueLocal = table.GetTableName();
        log.Info("Export Format Value:" + formatValueLocal);
        if (formatValueLocal is not null && exportFormats.TryGetValue(formatValueLocal, out var cachedFormat))
        {
            return cachedFormat.Value ?? "";
        }

        var where = " value = ? ";
        var sql = new Query(GetCtx(), I_EXP_Format.Table_Name, where, Get_TrxName()).SetParameters(formatValueLocal);
        if (sql.Match())
        {
            format = sql.First<MEXPFormat>();
            if (format is not null)
            {
                exportFormats[format.Value ?? ""] = format;
                return format.Value ?? "";
            }
        }

        format = MEXPFormat.GetFormatByValueAD_Client_IDAndVersion(GetCtx(), formatValueLocal, GetAD_Client_ID(), version, Get_TrxName());
        if (format is null)
        {
            format = new MEXPFormat(GetCtx(), 0, Get_TrxName());
        }
        //	Java: format.setAD_Org_ID(0) - getter-only in the generated base, written on this record.
        format.Set_ValueOfColumn(X_EXP_Format.COLUMNNAME_AD_Org_ID, 0);
        format.Value = formatValueLocal;
        format.Name = GetName(table);
        format.AD_Table_ID = table.GetID();
        format.Description = GetDescription(table);
        format.Help = GetHelp(table);
        format.Version = version;
        format.SaveEx();
        exportFormats[format.Value ?? ""] = format;

        var position = 10;
        foreach (var column in columns)
        {
            if (IsMandatory())
            {
                if (column.IsMandatory())
                {
                    CreateFormatLine(format, table, column, position, false);
                }
            }
            else
            {
                CreateFormatLine(format, table, column, position, false);
            }
            position++;
        }
        return format.Value ?? "";
    }

    /// <summary>
    /// Create or update one format line.
    /// </summary>
    /// <param name="format">Parent format.</param>
    /// <param name="table">Source table.</param>
    /// <param name="col">Source column.</param>
    /// <param name="position">Line position.</param>
    /// <param name="force">Force the unique-index flag.</param>
    /// <returns>The format line id.</returns>
    private int CreateFormatLine(MEXPFormat format, MTable table, MColumn col, int position, bool force)
    {
        MEXPFormatLine? formatLine = null;
        var formatlinevalue = col.GetColumnName();
        formatLine = MEXPFormatLine.GetFormatLineByValue(GetCtx(), formatlinevalue, format.EXP_Format_ID, Get_TrxName());
        if (formatLine is null)
        {
            formatLine = new MEXPFormatLine(GetCtx(), 0, Get_TrxName());
        }

        //	Java: formatLine.setAD_Org_ID(0) - getter-only in the generated base, written on this record.
        formatLine.Set_ValueOfColumn(X_EXP_FormatLine.COLUMNNAME_AD_Org_ID, 0);
        //	Java: formatLine.setEXP_Format_ID(...) - getter-only in the generated base.
        formatLine.Set_ValueOfColumn(X_EXP_FormatLine.COLUMNNAME_EXP_Format_ID, format.EXP_Format_ID);
        formatLine.Value = formatlinevalue;
        formatLine.Name = col.GetName();
        formatLine.Description = GetDescription(col);
        formatLine.Help = GetHelp(col);
        formatLine.Position = position;
        formatLine.IsMandatory = col.IsMandatory() ? "Y" : "N";
        if (force || (IsIdentifier(col) && !col.IsKey()))
        {
            formatLine.IsPartUniqueIndex = "Y";
            formatLine.IsActive = "Y";
        }
        else
        {
            formatLine.IsActive = "N";
        }

        MTable? tabledir = null;

        if ((col.GetColumnName() ?? "").Equals((parentTable ?? "") + "_ID", StringComparison.Ordinal)
                && DisplayType.IsID(col.GetAD_Reference_ID()))
        {
            MEXPFormat? referenceFormat = null;
            referenceFormat = MEXPFormat.GetFormatByValueAD_Client_IDAndVersion(GetCtx(), parentTable + "_Key", GetAD_Client_ID(), version, Get_TrxName());

            if (referenceFormat is null)
            {
                referenceFormat = new MEXPFormat(GetCtx(), 0, Get_TrxName());
            }

            //	Java: referenceFormat.setAD_Org_ID(0) - getter-only in the generated base.
            referenceFormat.Set_ValueOfColumn(X_EXP_Format.COLUMNNAME_AD_Org_ID, 0);
            referenceFormat.Value = parentTable + "_Key";
            referenceFormat.Name = parentTable + "_Key";
            referenceFormat.AD_Table_ID = MTable.GetTableID(parentTable);
            referenceFormat.Description = GetDescription(table);
            referenceFormat.Help = GetHelp(table);
            referenceFormat.SaveEx();

            var adColumnId = DB.GetSQLValue(Get_TrxName(), "SELECT AD_Column_ID FROM AD_Column WHERE AD_Table_ID=(SELECT AD_Table_ID FROM AD_Table WHERE TableName=?) AND UPPER(ColumnName)='DOCUMENTNO'", parentTable);
            if (adColumnId > 0)
            {
                //used if the export format is a document like invoice, etc.
                CreateFormatLine(referenceFormat, table, new MColumn(GetCtx(), adColumnId, Get_TrxName()), 10, true);
                adColumnId = 0;
                adColumnId = DB.GetSQLValue(Get_TrxName(), "SELECT AD_Column_ID FROM AD_Column WHERE AD_Table_ID=(SELECT AD_Table_ID FROM AD_Table WHERE TableName=?) AND UPPER(ColumnName)='C_DOCTYPE_ID'", parentTable);
                if (adColumnId > 0)
                {
                    CreateFormatLine(referenceFormat, table, new MColumn(GetCtx(), adColumnId, Get_TrxName()), 20, true);
                }
                formatLine.Value = parentTable + "_Key";
                formatLine.Name = "Key DocumentNo_C_DocType";
                formatLine.AD_Column_ID = col.GetID();
                formatLine.Type = TYPE_ReferencedEXPFormat;
                formatLine.EXP_EmbeddedFormat_ID = referenceFormat.EXP_Format_ID;
                formatLine.SaveEx();

                if (parentTable is not null)
                {
                    if (col.IsParent() && (col.GetColumnName() ?? "").Contains(parentTable, StringComparison.Ordinal))
                    {
                        var reference = exportFormats[formatValue ?? ""].EXP_Format_ID;
                        var embededformatLine = new MEXPFormatLine(GetCtx(), 0, Get_TrxName());
                        //	Java: embededformatLine.setAD_Org_ID(0) - getter-only in the generated base.
                        embededformatLine.Set_ValueOfColumn(X_EXP_FormatLine.COLUMNNAME_AD_Org_ID, 0);
                        embededformatLine.Value = (format.Value ?? "") + "_Embedded";
                        embededformatLine.Name = "Embedded " + format.Name;
                        embededformatLine.EXP_EmbeddedFormat_ID = formatLine.EXP_Format_ID;
                        //	Java: embededformatLine.setEXP_Format_ID(reference) - getter-only in the generated base.
                        embededformatLine.Set_ValueOfColumn(X_EXP_FormatLine.COLUMNNAME_EXP_Format_ID, reference);
                        embededformatLine.Type = TYPE_EmbeddedEXPFormat;
                        embededformatLine.AD_Column_ID = col.GetID();
                        embededformatLine.SaveEx();
                    }
                }
                log.Info("Export Format Line:" + formatLine.Name);
                return formatLine.EXP_FormatLine_ID;
            }
            else
            {
                adColumnId = DB.GetSQLValue(Get_TrxName(), "SELECT AD_Column_ID FROM AD_Column WHERE AD_Table_ID=(SELECT AD_Table_ID FROM AD_Table WHERE TableName=?) AND UPPER(ColumnName)='NAME'", parentTable);
                if (adColumnId > 0)
                {
                    CreateFormatLine(referenceFormat, table, new MColumn(GetCtx(), adColumnId, Get_TrxName()), 10, true);
                }
                else
                {
                    adColumnId = DB.GetSQLValue(Get_TrxName(), "SELECT AD_Column_ID FROM AD_Column WHERE AD_Table_ID=(SELECT AD_Table_ID FROM AD_Table WHERE TableName=?) AND UPPER(ColumnName)='VALUE'", parentTable);
                    if (adColumnId > 0)
                    {
                        CreateFormatLine(referenceFormat, table, new MColumn(GetCtx(), adColumnId, Get_TrxName()), 10, true);
                    }
                    else
                    {
                        throw new AdempiereException("Table without name or value column");
                    }
                }
                formatLine.Value = parentTable + "_Key";
                formatLine.Name = "Key " + col.GetColumnName();
                formatLine.AD_Column_ID = col.GetID();
                formatLine.Type = TYPE_ReferencedEXPFormat;
                formatLine.EXP_EmbeddedFormat_ID = referenceFormat.EXP_Format_ID;
                formatLine.SaveEx();
                return formatLine.EXP_FormatLine_ID;
            }
        }

        if (DisplayType.IsID(col.GetAD_Reference_ID()) && col.GetAD_Reference_Value_ID() > 0)
        {
            var adTableId = DB.GetSQLValue(Get_TrxName(), "SELECT rt.AD_Table_ID FROM AD_Reference r INNER JOIN AD_Ref_Table rt ON (r.AD_Reference_ID=rt.AD_Reference_ID)  WHERE r.AD_Reference_ID=?", col.GetAD_Reference_Value_ID());
            if (adTableId > 0)
            {
                tabledir = MTable.Get(GetCtx(), adTableId);
                if (tabledir is not null)
                {
                    formatLine.Value = (col.GetColumnName() ?? "") + "_Reference";
                    formatLine.Name = "Referenced " + tabledir.GetTableName();
                    formatLine.AD_Column_ID = col.GetID();
                    var formatValueOfTable = CreateFormat(tabledir);
                    var embedded = exportFormats[formatValueOfTable].EXP_Format_ID;
                    formatLine.Type = TYPE_ReferencedEXPFormat;
                    formatLine.EXP_EmbeddedFormat_ID = embedded;
                    formatLine.SaveEx();
                    return formatLine.EXP_FormatLine_ID;
                }
            }
        }
        if (DisplayType.IsID(col.GetAD_Reference_ID())
            && !col.IsKey()
            && DisplayType.ID != col.GetAD_Reference_ID()
            && DisplayType.Image != col.GetAD_Reference_ID())
        {
            var columnName = col.GetColumnName() ?? "";
            var tableName = columnName.Substring(0, columnName.LastIndexOf("_ID", StringComparison.Ordinal));
            log.Info("Table Name:" + tableName);

            if (tableName.Length == 0)
            {
                log.Info("Table Name: null");
                return 0;
            }

            tabledir = MTable.Get(GetCtx(), tableName);
            if (tabledir is null)
            {
                return 0;
            }
            //	throw new Exception ("Ilegal Table Name");

            formatLine.Value = tabledir.GetTableName() + "_Reference";
            formatLine.Name = "Referenced " + tabledir.GetTableName();

            //formatLine.setType(MEXPFormatLine.TYPE_XMLElement);
            var formatValueOfTable = CreateFormat(tabledir);
            var embedded = exportFormats[formatValueOfTable].EXP_Format_ID;
            formatLine.Type = TYPE_ReferencedEXPFormat;
            formatLine.EXP_EmbeddedFormat_ID = embedded;
        }
        formatLine.AD_Column_ID = col.GetID();
        formatLine.SaveEx();
        log.Info("Export Format Line:" + formatLine.Name);
        return formatLine.EXP_FormatLine_ID;
    }

    /// <summary>Java <c>column.isIdentifier()</c> (not emitted by the ported <see cref="MColumn"/>).</summary>
    /// <param name="column">Column.</param>
    /// <returns>Whether the column is an identifier.</returns>
    private static bool IsIdentifier(MColumn column)
        => column.Get_ValueAsString(X_AD_Column.COLUMNNAME_IsIdentifier) == "Y";

    /// <summary>Java <c>column.getSeqNo()</c> (not emitted by the ported <see cref="MColumn"/>).</summary>
    /// <param name="column">Column.</param>
    /// <returns>The sequence number.</returns>
    private static int GetSeqNo(MColumn column)
        => Convert.ToInt32(column.Get_Value(X_AD_Column.COLUMNNAME_SeqNo), System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Java <c>column.getDescription()</c> (not emitted by the ported <see cref="MColumn"/>).</summary>
    /// <param name="column">Column.</param>
    /// <returns>The description.</returns>
    private static string? GetDescription(MColumn column)
        => column.Get_ValueAsString(X_AD_Column.COLUMNNAME_Description);

    /// <summary>Java <c>column.getHelp()</c> (not emitted by the ported <see cref="MColumn"/>).</summary>
    /// <param name="column">Column.</param>
    /// <returns>The help text.</returns>
    private static string? GetHelp(MColumn column)
        => column.Get_ValueAsString(X_AD_Column.COLUMNNAME_Help);

    /// <summary>Java <c>table.getName()</c> (not emitted by the ported <see cref="MTable"/>).</summary>
    /// <param name="table">Table.</param>
    /// <returns>The name.</returns>
    private static string? GetName(MTable table)
        => table.Get_ValueAsString(X_AD_Table.COLUMNNAME_Name);

    /// <summary>Java <c>table.getDescription()</c> (not emitted by the ported <see cref="MTable"/>).</summary>
    /// <param name="table">Table.</param>
    /// <returns>The description.</returns>
    private static string? GetDescription(MTable table)
        => table.Get_ValueAsString(X_AD_Table.COLUMNNAME_Description);

    /// <summary>Java <c>table.getHelp()</c> (not emitted by the ported <see cref="MTable"/>).</summary>
    /// <param name="table">Table.</param>
    /// <returns>The help text.</returns>
    private static string? GetHelp(MTable table)
        => table.Get_ValueAsString(X_AD_Table.COLUMNNAME_Help);
}    //	Generate Export Format
