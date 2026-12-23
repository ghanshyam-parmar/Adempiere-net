using System.Text;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Prepare Migration Scripts: loads the SQL scripts of a directory into <c>AD_MigrationScript</c>.
/// Port of <c>org.adempiere.process.PrepareMigrationScripts</c> (262 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Language mappings</b> (house rules): <c>java.io.File</c> → <see cref="FileInfo"/>/<see cref="DirectoryInfo"/>;
/// <c>FilenameFilter</c> → the same predicate inline over the directory listing (name lower-cased, <c>.sql</c> suffix);
/// <c>java.util.Scanner</c> → <see cref="StreamReader"/> (<c>hasNextLine</c>/<c>nextLine</c> →
/// <see cref="StreamReader.EndOfStream"/>/<see cref="StreamReader.ReadLine"/>); <c>Vector&lt;String&gt;</c> →
/// <see cref="List{T}"/> of <see cref="string"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>Calendar.getInstance()
/// .getTimeInMillis()</c> → <see cref="DateTime.Now"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>PreparedStatement</c> parameter setters → the positional parameter list of
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>; <c>result =
/// pstmt.executeUpdate()</c> → <see cref="DB.ExecuteUpdateEx(string, IReadOnlyList{object?}?, string?, int)"/> (the
/// ported <c>Ex</c> variant throws on SQL failure exactly where JDBC throws the caught <c>SQLException</c>).
/// <c>body.toString().getBytes()</c> → <see cref="Encoding.UTF8"/> bytes (the port's established encoding for byte
/// columns; Java used the platform default charset).</para>
/// <para><b>Absent <c>Adempiere.MAIN_VERSION</c></b>: the ported <c>Compiere.Adempiere</c> class has no version constant
/// (documented gap), so the Java value is declared privately as <see cref="MAIN_VERSION"/> (<c>"Release 3.9.4"</c>),
/// the same substitution the Pipo handlers make.</para>
/// <para><b>Omitted members</b>: the Java field <c>public static boolean found = false</c> is never read or assigned
/// anywhere in the Java source tree (it stays <see langword="false"/>), so it is omitted under the no-unused-members
/// rule. The Java local <c>msg</c> accumulates the two failure texts but is never read - the method returns the constant
/// <c>"Sucess"</c> regardless - so <c>msg</c> and its concatenations are omitted; the failures are still logged at the
/// same points.</para>
/// <para><b>Notes</b>: Java binds <c>path</c> as the script file name (position 9 of the insert); <c>path</c> is the
/// checked non-null source of <c>directory</c> at that point, so the non-null <c>directory</c> local is bound instead.
/// <c>File.listFiles()</c> returning <see langword="null"/> for a missing directory becomes
/// <see cref="DirectoryNotFoundException"/> from <see cref="DirectoryInfo.GetFiles()"/>; both fail before any script is
/// inserted. The first unfiltered <c>dir.listFiles()</c> call is overwritten by the filtered one in Java and is kept
/// for the same (empty) effect. Java's <c>pstmt.close()</c> calls sit exactly where the ported <c>using</c> blocks end
/// (the check statement) or where <see cref="DB.ExecuteUpdateEx(string, IReadOnlyList{object?}?, string?, int)"/>
/// disposes its statement; the <c>Scanner</c> is a <see cref="StreamReader"/> disposed at the end of the same
/// <c>try</c> block (Java closes it right after the read loop and leaks it on an exception; the port also covers the
/// exception path). The reader uses UTF-8 by default, where Java's <c>Scanner(File)</c> used the platform default
/// charset.</para>
/// </remarks>
public class PrepareMigrationScripts : SvrProcess
{
    /// <summary>Java <c>org.compiere.Adempiere.MAIN_VERSION</c> (not ported; Java value).</summary>
    private const string MAIN_VERSION = "Release 3.9.4";

    /// <summary>Parameter value for Scripts Path.</summary>
    private string? path;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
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
            else if ("ScriptsPath".Equals(name))
            {
                path = para[i].GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <summary>
    /// Imports the SQL scripts of <see cref="path"/> into <c>AD_MigrationScript</c>.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        string directory;
        if (path is not null)
        {
            directory = path;
        }
        else
        {
            return "ERROR - No path";
        }

        var dir = new DirectoryInfo(directory);

        // The list of files can also be retrieved as File objects
        var dirList = dir.GetFiles();
        var fileName = new List<string>();

        //	Java's FilenameFilter: name.toLowerCase().endsWith(".sql")
        dirList = [.. dir.GetFiles().Where(file => file.Name.ToLowerInvariant().EndsWith(".sql", StringComparison.Ordinal))];

        log.Info("Searching for SQL files in the " + dir + " directory");

        for (var i = 0; i < dirList.Length; i++)
        {
            fileName.Add(dirList[i].ToString().Substring(directory.Length + 1));
            log.Fine("Found file ["
                     + fileName[i]
                     + "]. Finding out if the script has or hasn't been applied yet...");
            try
            {
                // First of all, check if the script hasn't been applied yet...
                const string checkScript = "select ad_migrationscript_id from ad_migrationscript where name = ?";
                using (var checkStatement = DB.PrepareStatement(checkScript, [fileName[i]], Get_TrxName()))
                {
                    using var rs = checkStatement.ExecuteReader();
                    if (rs.Read())
                    {
                        log.Warning("Script " + fileName[i]
                                    + " already in the database");
                        continue;
                    }
                }

                // first use a Scanner to get each line
                using var scanner = new StreamReader(dirList[i].FullName);
                var body = new StringBuilder();
                var blHeader = false;
                var blBody = false;
                var isFirstLine = true;
                var hasHeader = false;
                var name = fileName[i];
                var description = "Unknown";
                var projectName = "Adempiere";
                var tmp = MAIN_VERSION;
                tmp = tmp.Replace("Release ", "", StringComparison.Ordinal);
                tmp = tmp.Replace(".", "", StringComparison.Ordinal);
                var releaseNo = tmp;
                var developerName = "Not known";
                var reference = "--";
                var url = "http://www.sourceforge.net/projects/adempiere";
                var ts = DateTime.Now;
                while (!scanner.EndOfStream)
                {
                    string? line = null;
                    // if it's the first line check for the header
                    if (isFirstLine)
                    {
                        line = scanner.ReadLine();
                    }

                    if (isFirstLine && string.Equals(line, "--BEGINHEADER--", StringComparison.Ordinal))
                    {
                        hasHeader = true;
                    }

                    if (hasHeader)
                    {
                        if (!isFirstLine)
                        {
                            line = scanner.ReadLine();
                        }

                        if (string.Equals(line, "--ENDHEADER--", StringComparison.Ordinal))
                        {
                            blHeader = false;
                            blBody = false;
                        }

                        if (string.Equals(line, "--ENDMS--", StringComparison.Ordinal))
                        {
                            blHeader = false;
                            blBody = false;
                        }

                        if (blHeader)
                        {
                            if (line!.StartsWith("Name", StringComparison.Ordinal))
                            {
                                name = line.Substring("Name".Length + 1);
                            }
                            else if (line.StartsWith("Description", StringComparison.Ordinal))
                            {
                                description = line.Substring("Description".Length + 1);
                            }
                            else if (line.StartsWith("ProjectName", StringComparison.Ordinal))
                            {
                                projectName = line.Substring("ProjectName".Length + 1);
                            }
                            else if (line.StartsWith("ReleaseNo", StringComparison.Ordinal))
                            {
                                releaseNo = line.Substring("ReleaseNo".Length + 1);
                            }
                            else if (line.StartsWith("DeveloperName", StringComparison.Ordinal))
                            {
                                developerName = line.Substring("DeveloperName".Length + 1);
                            }
                            else if (line.StartsWith("Reference", StringComparison.Ordinal))
                            {
                                reference = line.Substring("Reference".Length + 1);
                            }
                            else if (line.StartsWith("Url", StringComparison.Ordinal))
                            {
                                url = line.Substring("Url".Length + 1);
                            }
                        }

                        if (blBody)
                        {
                            body.Append(line).Append('\n');
                        }

                        if (string.Equals(line, "--BEGINHEADER--", StringComparison.Ordinal))
                        {
                            blHeader = true;
                            blBody = false;
                        }

                        if (string.Equals(line, "--BEGINMS--", StringComparison.Ordinal))
                        {
                            blHeader = false;
                            blBody = true;
                        }
                    }
                    else
                    {
                        if (!isFirstLine)
                        {
                            line = scanner.ReadLine();
                        }

                        body.Append(line).Append('\n');
                    }

                    isFirstLine = false;
                }

                var seqID = DB.GetNextID(0, "AD_MigrationScript", Get_TrxName());
                var sql = "INSERT INTO ad_migrationscript (ad_client_id, ad_org_id, "
                          + "ad_migrationscript_id,  createdby, "
                          + "name, projectname, "
                          + "releaseno, status, "
                          + "url, updatedby, "
                          + "filename, description, "
                          + "developername, reference, "
                          + "isactive, isapply, "
                          + "created, updated) "
                          + "VALUES "
                          + "(0, 0, ?, ?, "
                          + "?, ?, ?, ?, "
                          + "?, ?, ?, ?, "
                          + "?, ?, ?, ?, "
                          + "?, ? )";
                List<object?> parameters =
                [
                    seqID,
                    Env.GetAD_User_ID(Env.GetCtx()),
                    name,
                    projectName,
                    releaseNo,
                    "IP",
                    url,
                    Env.GetAD_User_ID(Env.GetCtx()),
                    directory,
                    description,
                    developerName,
                    reference,
                    "Y",
                    "Y",
                    ts,
                    ts
                ];
                var result = DB.ExecuteUpdateEx(sql, parameters, Get_TrxName());
                if (result > 0)
                {
                    log.Info("Header inserted. Now inserting the script body");
                }
                else
                {
                    log.Severe("Script " + fileName[i] + " failed!");
                    continue;
                }

                sql = "UPDATE AD_MigrationScript SET script = ? WHERE AD_MigrationScript_ID = ?";
                result = DB.ExecuteUpdateEx(sql, [Encoding.UTF8.GetBytes(body.ToString()), seqID], Get_TrxName());
                if (result > 0)
                {
                    log.Info("Script Body inserted.");
                }
                else
                {
                    log.Severe("Script Body " + fileName[i] + " failed!");
                    DB.ExecuteUpdateEx("DELETE FROM ad_migrationscript WHERE ad_migrationscript_id = ?",
                        [seqID], Get_TrxName());
                    continue;
                }
            }
            catch (Exception ex)
            {
                log.Severe(ex.Message);
            }
        }

        return "Sucess";
    }
}
