namespace Compiere.Util;

using Compiere.Model;
using Compiere.Db.Core;
using System.Runtime.InteropServices;

/// <summary>
/// Logging configuration.
/// Partial port of <c>org.compiere.util.CLogMgt</c>: only the level handling and the output sink are ported,
/// because the remaining members of the Java class manage log handlers, file rotation and the database trace
/// (<c>CConnection</c>/<c>MClient</c> dependent) and therefore belong to a later slice.
/// </summary>
/// <remarks>
/// Java configures <c>java.util.logging</c> handlers. Here <see cref="Sink"/> is the single output hook: when it is
/// <see langword="null"/> messages go to <see cref="System.Diagnostics.Trace"/>.
/// </remarks>
public static class CLogMgt
{
    private static volatile LogLevel level = LogLevel.Info;

    /// <summary>Receives every enabled log record; <see langword="null"/> sends them to <c>Trace</c>.</summary>
    public static Action<LogRecord>? Sink { get; set; }

    /// <summary>Returns the configured log level.</summary>
    public static LogLevel GetLevel() => level;

    /// <summary>Sets the log level.</summary>
    public static void SetLevel(LogLevel newLevel) => level = newLevel;

    /// <summary>Returns whether records at <paramref name="candidate"/> are written.</summary>
    public static bool IsEnabled(LogLevel candidate)
    {
        var current = level;
        return current != LogLevel.Off
            && candidate != LogLevel.Off
            && candidate >= current;
    }

    /// <summary>Returns whether everything up to <see cref="LogLevel.Finest"/> is written.</summary>
    public static bool IsLevelFinest() => level <= LogLevel.Finest;

    /// <summary>
    /// Java <c>getInfo(StringBuffer)</c>: the Adempiere system info block (host, database, schema, context,
    /// implementation, client, language, runtime, memory, threads). Reproduces the Java layout for the parts the port
    /// has (the JAR implementation attributes, the JVM property names and the Java heap counters are .NET equivalents).
    /// </summary>
    /// <param name="sb">the buffer to append to, or <see langword="null"/> for a new one.</param>
    /// <returns>the info block.</returns>
    public static System.Text.StringBuilder GetInfo(System.Text.StringBuilder? sb = null)
    {
        sb ??= new System.Text.StringBuilder();
        const string eq = " = ";
        const string nl = "\n";
        var ctx = Env.GetCtx();

        string getMsg(string msg) => DB.IsConnected() ? Msg.Translate(ctx, msg) : msg;

        var connection = CConnection.Get();
        sb.Append(getMsg("Host")).Append(eq).Append(Environment.MachineName).Append(nl);
        sb.Append(getMsg("Database")).Append(eq).Append(connection.GetDbName()).Append(nl);
        sb.Append(getMsg("Schema")).Append(eq).Append(connection.GetDbUid()).Append(nl);
        //
        sb.Append(getMsg("AD_User_ID")).Append(eq).Append(Env.GetContext(ctx, "#AD_User_Name")).Append(nl);
        sb.Append(getMsg("AD_Role_ID")).Append(eq).Append(Env.GetContext(ctx, "#AD_Role_Name")).Append(nl);
        //
        sb.Append(getMsg("AD_Client_ID")).Append(eq).Append(Env.GetContext(ctx, "#AD_Client_Name")).Append(nl);
        sb.Append(getMsg("AD_Org_ID")).Append(eq).Append(Env.GetContext(ctx, "#AD_Org_Name")).Append(nl);
        //
        sb.Append(getMsg("Date")).Append(eq).Append(Env.GetContext(ctx, "#Date")).Append(nl);
        sb.Append(getMsg("Printer")).Append(eq).Append(Env.GetContext(ctx, "#Printer")).Append(nl);
        //  Show Implementation Vendor / Version.
        sb.Append(getMsg("ImplementationVendor")).Append(eq).Append(Adempiere.GetImplementationVendor()).Append(nl);
        sb.Append(getMsg("ImplementationVersion")).Append(eq).Append(Adempiere.GetImplementationVersion()).Append(nl);
        //
        sb.Append("AdempiereHome = ").Append(Adempiere.GetAdempiereHome()).Append(nl);
        sb.Append("AdempiereProperties = ").Append(Ini.GetFileName(false)).Append(nl);
        sb.Append(Env.GetLanguage(ctx)).Append(nl);
        var client = MClient.Get(ctx);
        sb.Append(client).Append(nl);
        sb.Append(getMsg("IsMultiLingualDocument"))
            .Append(eq).Append(client.IsMultiLingualDocument).Append(nl);
        sb.Append("BaseLanguage = ").Append(Env.IsBaseLanguage(ctx, "AD_Window"))
            .Append("/").Append(Env.IsBaseLanguage(ctx, "C_UOM")).Append(nl);
        sb.Append(Adempiere.GetJavaInfo()).Append(nl);
        sb.Append("java.io.tmpdir=" + System.IO.Path.GetTempPath()).Append(nl);
        sb.Append(Adempiere.GetOSInfo()).Append(nl);
        //  Memory info (Java Runtime.maxMemory/totalMemory/freeMemory -> the .NET process counters).
        sb.Append("Max Heap = " + FormatMemoryInfo(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes)).Append(nl);
        sb.Append("Allocated Heap = " + FormatMemoryInfo(Environment.WorkingSet)).Append(nl);
        sb.Append("Free Heap = " + FormatMemoryInfo(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes - Environment.WorkingSet))
            .Append(nl);
        //  Thread info.
        sb.Append("Active Threads = " + System.Diagnostics.Process.GetCurrentProcess().Threads.Count);
        return sb;
    }

    /// <summary>Java <c>formatMemoryInfo(long)</c>: bytes as "nKB (nMB)".</summary>
    private static string FormatMemoryInfo(long memory)
    {
        var kb = memory / 1024;
        var mb = kb / 1024;
        return kb.ToString(System.Globalization.CultureInfo.InvariantCulture) + "KB ("
            + mb.ToString(System.Globalization.CultureInfo.InvariantCulture) + "MB)";
    }
}
