using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Enable Native Sequence: switches the system to native (database) sequences and creates the sequence for every
/// table.
/// Port of <c>org.eevolution.process.EnableNativeSequence</c> (149 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b>: <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>MSysConfig.getBooleanValue</c> →
/// <see cref="MSysConfig.GetBooleanValue(string,bool,int)"/>; <c>DB.executeUpdateEx(sql, Object[], trxName)</c> →
/// <see cref="DB.ExecuteUpdateEx(string,object?[]?,string?)"/>; <c>MSequence.createTableSequence</c> is the ported
/// static helper (added to <see cref="MSequence"/> for this class).</para>
/// <para>Java's <c>main(String[])</c> harness is omitted (it bootstraps <c>Adempiere.startupEnvironment</c>, which the
/// port does not have — the same rule every ported process follows).</para>
/// </remarks>
public class EnableNativeSequence : SvrProcess
{
    /// <inheritdoc />
    protected override void Prepare()
    {
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var systemNativeSequence = MSysConfig.GetBooleanValue("SYSTEM_NATIVE_SEQUENCE", false);
        if (systemNativeSequence)
        {
            throw new AdempiereException("Native Sequence is Actived");
        }

        SetSystemNativeSequence(true);
        var ok = false;
        try
        {
            CreateSequence("AD_Sequence", null);
            CreateSequence("AD_Issue", null);
            CreateSequence("AD_ChangeLog", null);
            //
            const string whereClause = "TableName NOT IN ('AD_Sequence', 'AD_Issue', 'AD_ChangeLog')";
            List<MTable> tables = new Query(GetCtx(), X_AD_Table.Table_Name, whereClause, Get_TrxName())
                .SetOrderBy("TableName")
                .List<MTable>();
            foreach (var table in tables)
            {
                CreateSequence(table, Get_TrxName());
            }

            ok = true;
        }
        finally
        {
            if (!ok)
            {
                SetSystemNativeSequence(false);
            }
        }

        return "@OK@";
    }

    /// <summary>Creates the native sequence for a table (Java <c>createSequence(MTable, String)</c>).</summary>
    /// <param name="table">table.</param>
    /// <param name="trxName">transaction.</param>
    private void CreateSequence(MTable? table, string? trxName)
    {
        if (table is null || table.IsView())
        {
            return;
        }

        if (!MSequence.CreateTableSequence(GetCtx(), table.GetTableName()!, trxName))
        {
            throw new AdempiereException("Can not create Native Sequence for table " + table.GetTableName());
        }

        AddLog("Create Native Sequence for : " + table.GetTableName());
    }

    /// <summary>Creates the native sequence by table name (Java <c>createSequence(String, String)</c>).</summary>
    /// <param name="tableName">table name.</param>
    /// <param name="trxName">transaction.</param>
    private void CreateSequence(string tableName, string? trxName)
        => CreateSequence(MTable.Get(GetCtx(), tableName), trxName);

    /// <summary>Writes the <c>SYSTEM_NATIVE_SEQUENCE</c> flag (Java <c>setSystemNativeSequence</c>).</summary>
    /// <param name="value">new value.</param>
    private void SetSystemNativeSequence(bool value)
    {
        DB.ExecuteUpdateEx("UPDATE AD_SysConfig SET Value=? WHERE Name='SYSTEM_NATIVE_SEQUENCE'",
            [value ? "Y" : "N"], null);
        MSysConfig.ResetCache();
    }
}
