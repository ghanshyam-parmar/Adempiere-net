using Compiere.Model;
using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.WDocActionPanel</c> (Java 386 lines): the document-action dialog. It selects
/// the valid document actions for the record's DocStatus (DocumentEngine.GetValidActions + DocOptions customisation +
/// DocAction access check), shows the action list with its description and returns the chosen action to the grid tab
/// on OK (or closes without change on Cancel).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>org.zkforge.keylistener.Keylistener</c>/<c>KeyEvent</c> → the ported
/// <see cref="Component.Keylistener"/> (ctrl keys and last key code); <c>org.zkoss.zul.Space</c> → the private nested
/// <see cref="Space"/> stand-in.</item>
/// <item><c>Window.getAttribute/setAttribute</c> are the ported members; the ZK event dispatch is
/// <see cref="onEvent"/> with <see cref="ZkEvent"/> (or the raw target).</item>
/// <item><c>DocumentEngine.ACTION_Close</c> is the ported <see cref="DocAction.ACTION_Close"/> constant.</item>
/// </list>
/// </remarks>
public class WDocActionPanel : Component.Window
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -1467198100278350775L;

    /// <summary>Java <c>KEYBOARD_KEY_RETURN</c> (13).</summary>
    private const int KEYBOARD_KEY_RETURN = 13;

    /// <summary>Logger (Java <c>logger</c>).</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(WDocActionPanel));

    /// <summary>Java <c>lblDocAction</c>.</summary>
    private Label lblDocAction = new();

    /// <summary>Java <c>label</c> (the description of the selected action).</summary>
    private Label label = new();

    /// <summary>Java <c>lstDocAction</c>.</summary>
    private Listbox lstDocAction = new();

    /// <summary>The grid tab (Java <c>gridTab</c>).</summary>
    private readonly GridTab gridTab;

    /// <summary>Java <c>s_value</c>.</summary>
    private string?[] s_value = [];

    /// <summary>Java <c>s_name</c>.</summary>
    private string?[] s_name = [];

    /// <summary>Java <c>s_description</c>.</summary>
    private string?[] s_description = [];

    /// <summary>Java <c>DocStatus</c>.</summary>
    private readonly string? DocStatus;

    /// <summary>Java <c>DocAction</c>.</summary>
    private string? DocAction;

    /// <summary>Java <c>m_AD_Table_ID</c>.</summary>
    private readonly int m_AD_Table_ID;

    /// <summary>Java <c>m_OKpressed</c>.</summary>
    private bool m_OKpressed;

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private ConfirmPanel confirmPanel = new(true);

    /// <summary>Java <c>keyListener</c>.</summary>
    private Keylistener keyListener = new();

    /// <summary>Java ctor <c>WDocActionPanel(GridTab mgridTab)</c>.</summary>
    public WDocActionPanel(GridTab mgridTab)
    {
        gridTab = mgridTab;
        DocStatus = gridTab.GetValue("DocStatus") as string;
        DocAction = gridTab.GetValue("DocAction") as string;

        m_AD_Table_ID = Env.GetContextAsInt(Env.GetCtx(), gridTab.GetWindowNo(), "BaseTable_ID");

        readReference();
        initComponents();
        dynInit();

        init();
        setAttribute("mode", "modal");
    }

    /// <summary>Java <c>dynInit()</c>: determines the valid document actions for the DocStatus and fills the list.
    /// </summary>
    private void dynInit()
    {
        //
        var Processing = gridTab.GetValue("Processing");
        var OrderType = Env.GetContext(Env.GetCtx(), gridTab.GetWindowNo(), "OrderType");
        var IsSOTrx = Env.GetContext(Env.GetCtx(), gridTab.GetWindowNo(), "IsSOTrx");

        if (DocStatus is null)
        {
            //  message.setText("*** ERROR ***");
            return;
        }

        logger.Fine("DocStatus=" + DocStatus
            + ", DocAction=" + DocAction + ", OrderType=" + OrderType
            + ", IsSOTrx=" + IsSOTrx + ", Processing=" + Processing
            + ", AD_Table_ID=" + gridTab.GetAD_Table_ID() + ", Record_ID=" + gridTab.GetRecord_ID());
        var index = 0;
        if (lstDocAction.getSelectedItem()?.getValue() is { } selectedValue)
        {
            var selected = selectedValue.ToString();

            for (var i = 0; i < s_value.Length && index == 0; i++)
            {
                if (s_value[i] == selected)
                {
                    index = i;
                }
            }
        }

        var options = new string?[s_value.Length];
        //  Check Existence of Workflow Activities.
        var wfStatus = MWFActivity.GetActiveInfo(Env.GetCtx(), m_AD_Table_ID, gridTab.GetRecord_ID());
        if (wfStatus is not null)
        {
            FDialog.error(gridTab.GetWindowNo(), this, "WFActiveForRecord", wfStatus);
            return;
        }

        //  Status Change.
        if (!checkStatus(gridTab.GetTableName() ?? string.Empty, gridTab.GetRecord_ID(), DocStatus))
        {
            FDialog.error(gridTab.GetWindowNo(), this, "DocumentStatusChanged");
            return;
        }

        //  General Actions.
        string?[] docActionHolder = [DocAction];
        index = DocumentEngine.GetValidActions(DocStatus, Processing, OrderType, IsSOTrx,
            m_AD_Table_ID, docActionHolder, options);

        var table = MTable.Get(Env.GetCtx(), m_AD_Table_ID);
        var po = table?.GetPO(gridTab.GetRecord_ID(), null);
        if (po is DocOptions docOptions)
        {
            index = docOptions.CustomizeValidActions(DocStatus, Processing, OrderType, IsSOTrx,
                m_AD_Table_ID, docActionHolder, options, index);
        }

        var doctypeId = ToInt(gridTab.GetValue("C_DocType_ID"));
        if (doctypeId == 0)
        {
            doctypeId = ToInt(gridTab.GetValue("C_DocTypeTarget_ID"));
        }

        logger.Fine("get doctype: " + doctypeId);
        if (doctypeId != 0)
        {
            index = DocumentEngine.CheckActionAccess(Env.GetAD_Client_ID(Env.GetCtx()),
                Env.GetAD_Role_ID(Env.GetCtx()),
                doctypeId, options, index);
        }

        DocAction = docActionHolder[0];

        //  Fill actionCombo.
        var firstadded = true;
        for (var i = 0; i < index; i++)
        {
            //  Search for the option and add it.
            var added = false;

            for (var j = 0; j < s_value.Length && !added; j++)
            {
                if (options[i] == s_value[j])
                {
                    var newitem = lstDocAction.appendItem(s_name[j], s_value[j]);
                    if (firstadded)
                    {
                        //  Select by default the first added item - can be changed below.
                        lstDocAction.setSelectedItem(newitem);
                        firstadded = false;
                    }

                    added = true;
                }
            }
        }

        //  Look if the current DocAction is within the list and assign it as selected if it exists.
        var lst = lstDocAction.getItems();
        foreach (var item in lst)
        {
            var value = item.getValue()?.ToString();

            if (DocAction == value)
            {
                lstDocAction.setSelectedItem(item);
                label.setValue(s_description[getSelectedIndex()]);
            }
        }

        //  setDefault.
        if (DocAction == "--")  //  If None, suggest closing.
        {
            DocAction = Compiere.Process.DocAction.ACTION_Close;
        }
    }

    /// <summary>Java <c>checkStatus(String TableName, int Record_ID, String DocStatus)</c>: checks the record still
    /// has the given DocStatus (a SELECT of 2 returns 2).</summary>
    private static bool checkStatus(string TableName, int Record_ID, string DocStatus)
    {
        var sql = "SELECT 2 FROM " + TableName
            + " WHERE " + TableName + "_ID=" + Record_ID
            + " AND DocStatus='" + DocStatus + "'";
        var result = DB.GetSQLValue(null, sql);
        return result == 2;
    }

    /// <summary>Java <c>initComponents()</c>: the DocAction label, description label, action list and confirm panel.
    /// </summary>
    private void initComponents()
    {
        lblDocAction = new Label();
        lblDocAction.setId("lblDocAction");
        lblDocAction.setValue(Msg.Translate(Env.GetCtx(), "DocAction"));

        label = new Label();
        label.setId("label");

        lstDocAction = new Listbox();
        lstDocAction.setId("lstDocAction");
        lstDocAction.setRows(0);
        lstDocAction.setMold("select");
        lstDocAction.setWidth("100px");
        lstDocAction.addEventListener("onSelect", this);

        confirmPanel = new ConfirmPanel(true);
        confirmPanel.addActionListener("onClick", this);
    }

    /// <summary>Java <c>init()</c>: the 400px grid with the action panel/description/spacer/confirm rows, the title
    /// DocAction, width 410px, border normal, the key listener (#enter / onCTRL_KEY) and the onCancel listener.</summary>
    private void init()
    {
        var grid = GridFactory.newGridLayout();
        grid.setId("grd");
        grid.setWidth("400px");

        var rows = new Rows();

        var rowDocAction = new Row();
        var rowLabel = new Row();
        var rowConfirm = new Row();
        var rowSpacer = new Row();

        var pnlDocAction = new Panel();
        pnlDocAction.appendChild(lblDocAction);
        pnlDocAction.appendChild(lstDocAction);

        rowDocAction.appendChild(pnlDocAction);
        rowDocAction.setAlign("right");
        rowLabel.appendChild(label);
        rowConfirm.appendChild(confirmPanel);
        rowSpacer.appendChild(new Space());
        rows.appendChild(rowDocAction);
        rows.appendChild(rowLabel);
        rows.appendChild(rowSpacer);
        rows.appendChild(rowConfirm);

        grid.appendChild(rows);
        setTitle(Msg.Translate(Env.GetCtx(), "DocAction"));
        setWidth("410px");
        setBorder("normal");
        appendChild(grid);

        keyListener = new Keylistener();

        keyListener.setCtrlKeys("#enter");
        keyListener.addEventListener("onCTRL_KEY", this);
        appendChild(keyListener);
        addEventListener("onCancel", this);
    }

    /// <summary>Java <c>isStartProcess()</c>: whether OK was pressed.</summary>
    public bool isStartProcess() => m_OKpressed;

    /// <summary>Java <c>onEvent(Event event)</c>: OK/Enter sets the selected DocAction and detaches; Cancel detaches
    /// without change; a select event shows the action's description.</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        var target = evt?.getTarget() ?? eventArg;
        var name = evt?.getName();

        if (name == "onClick" || ReferenceEquals(target, keyListener))
        {
            var code = 0;
            if (name == "onCTRL_KEY")
            {
                code = keyListener.getKeyCode();
            }

            if (ReferenceEquals(target, confirmPanel.getButton("Ok")) || code == KEYBOARD_KEY_RETURN)
            {
                m_OKpressed = true;
                setValue();
                detach();
            }
        }

        if (ReferenceEquals(target, confirmPanel.getButton("Cancel")) || name == "onCancel")
        {
            m_OKpressed = false;
            detach();
        }
        else if (name == "onSelect")
        {
            if (ReferenceEquals(lstDocAction, target))
            {
                label.setValue(s_description[getSelectedIndex()]);
            }
        }
    }

    /// <summary>Java <c>setValue()</c>: saves the selected action to the grid tab's DocAction.</summary>
    private void setValue()
    {
        var index = getSelectedIndex();
        //  Save Selection.
        logger.Config("DocAction=" + s_value[index]);
        gridTab.SetValue("DocAction", s_value[index]);
    }  //  save

    /// <summary>Java <c>readReference()</c>: reads the DocAction reference list into the value/name/description
    /// arrays.</summary>
    private void readReference()
    {
        var v_value = new List<string?>();
        var v_name = new List<string?>();
        var v_description = new List<string?>();

        DocumentEngine.ReadReferenceList(v_value, v_name, v_description);

        var size = v_value.Count;
        s_value = new string?[size];
        s_name = new string?[size];
        s_description = new string?[size];

        for (var i = 0; i < size; i++)
        {
            s_value[i] = v_value[i];
            s_name[i] = v_name[i];
            s_description[i] = v_description[i];
        }
    }  //  readReference

    /// <summary>Java <c>getSelectedIndex()</c>: the index of the selected action value in <c>s_value</c> (0 when none).
    /// </summary>
    public int getSelectedIndex()
    {
        var index = 0;
        if (lstDocAction.getSelectedItem() is { } selectedItem)
        {
            var selected = selectedItem.getValue()?.ToString();

            for (var i = 0; i < s_value.Length && index == 0; i++)
            {
                if (s_value[i] == selected)
                {
                    index = i;
                    break;
                }
            }
        }

        return index;
    }  //  getSelectedIndex

    /// <summary>Java <c>getNumberOfOptions()</c>: the item count of the action list (0 before it is created).</summary>
    public int getNumberOfOptions() => lstDocAction is not null ? lstDocAction.getItemCount() : 0;

    /// <summary>Converts a context/grid-tab value to an integer (0 when null or non-numeric).</summary>
    private static int ToInt(object? value) => value switch
    {
        int i => i,
        long l => (int)l,
        decimal d => (int)d,
        double d => (int)d,
        null => 0,
        _ => int.TryParse(value.ToString(), System.Globalization.NumberStyles.Integer,
            System.Globalization.CultureInfo.InvariantCulture, out var parsed) ? parsed : 0,
    };

    /// <summary>Stand-in for <c>org.zkoss.zul.Space</c>.</summary>
    private sealed class Space : HtmlBasedComponent
    {
    }

}
