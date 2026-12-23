using Compiere.Model;
using Compiere.Print;
using Compiere.Util;

namespace Compiere;

/// <summary>
/// Migrate Data.
/// Port of <c>org.compiere.MigrateData</c> (129 Java lines); the Java package <c>org.compiere</c> maps to C#
/// namespace <see cref="Compiere"/> (the port keeps the root <c>org.compiere</c> package in this namespace, as
/// <c>Compiere.Adempiere</c> does).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>, the folder workers stage classes in before
/// integration; it is relocated to the folder that matches this namespace when the staged classes are integrated, and
/// the staging folder is excluded from compilation until then. <c>MigrateData</c> is not an <c>SvrProcess</c>
/// (<c>org.compiere.MigrateData</c> is not in the process package), so it is not staged under
/// <c>Compiere\Process</c>; the relocation target is the <c>Compiere</c> root folder.</para>
/// <para><b>Line-for-line mapping</b>: the same constructor (release-252c migration followed by the existing print-format
/// update), the same <c>M_ProductDownload</c> count guard, the same <c>M_Product.DownloadURL</c> migration loop and the
/// same logging. The Java <c>java.util.Properties</c> context becomes <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>DB.getSQLValue</c> → <see cref="DB.GetSQLValue(string?,string,object?[])"/>;
/// <c>DB.prepareStatement</c>/<c>executeQuery</c>/<c>rs.next()</c> → <see cref="DB.PrepareStatement(string,string?)"/> /
/// <see cref="SqlStatement.ExecuteReader"/> / <see cref="System.Data.Common.DbDataReader.Read"/>; the Java
/// <c>finally { DB.close(rs, pstmt); }</c> is the <c>using</c> declaration pair in the port.</para>
/// <para><b>Substitutions and gaps</b>:</para>
/// <list type="bullet">
/// <item><c>new Properties(Env.getCtx())</c> → a copy of <see cref="Env.GetCtx()"/> in a
/// <see cref="Dictionary{TKey,TValue}"/>; <c>Env.setContext(ctx, key, value)</c> has no public counterpart in the port,
/// so the four context entries the Java code sets (<c>#AD_Client_ID</c>, <c>AD_Client_ID</c>, <c>#AD_Org_ID</c>,
/// <c>AD_Org_ID</c>) are written to the dictionary directly. These are exactly the properties the Java calls produce.</item>
/// <item><c>rs.getInt(n)</c> → <see cref="System.Data.Common.DbDataReader.GetInt32(int)"/> with the same 1-based JDBC
/// ordinals shifted to 0-based; the four columns read here are mandatory, so the JDBC <c>wasNull</c> case cannot occur.
/// <c>rs.getString(n)</c> returns <see langword="null"/> for SQL NULL while <see cref="System.Data.Common.DbDataReader.GetString(int)"/>
/// throws, so the optional <c>Name</c>/<c>DownloadURL</c> reads are guarded with
/// <see cref="System.Data.Common.DbDataReader.IsDBNull(int)"/> (the port convention used by other ported readers).</item>
/// <item><c>new MProductDownload(ctx, 0, null)</c> keeps its reader-less constructor;
/// <c>pdl.setM_Product_ID(...)</c> has no generated setter in the port (the C# generated property is read-only), so it is
/// written through <see cref="PO.Set_ValueOfColumn(string?, object?)"/> with the same column-name constant;
/// <c>pdl.setName(...)</c>/<c>pdl.setDownloadURL(...)</c> → the generated properties; <c>pdl.save()</c> →
/// <see cref="PO.Save()"/>.</item>
/// <item><c>DB.executeUpdate(sql, null)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>;
/// the <c>updated != 1</c> warning and both <c>log.warning</c> messages are unchanged.</item>
/// <item>Java's <c>main(String[])</c> is omitted: it calls <c>Adempiere.startup(true)</c>, whose boot sequence is not
/// ported, and no ported process class keeps a <c>main</c> (same omission as <c>RoleAccessUpdate</c> /
/// <c>PrintFormatUtil</c>).</item>
/// <item><b>Note</b>: the port already carries the same release-252c logic as
/// <see cref="MProductDownload.MigrateDownloads"/>; this class keeps the Java layout
/// (constructor → <c>release252c</c>) rather than calling it, so the Java call graph is preserved.</item>
/// </list>
/// </remarks>
public class MigrateData
{
    /// <summary>
    /// Migrate Data.
    /// Called from DB.afterMigration.
    /// </summary>
    public MigrateData()
    {
        Release252c();

        //	Update existing Print Format
        var pfu = new PrintFormatUtil(Env.GetCtx());
        pfu.AddMissingColumns((string?)null);
    }	//	MigrateData

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(MigrateData));

    /// <summary>
    /// Release 252c.
    /// </summary>
    private void Release252c()
    {
        const string CountSql = "SELECT COUNT(*) FROM M_ProductDownload";
        var no = DB.GetSQLValue(null, CountSql);
        if (no > 0)
        {
            log.Finer("No Need - Downloads #" + no);
            return;
        }
        //
        var count = 0;
        const string Sql = "SELECT AD_Client_ID, AD_Org_ID, M_Product_ID, Name, DownloadURL "
                           + "FROM M_Product "
                           + "WHERE DownloadURL IS NOT NULL";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var AD_Client_ID = rs.GetInt32(0);
                var AD_Org_ID = rs.GetInt32(1);
                var M_Product_ID = rs.GetInt32(2);
                var Name = rs.IsDBNull(3) ? null : rs.GetString(3);
                var DownloadURL = rs.IsDBNull(4) ? null : rs.GetString(4);
                //
                var ctx = new Dictionary<string, object?>(Env.GetCtx());
                ctx["#AD_Client_ID"] = AD_Client_ID;
                ctx["AD_Client_ID"] = AD_Client_ID;
                ctx["#AD_Org_ID"] = AD_Org_ID;
                ctx["AD_Org_ID"] = AD_Org_ID;
                var pdl = new MProductDownload(ctx, 0, null);
                pdl.Set_ValueOfColumn(MProductDownload.COLUMNNAME_M_Product_ID, M_Product_ID);
                pdl.Name = Name;
                pdl.DownloadURL = DownloadURL;
                if (pdl.Save())
                {
                    count++;
                    var sqlUpdate = "UPDATE M_Product SET DownloadURL = NULL WHERE M_Product_ID=" + M_Product_ID;
                    var updated = DB.ExecuteUpdate(sqlUpdate);
                    if (updated != 1)
                    {
                        log.Warning("Product not updated");
                    }
                }
                else
                {
                    log.Warning("Product Download not created M_Product_ID=" + M_Product_ID);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, Sql, e);
        }
        // Java's finally calls DB.close(rs, pstmt); the using declarations above dispose both.

        log.Info("#" + count);
    }	//	release252c
}	//	MigrateData
