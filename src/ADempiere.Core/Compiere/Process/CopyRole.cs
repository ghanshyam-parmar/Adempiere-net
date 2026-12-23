using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy role access records.
/// Port of <c>org.compiere.process.CopyRole</c> (101 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>CopyRoleAbstract</c>, which is owned by the abstract-shells batch; the port
/// keeps the real inheritance, so <c>getRoleId()</c>/<c>getRoleToId()</c>/<c>getClientId()</c>/<c>getOrgId()</c> are the
/// generated parent accessors (<see cref="GetRoleId"/>, <see cref="GetRoleToId"/>, <see cref="GetClientId"/>,
/// <see cref="GetOrgId"/>).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>DB.executeUpdateEx(sql, get_TrxName())</c> → <see cref="DB.ExecuteUpdateEx(string, string?, int)"/> (the
/// same SQL text and transaction are passed, so no parameter binding changes).</item>
/// <item><c>addLog(action++, null, BigDecimal.valueOf(no), ...)</c> → <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/>
/// with the <see cref="int"/> count converted implicitly to the nullable number; Java <c>BigDecimal</c> becomes
/// <see cref="decimal"/>.</item>
/// <item><c>I_AD_Role_Included</c> (the generated table/column constants) → <see cref="I_AD_Role_Included"/> in
/// <c>Adempiere.Core.Domains.Models</c>, with <see cref="I_AD_Role_Included.Table_Name"/> and
/// <see cref="I_AD_Role_Included.COLUMNNAME_Included_Role_ID"/> unchanged.</item>
/// <item><c>Env.getAD_User_ID(Env.getCtx())</c> → <see cref="Env.GetAD_User_ID(IDictionary{string,object?})"/>; the SQL
/// expressions <c>getdate()</c> and <c>IsActive</c> stay part of the statement text.</item>
/// <item><c>String.equals(...)</c> → <see cref="string.Equals(string?, string?, StringComparison)"/> with
/// <see cref="StringComparison.Ordinal"/>.</item>
/// <item>The Java <c>final boolean</c> locals keep their Java names (<c>column_IsReadWrite</c>, <c>column_SeqNo</c>).
/// The Java <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only <c>doIt()</c>).</para>
/// </remarks>
public class CopyRole : CopyRoleAbstract
{
    /// <summary>
    /// Copy the role access records.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        string[] tables =
        [
            "AD_Window_Access", "AD_Process_Access", "AD_Form_Access",
            "AD_Workflow_Access", "AD_Task_Access", "AD_Document_Action_Access", "AD_Browse_Access",
            I_AD_Role_Included.Table_Name,
        ];
        string[] keycolumns =
        [
            "AD_Window_ID", "AD_Process_ID", "AD_Form_ID",
            "AD_Workflow_ID", "AD_Task_ID", "C_DocType_ID, AD_Ref_List_ID", "AD_Browse_ID",
            I_AD_Role_Included.COLUMNNAME_Included_Role_ID,
        ];

        var action = 0;

        for (var i = 0; i < tables.Length; i++)
        {
            var table = tables[i];
            var keycolumn = keycolumns[i];

            var sql = "DELETE FROM " + table + " WHERE AD_Role_ID = " + GetRoleToId();
            var no = DB.ExecuteUpdateEx(sql, Get_TrxName());
            AddLog(action++, null, no, "Old records deleted from " + table);

            var column_IsReadWrite =
                !string.Equals(table, "AD_Document_Action_Access", StringComparison.Ordinal)
                && !string.Equals(table, I_AD_Role_Included.Table_Name, StringComparison.Ordinal);
            var column_SeqNo = string.Equals(table, I_AD_Role_Included.Table_Name, StringComparison.Ordinal);

            sql = "INSERT INTO " + table
            +   " (AD_Client_ID, AD_Org_ID, Created, CreatedBy, Updated, UpdatedBy, "
            +   "AD_Role_ID, " + keycolumn + ", isActive";
            if (column_SeqNo)
                sql += ", SeqNo ";
            if (column_IsReadWrite)
                sql += ", isReadWrite) ";
            else
                sql += ") ";
            sql += "SELECT " + GetClientId()
            +   ", " + GetOrgId()
            +   ", getdate(), " + Env.GetAD_User_ID(Env.GetCtx())
            +   ", getdate(), " + Env.GetAD_User_ID(Env.GetCtx())
            +   ", " + GetRoleToId()
            +   ", " + keycolumn
            +   ", IsActive ";
            if (column_SeqNo)
                sql += ", SeqNo ";
            if (column_IsReadWrite)
                sql += ", isReadWrite ";
            sql += "FROM " + table + " WHERE AD_Role_ID = " + GetRoleId();

            no = DB.ExecuteUpdateEx(sql, Get_TrxName());

            AddLog(action++, null, no, "New records inserted into " + table);
        }

        return "Role copied";
    } //	doIt
} //	CopyRole
