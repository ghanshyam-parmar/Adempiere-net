using System.Data.Common;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DynamicDashBoard</c> (553 J): the SQL-driven dashboard. Builds a row of
/// labels per result row (varchar/numeric/bpchar/timestamptz typed cells), optionally attaches the row id and event for
/// zoom, and zooms on the row event. The ZK grid/paging build-up (createView/createRows/prepareSelectQuery) is not ported.</summary>
public class DynamicDashBoard : DashboardPanel
{
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(DynamicDashBoard));

    private readonly IDictionary<string, object?> ctx = Env.GetCtx();

    private int pageSize;

    private int zoomWindowId;

    private int zoomTabId;

    private int zoomFieldId;

    /// <summary>Java String event (ZK event name for zoom; renamed - <c>event</c> is a C# keyword).</summary>
    private string? eventName;

    private int browseId;

    private string zoomTableName = string.Empty;

    private string zoomTableColumnName = string.Empty;

    /// <summary>Java Boolean displayZoomCol.</summary>
    private bool displayZoomCol { get; set; }

    /// <summary>Java ctor: reads the browser/page/zoom/event context values.</summary>
    public DynamicDashBoard()
    {
        // initialize the context values
        browseId = Env.GetContextAsInt(ctx, "#AD_Browse_ID");
        pageSize = Env.GetContextAsInt(ctx, "#PageSize");
        zoomWindowId = Env.GetContextAsInt(ctx, "#Zoom_Window_ID");
        zoomTabId = Env.GetContextAsInt(ctx, "#Zoom_Tab_ID");
        zoomFieldId = Env.GetContextAsInt(ctx, "#Zoom_Field_ID");
        eventName = Env.GetContext(ctx, "#OnEvent");
    }

    /// <summary>Java <c>prepareSelectQuery()</c>.</summary>
    public string? prepareSelectQuery() => null;

    /// <summary>Java <c>createRows()</c>.</summary>
    public object? createRows() => null;

    /// <inheritdoc />
    public override void refresh(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>prepareRow(ResultSet rs, Label labelList[], Rows rows)</c>: reads one result row into the label
    /// list by column type (varchar/character varying, numeric, bpchar, timestamptz/timestamp), appends the labels to a
    /// new Row, sets its id to the zoom record id and attaches the zoom event (double click by default) when a zoom
    /// window/tab is configured, then attaches the row to rows. The 1-based JDBC column indexes become 0-based reader
    /// indexes; JDBC getInt(columnName) uses the reader ordinals.</summary>
    public void prepareRow(DbDataReader rs, Component.Label[] labelList, Component.Rows rows)
    {
        try
        {
            var count = rs.FieldCount;

            var i = 0;
            var a = 0;
            if (zoomWindowId > 0 && zoomTabId > 0)
            {
                if (displayZoomCol)
                {
                    i = 1;
                    a = 1;
                }
                else
                {
                    i = 2; // Event enabled
                    a = 2; // start creating labels from the second column as the first column is the record ID
                }
            }
            else
            {
                i = 1;
                a = 1;
            }

            var row = new Component.Row();
            // create rows with data
            while (i <= count)
            {
                var name = rs.GetDataTypeName(i - 1);
                if (IsType(name, "varchar", "character varying"))
                {
                    labelList[i - a] = new Component.Label(rs.IsDBNull(i - 1) ? " " : rs.GetString(i - 1));
                }
                else if (IsType(name, "numeric"))
                {
                    labelList[i - a] = new Component.Label(rs.IsDBNull(i - 1)
                        ? " "
                        : Convert.ToInt32(rs.GetValue(i - 1)).ToString());
                }
                else if (IsType(name, "bpchar", "character"))
                {
                    labelList[i - a] = new Component.Label(rs.IsDBNull(i - 1) ? " " : rs.GetString(i - 1));
                }
                else if (IsType(name, "timestamptz", "timestamp with time zone", "timestamp without time zone"))
                {
                    labelList[i - a] = new Component.Label(rs.IsDBNull(i - 1)
                        ? " "
                        : rs.GetDateTime(i - 1).ToString());
                }

                i = i + 1;
            }

            for (var j = 0; j < labelList.Length; j++)
            {
                row.appendChild(labelList[j]);
            }

            if (zoomWindowId > 0 && zoomTabId > 0)
            {
                row.setId(rs.GetInt32(rs.GetOrdinal(zoomTableColumnName)).ToString());
                if (string.IsNullOrEmpty(eventName))
                {
                    eventName = "onDoubleClick"; // default event
                }

                //	row.addEventListener(eventName, this) - the ZK listener registration is not ported
            }

            row.setParent(rows);
        }
        catch (Exception e)
        {
            logger.Warning("Result set execution failed" + e.Message);
        }
    }

    /// <summary>The JDBC column type name of the Java code maps to the PostgreSQL/Npgsql type names
    /// ("character varying", "timestamp with time zone", ...); compare against both spellings.</summary>
    private static bool IsType(string? name, params string[] candidates)
    {
        if (name is null)
        {
            return false;
        }

        foreach (var candidate in candidates)
        {
            if (string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Java <c>onEvent(Event event)</c>: a row event zooms to <c>zoomWindowId</c> with the row's record id as
    /// the zoom value/restriction. The ZK Event target is substituted by the Row (or its id as a string).</summary>
    public void onEvent(object? e)
    {
        var id = e switch
        {
            Component.Row row => row.getId(),
            string s => s,
            int n => n.ToString(),
            _ => null,
        };
        if (id is null || !int.TryParse(id, out var recordId))
        {
            return;
        }

        var query = new Compiere.Model.MQuery();
        query.SetZoomValue(recordId);
        query.SetZoomTableName(zoomTableName);
        query.SetZoomColumnName(zoomTableColumnName);
        query.SetRecordCount(1);
        query.AddRestriction(zoomTableColumnName, Compiere.Model.MQuery.EQUAL, recordId);
        org.adempiere.webui.apps.AEnv.zoom(zoomWindowId, query);
    }

    /// <summary>Java <c>updateUI()</c>: refreshes the dashboard rows (the ZK panels are not ported).</summary>
    public override void updateUI()
    {
    }
}
