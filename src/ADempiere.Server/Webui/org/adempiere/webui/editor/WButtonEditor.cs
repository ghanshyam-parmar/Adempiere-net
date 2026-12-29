using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.zkoss.zk.ui.@event;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WButtonEditor</c> (Java 278 lines): the button field editor. It builds the
/// <see cref="Component.Button"/> component from the grid field (label = field header, tooltip = field description) and
/// specialises the toolbar-like columns: PaymentRule (AD_Ref_List 195, Payment16 icon), DocAction (135, Process16),
/// CreateFrom (Copy16), Record_ID (Zoom16, label ZoomDocument) and Posted (234, InfoAccount16). For columns ending in
/// _ID (except Record_ID) it resolves an MLookup (Search) and for fields with an AD_Reference_Value_ID a List lookup;
/// readReference() fills the value/name map from AD_Ref_List (translated when not the base language). setValue()
/// displays the mapped name (map, then lookup, else the header); clicking the button creates an ActionEvent and calls
/// every registered ActionListener (addActionListener is duplicate-free). isReadWrite/setReadWrite follow the button's
/// enabled state.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>WEditor(new Button(), gridField)</c> — the port's WEditor has only the <c>WEditor(GridField)</c> and
/// 7-argument constructors, so the button editor calls <c>base(gridField)</c>, registers the button via
/// <c>setComponent</c>, creates the label component (<c>label ??= new Label("")</c> — Java's base constructor creates
/// it in <c>init()</c>) and sets the column name with <c>setColumnName</c>; the Java base also sets description,
/// readOnly, updateable, mandatory and header from the field, which the port's partial WEditor(GridField) constructor
/// does not, so the editor reads the field directly (<c>gridField.GetHeader()</c>/<c>GetDescription()</c>).</item>
/// <item><c>m_lookup.get(value)</c> → <see cref="Compiere.Model.Lookup.Lookup.Get"/> returning
/// <see cref="NamePair"/> whose <see cref="NamePair.Name"/> is the Java <c>getName()</c>.</item>
/// <item><c>PreparedStatement/ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// with a positional parameter list and <see cref="System.Data.Common.DbDataReader"/> (0-based ordinals,
/// <c>IsDBNull</c> checks); <c>logger.log(Level.SEVERE, SQL, e)</c> →
/// <see cref="CLogger.Severe(string)"/>.</item>
/// <item><c>HashMap&lt;String,String&gt;</c> → <see cref="Dictionary{TKey, TValue}"/>; <c>m_value.toString()</c> →
/// null-safe <c>m_value?.ToString() ?? ""</c>.</item>
/// <item><c>onEvent(Event)</c>: the ZK event name is read from the ported <see cref="Event"/>/
/// <see cref="ZkEvent"/> (or a plain event-name string); the action listeners are notified with the ported
/// <see cref="ActionEvent"/>.</item>
/// </list>
/// </remarks>
public class WButtonEditor : WEditor
{
    /// <summary>Java <c>LISTENER_EVENTS</c>: the events the editor listens to (onClick).</summary>
    private static readonly string[] LISTENER_EVENTS = [Events.ON_CLICK];

    /// <summary>Logger (Java static logger).</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(WButtonEditor));

    /// <summary>Initial button text, the field header (Java <c>m_text</c>).</summary>
    private string? m_text;

    /// <summary>Mandatory flag (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The last value (Java <c>m_value</c>).</summary>
    private object? m_value;

    /// <summary>Value -> name map from AD_Ref_List (Java <c>HashMap&lt;String,String&gt; m_values</c>).</summary>
    private Dictionary<string, string>? m_values;

    /// <summary>The lookup for _ID/List columns (Java <c>MLookup m_lookup</c>).</summary>
    private MLookup? m_lookup;

    /// <summary>The process id (Java <c>AD_Process_ID</c>).</summary>
    private readonly int AD_Process_ID;

    /// <summary>The grid field (Java <c>gridfield</c>).</summary>
    private readonly GridField? gridfield;

    /// <summary>The action listeners (Java <c>actionListeners</c>).</summary>
    private readonly List<ActionListener> actionListeners = [];

    /// <summary>The button component (Java <c>getComponent()</c> cast to Button).</summary>
    public Component.Button? component { get; private set; }

    /// <summary>Java ctor <c>WButtonEditor(GridField gridField)</c>.</summary>
    public WButtonEditor(GridField gridField) : base(gridField)
    {
        component = new Component.Button();
        setComponent(component);
        setColumnName(gridField.GetColumnName());
        label ??= new Component.Label("");
        m_text = gridField.GetHeader();
        AD_Process_ID = gridField.GetAD_Process_ID();
        gridfield = gridField;
        init();
    }

    /// <summary>Java <c>getProcess_ID()</c>: the AD_Process_ID (or 0).</summary>
    public int getProcess_ID() => AD_Process_ID;

    /// <summary>Java <c>getGridField()</c>: the field the editor was created for.</summary>
    public override GridField? getGridField() => gridfield;

    /// <summary>Java <c>init()</c>: the label text, button label/icon/tooltip per special column, and the lookup for
    /// _ID and list-reference columns.</summary>
    private void init()
    {
        label?.setValue(" ");
        getComponent()?.setLabel(gridField?.GetHeader());
        getComponent()?.setTooltiptext(gridField?.GetDescription());

        string? columnName = base.getColumnName();
        if ("PaymentRule".Equals(columnName))
        {
            readReference(195);
            getComponent()?.setImage("/images/Payment16.png");
        }
        else if ("DocAction".Equals(columnName))
        {
            readReference(135);
            getComponent()?.setImage("/images/Process16.png");
        }
        else if ("CreateFrom".Equals(columnName))
        {
            getComponent()?.setImage("/images/Copy16.png");
        }
        else if ("Record_ID".Equals(columnName))
        {
            getComponent()?.setImage("/images/Zoom16.png");
            getComponent()?.setLabel(Msg.GetMsg(Env.GetCtx(), "ZoomDocument"));
        }
        else if ("Posted".Equals(columnName))
        {
            readReference(234);
            getComponent()?.setImage("/images/InfoAccount16.png");
        }

        string? fieldColumnName = gridField?.GetColumnName();
        if (fieldColumnName != null && fieldColumnName.EndsWith("_ID", StringComparison.Ordinal) && !fieldColumnName.Equals("Record_ID"))
        {
            m_lookup = MLookupFactory.Get(Env.GetCtx(), gridField!.GetWindowNo(), 0,
                gridField.GetAD_Column_ID(), DisplayType.Search);
        }
        else if (gridField != null && gridField.GetAD_Reference_Value_ID() != 0)
        {
            //	Assuming List
            m_lookup = MLookupFactory.Get(Env.GetCtx(), gridField.GetWindowNo(), 0,
                gridField.GetAD_Column_ID(), DisplayType.List);
        }
    }

    /// <summary>Java <c>getDisplay()</c>: the string form of the last value.</summary>
    public override string getDisplay() => m_value?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: returns the value/name map (Java <c>m_values</c>).</summary>
    public override object? getValue() => m_values;

    /// <summary>Java <c>isMandatory()</c>.</summary>
    public override bool isMandatory() => m_mandatory;

    /// <summary>Java <c>setMandatory(boolean)</c>.</summary>
    public override void setMandatory(bool mandatory) => m_mandatory = mandatory;

    /// <summary>Java <c>setValue(Object value)</c>: records the value and sets the button label from the value map,
    /// the lookup name, or the field header (empty when none).</summary>
    public override void setValue(object? value)
    {
        m_value = value;
        string? text = m_text;

        //	Nothing to show or Record_ID
        if (value == null || "Record_ID".Equals(base.getColumnName()))
        {
            //	keep the current text
        }
        else if (m_values != null)
        {
            text = value is string stringValue && m_values.TryGetValue(stringValue, out var mapped) ? mapped : null;
        }
        else if (m_lookup != null)
        {
            NamePair? pp = m_lookup.Get(value);
            if (pp != null)
            {
                text = pp.Name;
            }
        }

        getComponent()?.setLabel(text ?? "");
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Button? getComponent() => component;

    /// <summary>Java <c>isReadWrite()</c>: the button's enabled state.</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? false;

    /// <summary>Java <c>setReadWrite(boolean)</c>: sets the button enabled state.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>getValues()</c>: the value/name map.</summary>
    public Dictionary<string, string>? getValues() => m_values;

    /// <summary>Java <c>readReference(int AD_Reference_ID)</c>: fills the value/name map from AD_Ref_List (with the
    /// translated names when the language is not the base language).</summary>
    private void readReference(int AD_Reference_ID)
    {
        m_values = [];

        string SQL;
        if (Env.IsBaseLanguage(Env.GetCtx(), "AD_Ref_List"))
        {
            SQL = "SELECT Value, Name FROM AD_Ref_List WHERE AD_Reference_ID=?";
        }
        else
        {
            SQL = "SELECT l.Value, t.Name FROM AD_Ref_List l, AD_Ref_List_Trl t "
                + "WHERE l.AD_Ref_List_ID=t.AD_Ref_List_ID"
                + " AND t.AD_Language='" + Env.GetAD_Language(Env.GetCtx()) + "'"
                + " AND l.AD_Reference_ID=?";
        }

        try
        {
            using var pstmt = DB.PrepareStatement(SQL, [AD_Reference_ID]);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                string value = rs.IsDBNull(0) ? "" : rs.GetString(0);
                string name = rs.IsDBNull(1) ? "" : rs.GetString(1);
                m_values[value] = name;
            }
        }
        catch (Exception e)
        {
            logger.Severe(SQL + " - " + e.Message);
        }
    }

    /// <summary>Java <c>addActionListener(ActionListener)</c>: adds the listener unless already registered.</summary>
    public void addActionListener(ActionListener? actionListener)
    {
        if (actionListener != null && !actionListeners.Contains(actionListener))
        {
            actionListeners.Add(actionListener);
        }
    }

    /// <summary>Java <c>getEvents()</c>: LISTENER_EVENTS.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>onEvent(Event event)</c>: a button click creates an ActionEvent and calls every action
    /// listener.</summary>
    public override void onEvent(object? eventArg)
    {
        string? name = eventArg switch
        {
            Event zkEvent => zkEvent.getName(),
            ZkEvent adempiereEvent => adempiereEvent.getName(),
            string eventName => eventName,
            _ => null,
        };

        if (Events.ON_CLICK.Equals(name))
        {
            var actionEvent = new ActionEvent(this, getColumnName(), Events.ON_CLICK);
            ActionListener[] listeners = [.. actionListeners];
            foreach (var listener in listeners)
            {
                listener.actionPerformed(actionEvent);
            }
        }
    }
}
