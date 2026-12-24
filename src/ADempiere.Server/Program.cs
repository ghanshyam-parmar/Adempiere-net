using Adempiere.Server.Api;
using Adempiere.Server.Grpc;
using Adempiere.Server.Services;
using Compiere.Db.Core;
using Compiere.Util;
using Compiere.Interfaces;
using Compiere.Servers;
using Compiere.Session;
using Grpc.Net.Client;

namespace Adempiere.Server;

/// <summary>
/// Application-server host: starts the ported Core in the server role, exposes the <c>ServerBean</c> contract over gRPC and (optionally)
/// runs the background servers. Java runs the same pieces in an EJB container reached through RMI; .NET has neither, so the port uses
/// ASP.NET Core + gRPC (documented substitution).
/// </summary>
/// <remarks>
/// <para><b>Usage</b></para>
/// <code>
/// Adempiere.Server.exe --port 47100 [--schedulers] [--seconds N]
/// Adempiere.Server.exe --probe http://127.0.0.1:47100        (client check: status/cacheReset/runProcess)
/// </code>
/// <para>Without <c>--schedulers</c> the six background processors are not started, so a test host never runs real jobs (port-only default;
/// the Java application server always starts them).</para>
/// </remarks>
public static class Program
{
    private const string PropertiesFileName = "Adempiere.properties";

    /// <summary>Entry point.</summary>
    /// <param name="args">the command line.</param>
    /// <returns>the exit code.</returns>
    public static async Task<int> Main(string[] args)
    {
        if (Array.Exists(args, argument => argument.Equals("--probe", StringComparison.OrdinalIgnoreCase)))
        {
            var probeIndex = Array.FindIndex(args, argument => argument.Equals("--probe", StringComparison.OrdinalIgnoreCase));
            var url = probeIndex + 1 < args.Length ? args[probeIndex + 1] : "http://127.0.0.1:47100";
            return await Probe(url);
        }

        var port = 47100;
        var portIndex = Array.FindIndex(args, argument => argument.Equals("--port", StringComparison.OrdinalIgnoreCase));
        if (portIndex >= 0 && portIndex + 1 < args.Length && int.TryParse(args[portIndex + 1], out var requestedPort))
        {
            port = requestedPort;
        }

        //	Binding: loopback by default (a local test host); `--bind any` (or `--bind <ip>`) serves the other workstations of the network.
        var bindToAllAddresses = false;
        var bindIndex = Array.FindIndex(args, argument => argument.Equals("--bind", StringComparison.OrdinalIgnoreCase));
        if (bindIndex >= 0 && bindIndex + 1 < args.Length)
        {
            bindToAllAddresses = args[bindIndex + 1].Equals("any", StringComparison.OrdinalIgnoreCase)
                                 || args[bindIndex + 1] == "0.0.0.0"
                                 || args[bindIndex + 1] == "*";
        }

        //	Browser pages (HTTP/1.1) need their own endpoint: Kestrel cannot mix HTTP/1.1 with h2c prior-knowledge HTTP/2 on a cleartext port.
        //	Default: gRPC port + 1; `--web-port N` overrides it, `--web-port 0` disables the browser pages.
        var webPort = port + 1;
        var webPortIndex = Array.FindIndex(args, argument => argument.Equals("--web-port", StringComparison.OrdinalIgnoreCase));
        if (webPortIndex >= 0 && webPortIndex + 1 < args.Length && int.TryParse(args[webPortIndex + 1], out var requestedWebPort))
        {
            webPort = requestedWebPort;
        }

        var withSchedulers = Array.Exists(args, argument => argument.Equals("--schedulers", StringComparison.OrdinalIgnoreCase));
        var seconds = 0;
        var secondsIndex = Array.FindIndex(args, argument => argument.Equals("--seconds", StringComparison.OrdinalIgnoreCase));
        if (secondsIndex >= 0 && secondsIndex + 1 < args.Length && int.TryParse(args[secondsIndex + 1], out var requestedSeconds))
        {
            seconds = requestedSeconds;
        }

        BootHost();

        var started = Compiere.Adempiere.StartupEnvironment(false);
        //	Adempiere.properties ships TraceLevel=WARNING: the server host logs its lifecycle at INFO (like the client's install log sink).
        CLogMgt.SetLevel(Compiere.Util.LogLevel.Info);
        WriteLine("server: startup=" + started + " db=" + DB.IsConnected() + " database=" + DB.GetDatabaseInfo());
        if (!started || !DB.IsConnected())
        {
            WriteError("server: the database connection is not available (check Adempiere.properties next to the executable)");
            FlushServerLog();
            return 1;
        }

        var serverBean = new ServerBean();
        InitialContext.Bind(Compiere.Interfaces.Server.JNDI_NAME, serverBean);
        WriteLine("server: bean=" + serverBean.GetStatus());

        var serverCount = 0;
        if (withSchedulers)
        {
            var manager = AdempiereServerMgr.Get();
            serverCount = manager.GetServers().Count;
            WriteLine("server: background servers=" + serverCount);
        }
        else
        {
            WriteLine("server: background servers skipped (pass --schedulers to start them)");
        }

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Warning);
        //	gRPC needs HTTP/2; a plain http:// endpoint has to be configured explicitly (h2c).
        builder.WebHost.ConfigureKestrel(options =>
        {
            if (bindToAllAddresses)
            {
                options.ListenAnyIP(port, listen => listen.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
            }
            else
            {
                options.ListenLocalhost(port, listen => listen.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
            }

            if (webPort > 0)
            {
                if (bindToAllAddresses)
                {
                    options.ListenAnyIP(webPort, listen => listen.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
                }
                else
                {
                    options.ListenLocalhost(webPort, listen => listen.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
                }
            }
        });
        _ = builder.Services.AddGrpc();
        //	Blazor Server web client (the .NET counterpart of the Java zkwebui view layer).
        _ = builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        _ = builder.Services.AddScoped<Adempiere.Server.Components.WebSession>();
        _ = builder.Services.AddSingleton(serverBean);
        _ = builder.Services.AddSingleton<Func<int>>(() => serverCount);

        var app = builder.Build();
        _ = app.UseAntiforgery();
        _ = app.MapGrpcService<AdempiereServerService>();
        _ = app.MapGrpcService<SqlRelayService>();

        //	Browser pages (Java serverRoot StatusInfo servlet): HTTP/1.1 on the same port as gRPC (h2c prior knowledge).
        var startedAt = DateTime.Now;
        WebStatus.GrpcPort = port;
        _ = app.MapGet("/", () => Results.Content(WebStatus.Html(serverBean.GetStatus(), serverCount, startedAt), "text/html; charset=utf-8"));
        _ = app.MapGet("/status", () => Results.Content(WebStatus.Html(serverBean.GetStatus(), serverCount, startedAt), "text/html; charset=utf-8"));
        _ = app.MapGet("/serverStatus", () => Results.Content(WebStatus.Html(serverBean.GetStatus(), serverCount, startedAt), "text/html; charset=utf-8"));
        _ = app.MapGet("/health", () => Results.Content(WebStatus.HealthJson(serverBean.GetStatus(), serverCount, startedAt), "application/json; charset=utf-8"));

        //	JSON web service (Java org.adempiere.webservice ADService contract, increment 1: login + window/tab data).
        WebApi.Map(app);

        //	Blazor Server web client: the interactive server components are mapped on the same Kestrel host; the login panel is at /ui
        //	(the page is the port of zkwebui's LoginPanel - the view logic calls the ported Core in-process).
        _ = app.MapRazorComponents<Adempiere.Server.Components.App>().AddInteractiveServerRenderMode();

        //	Web client: a static single-page app over the JSON web service, served from wwwroot/webclient at /webclient/.
        var webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        if (Directory.Exists(webRoot))
        {
            var fileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(webRoot);
            _ = app.UseStaticFiles(new Microsoft.AspNetCore.Builder.StaticFileOptions { FileProvider = fileProvider });
            //	Explicit index routes (UseDefaultFiles with RequestPath did not rewrite /webclient/ in the publish folder): redirect to the
            //	static index.html the static-file middleware serves.
            //	Razor: the route "/webclient" (with or without the trailing slash - ASP.NET treats it as the same route) redirects to the
            //	static index.html served by the static-file middleware.
            _ = app.MapGet("/webclient", () => Results.Redirect("/webclient/index.html"));
        }
        if (webPort > 0)
        {
            WriteLine("server: browser status on http://" + (bindToAllAddresses ? "0.0.0.0" : "127.0.0.1") + ":" + webPort + "/");
        }

        WriteLine("server: grpc listening on http://" + (bindToAllAddresses ? "0.0.0.0" : "127.0.0.1") + ":" + port
                              + " (AdempiereServer: GetStatus, PostImmediate, RunProcess, CacheReset, Workflow, DbProcess, ExecuteTask, CreateEMail; SqlRelay: SqlBegin/Commit/Rollback, SqlExecuteUpdate, SqlExecuteQuery)");

        using var stop = new CancellationTokenSource();
        if (seconds > 0)
        {
            stop.CancelAfter(TimeSpan.FromSeconds(seconds));
        }

        try
        {
            await app.RunAsync(stop.Token);
        }
        catch (OperationCanceledException)
        {
            //	The --seconds budget expired: a normal stop.
        }

        WriteLine("server: stopped");
        FlushServerLog();
        return 0;
    }

    /// <summary>Prepares the folder the server runs from (log folder, properties file) and the Core boot hooks.</summary>
    private static void BootHost()
    {
        var home = AppContext.BaseDirectory;
        Environment.SetEnvironmentVariable(Ini.ADEMPIERE_HOME, home);
        Ini.SetAdempiereHome(home);

        var logDirectory = Path.Combine(home, "log");
        _ = Directory.CreateDirectory(logDirectory);
        InstallServerLog(home);

        //	The deployment folder is self-contained: copy the properties file when it is missing (the client's StartupFiles does the same).
        var properties = Path.Combine(home, PropertiesFileName);
        if (!File.Exists(properties))
        {
            foreach (var candidate in new[]
                     {
                         Path.Combine(Directory.GetCurrentDirectory(), PropertiesFileName),
                         Path.Combine(home, "..", "..", "..", "..", PropertiesFileName),
                     })
            {
                if (File.Exists(candidate))
                {
                    File.Copy(candidate, properties);
                    WriteLine("server: copied " + candidate + " -> " + properties);
                    break;
                }
            }
        }

        Compiere.Adempiere.Boot = new Compiere.Adempiere.ClientBoot
        {
            InstallConnection = InstallConnection,
            EnsureConnection = () => false,
        };
    }

    /// <summary>Installs the PostgreSQL provider from the <c>Connection</c> property (the same steps as the WinForms client).</summary>
    private static void InstallConnection()
    {
        var connection = CConnection.Get();
        if (!string.Equals(connection.GetType(), "PostgreSQL", StringComparison.OrdinalIgnoreCase))
        {
            WriteError("server: connection type '" + connection.GetType() + "' is not supported");
            return;
        }

        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = connection.GetDbHost(),
            Port = connection.GetDbPort(),
            Database = connection.GetDbName(),
            Username = connection.GetDbUid(),
            Password = connection.GetDbPwd(),
        };
        DB.SetConnectionProvider(new ConnectionProvider(Npgsql.NpgsqlFactory.Instance, builder.ConnectionString,
            DbProviderKind.PostgreSql));
    }

    /// <summary>The server's log file (the ported <see cref="CLogFile"/>, Java's <c>AdempiereHome/log/&lt;date&gt;_N.log</c>).</summary>
    private static CLogFile? s_logFile;

    /// <summary>Path of the server log file, or <see langword="null"/> when it could not be created.</summary>
    private static string? s_logPath;

    /// <summary>
    /// Installs the file sink the way the WinForms client does (<c>Adempiere.Diagnostics.InstallLogFile</c>): the ported <see cref="CLogFile"/>
    /// with <c>isClient=false</c> creates <c>&lt;exe&gt;\log\&lt;date&gt;_N.log</c> (Java's server log name) and every <see cref="CLogger"/>
    /// record is published to it.
    /// </summary>
    /// <param name="home">the application folder.</param>
    private static void InstallServerLog(string home)
    {
        try
        {
            CLogMgt.SetLevel(Compiere.Util.LogLevel.Info);
            s_logFile = CLogFile.Get(true, home, isClient: false);
            if (s_logFile is null)
            {
                return;
            }

            s_logPath = s_logFile.GetFileName();
            var target = s_logFile;
            CLogMgt.Sink = record =>
            {
                try
                {
                    target.Publish(record);
                    target.Flush();
                }
                catch (IOException)
                {
                    //	Logging must never break the server.
                }
            };
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("server: cannot create the log file: " + exception.Message);
        }
    }

    /// <summary>Writes a host line to the console and to the server log.</summary>
    /// <param name="line">the line.</param>
    private static void WriteLine(string line)
    {
        Console.Out.WriteLine(line);
        CLogger.GetCLogger(typeof(Program)).Info(line);
    }

    /// <summary>Writes a host error to the console and to the server log.</summary>
    /// <param name="line">the line.</param>
    private static void WriteError(string line)
    {
        Console.Error.WriteLine(line);
        CLogger.GetCLogger(typeof(Program)).Severe(line);
    }

    /// <summary>Flushes and closes the server log file.</summary>
    private static void FlushServerLog()
    {
        try
        {
            s_logFile?.Flush();
            CLogMgt.Sink = null;
        }
        catch (IOException)
        {
            //	Never fail the exit because of logging.
        }
    }

    /// <summary>Client check: calls the four RPCs against a running server (port-only diagnostic).</summary>
    /// <param name="url">the gRPC address.</param>
    /// <returns>0 when every call succeeded.</returns>
    private static async Task<int> Probe(string url)
    {
        //	Cleartext HTTP/2 (h2c) for the local probe.
        AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
        using var channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions
        {
            HttpHandler = new System.Net.Http.SocketsHttpHandler { EnableMultipleHttp2Connections = true },
        });
        var client = new Grpc.AdempiereServer.AdempiereServerClient(channel);
        var status = await client.GetStatusAsync(new StatusRequest());
        WriteLine("probe: status ok=" + status.Ok + " status=[" + status.Status + "] servers=" + status.Servers
                              + " version=" + status.Version + " database=" + status.Database);

        var reset = await client.CacheResetAsync(new CacheResetRequest { Table = string.Empty, RecordId = 0 });
        WriteLine("probe: cacheReset ok=" + reset.Ok + " count=" + reset.Count);

        //	A non-existent process id exercises the process path and must come back as an error, not a crash.
        var run = await client.RunProcessAsync(new RunProcessRequest { ProcessId = 0 });
        WriteLine("probe: runProcess ok=" + run.Ok + " error=" + run.Error + " summary=[" + run.Summary + "]"
                              + " instance=" + run.InstanceId);

        var post = await client.PostImmediateAsync(new PostImmediateRequest { TableId = 0, RecordId = 0 });
        WriteLine("probe: postImmediate ok=" + post.Ok + " result=[" + post.Result + "]");
        return status.Ok && reset.Ok ? 0 : 1;
    }
}
