using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Product;
using Compiere.Util;
using org.adempiere.webui.component;
using org.adempiere.webui.@event;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WAssignmentDialog</c> (Java 430 lines): the resource-assignment dialog. It
/// shows the resource list (resource name, UOM lookup), the date + time, quantity + UOM, name and description of a
/// resource assignment, and offers Zoom (InfoSchedule), Delete, Cancel and OK (saves AssignDateFrom/Qty/Name/Description
/// and computes AssignDateTo from the quantity in minutes).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.util.GregorianCalendar</c> → <see cref="DateTime"/>: <see cref="getDateAndTimeFrom"/> returns the
/// date with the timebox's hour/minute applied (Java mutates the Calendar argument).</item>
/// <item><c>Listbox(KeyNamePair[])</c> → the ported <see cref="Listbox"/> pairs constructor fed with
/// (pair.Name, pair.Key) pairs.</item>
/// <item>The ZK event dispatch is <see cref="onEvent"/> with a <see cref="ZkEvent"/> (or the raw target); component ids
/// are the ported <c>getId()</c> names ("Zoom"/"Cancel"/"Delete"/"Ok").</item>
/// </list>
/// </remarks>
public class WAssignmentDialog : Component.Window
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -1762339564864115852L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WAssignmentDialog));

    /// <summary>Java <c>m_mAssignment</c>.</summary>
    private MResourceAssignment? m_mAssignment;

    /// <summary>Java <c>m_setting</c>: true while setting values.</summary>
    private bool m_setting;

    /// <summary>Java <c>m_lookup</c>: resource (S_Resource_ID/name) → UOM (C_UOM_ID/symbol).</summary>
    private readonly Dictionary<KeyNamePair, KeyNamePair> m_lookup = [];

    /// <summary>Java <c>mainPanel</c>.</summary>
    private readonly Grid mainPanel = new();

    /// <summary>Java <c>lResource</c>.</summary>
    private readonly Label lResource = new(Msg.Translate(Env.GetCtx(), "S_Resource_ID"));

    /// <summary>Java <c>fResource</c> (the resource list box).</summary>
    private Listbox fResource = new();

    /// <summary>Java <c>lDate</c>.</summary>
    private readonly Label lDate = new(Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Java <c>fDateFrom</c>.</summary>
    private readonly Datebox fDateFrom = new();

    /// <summary>Java <c>fTimeFrom</c>.</summary>
    private readonly Timebox fTimeFrom = new();

    /// <summary>Java <c>lQty</c>.</summary>
    private readonly Label lQty = new(Msg.Translate(Env.GetCtx(), "Qty"));

    /// <summary>Java <c>fQty</c>.</summary>
    private readonly NumberBox fQty = new(true);

    /// <summary>Java <c>lUOM</c>.</summary>
    private readonly Label lUOM = new();

    /// <summary>Java <c>lName</c>.</summary>
    private readonly Label lName = new(Msg.Translate(Env.GetCtx(), "Name"));

    /// <summary>Java <c>lDescription</c>.</summary>
    private readonly Label lDescription = new(Msg.Translate(Env.GetCtx(), "Description"));

    /// <summary>Java <c>fName</c>.</summary>
    private readonly Textbox fName = new();

    /// <summary>Java <c>fDescription</c>.</summary>
    private readonly Textbox fDescription = new();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private readonly ConfirmPanel confirmPanel = new(true, false, false, false, false, true);

    /// <summary>Java <c>delete</c> button.</summary>
    private readonly Button delete;

    /// <summary>Java <c>m_cancel</c>.</summary>
    private bool m_cancel;

    /// <summary>The resource assignment (Java <c>getMResourceAssignment()</c>).</summary>
    public MResourceAssignment? mResourceAssignment => m_mAssignment;

    /// <summary>Java <c>isCancelled()</c>.</summary>
    public bool isCancelled() => m_cancel;

    /// <summary>Java ctor <c>WAssignmentDialog(MResourceAssignment mAssignment, boolean allowZoom, boolean
    /// allowDelete)</c>.</summary>
    public WAssignmentDialog(MResourceAssignment? mAssignment, bool allowZoom, bool allowDelete)
    {
        Title = Msg.GetMsg(Env.GetCtx(), "VAssignmentDialog");
        setAttribute("mode", "modal");
        setBorder("normal");

        log.Config(mAssignment?.ToString() ?? string.Empty);
        m_mAssignment = mAssignment;
        delete = confirmPanel.createButton("Delete");
        //  Java field initializer: new Listbox(getResources()).
        fResource = new Listbox(GetResources().Select(k => new KeyValuePair<string, object?>(k.Name, k.Key)));
        try
        {
            init();
            confirmPanel.getButton("Zoom")?.setVisible(allowZoom);
            delete.setVisible(allowDelete);
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", e);
        }

        setDisplay();  //  from mAssignment
        //
        org.adempiere.webui.apps.AEnv.showWindow(this);
    }  //  VAssignmentDialog

    /// <summary>Java <c>init()</c>: the dialog grid with resource/date-time/quantity/UOM/name/description rows and the
    /// confirm panel.</summary>
    private void init()
    {
        fResource.setMold("select");
        fResource.addEventListener("onSelect", this);
        delete.addEventListener("onClick", this);
        confirmPanel.addComponentsLeft(delete);
        confirmPanel.addActionListener("onClick", this);
        //
        appendChild(mainPanel);
        mainPanel.makeNoStrip();
        mainPanel.setStyle("background-color: transparent");

        var rows = new Rows();
        mainPanel.appendChild(rows);
        var row = new Row();
        row.appendChild(lResource.rightAlign());
        row.appendChild(fResource);
        row.appendChild(new Label(" "));
        rows.appendChild(row);

        row = new Row();
        row.setSpans("1, 2");
        row.appendChild(lDate.rightAlign());
        var div = new Div();
        div.appendChild(fDateFrom);
        div.appendChild(fTimeFrom);
        fTimeFrom.setStyle("margin-left: 1px");
        row.appendChild(div);
        rows.appendChild(row);

        row = new Row();
        row.appendChild(lQty.rightAlign());
        row.appendChild(fQty);
        row.appendChild(lUOM);
        rows.appendChild(row);

        row = new Row();
        row.setSpans("1, 2");
        row.appendChild(lName.rightAlign());
        row.appendChild(fName);
        fName.setStyle("width: 100%");
        rows.appendChild(row);

        row = new Row();
        row.setSpans("1, 2");
        row.appendChild(lDescription.rightAlign());
        row.appendChild(fDescription);
        fDescription.setMultiline(true);
        fDescription.setRows(3);
        fDescription.setStyle("width: 100%");
        rows.appendChild(row);

        row = new Row();
        row.setSpans("3");
        row.appendChild(new Label(" "));
        rows.appendChild(row);

        row = new Row();
        row.setSpans("3");
        row.appendChild(confirmPanel);
        rows.appendChild(row);
    }  //  jbInit

    /// <summary>Java <c>setDisplay()</c>: initialise the component values from m_mAssignment.</summary>
    private void setDisplay()
    {
        if (m_mAssignment is null)
        {
            return;
        }

        m_setting = true;

        //  Set Resource.
        var S_Resource_ID = m_mAssignment.S_Resource_ID;

        foreach (var item in fResource.getItems())
        {
            if (item is not null && Convert.ToInt32(item.getValue(), System.Globalization.CultureInfo.InvariantCulture)
                == S_Resource_ID)
            {
                fResource.setSelectedItem(item);
                break;
            }
        }

        var listItem = fResource.getSelectedItem();
        var check = listItem is not null ? new KeyNamePair(Convert.ToInt32(listItem.getValue(),
            System.Globalization.CultureInfo.InvariantCulture), listItem.getLabel()) : null;
        if (check is null || check.Key != S_Resource_ID)
        {
            if (m_mAssignment.Get_ValueAsInt(m_mAssignment.GetColumnIndex("S_ResourceAssignment_ID")) == 0)
            {
                fResource.setSelectedItem(fResource.getSelectedItem());  //  initiates UOM display
            }
            else
            {
                log.Log(Compiere.Util.LogLevel.Severe, "Resource not found ID=" + S_Resource_ID);
            }
        }

        //  Set Date, Qty.
        fDateFrom.setValue(m_mAssignment.AssignDateFrom);
        fTimeFrom.setValue(m_mAssignment.AssignDateFrom);
        fQty.setValue(m_mAssignment.Qty);

        //  Name, Description.
        fName.setValue(m_mAssignment.Name);
        fDescription.setValue(m_mAssignment.Description);

        //  Set Editor to R/O if confirmed.
        var readWrite = true;
        if (m_mAssignment.IsConfirmed == "Y")
        {
            readWrite = false;
        }

        confirmPanel.getButton("Cancel")?.setVisible(readWrite);
        fResource.setEnabled(readWrite);
        fDateFrom.setReadonly(!readWrite);
        fQty.setEnabled(readWrite);

        m_setting = false;
    }  //  dynInit

    /// <summary>Java <c>getMResourceAssignment()</c>.</summary>
    public MResourceAssignment? getMResourceAssignment() => m_mAssignment;

    /// <summary>Java <c>cmd_save()</c>: sets AssignDateTo from AssignDateFrom + the quantity in minutes and saves the
    /// assignment.</summary>
    private bool cmd_save()
    {
        log.Config("");
        if (m_mAssignment is null)
        {
            return false;
        }

        //  Set AssignDateTo.
        var date = getDateAndTimeFrom(DateTime.Now);
        var assignDateFrom = date;
        var qty = fQty.getValue();
        var listItem = fResource.getSelectedItem();
        var resource = listItem is not null
            ? new KeyNamePair(Convert.ToInt32(listItem.getValue(), System.Globalization.CultureInfo.InvariantCulture),
                listItem.getLabel())
            : null;
        var uom = resource is not null && m_lookup.TryGetValue(resource, out var found) ? found : null;
        var minutes = MUOMConversion.ConvertToMinutes(Env.GetCtx(), uom?.Key ?? 0, qty);
        var assignDateTo = TimeUtil.AddMinutess(assignDateFrom, minutes);
        m_mAssignment.AssignDateTo = assignDateTo;
        //
        return m_mAssignment.Save();
    }  //  cmdSave

    /// <summary>Java <c>getResources()</c>: loads the active/inactive resources with their UOM into the lookup map and
    /// returns the sorted resource pairs.</summary>
    private KeyNamePair[] GetResources()
    {
        if (m_lookup.Count == 0)
        {
            var sql = MRole.GetDefault().AddAccessSQL(
                "SELECT r.S_Resource_ID, r.Name, r.IsActive,"  //  1..3
                + "uom.C_UOM_ID,uom.UOMSymbol "                 //  4..5
                + "FROM S_Resource r, S_ResourceType rt, C_UOM uom "
                + "WHERE r.S_ResourceType_ID=rt.S_ResourceType_ID AND rt.C_UOM_ID=uom.C_UOM_ID",
                "r", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
            try
            {
                using var pstmt = DB.PrepareStatement(sql, (IReadOnlyList<object?>?)null);
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    var sb = new System.Text.StringBuilder(GetString(rs, 1) ?? string.Empty);
                    if (!"Y".Equals(GetString(rs, 2)))
                    {
                        sb.Insert(0, '~').Append('~');  //  inactive marker
                    }

                    //  Key S_Resource_ID/Name.
                    var key = new KeyNamePair(GetInt(rs, 0), sb.ToString());
                    //  Value C_UOM_ID/Name.
                    var value = new KeyNamePair(GetInt(rs, 3), (GetString(rs, 4) ?? string.Empty).Trim());
                    m_lookup[key] = value;
                }
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, sql, e);
            }
        }

        //  Convert to array.
        var retValue = m_lookup.Keys.ToArray();
        Array.Sort(retValue);
        return retValue;
    }  //  getResources

    /// <summary>Java <c>onEvent(Event e)</c>: updates the assignment from the fields on any event and handles the
    /// resource select (UOM label), Zoom (InfoSchedule), Cancel, Delete and OK (save).</summary>
    public void onEvent(object? eventArg)
    {
        if (m_setting || m_mAssignment is null)
        {
            return;
        }

        var evt = eventArg as ZkEvent;
        var target = evt?.getTarget() ?? eventArg;

        //  Update Assignment.
        var listItem = fResource.getSelectedItem();
        var resource = listItem is not null
            ? new KeyNamePair(Convert.ToInt32(listItem.getValue(), System.Globalization.CultureInfo.InvariantCulture),
                listItem.getLabel())
            : null;
        if (resource is not null)
        {
            m_mAssignment.S_Resource_ID = resource.Key;
        }

        var date = getDateAndTimeFrom(DateTime.Now);
        m_mAssignment.AssignDateFrom = date;
        if (fQty.getValue() is { } qty)
        {
            m_mAssignment.Qty = qty;
        }

        m_mAssignment.Name = fName.getValue() as string;
        m_mAssignment.Description = fDescription.getValue();

        var targetId = target switch
        {
            Button button => button.getId(),
            string text => text,
            _ => null,
        };

        //  Resource - look up UOM.
        if (ReferenceEquals(target, fResource))
        {
            var o = resource is not null && m_lookup.TryGetValue(resource, out var found) ? found : null;
            lUOM.setValue(o is null ? " ? " : o.ToString());
        }
        //  Zoom - InfoResource.
        else if (targetId == "Zoom")
        {
            var isSchedule = new InfoSchedule(m_mAssignment, true);
            if (isSchedule.getMResourceAssignment() is not null)
            {
                m_mAssignment = isSchedule.getMResourceAssignment();
                //  setDisplay();
                detach();
            }
        }
        //  Cancel - return.
        else if (targetId == "Cancel")
        {
            m_cancel = true;
            detach();
        }
        //  Delete - delete and return.
        else if (targetId == "Delete")
        {
            if (m_mAssignment.Delete(true))
            {
                m_mAssignment = null;
                detach();
            }
            else
            {
                FDialog.error(0, this, "ResourceAssignmentNotDeleted");
            }
        }
        //  OK - Save.
        else if (targetId == "Ok")
        {
            if (cmd_save())
            {
                detach();
            }
        }
    }

    /// <summary>Java <c>getDateAndTimeFrom(Calendar date)</c>: takes the datebox date and the timebox hour/minute and
    /// returns the combined date-time (Java mutates the Calendar argument).</summary>
    private DateTime getDateAndTimeFrom(DateTime date)
    {
        var dateFrom = asDate(fDateFrom.getValue());
        var timeFrom = asDate(fTimeFrom.getValue());
        var result = dateFrom ?? date;

        if (timeFrom is not null)
        {
            result = result.Date + new TimeSpan(timeFrom.Value.Hour, timeFrom.Value.Minute, 0);
        }

        return result;
    }

    /// <summary>Reads a date value as <see cref="DateTime"/>? (Java <c>Date</c>).</summary>
    private static DateTime? asDate(object? value) => value switch
    {
        DateTime dateTime => dateTime,
        DateTimeOffset offset => offset.DateTime,
        null => null,
        _ => DateTime.TryParse(value.ToString(), System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var parsed) ? parsed : null,
    };

    /// <summary>Reads an integer reader column (null-safe).</summary>
    private static int GetInt(System.Data.Common.DbDataReader rs, int index)
        => rs.IsDBNull(index) ? 0 : Convert.ToInt32(rs.GetValue(index), System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Reads a string reader column (null-safe).</summary>
    private static string? GetString(System.Data.Common.DbDataReader rs, int index)
        => rs.IsDBNull(index) ? null : rs.GetValue(index)?.ToString();
}
