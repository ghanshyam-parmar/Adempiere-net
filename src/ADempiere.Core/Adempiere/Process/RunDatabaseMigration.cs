using Adempiere.Exceptions;

namespace Adempiere.Process;

/// <summary>
/// Command-line launcher that runs the database migration loader.
/// Port of <c>org.adempiere.process.RunDatabaseMigration</c> (12 Java lines), ported as a documented gap around the
/// unported <c>MigrationLoader</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.adempiere.process</c> → C# namespace <c>Adempiere.Process</c>, so its eventual home is
/// <c>Adempiere\Process\RunDatabaseMigration.cs</c>.</para>
/// <para><b>Documented gap — <c>org.adempiere.process.MigrationLoader</c> (139 Java lines) is not ported.</b> The whole
/// Java body of this class is the single statement <c>MigrationLoader.main(args)</c>, so there is nothing to reproduce
/// without that class: <see cref="Main"/> throws <see cref="AdempiereException"/> carrying the exact gap instead of
/// silently returning (a migration launcher that does nothing must not look like a successful run). The argument
/// vector is not consumed here for the same reason — Java only forwards it.</para>
/// <para><b>What the missing launcher does (for the future port)</b>: it reads <c>clean</c>/<c>force</c>/path arguments,
/// calls <c>Adempiere.startupEnvironment(true)</c>, <c>CLogMgt.setLevel(Level.INFO)</c>, checks
/// <c>DB.isConnected()</c> (exiting with status 1), turns off <c>Ini.P_LOGMIGRATIONSCRIPT</c>, defaults the migration
/// directory to <c>Adempiere.getAdempiereHome() + File.separator + "migration"</c>, then runs the
/// <c>MigrationFromXML</c>, <c>SequenceCheck</c>, <c>SynchronizeTerminology</c>, per-client <c>RoleAccessUpdate</c> and
/// <c>GardenWorldCleanup</c> processes through <c>ProcessBuilder</c>. All of those dependencies <b>are</b> already
/// ported (<c>Adempiere.Eevolution.Services.Dsl.ProcessBuilder</c>, <c>Compiere.Process.MigrationFromXML</c>,
/// <c>Compiere.Process.SequenceCheck</c>, <c>Compiere.Process.SynchronizeTerminology</c>,
/// <c>Compiere.Process.RoleAccessUpdate</c>, <c>Compiere.Process.GardenWorldCleanup</c>, <c>Compiere.Model.MClient</c>,
/// <c>Compiere.Adempiere</c>, <c>Compiere.Util.CLogMgt</c>, <c>Compiere.Util.Ini</c>, <c>Compiere.Util.DB</c>,
/// <c>Compiere.Util.Env</c>), so this launcher can be completed as soon as <c>MigrationLoader</c> itself is ported;
/// replace the throw with <c>MigrationLoader.Main(args)</c> and delete <see cref="MigrationLoaderGap"/>.</para>
/// <para><b>Class shape</b>: Java declares an instantiable class with only a static <c>main</c>. The port makes the class
/// <see langword="static"/> so it cannot be instantiated — a launcher has no instance state, and no Java caller ever
/// constructed it. Java's <c>System.exit(1)</c> calls and the caught-and-printed <c>AdempiereException</c> belong to
/// <c>MigrationLoader</c> (not this class) and therefore do not appear here.</para>
/// </remarks>
public static class RunDatabaseMigration
{
    /// <summary>
    /// The precise port gap: the migration loader class that Java delegates to is absent.
    /// </summary>
    private const string MigrationLoaderGap =
        "Database migration loading is not ported: org.adempiere.process.RunDatabaseMigration only calls "
        + "org.adempiere.process.MigrationLoader.main(args), and that class (139 Java lines) is not part of this port. "
        + "All of its dependencies are ported (ProcessBuilder, MigrationFromXML, SequenceCheck, SynchronizeTerminology, "
        + "RoleAccessUpdate, GardenWorldCleanup, MClient, Adempiere, CLogMgt, Ini, DB, Env), so only the loader itself "
        + "is missing; no migration was applied and no database connection was opened.";

    /// <summary>
    /// Java <c>main</c>: delegates the whole run to the migration loader.
    /// </summary>
    /// <param name="args">Command-line arguments (Java <c>clean</c> / <c>force</c> / migration path). Kept because it is
    /// the entry-point signature; not consumed, since Java only forwards it to the absent loader.</param>
    /// <exception cref="AdempiereException">Always: the migration loader is not ported (see the type remarks).</exception>
    public static void Main(string[] args)
    {
        //	Java: MigrationLoader.main(args);
        throw new AdempiereException(MigrationLoaderGap);
    }
}
