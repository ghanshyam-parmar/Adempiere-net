using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy columns from one table to other.
/// Port of <c>org.compiere.process.CopyColumnsFromTable</c> (174 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>;
/// <c>log.info/log.log(Level.SEVERE, ...)</c> → <see cref="CLogger.Info(string)"/> /
/// <see cref="CLogger.Log(LogLevel, string)"/>; <c>AdempiereSystemError</c> → <see cref="AdempiereException"/> with the
/// same message (the exception type itself is not ported); <c>String targetColumnName = new String(...)</c> → the
/// equivalent <see cref="string"/> expression.</para>
/// <para><c>MTable.getColumns(boolean)</c> → <see cref="MTable.GetColumns(bool)"/>; <c>MColumn.getName/getDescription/
/// getHelp/... </c> are the generated <c>X_AD_Column</c> accessors in Java, while the ported <see cref="MColumn"/> derives
/// from <see cref="PO"/> and does not expose them; the same column values are read through the public PO value layer with
/// <see cref="PO.Get_ValueAsInt(int)"/> (with <see cref="PO.GetColumnIndex(string?)"/>) and
/// <see cref="PO.Get_Value(string?)"/> and written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (Java's
/// generated <c>setXxx</c>). Boolean Java setters (<c>setIsKey(boolean)</c> ...) write the port's <c>"Y"</c>/<c>"N"</c>
/// flag values; <c>setIsEncrypted(String)</c>/<c>setIsSyncDatabase(String)</c> keep taking the column's string value.</para>
/// <para><c>new MColumn(targetTable)</c> is folded into <see cref="DoIt"/>: Java's constructor is
/// <c>this(parent.getCtx(), 0, parent.get_TrxName())</c> plus <c>setClientOrg(parent)</c>, <c>setAD_Table_ID</c> and
/// <c>setEntityType(parent.getEntityType())</c>, which is exactly what is executed here (with the process transaction).</para>
/// <para><c>MColumn.save(trxName)</c> → <see cref="PO.Save(string?)"/>; its boolean result is ignored, as in Java.
/// <c>M_Element</c> is ported, so <see cref="M_Element.Get(IDictionary{string,object?}, string?)"/> and the
/// <see cref="M_Element(IDictionary{string,object?}, string, string?, string?)"/> constructor are used unchanged.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the commented-out target-columns check is
/// not code in Java either. <c>MColumn.isEncrypted(int)</c> is not used by this class.</para>
/// </remarks>
public class CopyColumnsFromTable : SvrProcess
{
    /// <summary>Target Table.</summary>
    private int p_target_AD_Table_ID;

    /// <summary>Source Table.</summary>
    private int p_source_AD_Table_ID;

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
            else if ("AD_Table_ID".Equals(name))
            {
                p_source_AD_Table_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_target_AD_Table_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>Process.</summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        if (p_target_AD_Table_ID == 0)
        {
            throw new AdempiereException("@NotFound@ @AD_Table_ID@ " + p_target_AD_Table_ID);
        }

        if (p_source_AD_Table_ID == 0)
        {
            throw new AdempiereException("@NotFound@ @AD_Table_ID@ " + p_source_AD_Table_ID);
        }

        log.Info("Source AD_Table_ID=" + p_source_AD_Table_ID
                 + ", Target AD_Table_ID=" + p_target_AD_Table_ID);

        var targetTable = new MTable(GetCtx(), p_target_AD_Table_ID, Get_TrxName());
        var targetColumns = targetTable.GetColumns(true);
        //	if (targetColumns.length > 0)
        //		// TODO: dictionary message
        //	throw new AdempiereSystemError("Target table must not have columns");

        var sourceTable = new MTable(GetCtx(), p_source_AD_Table_ID, Get_TrxName());
        var sourceColumns = sourceTable.GetColumns(true);

        for (var i = 0; i < sourceColumns.Length; i++)
        {
            //	[FR1784588] logic to validate exist columns
            var foundColumn = false;
            //	Java: new MColumn(targetTable)
            var colTarget = new MColumn(GetCtx(), 0, Get_TrxName());
            colTarget.SetClientOrg(targetTable);
            colTarget.Set_ValueOfColumn("AD_Table_ID", targetTable.GetTable_ID());
            colTarget.Set_ValueOfColumn("EntityType", targetTable.GetEntityType());
            foreach (var col in targetColumns)
            {
                string? columnName;
                if (string.Equals(sourceColumns[i].GetColumnName(), sourceTable.GetTableName() + "_ID",
                        StringComparison.Ordinal))
                {
                    columnName = targetTable.GetTableName() + "_ID";
                }
                else
                {
                    columnName = sourceColumns[i].GetColumnName();
                }

                if (string.Equals(col.GetColumnName(), columnName, StringComparison.Ordinal))
                {
                    foundColumn = true;
                    break;
                }
            }

            if (foundColumn)
            {
                continue;
            }

            //	special case the key -> sourceTable_ID
            if (string.Equals(sourceColumns[i].GetColumnName(), sourceTable.GetTableName() + "_ID",
                    StringComparison.Ordinal))
            {
                var targetColumnName = targetTable.GetTableName() + "_ID";
                colTarget.Set_ValueOfColumn("ColumnName", targetColumnName);
                //	if the element don't exist, create it
                var element = M_Element.Get(GetCtx(), targetColumnName);
                if (element is null)
                {
                    element = new M_Element(GetCtx(), targetColumnName, targetTable.GetEntityType(), Get_TrxName());
                    if (string.Equals(targetColumnName, targetTable.GetTableName() + "_ID",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        element.ColumnName = targetTable.GetTableName() + "_ID";
                        element.Name = GetString(targetTable, "Name");
                        element.PrintName = GetString(targetTable, "Name");
                    }

                    element.Save(Get_TrxName());
                }

                colTarget.Set_ValueOfColumn("AD_Element_ID", element.AD_Element_ID);
                colTarget.Set_ValueOfColumn("Name", GetString(targetTable, "Name"));
                colTarget.Set_ValueOfColumn("Description", GetString(targetTable, "Description"));
                colTarget.Set_ValueOfColumn("Help", GetString(targetTable, "Help"));
            }
            else
            {
                colTarget.Set_ValueOfColumn("ColumnName", sourceColumns[i].GetColumnName());
                colTarget.Set_ValueOfColumn("AD_Element_ID", GetInt(sourceColumns[i], "AD_Element_ID"));
                colTarget.Set_ValueOfColumn("Name", GetString(sourceColumns[i], "Name"));
                colTarget.Set_ValueOfColumn("Description", GetString(sourceColumns[i], "Description"));
                colTarget.Set_ValueOfColumn("Help", GetString(sourceColumns[i], "Help"));
            }

            colTarget.Set_ValueOfColumn("Version", GetInt(sourceColumns[i], "Version"));
            colTarget.Set_ValueOfColumn("AD_Val_Rule_ID", GetInt(sourceColumns[i], "AD_Val_Rule_ID"));
            colTarget.Set_ValueOfColumn("DefaultValue", GetString(sourceColumns[i], "DefaultValue"));
            colTarget.Set_ValueOfColumn("FieldLength", sourceColumns[i].GetFieldLength());
            colTarget.Set_ValueOfColumn("IsKey", Flag(sourceColumns[i].IsKey()));
            colTarget.Set_ValueOfColumn("IsParent", Flag(sourceColumns[i].IsParent()));
            colTarget.Set_ValueOfColumn("IsMandatory", Flag(sourceColumns[i].IsMandatory()));
            colTarget.Set_ValueOfColumn("IsTranslated", Flag(sourceColumns[i].IsTranslated()));
            colTarget.Set_ValueOfColumn("IsIdentifier", Flag(sourceColumns[i].Get_ValueAsBoolean("IsIdentifier")));
            colTarget.Set_ValueOfColumn("SeqNo", GetInt(sourceColumns[i], "SeqNo"));
            colTarget.Set_ValueOfColumn("IsEncrypted", GetString(sourceColumns[i], "IsEncrypted"));
            colTarget.Set_ValueOfColumn("AD_Reference_ID", sourceColumns[i].GetAD_Reference_ID());
            colTarget.Set_ValueOfColumn("AD_Reference_Value_ID", sourceColumns[i].GetAD_Reference_Value_ID());
            colTarget.Set_ValueOfColumn("IsActive", Flag(sourceColumns[i].Get_ValueAsBoolean("IsActive")));
            colTarget.Set_ValueOfColumn("VFormat", GetString(sourceColumns[i], "VFormat"));
            colTarget.Set_ValueOfColumn("Callout", GetString(sourceColumns[i], "Callout"));
            colTarget.Set_ValueOfColumn("IsUpdateable", Flag(sourceColumns[i].IsUpdateable()));
            colTarget.Set_ValueOfColumn("AD_Process_ID", GetInt(sourceColumns[i], "AD_Process_ID"));
            colTarget.Set_ValueOfColumn("ValueMin", GetString(sourceColumns[i], "ValueMin"));
            colTarget.Set_ValueOfColumn("ValueMax", GetString(sourceColumns[i], "ValueMax"));
            colTarget.Set_ValueOfColumn("IsSelectionColumn",
                Flag(sourceColumns[i].Get_ValueAsBoolean("IsSelectionColumn")));
            colTarget.Set_ValueOfColumn("ReadOnlyLogic", GetString(sourceColumns[i], "ReadOnlyLogic"));
            colTarget.Set_ValueOfColumn("IsSyncDatabase", GetString(sourceColumns[i], "IsSyncDatabase"));
            colTarget.Set_ValueOfColumn("IsAlwaysUpdateable",
                Flag(sourceColumns[i].Get_ValueAsBoolean("IsAlwaysUpdateable")));
            colTarget.Set_ValueOfColumn("ColumnSQL", GetString(sourceColumns[i], "ColumnSQL"));
            colTarget.Save(Get_TrxName());
            // TODO: Copy translations
            m_count++;
        }

        //
        return "#" + m_count;
    }   //	doIt

    /// <summary>Reads an integer column through the PO value layer (Java's generated getter).</summary>
    /// <param name="po">Record.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The integer value.</returns>
    private static int GetInt(PO po, string columnName) => po.Get_ValueAsInt(po.GetColumnIndex(columnName));

    /// <summary>Reads a string column through the PO value layer (Java's generated getter).</summary>
    /// <param name="po">Record.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The string value, or <see langword="null"/>.</returns>
    private static string? GetString(PO po, string columnName) => po.Get_Value(columnName) as string;

    /// <summary>Translates a Java boolean value to the ADempiere <c>"Y"</c>/<c>"N"</c> flag.</summary>
    /// <param name="value">Boolean value.</param>
    /// <returns><c>"Y"</c> when true, otherwise <c>"N"</c>.</returns>
    private static string Flag(bool value) => value ? "Y" : "N";
}   //	CopyColumnsFromTable
