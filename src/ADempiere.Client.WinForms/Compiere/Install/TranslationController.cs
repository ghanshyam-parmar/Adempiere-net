using Compiere.Apps;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Controller of the translation maintenance dialog: it provides the client, language and table lists shown by the form and
/// resets its status bar. Port of <c>org.compiere.install.TranslationController</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.util.ArrayList&lt;KeyNamePair&gt;</c>/<c>&lt;ValueNamePair&gt;</c> → the port's
/// <see cref="IList{T}"/> of the ported <see cref="KeyNamePair"/>/<see cref="ValueNamePair"/> (the returned instances are
/// <see cref="List{T}"/>).</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql)</c> plus
/// <see cref="SqlStatement.ExecuteReader"/>; the Java <c>rs.close()</c>/<c>pstmt.close()</c> calls collapse into the
/// <c>using</c> declarations, and the JDBC 1-based <c>getInt</c>/<c>getString</c> accessors become the 0-based
/// <see cref="JdbcRead"/> ones (which keep JDBC's NULL coercion).</item>
/// <item><c>java.sql.SQLException</c> → <see cref="Exception"/> (the ADO.NET layer has no JDBC exception type); the Java
/// log-and-continue handling is preserved.</item>
/// <item><c>org.compiere.apps.IStatusBar</c> → the ported <see cref="IStatusBar"/>.</item>
/// <item>The public Java members keep their Java names: the logger is <see cref="log"/> and the window number is
/// <see cref="m_WindowNo"/>. The logger is <see langword="readonly"/> because nothing assigns it, and the window number keeps
/// the Java name because it is public API of this controller.</item>
/// </list>
/// </remarks>
public class TranslationController
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(TranslationController));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    public int m_WindowNo;

    /// <summary>Creates the controller (Java <c>TranslationController()</c>).</summary>
    public TranslationController()
    {
    }

    /// <summary>The active clients, prefixed with an empty entry (Java <c>getClientList</c>).</summary>
    /// <returns>the client key/name pairs, the first one being <c>(-1, "")</c>.</returns>
    public IList<KeyNamePair> GetClientList()
    {
        var list = new List<KeyNamePair>();

        list.Add(new KeyNamePair(-1, ""));
        var sql = "SELECT Name, AD_Client_ID "
                  + "FROM AD_Client "
                  + "WHERE IsActive='Y' "
                  + "ORDER BY AD_Client_ID";
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var kp = new KeyNamePair(JdbcRead.GetInt(rs, 1), JdbcRead.GetString(rs, 0));
                list.Add(kp);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return list;
    }

    /// <summary>The system/base languages (Java <c>getLanguageList</c>).</summary>
    /// <returns>the language value/name pairs.</returns>
    public IList<ValueNamePair> GetLanguageList()
    {
        var list = new List<ValueNamePair>();

        //	Fill Language
        var sql = "SELECT Name, AD_Language "
                  + "FROM AD_Language "
                  + "WHERE IsActive='Y' AND (IsSystemLanguage='Y' OR IsBaseLanguage='Y')"
                  + "ORDER BY Name";
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var vp = new ValueNamePair(JdbcRead.GetString(rs, 1), JdbcRead.GetString(rs, 0));
                list.Add(vp);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return list;
    }

    /// <summary>The translation tables, prefixed with an empty entry (Java <c>getTableList</c>).</summary>
    /// <returns>the table value/name pairs, the first one being <c>("", "")</c>.</returns>
    public IList<ValueNamePair> GetTableList()
    {
        var list = new List<ValueNamePair>();

        //	Fill Table
        list.Add(new ValueNamePair("", ""));
        var sql = "SELECT Name, TableName "
                  + "FROM AD_Table "
                  + "WHERE TableName LIKE '%_Trl' AND TableName<>'AD_Column_Trl' "
                  + "ORDER BY Name";
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var vp = new ValueNamePair(JdbcRead.GetString(rs, 1), JdbcRead.GetString(rs, 0));
                list.Add(vp);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return list;
    }

    /// <summary>Resets the status bar to its empty state (Java <c>setStatusBar</c>).</summary>
    /// <param name="statusBar">the status bar.</param>
    public void SetStatusBar(IStatusBar statusBar)
    {
        //	Info
        statusBar.SetStatusLine(" ");
        statusBar.SetStatusDB(" ");
    }
}
