using System.Text;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Archive search form model: holds the window/record context and builds the archive query. Port of
/// <c>org.compiere.apps.form.Archive</c>.
/// </summary>
/// <remarks>
/// <para>Java is a plain form model (no Swing types at all): the view <c>VArchive</c> drives it. The port keeps the same
/// shape — fields, the three combo loaders, <see cref="IsSame"/> and the query builder.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java's public fields (<c>m_WindowNo</c>, <c>m_archives</c>, <c>m_index</c>, <c>m_AD_Table_ID</c>,
/// <c>m_Record_ID</c>) become properties (<see cref="WindowNo"/>, <see cref="Archives"/>, <see cref="Index"/>,
/// <see cref="AD_Table_ID"/>, <see cref="Record_ID"/>), because the port never exposes mutable fields.</item>
/// <item>Java's public static <c>log</c> is kept as a public static readonly <see cref="CLogger"/>.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?</item>
/// <item><c>DB.getKeyNamePairs(sql, true)</c> → <see cref="DB.GetKeyNamePairs(string,bool,object?[])"/>;
/// <c>DB.TO_STRING</c> → <see cref="DB.To_String(string?)"/>; <c>DB.TO_DATE</c> →
/// <see cref="DB.To_Date(DateTime,bool)"/>; <c>TimeUtil.addDays</c> → <see cref="TimeUtil.AddDays(DateTime?,int)"/>.</item>
/// <item><c>role.isCanReport()</c> → the ported generated property <c>MRole.IsCanReport</c> compared to <c>"Y"</c>
/// (the port keeps the flag as the ADempiere <c>String</c>); <c>role.getAD_Role_ID()</c> → <c>MRole.AD_Role_ID</c>.</item>
/// <item>Java's <c>cmd_query</c> (lower-case, underscore) is ported as <see cref="CmdQuery"/>; all C# members follow the
/// port's PascalCase convention.</item>
/// </list>
/// <para>The class has no constant beyond the logger and no nested type in Java.</para>
/// </remarks>
public class Archive
{
    /// <summary>Logger (Java <c>public static CLogger log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(Archive));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    public int WindowNo { get; set; }

    /// <summary>The archives found by the last query (Java <c>m_archives</c>).</summary>
    public MArchive[] Archives { get; set; } = [];

    /// <summary>Archive index (Java <c>m_index</c>).</summary>
    public int Index { get; set; }

    /// <summary>Table direct (Java <c>m_AD_Table_ID</c>).</summary>
    public int AD_Table_ID { get; set; }

    /// <summary>Record direct (Java <c>m_Record_ID</c>).</summary>
    public int Record_ID { get; set; }

    /// <summary>
    /// Loads the report processes the user may search archives of (Java <c>getProcessData</c>).
    /// </summary>
    /// <returns>the process id/name pairs, ordered by name.</returns>
    public KeyNamePair[] GetProcessData()
    {
        //	Processes
        var role = MRole.GetDefault(); // metas
        var trl = !Env.IsBaseLanguage(Env.GetCtx(), "AD_Process");
        var lang = Env.GetAD_Language(Env.GetCtx());
        //	TODO: ASP - implement process and window access ASP control
        var sql = "SELECT DISTINCT p.AD_Process_ID,"
                + (trl ? "trl.Name" : "p.Name ")
            + " FROM AD_Process p INNER JOIN AD_Process_Access pa ON (p.AD_Process_ID=pa.AD_Process_ID) "
            + (trl ? "LEFT JOIN AD_Process_Trl trl on (trl.AD_Process_ID=p.AD_Process_ID and trl.AD_Language=" + DB.To_String(lang) + ")" : "")
            + " WHERE " + role.GetIncludedRolesWhereClause("pa.AD_Role_ID", null) // metas: use included roles
            + " AND p.IsReport='Y' AND p.IsActive='Y' AND pa.IsActive='Y' "
            + "ORDER BY 2";
        return DB.GetKeyNamePairs(sql, true);
    }

    /// <summary>
    /// Loads the tables the user may search archives of (Java <c>getTableData</c>).
    /// </summary>
    /// <returns>the table id/name pairs, ordered by name.</returns>
    public KeyNamePair[] GetTableData()
    {
        //	Tables
        var role = MRole.GetDefault(); // metas
        var trl = !Env.IsBaseLanguage(Env.GetCtx(), "AD_Table");
        var lang = Env.GetAD_Language(Env.GetCtx());
        var sql = "SELECT DISTINCT t.AD_Table_ID,"
                + (trl ? "trl.Name" : "t.Name")
            + " FROM AD_Table t INNER JOIN AD_Tab tab ON (tab.AD_Table_ID=t.AD_Table_ID)"
            + " INNER JOIN AD_Window_Access wa ON (tab.AD_Window_ID=wa.AD_Window_ID) "
            + (trl ? "LEFT JOIN AD_Table_Trl trl on (trl.AD_Table_ID=t.AD_Table_ID and trl.AD_Language=" + DB.To_String(lang) + ")" : "")
            + " WHERE " + role.GetIncludedRolesWhereClause("wa.AD_Role_ID", null) // metas
            + " AND t.IsActive='Y' AND tab.IsActive='Y' "
            + "ORDER BY 2";
        return DB.GetKeyNamePairs(sql, true);
    }

    /// <summary>
    /// Loads the internal users (Java <c>getUserData</c>, whose comment calls it <c>dynInit</c>).
    /// </summary>
    /// <returns>the user id/name pairs, ordered by name.</returns>
    public KeyNamePair[] GetUserData()
    {
        //	Internal Users
        var sql = "SELECT AD_User_ID, Name "
            + "FROM AD_User u WHERE EXISTS "
                + "(SELECT * FROM AD_User_Roles ur WHERE u.AD_User_ID=ur.AD_User_ID) "
            + "ORDER BY 2";
        return DB.GetKeyNamePairs(sql, true);
    }

    /// <summary>
    /// Compares two strings, treating <see langword="null"/> as a value (Java <c>isSame</c>).
    /// </summary>
    /// <param name="s1">first string.</param>
    /// <param name="s2">second string.</param>
    /// <returns>whether both are equal (both <see langword="null"/> counts as equal).</returns>
    public bool IsSame(string? s1, string? s2)
    {
        if (s1 is null)
        {
            return s2 is null;
        }

        return s2 is not null && s1.Equals(s2, StringComparison.Ordinal);
    }

    /// <summary>
    /// Builds and runs the archive query (Java <c>cmd_query</c>). The found archives are stored in
    /// <see cref="Archives"/>.
    /// </summary>
    /// <param name="reports">whether reports (rather than non-report documents) are searched.</param>
    /// <param name="process">the selected process, or <see langword="null"/>.</param>
    /// <param name="table">the selected table, or <see langword="null"/>.</param>
    /// <param name="cBPartner_ID">the business partner, or <see langword="null"/>.</param>
    /// <param name="name">name filter, or <see langword="null"/>.</param>
    /// <param name="description">description filter, or <see langword="null"/>.</param>
    /// <param name="help">help filter, or <see langword="null"/>.</param>
    /// <param name="createdBy">creator filter, or <see langword="null"/>.</param>
    /// <param name="createdFrom">created-from date, or <see langword="null"/>.</param>
    /// <param name="createdTo">created-to date, or <see langword="null"/>.</param>
    public void CmdQuery(bool reports, KeyNamePair? process, KeyNamePair? table, int? cBPartner_ID,
        string? name, string? description, string? help, KeyNamePair? createdBy,
        DateTime? createdFrom, DateTime? createdTo)
    {
        var sql = new StringBuilder();
        var role = MRole.GetDefault();
        if (role.IsCanReport != "Y")
        {
            log.Warning("User/Role cannot Report AD_User_ID=" + Env.GetAD_User_ID(Env.GetCtx()));
            return;
        }

        sql.Append(" AND IsReport=").Append(reports ? "'Y'" : "'N'");

        //	Process
        if (reports)
        {
            if (process is not null && process.Key > 0)
            {
                sql.Append(" AND AD_Process_ID=").Append(process.Key);
            }
        }

        //	Table
        if (AD_Table_ID > 0)
        {
            sql.Append(" AND ((AD_Table_ID=").Append(AD_Table_ID);
            if (Record_ID > 0)
            {
                sql.Append(" AND Record_ID=").Append(Record_ID);
            }

            sql.Append(')');
            if (AD_Table_ID == MBPartner.Table_ID && Record_ID > 0)
            {
                sql.Append(" OR C_BPartner_ID=").Append(Record_ID);
            }

            sql.Append(')');
            //	Reset for query
            AD_Table_ID = 0;
            Record_ID = 0;
        }
        else
        {
            if (table is not null && table.Key > 0)
            {
                sql.Append(" AND AD_Table_ID=").Append(table.Key);
            }
        }

        //	Business Partner
        if (!reports)
        {
            if (cBPartner_ID is not null)
            {
                sql.Append(" AND C_BPartner_ID=").Append(cBPartner_ID.Value);
            }
            else
            {
                sql.Append(" AND C_BPartner_ID IS NOT NULL");
            }
        }

        //	Name
        AppendTextFilter(sql, "Name", name);
        //	Description
        AppendTextFilter(sql, "Description", description);
        //	Help
        AppendTextFilter(sql, "Help", help);

        //	CreatedBy
        if (createdBy is not null && createdBy.Key > 0)
        {
            sql.Append(" AND CreatedBy=").Append(createdBy.Key);
        }

        //	Created
        if (createdFrom is not null)
        {
            sql.Append(" AND Created>=").Append(DB.To_Date(createdFrom.Value, true));
        }

        if (createdTo is not null)
        {
            sql.Append(" AND Created<").Append(DB.To_Date(TimeUtil.AddDays(createdTo, 1) ?? createdTo.Value, true));
        }

        log.Fine(sql.ToString());

        //metas: Bugfix zu included_Role
        //	Process Access
        sql.Append(" AND (AD_Process_ID IS NULL OR AD_Process_ID IN "
            + "(SELECT AD_Process_ID FROM AD_Process_Access WHERE AD_Role_ID=")
            .Append(role.AD_Role_ID)
            .Append(" OR ").Append(role.GetIncludedRolesWhereClause("AD_Role_ID", null))
            .Append("))");
        //	Table Access
        sql.Append(" AND (AD_Table_ID IS NULL "
            + "OR (AD_Table_ID IS NOT NULL AND AD_Process_ID IS NOT NULL) "	//	Menu Reports
            + "OR AD_Table_ID IN "
            + "(SELECT t.AD_Table_ID FROM AD_Tab t"
            + " INNER JOIN AD_Window_Access wa ON (t.AD_Window_ID=wa.AD_Window_ID) "
            + "WHERE wa.AD_Role_ID=").Append(role.AD_Role_ID)
            .Append(" OR ").Append(role.GetIncludedRolesWhereClause("wa.AD_Role_ID", null))
            .Append("))");
        log.Finest(sql.ToString());
        //metas: Bugfix zu included_Role ende
        //
        Archives = MArchive.Get(Env.GetCtx(), sql.ToString());
        log.Info("Length=" + Archives.Length);
    }

    /// <summary>
    /// Appends the Java name/description/help filter: a <c>LIKE</c> when the text contains a wildcard character, an
    /// exact match otherwise (Java repeated the same block three times).
    /// </summary>
    /// <param name="sql">the query being built.</param>
    /// <param name="columnName">the column to filter.</param>
    /// <param name="value">the filter value, or <see langword="null"/>.</param>
    private static void AppendTextFilter(StringBuilder sql, string columnName, string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        if (value.IndexOf('%') != -1 || value.IndexOf('_') != -1)
        {
            sql.Append(" AND ").Append(columnName).Append(" LIKE ").Append(DB.To_String(value));
        }
        else
        {
            sql.Append(" AND ").Append(columnName).Append('=').Append(DB.To_String(value));
        }
    }
}
