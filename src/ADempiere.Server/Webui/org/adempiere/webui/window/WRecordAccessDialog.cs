using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.component;
using org.adempiere.webui.@event;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WRecordAccessDialog</c> (Java 394 lines): the record-access dialog. It lists
/// the <c>AD_Record_Access</c> entries of a table record (one per role), lets the user add (New), navigate
/// (up/down), delete and edit the role's Active/Exclude/ReadOnly/Dependent-Entities flags, and saves the selected
/// entry on OK.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Toolbarbutton</c> → the ported <see cref="ToolBarButton"/>; the event dispatch is
/// <see cref="onEvent"/> with a <see cref="ZkEvent"/> (or the raw target); <c>ConfirmPanel.addActionListener(this)</c>
/// is the ported listener registration.</item>
/// <item><c>DB.getKeyNamePairs(sql, false)</c> includes the Java empty first pair (-1, ""): the ported
/// <see cref="DB.GetKeyNamePairs"/> does not prepend it, so <see cref="dynInit"/> prepends
/// <see cref="KeyNamePair.EMPTY"/> to match the Java list.</item>
/// <item><c>MRecordAccess(config, rs, null)</c> → the ported <see cref="MRecordAccess"/> reader constructor;
/// <c>isActive/isExclude/isReadOnly/isDependentEntities</c> → the generated <c>Is*</c> properties == "Y".</item>
/// </list>
/// </remarks>
public class WRecordAccessDialog : Component.Window
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -3591753244744022795L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WRecordAccessDialog));

    /// <summary>AD_Table_ID.</summary>
    public int AD_Table_ID { get; }

    /// <summary>Record_ID.</summary>
    public int Record_ID { get; }

    /// <summary>Java <c>m_AD_Table_ID</c>.</summary>
    private readonly int m_AD_Table_ID;

    /// <summary>Java <c>m_Record_ID</c>.</summary>
    private readonly int m_Record_ID;

    /// <summary>Java <c>m_recordAccesss</c>: the record-access entries of the record.</summary>
    private readonly List<MRecordAccess> m_recordAccesss = [];

    /// <summary>Java <c>m_currentRow</c>.</summary>
    private int m_currentRow;

    /// <summary>Java <c>m_currentData</c>: the entry being edited.</summary>
    private MRecordAccess? m_currentData;

    /// <summary>Java <c>roleLabel</c>.</summary>
    private Label roleLabel = new(Msg.Translate(Env.GetCtx(), "AD_Role_ID"));

    /// <summary>Java <c>roleField</c>.</summary>
    private Listbox? roleField;

    /// <summary>Java <c>cbActive</c>.</summary>
    private Checkbox cbActive = new();

    /// <summary>Java <c>cbExclude</c>.</summary>
    private Checkbox cbExclude = new();

    /// <summary>Java <c>cbReadOnly</c>.</summary>
    private readonly Checkbox cbReadOnly = new();

    /// <summary>Java <c>cbDependent</c>.</summary>
    private readonly Checkbox cbDependent = new();

    /// <summary>Java <c>bDelete</c>.</summary>
    private readonly ToolBarButton bDelete = new();

    /// <summary>Java <c>bNew</c>.</summary>
    private readonly ToolBarButton bNew = new();

    /// <summary>Java <c>rowNoLabel</c>.</summary>
    private readonly Label rowNoLabel = new();

    /// <summary>Java <c>bUp</c>.</summary>
    private readonly ToolBarButton bUp = new();

    /// <summary>Java <c>bDown</c>.</summary>
    private readonly ToolBarButton bDown = new();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>Java ctor <c>WRecordAccessDialog(Window parent, int AD_Table_ID, int Record_ID)</c>.</summary>
    public WRecordAccessDialog(object? parent, int adTableId, int recordId)
    {
        _ = parent;
        AD_Table_ID = adTableId;
        Record_ID = recordId;
        m_AD_Table_ID = adTableId;
        m_Record_ID = recordId;

        Title = Msg.Translate(Env.GetCtx(), "RecordAccessDialog");
        setAttribute("modal", true);
        setBorder("normal");
        setWidth("600px");
        setSizable(true);

        log.Info("AD_Table_ID=" + adTableId + ", Record_ID=" + recordId);
        try
        {
            dynInit();
            jbInit();
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", e);
        }

        org.adempiere.webui.apps.AEnv.showWindow(this);
    }  //  RecordAccessDialog

    /// <summary>Java <c>dynInit()</c>: loads the role list and the record-access rows of the table record.</summary>
    private void dynInit()
    {
        //  Load Roles.
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT AD_Role_ID, Name FROM AD_Role ORDER BY 2",
            "AD_Role", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        var pairs = DB.GetKeyNamePairs(sql, false).ToList();
        //  Java getKeyNamePairs(sql, false) prepends the empty selection pair.
        pairs.Insert(0, KeyNamePair.EMPTY);
        roleField = new Listbox(pairs.Select(k => new KeyValuePair<string, object?>(k.Name, k.Key)));
        roleField.setMold("select");

        //  Load Record Access for all roles.
        sql = "SELECT * FROM AD_Record_Access "
            + "WHERE AD_Table_ID=? AND Record_ID=? AND AD_Client_ID=?";
        try
        {
            var parameters = new object?[] { m_AD_Table_ID, m_Record_ID, Env.GetAD_Client_ID(Env.GetCtx()) };
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                m_recordAccesss.Add(new MRecordAccess(Env.GetCtx(), rs, null));
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }

        log.Fine("#" + m_recordAccesss.Count);
        setLine(0, false);
    }  //  dynInit

    /// <summary>Java <c>jbInit()</c>: the New/Delete/Up/Down buttons, the checkbox labels, the grid rows and the
    /// listeners.</summary>
    private void jbInit()
    {
        bDelete.setImage("/images/dark/Delete16.png");
        bDelete.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Delete"));
        bNew.setImage("/images/dark/New16.png");
        bNew.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "New"));
        bUp.setImage("/images/dark/Previous16.png");
        bUp.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Previous"));
        bDown.setImage("/images/dark/Next16.png");
        bDown.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Next"));

        cbActive.setText(Msg.Translate(Env.GetCtx(), "IsActive"));
        cbExclude.setText(Msg.Translate(Env.GetCtx(), "IsExclude"));
        cbReadOnly.setText(Msg.Translate(Env.GetCtx(), "IsReadOnly"));
        cbDependent.setText(Msg.Translate(Env.GetCtx(), "IsDependentEntities"));

        var grid = GridFactory.newGridLayout();
        appendChild(grid);

        var rows = new Rows();
        grid.appendChild(rows);

        var row = new Row();
        rows.appendChild(row);
        row.appendChild(bUp);
        row.appendChild(new Label());
        row.appendChild(new Label());
        row.appendChild(new Label());
        row.appendChild(new Label());
        row.appendChild(new Label());
        row.appendChild(bNew);

        row = new Row();
        rows.appendChild(row);
        row.appendChild(roleLabel);
        row.appendChild(roleField);
        row.appendChild(cbActive);
        row.appendChild(cbExclude);
        row.appendChild(cbReadOnly);
        row.appendChild(cbDependent);
        row.appendChild(bDelete);

        row = new Row();
        rows.appendChild(row);
        row.appendChild(bDown);
        row.appendChild(new Label());
        row.appendChild(new Label());
        row.appendChild(new Label());
        row.appendChild(new Label());
        row.appendChild(new Label());
        row.appendChild(rowNoLabel);

        row = new Row();
        rows.appendChild(row);
        row.setSpans("7");
        var div = new Div();
        div.setAlign("right");
        div.appendChild(confirmPanel);
        row.appendChild(div);

        bUp.addEventListener("onClick", this);
        bDown.addEventListener("onClick", this);
        bDelete.addEventListener("onClick", this);
        bNew.addEventListener("onClick", this);
        confirmPanel.addActionListener(this);
    }  //  jbInit

    /// <summary>Java <c>setLine(int rowDelta, boolean newRecord)</c>: moves within the record-access rows, updates the
    /// row label and the up/down button state.</summary>
    private void setLine(int rowDelta, bool newRecord)
    {
        log.Fine("delta=" + rowDelta + ", new=" + newRecord
            + " - currentRow=" + m_currentRow + ", size=" + m_recordAccesss.Count);
        var maxIndex = 0;
        //  Nothing defined.
        if (m_recordAccesss.Count == 0)
        {
            m_currentRow = 0;
            maxIndex = 0;
            newRecord = true;
            setLine((MRecordAccess?)null);
        }
        else if (newRecord)
        {
            m_currentRow = m_recordAccesss.Count;
            maxIndex = m_currentRow;
            setLine((MRecordAccess?)null);
        }
        else
        {
            m_currentRow += rowDelta;
            maxIndex = m_recordAccesss.Count - 1;
            if (m_currentRow < 0)
            {
                m_currentRow = 0;
            }
            else if (m_currentRow > maxIndex)
            {
                m_currentRow = maxIndex;
            }

            //
            var ra = m_recordAccesss[m_currentRow];
            setLine(ra);
        }

        //  Label.
        var txt = new System.Text.StringBuilder();
        if (newRecord)
        {
            txt.Append("+");
        }

        txt.Append(m_currentRow + 1).Append("/").Append(maxIndex + 1);
        rowNoLabel.setText(txt.ToString());
        //  Set up/down.
        bUp.setDisabled(m_currentRow <= 0);
        bDown.setDisabled(m_currentRow >= maxIndex);
    }  //  setLine

    /// <summary>Java <c>setLine(MRecordAccess ra)</c>: shows an entry's role and flags (null = new entry defaults).
    /// </summary>
    private void setLine(MRecordAccess? ra)
    {
        var AD_Role_ID = 0;
        var active = true;
        var exclude = true;
        var readOnly = false;
        var dependent = false;
        //
        if (ra is not null)
        {
            AD_Role_ID = ra.AD_Role_ID;
            active = ra.IsActive == "Y";
            exclude = ra.IsExclude == "Y";
            readOnly = ra.IsReadOnly == "Y";
            dependent = ra.IsDependentEntities == "Y";
        }

        cbActive.setSelected(active);
        cbExclude.setSelected(exclude);
        cbReadOnly.setSelected(readOnly);
        cbDependent.setSelected(dependent);
        bDelete.setDisabled(ra is null);
        //
        ListItem? selection = null;
        if (roleField is not null)
        {
            for (var i = 0; i < roleField.getItemCount(); i++)
            {
                var pp = roleField.getItemAtIndex(i);
                if (pp?.getValue() is { } value
                    && Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture) == AD_Role_ID)
                {
                    selection = pp;
                }
            }

            if (selection is not null && ra is not null)
            {
                roleField.setSelectedItem(selection);
                m_currentData = ra;
                log.Fine("" + ra);
            }
            else
            {
                m_currentData = null;
            }
        }
    }  //  setLine

    /// <summary>Java <c>onEvent(Event e)</c>: Up/Down navigation, New row, Delete, OK (save) and dispose.</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        var target = evt?.getTarget() ?? eventArg;

        if (ReferenceEquals(target, bUp))
        {
            setLine(-1, false);
        }
        else if (ReferenceEquals(target, bDown))
        {
            setLine(+1, false);
        }
        else if (ReferenceEquals(target, bNew))
        {
            setLine(0, true);
        }
        else
        {
            if (ReferenceEquals(target, bDelete))
            {
                _ = cmd_delete();
            }
            else if (target is Button button && button.getId() == ConfirmPanel.A_OK)
            {
                if (!cmd_save())
                {
                    return;
                }
            }

            dispose();
        }
    }

    /// <summary>Java <c>cmd_save()</c>: creates/updates the record access of the selected role with the checkbox flags
    /// and saves it.</summary>
    private bool cmd_save()
    {
        var pp = roleField?.getSelectedItem();
        if (pp is null)
        {
            return false;
        }

        var AD_Role_ID = Convert.ToInt32(pp.getValue(), System.Globalization.CultureInfo.InvariantCulture);
        //
        var isActive = cbActive.isSelected();
        var isExclude = cbExclude.isSelected();
        var isReadOnly = cbReadOnly.isSelected();
        var isDependentEntities = cbDependent.isSelected();
        //
        if (m_currentData is null)
        {
            m_currentData = new MRecordAccess(Env.GetCtx(), AD_Role_ID, m_AD_Table_ID, m_Record_ID, null);
            m_recordAccesss.Add(m_currentData);
            m_currentRow = m_recordAccesss.Count - 1;
        }

        m_currentData.IsActive = isActive ? "Y" : "N";
        m_currentData.IsExclude = isExclude ? "Y" : "N";
        m_currentData.IsReadOnly = isReadOnly ? "Y" : "N";
        m_currentData.IsDependentEntities = isDependentEntities ? "Y" : "N";
        var success = m_currentData.Save();
        //
        log.Fine("Success=" + success);
        return success;
    }  //  cmd_save

    /// <summary>Java <c>cmd_delete()</c>: deletes the current record access and removes it from the list.</summary>
    private bool cmd_delete()
    {
        var success = false;
        if (m_currentData is null)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "No data");
        }
        else
        {
            success = m_currentData.Delete(true);
            m_currentData = null;
            m_recordAccesss.RemoveAt(m_currentRow);
            log.Fine("Success=" + success);
        }

        return success;
    }  //  cmd_delete
}
