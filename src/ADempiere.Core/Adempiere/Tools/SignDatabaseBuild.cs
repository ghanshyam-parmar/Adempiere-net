using Compiere.Util;

namespace Adempiere.Tools;

/// <summary>
/// Writes the build information into <c>AD_System.LastBuildInfo</c>.
/// Port of <c>org.compiere.model.SignDatabaseBuild</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java uses <c>org.compiere.Adempiere.getImplementationVersion()</c> (the bootstrap class is not
/// ported); the port reads the executing assembly's informational version instead.
/// </remarks>
public class SignDatabaseBuild
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(SignDatabaseBuild));

    /// <summary>Signs the database build.</summary>
    public static void Main(string[] args)
    {
        s_log.Info("Sign Database Build");
        s_log.Info("-------------------");

        if (!DB.IsConnected())
        {
            s_log.Info("No DB Connection");
            return;
        }

        try
        {
            var implementationVersion = typeof(SignDatabaseBuild).Assembly
                .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
                .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
                .FirstOrDefault()?.InformationalVersion ?? "unknown";
            const string Upd = "UPDATE AD_System SET LastBuildInfo = ?";
            using var updateStmt = DB.PrepareStatement(Upd, [implementationVersion]);
            s_log.Info(Upd + " (" + implementationVersion + ")");
            Console.WriteLine(Upd + " (" + implementationVersion + ")"); // also show the update to the console
            updateStmt.ExecuteUpdate();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
        }
    }
}
