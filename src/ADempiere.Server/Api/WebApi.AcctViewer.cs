using System.Globalization;
using System.Text.Json;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Report.Core;
using Compiere.Util;
using org.adempiere.webui.acct;
using Component = org.adempiere.webui.component;

namespace Adempiere.Server.Api;

/// <summary>A where condition of the account viewer query: the Fact_Acct column and the numeric id to match.</summary>
public sealed class AcctViewerWhere
{
    /// <summary>The Fact_Acct / accounting-schema element column (e.g. Account_ID, AD_Org_ID, C_BPartner_ID).</summary>
    public string? column { get; set; }

    /// <summary>The numeric id the column must equal.</summary>
    public string? value { get; set; }
}

/// <summary>The JSON body of <c>POST /api/v1/acctviewer/query</c> (the account viewer's query state).</summary>
public sealed class AcctViewerQueryRequest
{
    /// <summary>C_AcctSchema_ID (0 = the client's first schema).</summary>
    public int C_AcctSchema_ID { get; set; }

    /// <summary>PostingType value (e.g. A = Actual); empty defaults to A.</summary>
    public string? PostingType { get; set; }

    /// <summary>AD_Org_ID (0 = all).</summary>
    public int AD_Org_ID { get; set; }

    /// <summary>DateFrom (yyyy-MM-dd).</summary>
    public string? DateFrom { get; set; }

    /// <summary>DateTo (yyyy-MM-dd).</summary>
    public string? DateTo { get; set; }

    /// <summary>Document query (the document table/record instead of the date/organisation/where filters).</summary>
    public bool documentQuery { get; set; }

    /// <summary>AD_Table_ID for a document query.</summary>
    public int AD_Table_ID { get; set; }

    /// <summary>Record_ID for a document query.</summary>
    public int Record_ID { get; set; }

    /// <summary>The where conditions (column = numeric id).</summary>
    public List<AcctViewerWhere>? where { get; set; }

    /// <summary>First sort column.</summary>
    public string? sortBy1 { get; set; }

    /// <summary>Second sort column.</summary>
    public string? sortBy2 { get; set; }

    /// <summary>Third sort column.</summary>
    public string? sortBy3 { get; set; }

    /// <summary>Fourth sort column.</summary>
    public string? sortBy4 { get; set; }

    /// <summary>Group on the first sort column.</summary>
    public bool group1 { get; set; }

    /// <summary>Group on the second sort column.</summary>
    public bool group2 { get; set; }

    /// <summary>Group on the third sort column.</summary>
    public bool group3 { get; set; }

    /// <summary>Group on the fourth sort column.</summary>
    public bool group4 { get; set; }

    /// <summary>Show the quantity columns.</summary>
    public bool displayQty { get; set; }

    /// <summary>Show the source-amount columns.</summary>
    public bool displaySourceAmt { get; set; }

    /// <summary>Show the document info columns.</summary>
    public bool displayDocumentInfo { get; set; }

    /// <summary>Row offset of the returned page.</summary>
    public int start { get; set; }

    /// <summary>Number of rows of the returned page (0 or &gt; 1000 = 200).</summary>
    public int count { get; set; }
}

/// <summary>
/// JSON endpoints of the ported accounting viewer: <c>GET /api/v1/acctviewer/options</c> (schemas, posting types,
/// tables, organisations and the filter/sort column lists) and <c>POST /api/v1/acctviewer/query</c> (the Fact_Acct
/// query through <see cref="WAcctViewerData"/>). The SPA's Account Viewer screen calls these.
/// </summary>
public static partial class WebApi
{
    /// <summary>Columns of Fact_Acct (and its accounting-schema elements) that the account viewer can filter by.</summary>
    private static readonly string[] AcctViewerWhereColumns =
    [
        "AD_Org_ID", "Account_ID", "C_BPartner_ID", "M_Product_ID", "C_Project_ID", "C_Activity_ID",
        "C_Campaign_ID", "C_SalesRegion_ID", "C_LocFrom_ID", "C_LocTo_ID", "C_Period_ID", "C_Currency_ID",
        "C_AcctSchema_ID", "UserElement1", "UserElement2", "User1_ID", "User2_ID", "User3_ID", "User4_ID",
    ];

    /// <summary>Columns of Fact_Acct that the account viewer can sort/group by.</summary>
    private static readonly string[] AcctViewerSortColumns =
    [
        "DateAcct", "DateTrx", "AD_Org_ID", "Account_ID", "C_BPartner_ID", "M_Product_ID", "C_Project_ID",
        "C_Activity_ID", "C_Campaign_ID", "C_SalesRegion_ID", "C_LocFrom_ID", "C_LocTo_ID", "C_Period_ID",
        "C_Currency_ID", "UserElement1", "UserElement2", "User1_ID", "User2_ID", "User3_ID", "User4_ID",
        "GL_JournalBatch_ID", "C_Invoice_ID", "C_Payment_ID", "C_Order_ID", "M_InOut_ID",
    ];

    /// <summary>Maps the account viewer endpoints on the application builder.</summary>
    public static void MapAcctViewer(Microsoft.AspNetCore.Builder.WebApplication app)
    {
        _ = app.MapGet("/api/v1/acctviewer/options", AcctViewerOptions);
        _ = app.MapPost("/api/v1/acctviewer/query", AcctViewerQuery);
    }

    /// <summary>
    /// <c>GET /api/v1/acctviewer/options?token=...</c>: the account viewer's pick lists from
    /// <see cref="WAcctViewerData"/>: accounting schemas (fillAcctSchema), posting types (fillPostingType, AD_Ref_List
    /// 125), posted tables (fillTable, with their AD_Table_ID) and organisations (fillOrg), plus the where/sort columns
    /// of the selected schema's elements.
    /// </summary>
    public static IResult AcctViewerOptions(Microsoft.AspNetCore.Http.HttpRequest request)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        return InContext(session, () =>
        {
            var data = new WAcctViewerData(Env.GetCtx(), 0, session.ClientId, 0);

            var lbSchema = new Component.Listbox();
            data.fillAcctSchema(lbSchema);
            var schemas = new List<object>();
            foreach (var item in lbSchema.getItems())
            {
                if (item.Value is KeyNamePair pair)
                {
                    schemas.Add(new { key = pair.Key, val = pair.Name });
                }
            }

            var lbPosting = new Component.Listbox();
            data.fillPostingType(lbPosting);
            var postingTypes = new List<object>();
            foreach (var item in lbPosting.getItems())
            {
                if (item.Value is ValueNamePair pair)
                {
                    postingTypes.Add(new { value = pair.Value, name = pair.Name });
                }
            }

            var lbTable = new Component.Listbox();
            data.fillTable(lbTable);
            var tables = new List<object>();
            foreach (var item in lbTable.getItems())
            {
                if (item.Value is ValueNamePair pair)
                {
                    tables.Add(new
                    {
                        tableName = pair.Value,
                        label = pair.Name,
                        tableId = data.tableInfo.TryGetValue(pair.Value, out var id) ? id : 0,
                    });
                }
            }

            var lbOrg = new Component.Listbox();
            data.fillOrg(lbOrg);
            var orgs = new List<object>();
            foreach (var item in lbOrg.getItems())
            {
                if (item.Value is KeyNamePair pair)
                {
                    orgs.Add(new { key = pair.Key, val = pair.Name });
                }
            }

            //	Where columns: the selected schema's elements (the account viewer builds a filter per element).
            var whereColumns = new List<string>(AcctViewerWhereColumns);
            var schema = data.ASchema as MAcctSchema;
            if (schema is not null)
            {
                foreach (var element in schema.GetAcctSchemaElements())
                {
                    var column = element.GetColumnName();
                    if (!string.IsNullOrEmpty(column) && !whereColumns.Contains(column, StringComparer.Ordinal))
                    {
                        whereColumns.Add(column);
                    }
                }
            }

            var schemaList = new List<object>();
            foreach (var column in whereColumns)
            {
                var label = Msg.Translate(Env.GetCtx(), column);
                schemaList.Add(new { column, label = string.IsNullOrEmpty(label) ? column : label });
            }

            var defaultSchemaId = schema?.C_AcctSchema_ID ?? 0;
            var defaultPosting = "";
            foreach (var item in lbPosting.getItems())
            {
                if (item.Value is ValueNamePair pair)
                {
                    if (defaultPosting.Length == 0)
                    {
                        defaultPosting = pair.Value;
                    }

                    if (pair.Value == "A")
                    {
                        defaultPosting = "A";
                        break;
                    }
                }
            }

            return Results.Json(new
            {
                status = 0,
                schemas,
                postingTypes,
                tables,
                orgs,
                whereColumns = schemaList,
                sortColumns = AcctViewerSortColumns,
                defaultSchemaId,
                defaultPostingType = defaultPosting,
            });
        });
    }

    /// <summary>
    /// <c>POST /api/v1/acctviewer/query?token=...</c>: runs the account viewer query. The request carries the selection
    /// state; the endpoint validates the posting type, schema, dates, numeric where values and sort columns, fills
    /// <see cref="WAcctViewerData"/> and calls its <c>query()</c> (the Fact_Acct report model with the schema element
    /// columns, amounts, optional source/quantity/document columns, groups and sums). Returns the columns (name/header;
    /// User1..4 headers replaced by the schema element names as in the account viewer), the page of rows and the total
    /// row count.
    /// </summary>
    public static async Task<IResult> AcctViewerQuery(Microsoft.AspNetCore.Http.HttpRequest request)
    {
        var session = FindSession(request);
        if (session is null)
        {
            return Results.Json(new { status = -1, message = "Invalid or expired token" }, statusCode: 401);
        }

        AcctViewerQueryRequest? body;
        try
        {
            body = await JsonSerializer.DeserializeAsync<AcctViewerQueryRequest>(request.Body, Json);
        }
        catch (JsonException e)
        {
            return Results.Json(new { status = -1, message = "Invalid JSON: " + e.Message }, statusCode: 400);
        }

        if (body is null)
        {
            return Results.Json(new { status = -1, message = "Empty request body" }, statusCode: 400);
        }

        return InContext(session, () =>
        {
            var data = new WAcctViewerData(Env.GetCtx(), 0, session.ClientId, 0);

            //	Schema: 0 -> the client's first schema (the account viewer preselects it).
            var schemaId = body.C_AcctSchema_ID;
            if (schemaId == 0 && data.ASchemas is { Length: > 0 } && data.ASchemas[0] is MAcctSchema firstSchema)
            {
                schemaId = firstSchema.C_AcctSchema_ID;
            }

            if (schemaId != 0)
            {
                var selected = MAcctSchema.Get(Env.GetCtx(), schemaId);
                if (selected is null)
                {
                    return Results.Json(new { status = -1, message = "Unknown accounting schema: " + schemaId }, statusCode: 400);
                }

                data.ASchema = selected;
            }

            data.C_AcctSchema_ID = schemaId;

            //	Posting type: must be a value of AD_Ref_List 125 (empty defaults to A = Actual).
            var postingType = string.IsNullOrWhiteSpace(body.PostingType) ? "A" : body.PostingType!.Trim();
            var postingValid = false;
            foreach (var posting in MRefList.GetList(Env.GetCtx(), 125, true))
            {
                if (string.Equals(posting.Value, postingType, StringComparison.Ordinal))
                {
                    postingValid = true;
                    break;
                }
            }

            if (!postingValid)
            {
                return Results.Json(new { status = -1, message = "Unknown posting type: " + postingType }, statusCode: 400);
            }

            data.PostingType = postingType;
            data.AD_Org_ID = body.AD_Org_ID;
            data.documentQuery = body.documentQuery;
            data.AD_Table_ID = body.AD_Table_ID;
            data.Record_ID = body.Record_ID;

            if (data.documentQuery)
            {
                if (data.AD_Table_ID == 0 || data.Record_ID == 0)
                {
                    return Results.Json(new { status = -1, message = "A document query needs AD_Table_ID and Record_ID" }, statusCode: 400);
                }
            }
            else
            {
                if (!TryParseAcctViewerDate(body.DateFrom, out var dateFrom))
                {
                    return Results.Json(new { status = -1, message = "Invalid DateFrom (use yyyy-MM-dd): " + body.DateFrom }, statusCode: 400);
                }

                if (!TryParseAcctViewerDate(body.DateTo, out var dateTo))
                {
                    return Results.Json(new { status = -1, message = "Invalid DateTo (use yyyy-MM-dd): " + body.DateTo }, statusCode: 400);
                }

                data.DateFrom = dateFrom;
                data.DateTo = dateTo;

                //	Where conditions: column in the Fact_Acct filter list and a numeric id (no free SQL from the client).
                if (body.where is not null)
                {
                    var schema = data.ASchema as MAcctSchema;
                    var elementColumns = new List<string>();
                    if (schema is not null)
                    {
                        foreach (var element in schema.GetAcctSchemaElements())
                        {
                            if (element.GetColumnName() is { Length: > 0 } column)
                            {
                                elementColumns.Add(column);
                            }
                        }
                    }

                    foreach (var condition in body.where)
                    {
                        if (condition is null || string.IsNullOrWhiteSpace(condition.column))
                        {
                            continue;
                        }

                        var column = condition.column!.Trim();
                        var value = (condition.value ?? "").Trim();
                        if (value.Length == 0)
                        {
                            continue;
                        }

                        if (!AcctViewerWhereColumns.Contains(column, StringComparer.Ordinal)
                            && !elementColumns.Contains(column, StringComparer.Ordinal))
                        {
                            return Results.Json(new { status = -1, message = "Unsupported where column: " + column }, statusCode: 400);
                        }

                        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
                        {
                            return Results.Json(new { status = -1, message = "Where value must be a numeric id (" + column + ")" }, statusCode: 400);
                        }

                        data.whereInfo[column] = column + "=" + id.ToString(CultureInfo.InvariantCulture);
                    }
                }
            }

            //	Sort columns and grouping flags (a group flag only applies to a non-empty sort column).
            var sortColumns = new List<string>();
            var schemaForSort = data.ASchema as MAcctSchema;
            var sortElements = new List<string>();
            if (schemaForSort is not null)
            {
                foreach (var element in schemaForSort.GetAcctSchemaElements())
                {
                    if (element.GetColumnName() is { Length: > 0 } column)
                    {
                        sortElements.Add(column);
                    }
                }
            }

            for (var i = 0; i < 4; i++)
            {
                var sort = i switch
                {
                    0 => body.sortBy1,
                    1 => body.sortBy2,
                    2 => body.sortBy3,
                    _ => body.sortBy4,
                };

                sort = sort?.Trim() ?? "";
                if (sort.Length > 0 && !AcctViewerSortColumns.Contains(sort, StringComparer.Ordinal)
                    && !sortElements.Contains(sort, StringComparer.Ordinal))
                {
                    return Results.Json(new { status = -1, message = "Unsupported sort column: " + sort }, statusCode: 400);
                }

                sortColumns.Add(sort);
            }

            data.sortBy1 = sortColumns[0];
            data.sortBy2 = sortColumns[1];
            data.sortBy3 = sortColumns[2];
            data.sortBy4 = sortColumns[3];
            data.group1 = body.group1 && data.sortBy1.Length > 0;
            data.group2 = body.group2 && data.sortBy2.Length > 0;
            data.group3 = body.group3 && data.sortBy3.Length > 0;
            data.group4 = body.group4 && data.sortBy4.Length > 0;
            data.displayQty = body.displayQty;
            data.displaySourceAmt = body.displaySourceAmt;
            data.displayDocumentInfo = body.displayDocumentInfo;

            RModel model;
            try
            {
                model = data.query();
            }
            catch (Exception e)
            {
                return Results.Json(new { status = -1, message = "Account viewer query failed: " + e.Message }, statusCode: 500);
            }

            //	Columns: the User1..4 elements get the translated schema element name as the header (as in WAcctViewer).
            var columns = new List<object>();
            MAcctSchema? schemaForHeaders = data.ASchema as MAcctSchema;
            for (var i = 0; i < model.GetColumnCount(); i++)
            {
                var name = model.GetColumnName(i) ?? string.Empty;
                var header = name;
                var column = model.GetColumn(i);
                var columnName = column.GetColumnName();
                if (schemaForHeaders is not null && columnName is "User1_ID" or "User2_ID" or "User3_ID" or "User4_ID")
                {
                    var elementType = columnName switch
                    {
                        "User1_ID" => MAcctSchemaElement.ELEMENTTYPE_UserList1,
                        "User2_ID" => MAcctSchemaElement.ELEMENTTYPE_UserList2,
                        "User3_ID" => MAcctSchemaElement.ELEMENTTYPE_UserList3,
                        _ => MAcctSchemaElement.ELEMENTTYPE_UserList4,
                    };
                    var element = schemaForHeaders.GetAcctSchemaElement(elementType);
                    if (element?.Name is { Length: > 0 } elementName)
                    {
                        header = Msg.Translate(Env.GetCtx(), elementName);
                    }
                }

                columns.Add(new { name, header });
            }

            //	Rows (paged): values converted to display strings by the RColumn display type.
            var total = model.GetRowCount();
            var start = body.start < 0 ? 0 : body.start;
            var count = body.count <= 0 || body.count > 1000 ? 200 : body.count;
            var end = Math.Min(total, start + count);
            var rows = new List<object>();
            for (var row = start; row < end; row++)
            {
                var values = new List<string?>(model.GetColumnCount());
                for (var col = 0; col < model.GetColumnCount(); col++)
                {
                    var type = model.GetColumn(col).GetDisplayType();
                    values.Add(formatAcctViewerValue(model.GetValueAt(row, col), type));
                }

                rows.Add(new { row, isGroup = model.IsGroupRow(row), values });
            }

            return Results.Json(new
            {
                status = 0,
                columns,
                rows,
                rowCount = total,
                start,
                count = rows.Count,
                query = new
                {
                    C_AcctSchema_ID = data.C_AcctSchema_ID,
                    PostingType = data.PostingType,
                    AD_Org_ID = data.AD_Org_ID,
                    documentQuery = data.documentQuery,
                    AD_Table_ID = data.AD_Table_ID,
                    Record_ID = data.Record_ID,
                    DateFrom = data.DateFrom?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    DateTo = data.DateTo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    where = data.whereInfo.Values.ToArray(),
                    sortBy = sortColumns.ToArray(),
                },
            });
        });
    }

    /// <summary>Parses an optional yyyy-MM-dd (or ISO) date; an empty/null value is valid (null).</summary>
    private static bool TryParseAcctViewerDate(string? text, out DateTime? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (DateTime.TryParse(text.Trim(), CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeLocal, out var parsed))
        {
            value = parsed.Date;
            return true;
        }

        return false;
    }

    /// <summary>Formats an RModel cell value for the JSON response (dates yyyy-MM-dd, numbers invariant, null kept).</summary>
    private static string? formatAcctViewerValue(object? value, int displayType)
    {
        if (value is null || value is DBNull)
        {
            return null;
        }

        if (value is DateTime dateTime)
        {
            return DisplayType.IsDate(displayType) || displayType == 0
                ? dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : dateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        if (value is bool flag)
        {
            return flag ? "Y" : "N";
        }

        return Convert.ToString(value, CultureInfo.InvariantCulture);
    }
}
