using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Create Export Format Lines from Columns of selected table.
/// Port of <c>org.spin.process.ExportFormatCreateFromTable</c> (125 lines) plus its generated parent
/// <c>org.spin.process.ExportFormatCreateFromTableAbstract</c> (97 lines, ported in
/// <see cref="ExportFormatCreateFromTableAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>AtomicInteger</c> → <see cref="int"/>;
/// <c>LinkedHashMap&lt;Integer, MEXPFormat&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> (the insertion order is not
/// observable: the map is only used as a lookup); <c>Comparator.comparing(MEXPFormatLine::getPosition).reversed()</c> →
/// <see cref="Enumerable.OrderByDescending"/>; <c>getAndAdd/getAndIncrement</c> → the same read-then-increment sequence.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Util.isEmpty(getSuffix())</c> → <c>global::Compiere.Util.Util.IsEmpty</c> exactly as Java resolves it.</item>
/// <item><c>selectedColumn.getAD_Column_ID()</c>/<c>formatLine.getAD_Column_ID()</c> (generated key getters) → the ported
/// <see cref="PO.GetID"/> and the generated <see cref="X_EXP_FormatLine.AD_Column_ID"/> property; both are the
/// <c>AD_Column_ID</c> column value.</item>
/// <item><c>selectedColumn.getDescription()/getHelp()</c> are not exposed by the ported <see cref="MColumn"/>; the generated
/// <c>AD_Column</c> column values are read through <see cref="PO.Get_ValueAsString(string)"/> with the
/// <see cref="X_AD_Column"/> constants (the same columns Java's generated getters read).</item>
/// <item><c>formatLine.setAD_Org_ID(0)</c>/<c>setEXP_Format_ID(...)</c>/<c>formatLine.setAD_Org_ID</c> and
/// <c>exportFormat.setAD_Org_ID(0)</c>: those generated setters are not emitted (the columns are getter-only), so the public
/// <see cref="PO.Set_ValueOfColumn"/> is used — the cross-instance equivalent of the Java generated setter, never the
/// protected <c>Set_ValueNoCheck</c> of another instance.</item>
/// <item><c>formatLine.deleteEx(true)</c> → <see cref="PO.DeleteEx(bool,string)"/> with the process transaction name (Java's
/// one-argument overload uses the record's transaction, which is the same name).</item>
/// <item><c>MTable.get(...)</c> always returns an object in Java; the ported <see cref="MTable.Get"/> returns
/// <see langword="null"/> for an unknown id, so the null-forgiving operator keeps Java's assumption (the id comes from an
/// existing column).</item>
/// <item><c>selectedColumn.getColumnName()</c> is <see cref="MColumn.GetColumnName"/>; <c>getName()</c> is
/// <see cref="MColumn.GetName"/>; <c>isMandatory()</c> is <see cref="MColumn.IsMandatory"/>.</item>
/// </list>
/// <para>No omissions.</para>
/// </remarks>
public class ExportFormatCreateFromTable : ExportFormatCreateFromTableAbstract
{
    /// <summary>Counter for created.</summary>
    private int created;

    /// <summary>Sequence.</summary>
    private int sequence = 10;

    /// <summary>Formats.</summary>
    private Dictionary<int, MEXPFormat>? exportFormatMap;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (GetRecord_ID() != 0)
        {
            var formatLines = MEXPFormat.Get(GetCtx(), GetRecord_ID(), Get_TrxName()).GetFormatLines();
            //	Delete Old
            if (IsDeleteOld())
            {
                foreach (var formatLine in MEXPFormat.Get(GetCtx(), GetRecord_ID(), Get_TrxName()).GetFormatLines())
                {
                    formatLine.DeleteEx(true, Get_TrxName());
                }
            }
            else
            {
                //	Seek for last
                var lastLine = formatLines
                    .OrderByDescending(formatLine => formatLine.Position)
                    .FirstOrDefault();
                if (lastLine is not null)
                {
                    sequence = lastLine.Position + 10;
                }
            }

            foreach (var columnId in GetSelectionKeys()!)
            {
                var selectedColumn = MColumn.Get(GetCtx(), columnId);
                if (!DisplayType.IsID(selectedColumn.GetAD_Reference_ID())
                    && (IsDeleteOld()
                        || !formatLines.Any(formatLine => formatLine.AD_Column_ID == selectedColumn.GetID())))
                {
                    var formatLine = new MEXPFormatLine(GetCtx(), 0, Get_TrxName());
                    formatLine.Set_ValueOfColumn(X_EXP_FormatLine.COLUMNNAME_AD_Org_ID, 0);
                    formatLine.Set_ValueOfColumn(X_EXP_FormatLine.COLUMNNAME_EXP_Format_ID, GetRecord_ID());
                    formatLine.Position = sequence;
                    sequence += 10;
                    formatLine.Value = selectedColumn.GetColumnName();
                    formatLine.Name = selectedColumn.GetName();
                    formatLine.Description = selectedColumn.Get_ValueAsString(X_AD_Column.COLUMNNAME_Description);
                    formatLine.Help = selectedColumn.Get_ValueAsString(X_AD_Column.COLUMNNAME_Help);
                    formatLine.AD_Column_ID = selectedColumn.GetID();
                    if (string.Equals(selectedColumn.GetColumnName(), I_AD_Element.COLUMNNAME_UUID,
                            StringComparison.Ordinal))
                    {
                        formatLine.IsPartUniqueIndex = "Y";
                        formatLine.IsMandatory = "Y";
                    }
                    else
                    {
                        formatLine.IsMandatory = selectedColumn.IsMandatory() ? "Y" : "N";
                    }

                    formatLine.SaveEx();
                    //	Increment counter
                    created++;
                }
            }
        }
        else
        {
            exportFormatMap = new Dictionary<int, MEXPFormat>();
            foreach (var columnId in GetSelectionKeys()!)
            {
                var selectedColumn = MColumn.Get(GetCtx(), columnId);
                var exportFormat = exportFormatMap.GetValueOrDefault(selectedColumn.GetAD_Table_ID());
                if (exportFormat is null)
                {
                    var table = MTable.Get(GetCtx(), selectedColumn.GetAD_Table_ID())!;
                    exportFormat = new MEXPFormat(GetCtx(), 0, Get_TrxName());
                    exportFormat.Set_ValueOfColumn(X_EXP_Format.COLUMNNAME_AD_Org_ID, 0);
                    exportFormat.AD_Table_ID = table.GetTable_ID();
                    exportFormat.Value = table.GetTableName()
                                         + (global::Compiere.Util.Util.IsEmpty(GetSuffix()) ? "" : "_" + GetSuffix());
                    exportFormat.Name = table.GetTableName()
                                        + (global::Compiere.Util.Util.IsEmpty(GetSuffix()) ? "" : "_" + GetSuffix());
                    exportFormat.Version = GetVersion();
                    exportFormat.SaveEx();
                    exportFormatMap[table.GetTable_ID()] = exportFormat;
                    //	Increment counter
                    created++;
                }

                if (!DisplayType.IsID(selectedColumn.GetAD_Reference_ID()))
                {
                    var formatLine = new MEXPFormatLine(GetCtx(), 0, Get_TrxName());
                    formatLine.Set_ValueOfColumn(X_EXP_FormatLine.COLUMNNAME_AD_Org_ID, 0);
                    formatLine.Set_ValueOfColumn(X_EXP_FormatLine.COLUMNNAME_EXP_Format_ID, exportFormat.EXP_Format_ID);
                    formatLine.Position = sequence;
                    sequence += 10;
                    formatLine.Value = selectedColumn.GetColumnName();
                    formatLine.Name = selectedColumn.GetName();
                    formatLine.Description = selectedColumn.Get_ValueAsString(X_AD_Column.COLUMNNAME_Description);
                    formatLine.Help = selectedColumn.Get_ValueAsString(X_AD_Column.COLUMNNAME_Help);
                    formatLine.AD_Column_ID = selectedColumn.GetID();
                    if (string.Equals(selectedColumn.GetColumnName(), I_AD_Element.COLUMNNAME_UUID,
                            StringComparison.Ordinal))
                    {
                        formatLine.IsPartUniqueIndex = "Y";
                        formatLine.IsMandatory = "Y";
                    }
                    else
                    {
                        formatLine.IsMandatory = selectedColumn.IsMandatory() ? "Y" : "N";
                    }

                    formatLine.SaveEx();
                }
            }
        }

        return "@Created@: " + created;
    }
}
