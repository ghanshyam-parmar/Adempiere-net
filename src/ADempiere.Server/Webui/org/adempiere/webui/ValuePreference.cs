using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui;

/// <summary>
/// Port of <c>org.adempiere.webui.ValuePreference</c> (Java 540 lines): the value-preference window. It edits a user
/// preference for a field (attribute/value) for the current client/organization/user/window scope, saves it into
/// <c>AD_Preference</c> (<c>insert</c>), deletes the matching preference rows (<c>delete</c>) and explains the chosen
/// scope (<c>setExplanation</c>).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK widgets are the port's component stand-ins (<see cref="Window"/>, <see cref="Vbox"/>, <see cref="Grid"/>/
/// <see cref="Rows"/>/<see cref="Row"/>, <see cref="Label"/>, <see cref="Textbox"/>, <see cref="Checkbox"/>,
/// <see cref="Separator"/>, <see cref="ConfirmPanel"/>); ZK's <c>Div</c> (right-aligned cell) is substituted by a
/// <see cref="Panel"/> with <c>setStyle("text-align: right")</c>.</item>
/// <item>Checkbox <c>addEventListener(ON_CHECK, this)</c> → the ported <c>addActionListener(this)</c> (ON_CHECK list);
/// ZK event dispatch is explicit through <see cref="onEvent"/> (a <see cref="ZkEvent"/> or the target/button id).</item>
/// <item><c>CLogMgt.isLevelFine()</c> → <c>CLogMgt.IsLevelFinest()</c> check for hiding the raw attribute/value labels
/// (the ported CLogMgt exposes IsLevelFinest).</item>
/// <item><c>MRole.PREFERENCETYPE_Client</c> is not declared by the ported MRole: the Java value "C" is compared
/// directly against <c>m_role.PreferenceType</c>.</item>
/// <item><c>FDialog</c> records messages (warn(text) / info/module message) instead of showing ZK message boxes;
/// <c>GridField.isEditable/getAD_Window_ID/...</c> → the ported <c>IsEditable/GetAD_Window_ID/GetColumnName/GetHeader/
/// GetDisplayType/GetWindowNo</c>. <c>confirmPanel.getButton("Delete")</c> is the newly created button.</item>
/// </list>
/// </remarks>
public class ValuePreference : Component.Window
{
    /// <summary>The Name of the Editor (Java <c>NAME</c>).</summary>
    public const string NAME = "ValuePreference";

    /// <summary>The Menu Icon (Java <c>ICON_URL</c>).</summary>
    private const string ICON_URL = "images/Preference16.png";

    /// <summary>Java <c>log</c>.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ValuePreference));

    /// <summary>Java <c>m_ctx</c>.</summary>
    private IDictionary<string, object?> m_ctx = null!;

    /// <summary>Java <c>m_WindowNo</c>.</summary>
    private int m_WindowNo;

    /// <summary>Java <c>m_AD_Client_ID</c>.</summary>
    private int m_AD_Client_ID;

    /// <summary>Java <c>m_AD_Org_ID</c>.</summary>
    private int m_AD_Org_ID;

    /// <summary>Java <c>m_AD_User_ID</c>.</summary>
    private int m_AD_User_ID;

    /// <summary>Java <c>m_AD_Window_ID</c>.</summary>
    private int m_AD_Window_ID;

    /// <summary>Java <c>m_Attribute</c>.</summary>
    private string? m_Attribute;

    /// <summary>Java <c>m_DisplayAttribute</c>.</summary>
    private string? m_DisplayAttribute;

    /// <summary>Java <c>m_Value</c>.</summary>
    private string? m_Value;

    /// <summary>Java <c>m_DisplayValue</c>.</summary>
    private string? m_DisplayValue;

    /// <summary>Java <c>m_DisplayType</c>.</summary>
    private int m_DisplayType;

    /// <summary>Java <c>m_role</c>.</summary>
    private MRole m_role = null!;

    //  Display
    /// <summary>Java <c>setPanel</c>.</summary>
    private Panel setPanel = new();

    /// <summary>Java <c>setLayout</c>.</summary>
    private Grid setLayout = new();

    /// <summary>Java <c>lAttribute</c>.</summary>
    private Label lAttribute = new();

    /// <summary>Java <c>fAttribute</c>.</summary>
    private Textbox fAttribute = new();

    /// <summary>Java <c>lAttributeValue</c>.</summary>
    private Label lAttributeValue = new();

    /// <summary>Java <c>lValue</c>.</summary>
    private Label lValue = new();

    /// <summary>Java <c>lValueValue</c>.</summary>
    private Label lValueValue = new();

    /// <summary>Java <c>fValue</c>.</summary>
    private Textbox fValue = new();

    /// <summary>Java <c>lSetFor</c>.</summary>
    private Label lSetFor = new();

    /// <summary>Java <c>cbClient</c>.</summary>
    private Checkbox cbClient = new();

    /// <summary>Java <c>cbOrg</c>.</summary>
    private Checkbox cbOrg = new();

    /// <summary>Java <c>cbUser</c>.</summary>
    private Checkbox cbUser = new();

    /// <summary>Java <c>cbWindow</c>.</summary>
    private Checkbox cbWindow = new();

    /// <summary>Java <c>lExplanation</c>.</summary>
    private Label lExplanation = new();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private ConfirmPanel confirmPanel = new(true);

    /// <summary>Java <c>bDelete</c>.</summary>
    private Button? bDelete;

    /// <summary>Java <c>windowNo</c> property alias (previous stub surface).</summary>
    public int windowNo => m_WindowNo;

    /// <summary>Java <c>start(GridField mField, Object aValue)</c>: factory; null when the field is not editable.</summary>
    public static ValuePreference? start(GridField? mField, object? aValue)
    {
        return start(mField, aValue, null);
    }

    /// <summary>Java <c>start(GridField mField, Object aValue, String aDisplayValue)</c>: reads the field/window context
    /// and creates the preference window; returns null when the field is read-only.</summary>
    public static ValuePreference? start(GridField? mField, object? aValue, string? aDisplayValue)
    {
        if (mField is null)
        {
            return null;
        }

        if (!mField.IsEditable(false))
        {
            log.Info("Field not editable (R/O)");
            return null;
        }

        //  Set Value/DisplayValue
        string? Value = null;
        string? DisplayValue = null;
        if (aValue is not null)
        {
            Value = aValue.ToString();
            DisplayValue = aDisplayValue ?? Value;
        }

        //  Get from mField
        //  AD_Window_ID, DisplayAttribute, Attribute, DisplayType, AD_Referenece_ID
        var AD_Window_ID = mField.GetAD_Window_ID();
        var Attribute = mField.GetColumnName();
        var DisplayAttribute = mField.GetHeader();
        var displayType = mField.GetDisplayType();
        var AD_Reference_ID = 0;
        var WindowNo = mField.GetWindowNo();

        //  Get from Environment (WindowNo)
        //  AD_Client_ID, AD_Org_ID, AD_User_ID, Frame
        var AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
        var AD_Org_ID = Env.GetContextAsInt(Env.GetCtx(), WindowNo, "AD_Org_ID");
        var AD_User_ID = Env.GetAD_User_ID(Env.GetCtx());

        //  Create Editor
        var vp = new ValuePreference(WindowNo,
            AD_Client_ID, AD_Org_ID, AD_User_ID, AD_Window_ID,
            Attribute, DisplayAttribute, Value, DisplayValue,
            displayType, AD_Reference_ID);
        return vp;
    }

    /// <summary>Java <c>ValuePreference(int WindowNo, int AD_Client_ID, int AD_Org_ID, int AD_User_ID, int AD_Window_ID,
    /// String Attribute, String DisplayAttribute, String Value, String DisplayValue, int displayType,
    /// int AD_Reference_ID)</c>: sets the title/scope fields, builds the layout and shows the window centred.</summary>
    public ValuePreference(int WindowNo,
        int AD_Client_ID, int AD_Org_ID, int AD_User_ID, int AD_Window_ID,
        string? Attribute, string? DisplayAttribute, string? Value, string? DisplayValue,
        int displayType, int AD_Reference_ID)
    {
        setTitle(Msg.GetMsg(Env.GetCtx(), NAME) + " " + DisplayAttribute);

        log.Config("WindowNo=" + WindowNo
            + ", Client_ID=" + AD_Client_ID + ", Org_ID=" + AD_Org_ID + ", User_ID=" + AD_User_ID + ", Window_ID=" + AD_Window_ID
            + ",  Attribute=" + Attribute + "/" + DisplayAttribute + ",  Value=" + Value + "/" + DisplayValue
            + ",  DisplayType=" + displayType + ", Reference_ID=" + AD_Reference_ID);

        m_ctx = Env.GetCtx();
        m_WindowNo = WindowNo;
        m_AD_Client_ID = AD_Client_ID;
        m_AD_Org_ID = AD_Org_ID;
        m_AD_User_ID = AD_User_ID;
        m_AD_Window_ID = AD_Window_ID;
        m_Attribute = Attribute;
        m_DisplayAttribute = DisplayAttribute;
        m_Value = Value;
        m_DisplayValue = DisplayValue;
        m_DisplayType = displayType;
        //
        m_role = MRole.GetDefault();
        try
        {
            init();
            dynInit();
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", ex);
        }

        setClosable(true);
        AEnv.showCenterScreen(this);
    }

    /// <summary>Compatibility constructor (previous stub surface): preferences window for a window number only.</summary>
    public ValuePreference(int windowNo)
        : this(windowNo, 0, 0, 0, 0, "", "", null, null, 0, 0)
    {
    }

    /// <summary>Java <c>init()</c>: builds the preference grid (attribute row, value row, "set for" checkboxes, the
    /// explanation row) inside a Vbox with a separator and the confirm panel.</summary>
    private void init()
    {
        //
        lAttribute.setValue(Msg.Translate(m_ctx, "Attribute").Replace("&", ""));
        lValue.setValue(Msg.Translate(m_ctx, "Value").Replace("&", ""));
        lSetFor.setValue(Msg.GetMsg(m_ctx, "ValuePreferenceSetFor"));
        cbClient.setLabel(Msg.Translate(m_ctx, "AD_Client_ID"));
        cbOrg.setLabel(Msg.Translate(m_ctx, "AD_Org_ID"));
        cbUser.setLabel(Msg.Translate(m_ctx, "AD_User_ID"));
        cbUser.setChecked(true);
        cbWindow.setLabel(Msg.Translate(m_ctx, "AD_Window_ID"));
        cbWindow.setChecked(true);
        //
        setPanel.appendChild(setLayout);
        fAttribute.setReadonly(true);
        fValue.setReadonly(true);

        var box = new Vbox();
        box.setWidth("100%");
        box.setHeight("100%");
        appendChild(box);
        box.appendChild(setPanel);

        var rows = new Rows();
        setLayout.appendChild(rows);

        var row = new Row();
        row.setSpans("1, 4, 1");
        var div = new Panel();
        div.setStyle("text-align: right");
        div.appendChild(lAttribute);
        row.appendChild(div);
        row.appendChild(fAttribute);
        fAttribute.setWidth("100%");
        row.appendChild(lAttributeValue);
        rows.appendChild(row);

        row = new Row();
        row.setSpans("1, 4, 1");
        div = new Panel();
        div.setStyle("text-align: right");
        div.appendChild(lValue);
        row.appendChild(div);
        row.appendChild(fValue);
        fValue.setWidth("100%");
        row.appendChild(lValueValue);
        rows.appendChild(row);

        row = new Row();
        div = new Panel();
        div.setStyle("text-align: right");
        div.appendChild(lSetFor);
        row.appendChild(div);
        row.appendChild(cbClient);
        row.appendChild(cbOrg);
        row.appendChild(cbUser);
        row.appendChild(cbWindow);
        rows.appendChild(row);

        row = new Row();
        row.setSpans("1, 5");
        row.appendChild(new Separator());
        row.appendChild(lExplanation);
        rows.appendChild(row);

        //
        var separator = new Separator();
        separator.setBar(true);
        separator.setHeight("20px");
        box.appendChild(separator);
        box.appendChild(confirmPanel);

        setBorder("normal");
        setLayout.makeNoStrip();
        setLayout.setOddRowSclass("even");
    }

    /// <summary>Java <c>dynInit()</c>: sets the attribute/value texts, the scope checkbox enable rules (client fixed;
    /// org/user depend on the role's preference type; window always checkable), adds the Delete button and the
    /// explanation.</summary>
    private void dynInit()
    {
        //  Set Attribute/Value
        fAttribute.setText(m_DisplayAttribute);
        lAttributeValue.setValue(m_Attribute);
        fValue.setText(m_DisplayValue);
        lValueValue.setValue(m_Value);
        if (CLogMgt.IsLevelFinest())
        {
            lAttributeValue.setVisible(false);
            lValueValue.setVisible(false);
        }

        //  ActionListener
        cbClient.setEnabled(false);
        cbClient.setChecked(true);

        //  Can Change Org
        if ("C".Equals(m_role.PreferenceType, StringComparison.Ordinal))
        {
            cbOrg.addActionListener(this);
        }
        else
        {
            cbOrg.setEnabled(false);
            cbOrg.setChecked(true);
        }

        //  Can Change User
        if ("C".Equals(m_role.PreferenceType, StringComparison.Ordinal)
            || MRole.PREFERENCETYPE_Organization.Equals(m_role.PreferenceType))
        {
            cbUser.addActionListener(this);
        }
        else
        {
            cbUser.setEnabled(false);
            cbUser.setChecked(true);
        }

        //  Can change all/specific
        cbWindow.addActionListener(this);

        //  Other
        confirmPanel.addComponentsLeft(confirmPanel.createButton("Delete"));
        confirmPanel.addActionListener("onClick", this);
        bDelete = confirmPanel.getButton("Delete");
        setExplanation();
    }

    /// <summary>Java <c>onEvent(Event e)</c>: Cancel closes; Ok inserts the preference and closes; Delete deletes and
    /// reports; any other event (a checkbox change) updates the explanation.</summary>
    public void onEvent(object? e)
    {
        var target = e is ZkEvent zk ? zk.getTarget() : e;
        var id = target switch
        {
            ConfirmPanel panel => panel.getId(),
            Button button => button.getId() ?? button.getName(),
            string text => text,
            _ => null,
        };
        if (id == "Cancel")
        {
            dispose();
        }
        else if (id == "Ok")
        {
            insert();
            dispose();
        }
        else if (ReferenceEquals(target, bDelete))
        {
            var no = delete();
            if (no == 0)
            {
                FDialog.warn(m_WindowNo, Title, "ValuePreferenceNotFound");
            }
            else
            {
                FDialog.info(m_WindowNo, this, "ValuePreferenceDeleted", no.ToString());
            }

            dispose();
        }
        else
        {
            setExplanation();
        }
    }

    /// <summary>Java <c>setExplanation()</c>: builds the "For ..." scope description from the checkboxes (client/org
    /// combination, user, window) and shows it when the language is the base language.</summary>
    private void setExplanation()
    {
        var expl = new System.Text.StringBuilder("For ");
        if (cbClient.isChecked() && cbOrg.isChecked())
        {
            expl.Append("this Client and Organization");
        }
        else if (cbClient.isChecked() && !cbOrg.isChecked())
        {
            expl.Append("all Organizations of this Client");
        }
        else if (!cbClient.isChecked() && cbOrg.isChecked())
        {
            cbOrg.setChecked(false);
            expl.Append("entire System");
        }
        else
        {
            expl.Append("entire System");
        }

        //
        if (cbUser.isChecked())
        {
            expl.Append(", this User");
        }
        else
        {
            expl.Append(", all Users");
        }

        //
        if (cbWindow.isChecked())
        {
            expl.Append(" and this Window");
        }
        else
        {
            expl.Append(" and all Windows");
        }

        //
        if (Env.GetLanguage(Env.GetCtx()).IsBaseLanguage())
        {
            lExplanation.setValue(expl.ToString());
        }
    }

    /// <summary>Java <c>delete()</c>: deletes the AD_Preference rows matching the selected scope + attribute; clears the
    /// context value when rows were deleted and returns the number of deleted rows.</summary>
    public int delete()
    {
        log.Info("");

        var sql = new System.Text.StringBuilder("DELETE FROM AD_Preference WHERE ");
        sql.Append("AD_Client_ID=").Append(cbClient.isChecked() ? m_AD_Client_ID : 0);
        sql.Append(" AND AD_Org_ID=").Append(cbOrg.isChecked() ? m_AD_Org_ID : 0);
        if (cbUser.isChecked())
        {
            sql.Append(" AND AD_User_ID=").Append(m_AD_User_ID);
        }
        else
        {
            sql.Append(" AND AD_User_ID IS NULL");
        }

        if (cbWindow.isChecked())
        {
            sql.Append(" AND AD_Window_ID=").Append(m_AD_Window_ID);
        }
        else
        {
            sql.Append(" AND AD_Window_ID IS NULL");
        }

        sql.Append(" AND Attribute='").Append(m_Attribute).Append("'");
        //
        log.Fine(sql.ToString());
        var no = DB.ExecuteUpdate(sql.ToString(), null);
        if (no > 0)
        {
            Env.SetContext(m_ctx, getContextKey(), (string?)null);
        }

        return no;
    }

    /// <summary>Java <c>getContextKey()</c>: "P&lt;windowId&gt;|&lt;attribute&gt;" when the preference is per window, else
    /// "P|&lt;attribute&gt;".</summary>
    private string getContextKey()
    {
        if (cbWindow.isChecked())
        {
            return "P" + m_AD_Window_ID + "|" + m_Attribute;
        }

        return "P|" + m_Attribute;
    }

    /// <summary>Java <c>insert()</c>: deletes the previous preference, handles a null value (lookup "-1", date " ",
    /// otherwise warns and aborts), then inserts the AD_Preference row (client/org/window/user/attribute/value), sets
    /// the context value and reports.</summary>
    public void insert()
    {
        log.Info("");

        //  --- Delete first
        var no = delete();

        //  Handle NULL
        if (string.IsNullOrEmpty(m_Value))
        {
            if (DisplayType.IsLookup(m_DisplayType))
            {
                m_Value = "-1";     //  -1 may cause problems (BPartner - M_DiscountSchema
            }
            else if (DisplayType.IsDate(m_DisplayType))
            {
                m_Value = " ";
            }
            else
            {
                FDialog.warn(m_WindowNo, Title, "ValuePreferenceNotInserted");
                return;
            }
        }

        //  --- Inserting
        var Client_ID = cbClient.isChecked() ? m_AD_Client_ID : 0;
        var Org_ID = cbOrg.isChecked() ? m_AD_Org_ID : 0;
        var AD_Preference_ID = DB.GetNextID(m_ctx, "AD_Preference", null);
        //
        var sql = new System.Text.StringBuilder("INSERT INTO AD_Preference ("
            + "AD_Preference_ID, AD_Client_ID, AD_Org_ID, IsActive, Created,CreatedBy,Updated,UpdatedBy,"
            + "AD_Window_ID, AD_User_ID, Attribute, Value) VALUES (");
        sql.Append(AD_Preference_ID).Append(",").Append(Client_ID).Append(",").Append(Org_ID)
            .Append(", 'Y',SysDate,").Append(m_AD_User_ID).Append(",SysDate,").Append(m_AD_User_ID).Append(", ");
        if (cbWindow.isChecked())
        {
            sql.Append(m_AD_Window_ID).Append(",");
        }
        else
        {
            sql.Append("NULL,");
        }

        if (cbUser.isChecked())
        {
            sql.Append(m_AD_User_ID).Append(",");
        }
        else
        {
            sql.Append("NULL,");
        }

        //
        sql.Append(DB.To_String(m_Attribute)).Append(",").Append(DB.To_String(m_Value)).Append(")");
        //
        log.Fine(sql.ToString());
        no = DB.ExecuteUpdate(sql.ToString(), null);
        if (no == 1)
        {
            Env.SetContext(m_ctx, getContextKey(), m_Value);
            FDialog.info(m_WindowNo, this, "ValuePreferenceInserted");
        }
        else
        {
            FDialog.warn(m_WindowNo, Title, "ValuePreferenceNotInserted");
        }
    }
}
