using System.Text;
using Compiere.Util;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Adempiere.Server;

/// <summary>
/// Browser pages of the application server - the port's counterpart of Java's serverRoot servlets (<c>StatusInfo</c>, <c>ServerStatus</c>).
/// </summary>
/// <remarks>
/// <para><b>Java relation.</b> The Java application server is a servlet container: a browser gets an HTML page from <c>StatusInfo</c>
/// (the <c>Status</c> and <c>Server</c> bean status lines plus the DataSource information) and the ZK web client lives in the separate
/// <c>zkwebui</c> web application. The port's server is Kestrel; the browser page below is the counterpart of <c>StatusInfo</c> (the same
/// two status lines, the database information and the server counters). The ZK web client is not ported (Java's <c>zkwebui</c> module is a
/// ZK-framework application); see the CLIENT_PORT_PLAN entry "browser status page".</para>
/// </remarks>
public static class WebStatus
{
    /// <summary>Renders the HTML status page (Java <c>StatusInfo.doGet</c> content, the port's bean counters added).</summary>
    /// <param name="serverStatus">the <c>Server</c> bean status line.</param>
    /// <param name="serverCount">the number of running background servers.</param>
    /// <param name="startedAt">when the host started.</param>
    /// <returns>the HTML text.</returns>
    public static string Html(string serverStatus, int serverCount, DateTime startedAt)
    {
        var sb = new StringBuilder();
        _ = sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Status Info - ADempiere .NET Server</title>");
        _ = sb.Append("<style>body{font-family:Segoe UI,Arial,sans-serif;margin:24px;color:#222}h1{font-size:20px}h2{font-size:15px;margin-top:22px}table{border-collapse:collapse}td{padding:2px 14px 2px 0;vertical-align:top}code{background:#f4f4f4;padding:1px 4px}small{color:#666}</style>");
        _ = sb.Append("</head><body>");
        _ = sb.Append("<p><img src=\"/Logo.png\" alt=\"ADempiere\" style=\"height:48px\" /></p>");
        _ = sb.Append("<h1>ADempiere .NET Server &mdash; Status Info</h1>");

        _ = sb.Append("<h2>Status</h2><p>").Append(HtmlEncode(serverStatus)).Append("</p>");
        _ = sb.Append("<table>");
        Row(sb, "Version", global::Compiere.Adempiere.GetVersion());
        Row(sb, "Main version", global::Compiere.Adempiere.MAIN_VERSION);
        Row(sb, "Date version (client/server check)", global::Compiere.Adempiere.DATE_VERSION);
        Row(sb, "Started", startedAt.ToString("yyyy-MM-dd HH:mm:ss"));
        Row(sb, "Uptime", (DateTime.Now - startedAt).ToString(@"d\.hh\:mm\:ss"));
        Row(sb, "Background servers", serverCount.ToString());
        _ = sb.Append("</table>");

        _ = sb.Append("<h2>Server</h2>");
        _ = sb.Append("<p>").Append(HtmlEncode(serverStatus)).Append("</p>");
        _ = sb.Append("<p>gRPC (HTTP/2): <code>AdempiereServer</code> GetStatus, PostImmediate, RunProcess, CacheReset, Workflow, DbProcess, ExecuteTask, "
                      + "CreateEMail, GetStatus - and the <code>SqlRelay</code> service.</p>");

        _ = sb.Append("<h2>Database</h2><table>");
        try
        {
            var connection = Compiere.Db.Core.CConnection.Get();
            Row(sb, "Database info", DB.GetDatabaseInfo() ?? string.Empty);
            Row(sb, "Type", connection.GetType());
            Row(sb, "Host", connection.GetDbHost());
            Row(sb, "Port", connection.GetDbPort().ToString());
            Row(sb, "Name", connection.GetDbName() ?? string.Empty);
            Row(sb, "User", connection.GetDbUid() ?? string.Empty);
            Row(sb, "Connection URL", connection.GetConnectionURL() ?? string.Empty);
        }
        catch (Exception exception)
        {
            _ = sb.Append("<tr><td colspan=\"2\"><b>").Append(HtmlEncode(exception.Message)).Append("</b></td></tr>");
        }

        _ = sb.Append("</table>");
        _ = sb.Append("<h2>Pages</h2><p><a href=\"/\">/</a> &middot; <a href=\"/status\">/status</a> &middot; <a href=\"/health\">/health</a> (JSON) &middot; <a href=\"/webclient/\">/webclient/</a> (web client)</p>");
        _ = sb.Append("<p><small>Port of <code>org.compiere.web.StatusInfo</code> (serverRoot). The Java ZK web client (zkwebui) is not ported; "
                      + "this page is the browser-visible status of the .NET application server.</small></p>");
        _ = sb.Append("</body></html>");
        return sb.ToString();
    }

    /// <summary>The JSON health document of <c>/health</c>.</summary>
    /// <param name="serverStatus">the <c>Server</c> bean status line.</param>
    /// <param name="serverCount">the number of running background servers.</param>
    /// <param name="startedAt">when the host started.</param>
    /// <returns>the JSON text.</returns>
    public static string HealthJson(string serverStatus, int serverCount, DateTime startedAt)
    {
        var connection = Compiere.Db.Core.CConnection.Get();
        return "{"
               + "\"ok\":true,"
               + "\"product\":" + JsonString(global::Compiere.Adempiere.Name) + ","
               + "\"version\":" + JsonString(global::Compiere.Adempiere.GetVersion()) + ","
               + "\"dateVersion\":" + JsonString(global::Compiere.Adempiere.DATE_VERSION) + ","
               + "\"status\":" + JsonString(serverStatus) + ","
               + "\"backgroundServers\":" + serverCount + ","
               + "\"startedAt\":" + JsonString(startedAt.ToString("O")) + ","
               + "\"database\":" + JsonString(DB.GetDatabaseInfo() ?? string.Empty) + ","
               + "\"dbHost\":" + JsonString(connection.GetDbHost()) + ","
               + "\"dbPort\":" + connection.GetDbPort() + ","
               + "\"dbName\":" + JsonString(connection.GetDbName() ?? string.Empty) + ","
               + "\"grpcPort\":" + GrpcPort + ""
               + "}";
    }

    /// <summary>The port the gRPC host listens on (set when the web host is configured).</summary>
    public static int GrpcPort { get; set; }

    private static void Row(StringBuilder sb, string name, string? value) =>
        _ = sb.Append("<tr><td>").Append(HtmlEncode(name)).Append("</td><td>").Append(HtmlEncode(value ?? string.Empty)).Append("</td></tr>");

    private static string HtmlEncode(string value) => System.Net.WebUtility.HtmlEncode(value);

    private static string JsonString(string value) => System.Text.Json.JsonSerializer.Serialize(value);
}
