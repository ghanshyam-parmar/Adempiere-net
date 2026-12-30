using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Server.Api;

/// <summary>An open API session: the context dictionary of a web-service login.</summary>
public sealed class ApiSession
{
    /// <summary>Session token (sent back by the client as <c>?token=</c> or the <c>X-API-Token</c> header).</summary>
    public required string Token { get; init; }

    /// <summary>The Env context of the logged-in user (set with <see cref="Env.SetCtx"/> for each request).</summary>
    public required IDictionary<string, object?> Ctx { get; init; }

    /// <summary>AD_Client_ID.</summary>
    public int ClientId { get; init; }

    /// <summary>AD_Org_ID.</summary>
    public int OrgId { get; init; }

    /// <summary>AD_User_ID.</summary>
    public int UserId { get; init; }

    /// <summary>AD_Role_ID.</summary>
    public int RoleId { get; init; }

    /// <summary>M_Warehouse_ID (0 when none).</summary>
    public int WarehouseId { get; init; }

    /// <summary>AD_Language.</summary>
    public string? Language { get; init; }

    /// <summary>Creation time.</summary>
    public DateTime CreatedAt { get; init; } = DateTime.Now;

    /// <summary>Last request time.</summary>
    public DateTime LastUsed { get; set; } = DateTime.Now;

    /// <summary>The window model loaded by this session (one window at a time - the Java webservice keeps one window per session too).</summary>
    public GridWindow? Window { get; set; }

    /// <summary>The AD_Window_ID of <see cref="Window"/>.</summary>
    public int WindowId { get; set; }

    /// <summary>The WindowNo given to <see cref="Window"/>.</summary>
    public int WindowNo { get; set; }
}

/// <summary>The JSON body of <c>POST /api/v1/login</c> (Java <c>ADLoginRequest</c>: user, pass, lang, ClientID, RoleID, OrgID, WarehouseID, stage).</summary>
public sealed class LoginRequest
{
    /// <summary>User name.</summary>
    public string? User { get; set; }

    /// <summary>Password.</summary>
    public string? Pass { get; set; }

    /// <summary>AD_Language (e.g. <c>en_US</c>).</summary>
    public string? Lang { get; set; }

    /// <summary>AD_Client_ID, 0 = not set.</summary>
    public int ClientID { get; set; }

    /// <summary>AD_Role_ID, 0 = not set.</summary>
    public int RoleID { get; set; }

    /// <summary>AD_Org_ID, 0 = not set.</summary>
    public int OrgID { get; set; }

    /// <summary>M_Warehouse_ID, 0 = not set.</summary>
    public int WarehouseID { get; set; }

    /// <summary>Java stage: 0 = languages, 1 = lists (roles/clients/orgs/warehouses), 2 = login.</summary>
    public int Stage { get; set; }
}

/// <summary>
/// JSON web service of the application server - the .NET counterpart of the Java <c>org.adempiere.webservice</c> module
/// (<c>ADService</c>): login, window metadata and tab data rows.
/// </summary>
/// <remarks>
/// <para><b>Java relation.</b> Java exposes the same contract as SOAP (XFire) with an XML envelope per call and a per-service
/// <c>CompiereService</c> session. The port keeps the fields and the staged login of <c>ADLoginRequest</c>/<c>ADLoginResponse</c>
/// (stage 0 languages, stage 1 role/client/org/warehouse lists, stage 2 login) and returns JSON documents instead of SOAP envelopes; the
/// session is a token instead of one static context per SOAP service instance. <c>ADLoginRequest</c> JSON names are accepted
/// case-insensitively (<c>ClientID</c> or <c>clientId</c>).</para>
/// <para><b>Increment 1</b> (this file): <c>POST /api/v1/login</c>, <c>POST /api/v1/logout</c>, <c>GET /api/v1/window/{windowId}</c>
/// (window + tab metadata), <c>GET /api/v1/window/{windowId}/tab/{tabNo}</c> (read-only tab rows from the ported
/// <see cref="GridTab"/>/<see cref="GridTable"/>). Saving rows, lookups, process execution and the menu document of Java's ADService are
/// not in this increment.</para>
/// <para>The context of a session is the dictionary created for its login (the same values the WinForms login leaves in
/// <c>Env.GetCtx()</c>: #AD_Client_ID, #AD_Org_ID, #AD_User_ID, #AD_Role_ID, #M_Warehouse_ID, #AD_Language, #Date, ...). Each request sets
/// <see cref="Env.SetCtx"/> to that dictionary (the ported Env context is AsyncLocal) and restores the previous context afterwards.</para>
/// </remarks>
public static partial class WebApi
{
    private static readonly ConcurrentDictionary<string, ApiSession> Sessions = new(StringComparer.Ordinal);
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Maps the JSON endpoints on the application builder.</summary>
    /// <param name="app">the web application.</param>
    public static void Map(Microsoft.AspNetCore.Builder.WebApplication app)
    {
        _ = app.MapGet("/api/v1", () => Results.Json(new
        {
            name = "ADempiere .NET web service",
            increment = 8,
            endpoints = new[]
            {
                "POST /api/v1/login    {user, pass, lang, ClientID, RoleID, OrgID, WarehouseID, stage}",
                "POST /api/v1/logout   {token}",
                "GET  /api/v1/window/{windowId}?token=...",
                "GET  /api/v1/window/{windowId}/tab/{tabNo}?token=...&start=0&count=100",
                "GET  /api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}?token=...   (recordId = the keyId from the tab rows)",
                "POST /api/v1/window/{windowId}/tab/{tabNo}/row            {values:{COLUMN:value}}  (new row + save)",
                "PUT  /api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}  {values:{COLUMN:value}}  (change + save)",
                "DELETE /api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}",
                "POST /api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}/ignore",
                "GET  /api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}/lookup/{columnName}?query=...&limit=100  (lookup values / search)",
                "GET  /api/v1/menu?token=...    (menu tree of the logged-in role, Java ADService.getADMenu)",
                "GET  /api/v1/process/{processId}?token=...           (process definition + parameters, Java getProcessParams)",
                "POST /api/v1/process/{processId}?token=...   {recordId, tableId, parameters:{NAME:value}}  (Java runProcess)",
                "GET  /api/v1/model/{tableName}/{recordId}?token=...            (Java ModelADService.readData)",
                "GET  /api/v1/model/{tableName}?where=...&limit=100&offset=0  (ModelADService.queryData / getList)",
                "POST /api/v1/model/{tableName}              {values:{COLUMN:value}}  (ModelADService.createData)",
                "PUT  /api/v1/model/{tableName}/{recordId}   {values:{COLUMN:value}}  (ModelADService.updateData)",
                "DELETE /api/v1/model/{tableName}/{recordId}                     (ModelADService.deleteData)",
                "POST /api/v1/model/{tableName}/{recordId}/docaction   {docAction:CO}  (ModelADService.setDocAction)",
                "GET  /api/v1/externalsales/version, POST /api/v1/externalsales/{products|productsplus|orders}  (ExternalSales stub - Java is a TODO stub too)",
                "GET  /api/v1/acctviewer/options?token=...   (account viewer pick lists: schemas, posting types, tables, organisations, filter/sort columns)",
                "POST /api/v1/acctviewer/query?token=...     {C_AcctSchema_ID, PostingType, AD_Org_ID, DateFrom, DateTo, where[], sortBy1..4, group1..4, display*, start, count}  (account viewer Fact_Acct query)",
                "GET  /api/v1/session?token=...",
            },
        }));
        _ = app.MapPost("/api/v1/login", Login);
        _ = app.MapPost("/api/v1/logout", Logout);
        _ = app.MapGet("/api/v1/session", (HttpRequest request) =>
        {
            var session = FindSession(request);
            return session is null
                ? Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401)
                : Results.Json(new
                {
                    status = 0,
                    session.ClientId, session.OrgId, session.UserId, session.RoleId, session.WarehouseId, session.Language,
                    session.CreatedAt, session.LastUsed,
                });
        });
        _ = app.MapGet("/api/v1/window/{windowId}", GetWindow);
        _ = app.MapGet("/api/v1/window/{windowId}/tab/{tabNo}", GetTab);
        _ = app.MapGet("/api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}", GetRecord);
        _ = app.MapPost("/api/v1/window/{windowId}/tab/{tabNo}/row", AddRow);
        _ = app.MapPut("/api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}", UpdateRecord);
        _ = app.MapDelete("/api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}", DeleteRecord);
        _ = app.MapPost("/api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}/ignore", IgnoreRecord);
        _ = app.MapGet("/api/v1/window/{windowId}/tab/{tabNo}/record/{recordId}/lookup/{columnName}", GetLookup);
        _ = app.MapGet("/api/v1/menu", GetMenu);
        _ = app.MapGet("/api/v1/process/{processId}", GetProcess);
        _ = app.MapPost("/api/v1/process/{processId}", RunProcess);
        _ = app.MapGet("/api/v1/model/{tableName}", QueryModel);
        _ = app.MapGet("/api/v1/model/{tableName}/{recordId}", GetModel);
        _ = app.MapPost("/api/v1/model/{tableName}", CreateModel);
        _ = app.MapPut("/api/v1/model/{tableName}/{recordId}", UpdateModel);
        _ = app.MapDelete("/api/v1/model/{tableName}/{recordId}", DeleteModel);

        //	ExternalSales (Openbravo POS interface). Java's ExternalSalesImpl is a TODO stub: uploadOrders / getProductsCatalog /
        //	getProductsPlusCatalog return empty response documents and authenticate() always throws "Security not implemented yet".
        //	The port exposes the same stub contract (empty results, token required) instead of inventing logic Java does not have.
        _ = app.MapGet("/api/v1/externalsales/version", (Microsoft.AspNetCore.Http.HttpRequest request) =>
            FindSession(request) is null
                ? Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401)
                : Results.Json(new { status = 0, version = "0.1.0" }));
        _ = app.MapPost("/api/v1/externalsales/products", (Microsoft.AspNetCore.Http.HttpRequest request) => ExternalSalesStub(request, "getProductsCatalog"));
        _ = app.MapPost("/api/v1/externalsales/productsplus", (Microsoft.AspNetCore.Http.HttpRequest request) => ExternalSalesStub(request, "getProductsPlusCatalog"));
        _ = app.MapPost("/api/v1/externalsales/orders", (Microsoft.AspNetCore.Http.HttpRequest request) => ExternalSalesStub(request, "uploadOrders"));
        _ = app.MapPost("/api/v1/model/{tableName}/{recordId}/docaction", SetDocAction);

        //	Diagnostic (type names only): how MTable resolves the model class and what GetPO returns.
        _ = app.MapGet("/api/v1/diag", () =>
        {
            var orderTable = MTable.Get(Env.GetCtx(), "C_Order");
            var orderPo = orderTable?.GetPO(50055, null);
            return Results.Json(new
            {
                cOrderClass = MTable.GetClass("C_Order")?.FullName,
                cOrderPoType = orderPo?.GetType().FullName,
                cOrderPoIsDocAction = orderPo is Compiere.Process.DocAction,
                cBPartnerClass = MTable.GetClass("C_BPartner")?.FullName,
                mOrderDocAction = typeof(Compiere.Model.Documents.MOrder).GetInterfaces().Any(i => i.Name == "DocAction"),
            });
        });

        //	Account viewer (ported WAcctViewerData): options + Fact_Acct query for the SPA's Account Viewer screen.
        MapAcctViewer(app);
    }

    /// <summary>The staged login (Java <c>ADService.login(ADLoginRequestDocument)</c>).</summary>
    /// <param name="request">the HTTP request.</param>
    /// <returns>the JSON result.</returns>
    public static async Task<IResult> Login(Microsoft.AspNetCore.Http.HttpRequest request)
    {
        LoginRequest? body;
        try
        {
            body = await JsonSerializer.DeserializeAsync<LoginRequest>(request.Body, Json);
        }
        catch (Exception exception)
        {
            return Results.Json(new { status = -1, message = "Invalid JSON: " + exception.Message }, statusCode: 400);
        }

        if (body is null)
        {
            return Results.Json(new { status = -1, message = "Empty request" }, statusCode: 400);
        }

        var ctx = new Dictionary<string, object?>(StringComparer.Ordinal);
        Env.SetCtx(ctx);

        //	Stage 0: possible translations (Java: for every Language add key=AD_Language, val=name).
        if (body.Stage == 0)
        {
            return Results.Json(new { status = 0, langs = Languages() });
        }

        try
        {
            var login = new Login(ctx);
            var roles = login.GetRoles(body.User, body.Pass);
            if (roles is null || roles.Length == 0)
            {
                return Results.Json(new { status = -1, message = "@UserPwdError@" });
            }

            if (body.Stage == 1)
            {
                //	Java ADServiceImpl.login stage 1: default the first role/client/org and return the lists of the level below.
                var roleId = body.RoleID > 0 ? body.RoleID : roles[0].Key;
                KeyNamePair[]? clients = roleId > 0 ? login.GetClients(new KeyNamePair(roleId, string.Empty)) : null;
                var clientId = body.ClientID > 0 ? body.ClientID : clients is { Length: > 0 } ? clients[0].Key : 0;
                KeyNamePair[]? orgs = clientId > 0 ? login.GetOrgs(new KeyNamePair(clientId, string.Empty)) : null;
                var orgId = body.OrgID > 0 ? body.OrgID : orgs is { Length: > 0 } ? orgs[0].Key : 0;
                KeyNamePair[]? warehouses = orgId > 0 ? login.GetWarehouses(new KeyNamePair(orgId, string.Empty)) : null;
                return Results.Json(new
                {
                    status = 0,
                    roles = Values(roles),
                    clients = Values(clients),
                    orgs = Values(orgs),
                    warehouses = Values(warehouses),
                    langs = Languages(),
                });
            }

            if (body.Stage != 2)
            {
                return Results.Json(new { status = -1, message = "Unknown login stage " + body.Stage });
            }

            //	Stage 2: login with the selected role/client/org/warehouse (Java: validateLogin then CompiereService.login).
            var role = new KeyNamePair(body.RoleID, string.Empty);
            var validateError = login.ValidateLogin(role);
            if (!string.IsNullOrEmpty(validateError))
            {
                return Results.Json(new { status = -1, message = validateError });
            }

            var clientPairs = login.GetClients(role);
            if (clientPairs is null || clientPairs.Length == 0)
            {
                return Results.Json(new { status = -1, message = "@NoClient@" });
            }

            Env.SetContext(ctx, "#AD_Client_ID", body.ClientID);
            var orgPairs = login.GetOrgs(new KeyNamePair(body.ClientID, string.Empty));
            if (orgPairs is null || orgPairs.Length == 0)
            {
                return Results.Json(new { status = -1, message = "@NoOrg@" });
            }

            var org = new KeyNamePair(body.OrgID, string.Empty);
            var warehousePairs = login.GetWarehouses(org);
            KeyNamePair? warehouse = null;
            if (warehousePairs is { Length: > 0 })
            {
                warehouse = body.WarehouseID > 0
                    ? Array.Find(warehousePairs, pair => pair.Key == body.WarehouseID)
                    : warehousePairs[0];
            }

            var language = string.IsNullOrEmpty(body.Lang) ? "en_US" : body.Lang!;
            Env.SetContext(ctx, Env.LANGUAGE, language);
            var preferencesMessage = login.LoadPreferences(org, warehouse, DateTime.Now, string.Empty);

            var token = Guid.NewGuid().ToString("N");
            var session = new ApiSession
            {
                Token = token,
                Ctx = ctx,
                ClientId = body.ClientID,
                OrgId = body.OrgID,
                UserId = Env.GetAD_User_ID(ctx),
                RoleId = body.RoleID,
                WarehouseId = warehouse?.Key ?? 0,
                Language = language,
            };
            Sessions[token] = session;
            return Results.Json(new
            {
                status = 0,
                token,
                userId = session.UserId,
                roleId = session.RoleId,
                clientId = session.ClientId,
                orgId = session.OrgId,
                warehouseId = session.WarehouseId,
                lang = language,
                message = preferencesMessage,
            });
        }
        catch (Exception exception)
        {
            return Results.Json(new { status = -1, message = exception.Message });
        }
    }

    /// <summary>Removes a session (Java: the user logs out of the service context).</summary>
    /// <param name="request">the HTTP request (token in the query or the X-API-Token header, or in the body).</param>
    /// <returns>the JSON result.</returns>
    public static async Task<IResult> Logout(Microsoft.AspNetCore.Http.HttpRequest request)
    {
        var token = TokenOf(request);
        if (token is null && request.Body.CanRead)
        {
            try
            {
                using var document = await JsonDocument.ParseAsync(request.Body);
                if (document.RootElement.TryGetProperty("token", out var tokenElement))
                {
                    token = tokenElement.GetString();
                }
            }
            catch (JsonException)
            {
                //	no body - the token then has to come from the query/header.
            }
        }

        if (token is null || !Sessions.TryRemove(token, out var session))
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        session.Window?.Dispose();
        return Results.Json(new { status = 0 });
    }

    /// <summary>Window metadata: name, description and the tabs (Java ADService.getADWindow, reduced to the metadata).</summary>
    /// <param name="request">the HTTP request.</param>
    /// <param name="windowId">the AD_Window_ID.</param>
    /// <returns>the JSON result.</returns>
    public static IResult GetWindow(Microsoft.AspNetCore.Http.HttpRequest request, int windowId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var window = EnsureWindow(session, windowId);
            if (window is null)
            {
                return Results.Json(new { status = -1, message = "Window not found: " + windowId }, statusCode: 404);
            }

            var tabs = new List<object>();
            for (var index = 0; index < window.GetTabCount(); index++)
            {
                var tab = window.GetTab(index);
                if (tab is null)
                {
                    continue;
                }

                tabs.Add(new
                {
                    index,
                    tabNo = tab.GetTabNo(),
                    name = tab.GetName(),
                    description = tab.GetDescription(),
                    tableName = tab.GetTableName(),
                    tabLevel = tab.GetTabLevel(),
                    keyColumn = tab.GetKeyColumnName(),
                });
            }

            return Results.Json(new
            {
                status = 0,
                windowId,
                name = window.GetName(),
                description = window.GetDescription(),
                tabs,
            });
        });
    }

    /// <summary>Tab rows (Java ADService.getWindowTabData, reduced to the read-only rows of the ported GridTab/GridTable).</summary>
    /// <param name="request">the HTTP request (start, count).</param>
    /// <param name="windowId">the AD_Window_ID.</param>
    /// <param name="tabNo">the zero-based tab index (the Java WindowNo/TabNo addressing of getWindowTabData).</param>
    /// <returns>the JSON result.</returns>
    public static IResult GetTab(Microsoft.AspNetCore.Http.HttpRequest request, int windowId, int tabNo)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var window = EnsureWindow(session, windowId);
            if (window is null)
            {
                return Results.Json(new { status = -1, message = "Window not found: " + windowId }, statusCode: 404);
            }

            if (tabNo < 0 || tabNo >= window.GetTabCount())
            {
                return Results.Json(new { status = -1, message = "Tab not found: " + tabNo }, statusCode: 404);
            }

            window.InitTab(tabNo);
            var tab = window.GetTab(tabNo);
            if (tab is null)
            {
                return Results.Json(new { status = -1, message = "Tab not initialised: " + tabNo }, statusCode: 500);
            }

            tab.Query(false, 0, 0);
            var table = tab.GetTableModel();
            var rowCount = table.GetRowCount();
            var columnCount = table.GetFieldCount();
            var start = ReadInt(request, "start", 0);
            var count = ReadInt(request, "count", 100);
            if (start < 0)
            {
                start = 0;
            }

            if (count <= 0 || count > 1000)
            {
                count = 100;
            }

            var columns = new List<object>();
            for (var col = 0; col < columnCount; col++)
            {
                var field = table.GetField(col);
                if (field is null)
                {
                    continue;
                }

                columns.Add(new
                {
                    columnName = field.GetColumnName(),
                    header = field.GetHeader(),
                    displayType = field.GetDisplayType(),
                    displayed = field.IsDisplayed(),
                    readOnly = field.IsReadOnly(),
                });
            }

            var rows = new List<object>();
            var end = Math.Min(rowCount, start + count);
            for (var row = start; row < end; row++)
            {
                var values = new Dictionary<string, object?>(StringComparer.Ordinal);
                for (var col = 0; col < columnCount; col++)
                {
                    var field = table.GetField(col);
                    if (field is null)
                    {
                        continue;
                    }

                    var value = table.GetValueAt(row, col);
                    string? text;
                    if (value is null)
                    {
                        text = null;
                    }
                    else if (DisplayType.IsLookup(field.GetDisplayType()))
                    {
                        text = field.GetLookup()?.GetDisplay(value)
                               ?? Convert.ToString(value, CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        text = Convert.ToString(value, CultureInfo.InvariantCulture);
                    }

                    values[field.GetColumnName()] = text;
                }

                rows.Add(new { row = start + rows.Count, keyId = table.GetKeyID(row), values });
            }

            return Results.Json(new
            {
                status = 0,
                windowId,
                tabNo = tab.GetTabNo(),
                name = tab.GetName(),
                tableName = tab.GetTableName(),
                rowCount,
                start,
                count = rows.Count,
                columns,
                rows,
            });
        });
    }

    /// <summary>Single record (Java ADService.getDataRow), addressed by its key id.</summary>
    public static IResult GetRecord(Microsoft.AspNetCore.Http.HttpRequest request, int windowId, int tabNo, int recordId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var (tab, table, error) = LoadTab(session, windowId, tabNo);
            if (error is not null)
            {
                return error;
            }

            var row = FindRow(table!, recordId);
            if (row < 0)
            {
                return Results.Json(new { status = -1, message = "Record not found: " + recordId }, statusCode: 404);
            }

            return Results.Json(new
            {
                status = 0,
                windowId,
                tabNo = tab!.GetTabNo(),
                row,
                keyId = recordId,
                values = DescribeRow(table!, row),
            });
        });
    }

    /// <summary>New record with optional values (Java ADService.addNewDataRow + saveDataRow): the record is saved like the UI's save button.</summary>
    public static async Task<IResult> AddRow(Microsoft.AspNetCore.Http.HttpRequest request, int windowId, int tabNo)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        var parsed = await ReadValues(request);
        if (parsed.error is not null)
        {
            return parsed.error!;
        }

        return InContext(session, () =>
        {
            var (tab, _, error) = LoadTab(session, windowId, tabNo);
            if (error is not null)
            {
                return error;
            }

            CLogger.ResetLast();
            if (!tab!.DataNew(false))
            {
                return Failed(false, CLogger.RetrieveErrorString("Cannot create a new row"), 0, 0);
            }

            var setError = ApplyValues(tab, parsed.values!);
            if (setError is not null)
            {
                return Failed(false, setError, tab.GetCurrentRow(), tab.GetRecord_ID());
            }

            var saved = tab.DataSave(true);
            var message = saved ? string.Empty : CLogger.RetrieveErrorString("Save failed");
            var row = tab.GetCurrentRow();
            return saved
                ? Success(row, tab.GetRecord_ID(), DescribeRow(tab.GetTableModel(), row))
                : Failed(saved, message, row, tab.GetRecord_ID());
        });
    }

    /// <summary>Sets values on a record and saves it (Java ADService.updateDataRow + saveDataRow); addressed by key id.</summary>
    public static async Task<IResult> UpdateRecord(Microsoft.AspNetCore.Http.HttpRequest request, int windowId, int tabNo, int recordId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        var parsed = await ReadValues(request);
        if (parsed.error is not null)
        {
            return parsed.error!;
        }

        return InContext(session, () =>
        {
            var (tab, table, error) = LoadTab(session, windowId, tabNo);
            if (error is not null)
            {
                return error;
            }

            var row = FindRow(table!, recordId);
            if (row < 0)
            {
                return Results.Json(new { status = -1, message = "Record not found: " + recordId }, statusCode: 404);
            }

            tab!.SetCurrentRow(row);
            if (tab.GetCurrentRow() != row)
            {
                return Results.Json(new { status = -1, message = "Record not reachable: " + recordId }, statusCode: 409);
            }

            CLogger.ResetLast();
            var setError = ApplyValues(tab, parsed.values!);
            if (setError is not null)
            {
                return Failed(false, setError, row, recordId);
            }

            var saved = tab.DataSave(true);
            var message = saved ? string.Empty : CLogger.RetrieveErrorString("Save failed");
            var current = tab.GetCurrentRow();
            return saved
                ? Success(current, tab.GetRecord_ID(), DescribeRow(tab.GetTableModel(), current))
                : Failed(saved, message, current, tab.GetRecord_ID());
        });
    }

    /// <summary>Deletes a record (Java ADService.deleteDataRow); addressed by key id.</summary>
    public static IResult DeleteRecord(Microsoft.AspNetCore.Http.HttpRequest request, int windowId, int tabNo, int recordId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var (tab, table, error) = LoadTab(session, windowId, tabNo);
            if (error is not null)
            {
                return error;
            }

            var row = FindRow(table!, recordId);
            if (row < 0)
            {
                return Results.Json(new { status = -1, message = "Record not found: " + recordId }, statusCode: 404);
            }

            tab!.SetCurrentRow(row);
            CLogger.ResetLast();
            var deleted = tab.DataDelete();
            return deleted
                ? Results.Json(new { status = 0, deleted, message = string.Empty, keyId = recordId, rowCount = GetTabRowCount(tab) })
                : Failed(false, CLogger.RetrieveErrorString("Delete failed"), tab.GetCurrentRow(), recordId);
        });
    }

    /// <summary>Discards the changed values of a record (Java ADService.ignoreDataRow); addressed by key id.</summary>
    public static IResult IgnoreRecord(Microsoft.AspNetCore.Http.HttpRequest request, int windowId, int tabNo, int recordId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var (tab, table, error) = LoadTab(session, windowId, tabNo);
            if (error is not null)
            {
                return error;
            }

            var row = FindRow(table!, recordId);
            if (row < 0)
            {
                return Results.Json(new { status = -1, message = "Record not found: " + recordId }, statusCode: 404);
            }

            tab!.SetCurrentRow(row);
            tab.DataIgnore();
            return Results.Json(new { status = 0, message = string.Empty, row });
        });
    }

    /// <summary>
    /// Lookup values of a column for a record (Java ADService.getLookupData) with an optional text filter (the port's
    /// getLookupSearchData: the loaded values are filtered by the query text). Entries are LookupValue pairs {key, val}.
    /// </summary>
    public static IResult GetLookup(Microsoft.AspNetCore.Http.HttpRequest request, int windowId, int tabNo, int recordId, string columnName)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var (tab, table, error) = LoadTab(session, windowId, tabNo);
            if (error is not null)
            {
                return error;
            }

            var row = FindRow(table!, recordId);
            if (row < 0)
            {
                return Results.Json(new { status = -1, message = "Record not found: " + recordId }, statusCode: 404);
            }

            var field = tab!.GetField(columnName);
            if (field is null)
            {
                return Results.Json(new { status = -1, message = "Column not found: " + columnName }, statusCode: 404);
            }

            var lookup = field.GetLookup();
            if (lookup is null)
            {
                return Results.Json(new { status = -1, message = "Column has no lookup: " + columnName }, statusCode: 400);
            }

            var current = tab.GetValue(row, columnName);
            var display = current is null ? null : lookup.GetDisplay(current);
            var query = request.Query["query"].FirstOrDefault();
            var limit = ReadInt(request, "limit", 100);
            if (limit <= 0 || limit > 1000)
            {
                limit = 100;
            }

            var entries = new List<object>();
            var data = lookup.GetData(true, false, false, false);
            foreach (var item in data)
            {
                if (item is not NamePair pair)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(query)
                    && (pair.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                        && (pair.GetID() ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0))
                {
                    continue;
                }

                entries.Add(new { key = pair.GetID(), val = pair.Name });
            }

            var total = entries.Count;
            if (entries.Count > limit)
            {
                entries = entries.GetRange(0, limit);
            }

            return Results.Json(new
            {
                status = 0,
                column = columnName,
                value = current is null ? null : Convert.ToString(current, CultureInfo.InvariantCulture),
                display,
                total,
                count = entries.Count,
                entries,
            });
        });
    }

    /// <summary>
    /// Menu tree of the logged-in role (Java ADService.getADMenu): the menu tree id comes from the role/client info
    /// (COALESCE(AD_Role.AD_Tree_Menu_ID, AD_ClientInfo.AD_Tree_Menu_ID), fallback 10), tasks/workbenches/workflows and the
    /// "Reset Cache" node 383 are pruned as Java does, the empty summaries are trimmed; nodes carry name/description/AD_Menu_ID/type.
    /// </summary>
    public static IResult GetMenu(Microsoft.AspNetCore.Http.HttpRequest request)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var roleId = Env.GetContextAsInt(session.Ctx, "#AD_Role_ID");
            var treeId = DB.GetSQLValue(null,
                "SELECT COALESCE(r.AD_Tree_Menu_ID, ci.AD_Tree_Menu_ID)"
                + " FROM AD_ClientInfo ci INNER JOIN AD_Role r ON (ci.AD_Client_ID=r.AD_Client_ID)"
                + " WHERE AD_Role_ID=?", roleId);
            if (treeId <= 0)
            {
                treeId = 10;
            }

            var tree = new MTree(session.Ctx, treeId, false, null);
            var root = tree.GetRoot();
            if (root is null)
            {
                return Results.Json(new { status = -1, message = "Menu tree not found: " + treeId }, statusCode: 404);
            }

            foreach (var node in root.PreorderEnumeration().ToList())
            {
                if (ReferenceEquals(node, root))
                {
                    continue;
                }

                //	Java: tasks/workbenches/workflows and the Reset Cache node are not part of the web menu.
                if (node.IsTask() || node.IsWorkbench() || node.IsWorkFlow() || node.GetNode_ID() == 383)
                {
                    node.RemoveFromParent();
                }
            }

            tree.TrimTree();
            return Results.Json(new { status = 0, name = "Menu", type = "Summary", treeId, items = BuildMenuItems(root) });
        });
    }

    /// <summary>Nested ADMenuItem documents (name, description, adMenuID, type, items) of a tree node's children.</summary>
    private static List<object> BuildMenuItems(MTreeNode parent)
    {
        var items = new List<object>();
        foreach (var child in parent.GetChildren())
        {
            var type = child.IsWindow() ? "Window"
                : child.IsForm() ? "Form"
                : child.IsReport() ? "Report"
                : child.IsProcess() ? "Process"
                : child.IsSummary() ? "Summary"
                : child.IsTask() ? "Task"
                : child.IsWorkbench() ? "Workbench"
                : child.IsWorkFlow() ? "Workbench"
                : string.Empty;
            //	The menu node's AD_Menu row gives the target (the web client needs the window/process id to open the entry).
            var menu = MMenu.GetFromId(Env.GetCtx(), child.GetNode_ID());
            items.Add(new
            {
                name = child.Name,
                description = child.GetDescription(),
                adMenuID = child.GetNode_ID(),
                type,
                action = menu?.Action ?? string.Empty,
                windowId = menu?.AD_Window_ID ?? 0,
                processId = menu?.AD_Process_ID ?? 0,
                workflowId = menu?.AD_Workflow_ID ?? 0,
                formId = menu?.AD_Form_ID ?? 0,
                taskId = menu?.AD_Task_ID ?? 0,
                browseId = menu?.AD_Browse_ID ?? 0,
                items = BuildMenuItems(child),
            });
        }

        return items;
    }

    /// <summary>Process definition and its parameters (Java ADService.getProcessParams / Process.getProcessParams).</summary>
    public static IResult GetProcess(Microsoft.AspNetCore.Http.HttpRequest request, int processId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var process = MProcess.Get(session.Ctx, processId);
            if (process is null)
            {
                return Results.Json(new { status = -1, message = "Process not found: " + processId }, statusCode: 404);
            }

            var parameters = new List<object>();
            foreach (var parameter in process.GetParametersAsList())
            {
                parameters.Add(new
                {
                    columnName = parameter.ColumnName,
                    name = parameter.Name,
                    description = parameter.Description,
                    mandatory = parameter.IsMandatory == "Y",
                    isRange = parameter.IsRange == "Y",
                    referenceId = parameter.AD_Reference_ID,
                    defaultValue = parameter.DefaultValue,
                    fieldLength = parameter.FieldLength,
                });
            }

            return Results.Json(new
            {
                status = 0,
                processId = process.AD_Process_ID,
                name = process.Name,
                description = process.Description,
                isReport = process.IsReport == "Y",
                isJavaProcess = process.IsJavaProcess(),
                workflowId = process.AD_Workflow_ID,
                parameters,
            });
        });
    }

    /// <summary>
    /// Runs a process (Java ADService.runProcess): ProcessInfo for the process, the optional record (tableId/recordId) and the
    /// JSON parameters, started through the ported ServerProcessCtl on its own transaction; the summary/log/instance id are returned.
    /// </summary>
    public static async Task<IResult> RunProcess(Microsoft.AspNetCore.Http.HttpRequest request, int processId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        var tableId = 0;
        var recordId = 0;
        var parameters = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("tableId", out var tableElement) && tableElement.TryGetInt32(out var tableValue))
                {
                    tableId = tableValue;
                }

                if (root.TryGetProperty("recordId", out var recordElement) && recordElement.TryGetInt32(out var recordValue))
                {
                    recordId = recordValue;
                }

                if (root.TryGetProperty("parameters", out var parametersElement) && parametersElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var property in parametersElement.EnumerateObject())
                    {
                        parameters[property.Name] = property.Value.Clone();
                    }
                }
            }
        }
        catch (JsonException exception)
        {
            return Results.Json(new { status = -1, message = "Invalid JSON: " + exception.Message }, statusCode: 400);
        }

        return InContext(session, () =>
        {
            var process = MProcess.Get(session.Ctx, processId);
            if (process is null)
            {
                return Results.Json(new { status = -1, message = "Process not found: " + processId }, statusCode: 404);
            }

            //	managedTransaction: false - the API owns the transaction (commit/rollback below), exactly like the scheduler's process run.
            var processInfo = new ProcessInfo(process.Name, processId, tableId, recordId, managedTransaction: false);
            processInfo.SetAD_User_ID(Env.GetAD_User_ID(session.Ctx));
            processInfo.SetAD_Client_ID(Env.GetAD_Client_ID(session.Ctx));
            foreach (var pair in parameters)
            {
                var parameter = process.GetParameter(pair.Key);
                if (parameter is null)
                {
                    return Results.Json(new { status = -1, message = "Unknown process parameter: " + pair.Key }, statusCode: 400);
                }

                processInfo.AddParameter(pair.Key, ConvertProcessValue(parameter, pair.Value), null);
            }

            var transactionName = Trx.CreateTrxName("WebApi");
            var transaction = Trx.Get(transactionName, createNew: true);
            if (transaction is null)
            {
                return Results.Json(new { status = -1, message = "Could not create the process transaction" }, statusCode: 500);
            }

            try
            {
                _ = ServerProcessCtl.Process(null, processInfo, transaction);
                transaction.Commit();
            }
            catch (Exception exception)
            {
                transaction.Rollback();
                return Results.Json(new { status = -1, error = true, message = exception.Message, processId });
            }
            finally
            {
                transaction.Close();
            }

            var failed = processInfo.IsError();
            return Results.Json(new
            {
                status = failed ? -1 : 0,
                error = failed,
                processId,
                instanceId = processInfo.GetAD_PInstance_ID(),
                summary = processInfo.GetSummary() ?? string.Empty,
                log = processInfo.GetLogInfo(),
            });
        });
    }

    /// <summary>Converts a JSON parameter value to the process parameter's reference type.</summary>
    private static object? ConvertProcessValue(MProcessPara parameter, JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null || element.ValueKind == JsonValueKind.Undefined)
        {
            return null;
        }

        var referenceId = parameter.AD_Reference_ID;
        if (element.ValueKind == JsonValueKind.True || element.ValueKind == JsonValueKind.False)
        {
            return element.GetBoolean() ? "Y" : "N";
        }

        if (element.ValueKind == JsonValueKind.Number)
        {
            if (referenceId is 11 or 13)
            {
                return element.TryGetInt32(out var integer) ? integer : (int)element.GetDecimal();
            }

            if (referenceId is 12 or 22 or 29)
            {
                return element.GetDecimal();
            }

            return element.GetRawText();
        }

        var text = element.GetString();
        if (text is null)
        {
            return null;
        }

        if (referenceId is 11 or 13)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer) ? integer : text;
        }

        if (referenceId is 12 or 22 or 29)
        {
            return decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var number) ? number : text;
        }

        if (referenceId is 15 or 16)
        {
            return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : text;
        }

        return text;
    }

    /// <summary>Model CRUD read (Java ModelADService.readData): one record by table name and key id, all columns as text.</summary>
    public static IResult GetModel(Microsoft.AspNetCore.Http.HttpRequest request, string tableName, int recordId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var table = MTable.Get(session.Ctx, tableName);
            if (table is null)
            {
                return Results.Json(new { status = -1, message = "Table not found: " + tableName }, statusCode: 404);
            }

            var po = RecordExists(table, recordId) ? table.GetPO(recordId, null) : null;
            if (po is null)
            {
                return Results.Json(new { status = -1, message = "Record not found: " + tableName + "/" + recordId }, statusCode: 404);
            }

            return Results.Json(new { status = 0, tableName, recordId, values = DescribePO(po) });
        });
    }

    /// <summary>
    /// Model CRUD query (Java ModelADService.queryData / getList): the table's PO rows matching the where clause (admin API - the clause is
    /// passed to SQL as Java does), limited/offset.
    /// </summary>
    public static IResult QueryModel(Microsoft.AspNetCore.Http.HttpRequest request, string tableName)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var table = MTable.Get(session.Ctx, tableName);
            if (table is null)
            {
                return Results.Json(new { status = -1, message = "Table not found: " + tableName }, statusCode: 404);
            }

            var where = request.Query["where"].FirstOrDefault() ?? string.Empty;
            var limit = ReadInt(request, "limit", 100);
            if (limit <= 0 || limit > 1000)
            {
                limit = 100;
            }

            var offset = ReadInt(request, "offset", 0);
            if (offset < 0)
            {
                offset = 0;
            }

            var rows = new List<object>();
            //	Query.List<PO>() needs the generic PO's data-reader constructor (it has none in the port); the ids + MTable.GetPO path
            //	returns the generated PO class instances (the same objects Java's Query.list() builds through MTable.getPO(rs)).
            var ids = new Query(session.Ctx, tableName, where, null).SetLimit(limit, offset).SetOnlyActiveRecords(false).GetIDsAsList();
            //	GetIDsAsList does not apply the limit/offset (Java's query.getIDsAsList is the same); the API pages the ids.
            foreach (var id in ids.Skip(offset).Take(limit))
            {
                var po = table.GetPO(id, null);
                if (po is not null)
                {
                    rows.Add(new { id = po.GetID(), values = DescribePO(po) });
                }
            }

            return Results.Json(new { status = 0, tableName, count = rows.Count, rows });
        });
    }

    /// <summary>Model CRUD create (Java ModelADService.createData): new PO of the table, values set, SaveEx.</summary>
    public static async Task<IResult> CreateModel(Microsoft.AspNetCore.Http.HttpRequest request, string tableName)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        var parsed = await ReadValues(request);
        if (parsed.error is not null)
        {
            return parsed.error!;
        }

        return InContext(session, () =>
        {
            var table = MTable.Get(session.Ctx, tableName);
            if (table is null)
            {
                return Results.Json(new { status = -1, message = "Table not found: " + tableName }, statusCode: 404);
            }

            return SaveModel(table.GetPO(0, null), parsed.values!, tableName);
        });
    }

    /// <summary>Model CRUD update (Java ModelADService.updateData): the record's PO, values set, SaveEx.</summary>
    public static async Task<IResult> UpdateModel(Microsoft.AspNetCore.Http.HttpRequest request, string tableName, int recordId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        var parsed = await ReadValues(request);
        if (parsed.error is not null)
        {
            return parsed.error!;
        }

        return InContext(session, () =>
        {
            var table = MTable.Get(session.Ctx, tableName);
            if (table is null)
            {
                return Results.Json(new { status = -1, message = "Table not found: " + tableName }, statusCode: 404);
            }

            var po = RecordExists(table, recordId) ? table.GetPO(recordId, null) : null;
            if (po is null)
            {
                return Results.Json(new { status = -1, message = "Record not found: " + tableName + "/" + recordId }, statusCode: 404);
            }

            return SaveModel(po, parsed.values!, tableName);
        });
    }

    /// <summary>Model CRUD delete (Java ModelADService.deleteData).</summary>
    public static IResult DeleteModel(Microsoft.AspNetCore.Http.HttpRequest request, string tableName, int recordId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var table = MTable.Get(session.Ctx, tableName);
            if (table is null)
            {
                return Results.Json(new { status = -1, message = "Table not found: " + tableName }, statusCode: 404);
            }

            var po = RecordExists(table, recordId) ? table.GetPO(recordId, null) : null;
            if (po is null)
            {
                return Results.Json(new { status = -1, message = "Record not found: " + tableName + "/" + recordId }, statusCode: 404);
            }

            try
            {
                CLogger.ResetLast();
                var deleted = po.Delete(true);
                return deleted
                    ? Results.Json(new { status = 0, deleted = true, tableName, recordId })
                    : Results.Json(new { status = -1, deleted = false, message = CLogger.RetrieveErrorString("Delete failed"), tableName, recordId });
            }
            catch (Exception exception)
            {
                return Results.Json(new { status = -1, deleted = false, message = exception.Message, tableName, recordId });
            }
        });
    }

    /// <summary>
    /// Whether the record exists. The generated PO constructor with an id keeps the id even when nothing was loaded (all values empty),
    /// so existence is checked with the table's single key column first (the port's PO has no "loaded" flag).
    /// </summary>
    private static bool RecordExists(MTable table, int recordId)
    {
        var keys = table.GetKeyColumns();
        if (recordId <= 0 || keys.Length != 1)
        {
            return false;
        }

        return DB.GetSQLValue(null, "SELECT COUNT(*) FROM " + table.GetTableName() + " WHERE " + keys[0] + "=?", recordId) > 0;
    }

    private static IResult SaveModel(PO? po, Dictionary<string, JsonElement> values, string tableName)
    {
        if (po is null)
        {
            return Results.Json(new { status = -1, message = "Cannot create a PO for " + tableName }, statusCode: 500);
        }

        var info = POInfo.GetPOInfo(Env.GetCtx(), po.Get_Table_ID());
        foreach (var pair in values)
        {
            var index = po.GetColumnIndex(pair.Key);
            if (index < 0)
            {
                return Results.Json(new { status = -1, message = "Unknown column: " + pair.Key }, statusCode: 400);
            }

            po.Set_ValueOfColumn(pair.Key, ConvertColumnValue(info?.GetColumnClass(index), pair.Value));
        }

        try
        {
            CLogger.ResetLast();
            po.SaveEx();
        }
        catch (Exception exception)
        {
            return Results.Json(new { status = -1, saved = false, message = exception.Message, tableName, recordId = po.GetID() });
        }

        return Results.Json(new { status = 0, saved = true, tableName, recordId = po.GetID(), values = DescribePO(po) });
    }

    /// <summary>Converts a JSON value to the CLR type of a PO column.</summary>
    private static object? ConvertColumnValue(Type? columnClass, JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null || element.ValueKind == JsonValueKind.Undefined)
        {
            return null;
        }

        if (columnClass == typeof(bool))
        {
            if (element.ValueKind == JsonValueKind.True || element.ValueKind == JsonValueKind.False)
            {
                return element.GetBoolean();
            }

            var flag = element.GetString();
            return flag is "Y" or "y" or "true" or "True" or "1";
        }

        if (columnClass == typeof(int))
        {
            if (element.ValueKind == JsonValueKind.Number)
            {
                return element.TryGetInt32(out var integer) ? integer : 0;
            }

            return int.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
        }

        if (columnClass == typeof(decimal))
        {
            if (element.ValueKind == JsonValueKind.Number)
            {
                return element.GetDecimal();
            }

            return decimal.TryParse(element.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m;
        }

        if (columnClass == typeof(DateTime))
        {
            return DateTime.TryParse(element.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : default(DateTime);
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            return element.GetString();
        }

        return element.GetRawText();
    }

    /// <summary>The PO's columns as text (ISO-ish date/time, invariant numbers).</summary>
    private static Dictionary<string, object?> DescribePO(PO po)
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        for (var i = 0; i < po.GetColumnCount(); i++)
        {
            var name = po.Get_ColumnName(i);
            if (name is null)
            {
                continue;
            }

            var value = po.Get_Value(i);
            values[name] = value switch
            {
                null => null,
                DateTime date => date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                bool flag => flag ? "Y" : "N",
                _ => Convert.ToString(value, CultureInfo.InvariantCulture),
            };
        }

        return values;
    }

    /// <summary>
    /// The ExternalSales contract of Java: the methods return empty response documents because Java's ExternalSalesImpl is a TODO stub
    /// (see the commented "Sample of needed work" in getProductsPlusCatalog).
    /// </summary>
    private static IResult ExternalSalesStub(Microsoft.AspNetCore.Http.HttpRequest request, string method)
    {
        if (FindSession(request) is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return Results.Json(new
        {
            status = 0,
            method,
            rows = Array.Empty<object>(),
            note = "ExternalSalesImpl is a TODO stub in Java (empty response document) - same behaviour here",
        });
    }

    /// <summary>
    /// Model setDocAction (Java ModelADService.setDocAction): sets the DocAction column, saves, calls the document's ProcessIt(docAction)
    /// on a transaction owned by the API, saves and commits. Returns the resulting DocStatus and the process message.
    /// </summary>
    public static async Task<IResult> SetDocAction(Microsoft.AspNetCore.Http.HttpRequest request, string tableName, int recordId)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        var docAction = string.Empty;
        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.String)
            {
                docAction = root.GetString() ?? string.Empty;
            }
            else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("docAction", out var actionElement))
            {
                docAction = actionElement.GetString() ?? string.Empty;
            }
        }
        catch (JsonException exception)
        {
            return Results.Json(new { status = -1, message = "Invalid JSON: " + exception.Message }, statusCode: 400);
        }

        if (string.IsNullOrEmpty(docAction))
        {
            return Results.Json(new { status = -1, message = "The parameter docAction is mandatory" }, statusCode: 400);
        }

        return InContext(session, () =>
        {
            var table = MTable.Get(session.Ctx, tableName);
            if (table is null)
            {
                return Results.Json(new { status = -1, message = "No table " + tableName }, statusCode: 404);
            }

            if (!RecordExists(table, recordId))
            {
                return Results.Json(new { status = -1, message = "No Record " + recordId + " in " + tableName }, statusCode: 404);
            }

            var transactionName = Trx.CreateTrxName("WebApiDocAction");
            var transaction = Trx.Get(transactionName, createNew: true);
            if (transaction is null)
            {
                return Results.Json(new { status = -1, message = "Could not create the docaction transaction" }, statusCode: 500);
            }

            try
            {
                var po = table.GetPO(recordId, transactionName);
                if (po is null)
                {
                    transaction.Rollback();
                    return Results.Json(new { status = -1, message = "No Record " + recordId + " in " + tableName }, statusCode: 404);
                }

                //	Java: po.set_ValueOfColumn("DocAction", docAction); if (!po.save()) rollback...
                po.Set_ValueOfColumn("DocAction", docAction);
                if (!po.Save())
                {
                    transaction.Rollback();
                    return DocActionResult(false, "Cannot save before set docAction: " + CLogger.RetrieveErrorString("no log"), recordId, docAction, null, null);
                }

                if (po is not Compiere.Process.DocAction docActionPo)
                {
                    transaction.Rollback();
                    return DocActionResult(false, "The record " + tableName + "/" + recordId + " does not implement DocAction", recordId, docAction, null, null);
                }

                try
                {
                    if (!docActionPo.ProcessIt(docAction))
                    {
                        transaction.Rollback();
                        return DocActionResult(false, "Couldn't set docAction: " + (docActionPo.GetProcessMsg() ?? string.Empty),
                            recordId, docAction, docActionPo.GetDocStatus(), docActionPo.GetProcessMsg());
                    }
                }
                catch (Exception exception)
                {
                    transaction.Rollback();
                    return DocActionResult(false, exception.Message, recordId, docAction, docActionPo.GetDocStatus(), docActionPo.GetProcessMsg());
                }

                //	Java: if (!po.save()) rollback; if (!trx.commit()) rollback...
                if (!po.Save())
                {
                    transaction.Rollback();
                    return DocActionResult(false, "Cannot save after set docAction: " + CLogger.RetrieveErrorString("no log"),
                        recordId, docAction, docActionPo.GetDocStatus(), docActionPo.GetProcessMsg());
                }

                transaction.Commit();
                return DocActionResult(true, string.Empty, recordId, docAction, docActionPo.GetDocStatus(), docActionPo.GetProcessMsg());
            }
            catch (Exception exception)
            {
                transaction.Rollback();
                return DocActionResult(false, exception.Message, recordId, docAction, null, null);
            }
            finally
            {
                transaction.Close();
            }
        });
    }

    /// <summary>The StandardResponse of Java's ModelADService.setDocAction: isError + error text + recordID (and the doc status/message).</summary>
    private static IResult DocActionResult(bool ok, string error, int recordId, string docAction, string? docStatus, string? processMsg)
        => Results.Json(new
        {
            status = ok ? 0 : -1,
            isError = !ok,
            error,
            recordId,
            docAction,
            docStatus,
            processMsg,
        });

    /// <summary>Row index of a record id in the tab's table, or -1.</summary>
    private static int FindRow(GridTable table, int recordId)
    {
        for (var row = 0; row < table.GetRowCount(); row++)
        {
            if (table.GetKeyID(row) == recordId)
            {
                return row;
            }
        }

        return -1;
    }

    private static int GetTabRowCount(GridTab tab) => tab.GetTableModel().GetRowCount();

    private static IResult Success(int row, int keyId, Dictionary<string, object?> values)
        => Results.Json(new { status = 0, saved = true, message = string.Empty, row, keyId, values });

    private static IResult Failed(bool saved, string message, int row, int keyId)
        => Results.Json(new { status = -1, saved, message, row, keyId });

    /// <summary>Initialises the window/tab and queries it (the ported GridWindow.InitTab + GridTab.Query path of the UI).</summary>
    private static (GridTab? tab, GridTable? table, IResult? error) LoadTab(ApiSession session, int windowId, int tabNo)
    {
        var window = EnsureWindow(session, windowId);
        if (window is null)
        {
            return (null, null, Results.Json(new { status = -1, message = "Window not found: " + windowId }, statusCode: 404));
        }

        if (tabNo < 0 || tabNo >= window.GetTabCount())
        {
            return (null, null, Results.Json(new { status = -1, message = "Tab not found: " + tabNo }, statusCode: 404));
        }

        window.InitTab(tabNo);
        var tab = window.GetTab(tabNo);
        if (tab is null)
        {
            return (null, null, Results.Json(new { status = -1, message = "Tab not initialised: " + tabNo }, statusCode: 500));
        }

        tab.Query(false, 0, 0);
        return (tab, tab.GetTableModel(), null);
    }

    /// <summary>Reads the JSON body of a write call: <c>{"values": {...}}</c> or a flat object of column values.</summary>
    private static async Task<(Dictionary<string, JsonElement>? values, IResult? error)> ReadValues(Microsoft.AspNetCore.Http.HttpRequest request)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return (null, Results.Json(new { status = -1, message = "A JSON object with values is expected" }, statusCode: 400));
            }

            var valuesElement = root.TryGetProperty("values", out var nested) && nested.ValueKind == JsonValueKind.Object ? nested : root;
            var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var property in valuesElement.EnumerateObject())
            {
                values[property.Name] = property.Value.Clone();
            }

            return (values, null);
        }
        catch (JsonException exception)
        {
            return (null, Results.Json(new { status = -1, message = "Invalid JSON: " + exception.Message }, statusCode: 400));
        }
    }

    /// <summary>Sets the given column values on the current row (Java GridTab.setValue); returns an error message or null.</summary>
    private static string? ApplyValues(GridTab tab, Dictionary<string, JsonElement> values)
    {
        foreach (var pair in values)
        {
            var field = tab.GetField(pair.Key);
            if (field is null)
            {
                return "Unknown column: " + pair.Key;
            }

            var result = tab.SetValue(field, ToFieldValue(field, pair.Value));
            if (!string.IsNullOrEmpty(result))
            {
                return pair.Key + ": " + result;
            }
        }

        return null;
    }

    /// <summary>Converts a JSON value to the CLR type of the field's display type.</summary>
    private static object? ToFieldValue(GridField field, JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null || element.ValueKind == JsonValueKind.Undefined)
        {
            return null;
        }

        var displayType = field.GetDisplayType();
        if (element.ValueKind == JsonValueKind.True || element.ValueKind == JsonValueKind.False)
        {
            var flag = element.GetBoolean();
            return displayType == DisplayType.YesNo ? (flag ? "Y" : "N") : flag;
        }

        if (element.ValueKind == JsonValueKind.Number)
        {
            if (displayType == DisplayType.Integer || DisplayType.IsID(displayType))
            {
                return element.TryGetInt32(out var integer) ? integer : (int)element.GetDecimal();
            }

            if (DisplayType.IsNumeric(displayType))
            {
                return element.GetDecimal();
            }

            return element.GetRawText();
        }

        var text = element.GetString();
        if (text is null)
        {
            return null;
        }

        if (displayType == DisplayType.Integer || DisplayType.IsID(displayType))
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer) ? integer : text;
        }

        if (DisplayType.IsNumeric(displayType))
        {
            return decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var number) ? number : text;
        }

        if (DisplayType.IsDate(displayType))
        {
            return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : text;
        }

        if (displayType == DisplayType.YesNo)
        {
            if (bool.TryParse(text, out var flag))
            {
                return flag ? "Y" : "N";
            }

            return text;
        }

        return text;
    }

    /// <summary>The values of one row as text (lookups through the field's lookup display).</summary>
    private static Dictionary<string, object?> DescribeRow(GridTable table, int row)
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        var columnCount = table.GetFieldCount();
        for (var col = 0; col < columnCount; col++)
        {
            var field = table.GetField(col);
            if (field is null)
            {
                continue;
            }

            var value = table.GetValueAt(row, col);
            string? text;
            if (value is null)
            {
                text = null;
            }
            else if (DisplayType.IsLookup(field.GetDisplayType()))
            {
                text = field.GetLookup()?.GetDisplay(value) ?? Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            else
            {
                text = Convert.ToString(value, CultureInfo.InvariantCulture);
            }

            values[field.GetColumnName()] = text;
        }

        return values;
    }

    private static IResult InContext(ApiSession session, Func<IResult> action)
    {
        var previous = Env.GetCtx();
        Env.SetCtx(session.Ctx);
        try
        {
            session.LastUsed = DateTime.Now;
            return action();
        }
        catch (Exception exception)
        {
            return Results.Json(new { status = -1, message = exception.Message });
        }
        finally
        {
            Env.SetCtx(previous);
        }
    }

    private static GridWindow? EnsureWindow(ApiSession session, int windowId)
    {
        if (session.Window is not null && session.WindowId == windowId)
        {
            return session.Window;
        }

        session.Window?.Dispose();
        session.WindowNo = 1;
        session.Window = GridWindow.Get(session.Ctx, session.WindowNo, windowId);
        session.WindowId = windowId;
        return session.Window;
    }

    private static ApiSession? FindSession(Microsoft.AspNetCore.Http.HttpRequest request)
    {
        var token = TokenOf(request);
        if (token is null || !Sessions.TryGetValue(token, out var session))
        {
            return null;
        }

        session.LastUsed = DateTime.Now;
        return session;
    }

    private static string? TokenOf(Microsoft.AspNetCore.Http.HttpRequest request)
    {
        var fromQuery = request.Query["token"].FirstOrDefault();
        if (!string.IsNullOrEmpty(fromQuery))
        {
            return fromQuery;
        }

        var fromHeader = request.Headers["X-API-Token"].FirstOrDefault();
        return string.IsNullOrEmpty(fromHeader) ? null : fromHeader;
    }

    private static int ReadInt(Microsoft.AspNetCore.Http.HttpRequest request, string name, int fallback)
        => int.TryParse(request.Query[name].FirstOrDefault(), out var value) ? value : fallback;

    private static List<object> Languages()
    {
        var list = new List<object>();
        for (var i = 0; i < Language.GetLanguageCount(); i++)
        {
            var language = Language.GetLanguage(i);
            list.Add(new { key = language.GetAD_Language(), val = language.GetName() });
        }

        return list;
    }

    private static List<object> Values(KeyNamePair[]? pairs)
    {
        var list = new List<object>();
        if (pairs is not null)
        {
            foreach (var pair in pairs)
            {
                list.Add(new { key = pair.Key.ToString(CultureInfo.InvariantCulture), val = pair.Name ?? string.Empty });
            }
        }

        return list;
    }
}
