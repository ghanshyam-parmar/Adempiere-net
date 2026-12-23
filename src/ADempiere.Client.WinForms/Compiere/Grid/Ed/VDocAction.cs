using System.Globalization;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Displays the valid document-action options for a record, based on its document status, its document type and the
/// workflow/access checks, and stores the chosen action back into the tab. Port of
/// <c>org.compiere.grid.ed.VDocAction</c> (426 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>Frame</c> → <see cref="Form"/> through the ported <see cref="CDialog"/>.
/// <c>super(Env.getWindow(WindowNo), title, true)</c>: the ported <see cref="Env"/> has no window registry (Java's
/// <c>Env.s_windows</c> maps a window number to its <c>Window</c>), so the dialog is owned by
/// <see cref="Form.ActiveForm"/> — the window the action was started from.</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> is not ported; <see cref="AEnv.PositionCenterScreen"/> centres the
/// dialog on its screen, which is the same placement for the modal action dialog.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>CComboBox</c> → the ported <see cref="CComboBox"/>;
/// <c>JTextArea</c> → <see cref="CTextArea"/>; <c>JScrollPane</c> + <c>getViewport().add(message)</c> →
/// <see cref="CScrollPane"/>(<see cref="CTextArea"/>), the ported pane hosting its view directly (it is its own viewport)
/// with the pane's auto-scroll switched off because the ported text area already scrolls internally.</item>
/// <item><c>BorderLayout</c>/<c>FlowLayout</c> have no WinForms counterpart as objects: the five layout managers are
/// replaced by docking (<see cref="Control.Dock"/>) and by a right-to-left <see cref="FlowLayoutPanel"/> for Java's
/// right-aligned flow (with the combo added before the label, because a right-to-left flow puts the first control at the
/// right edge). The two Java layout fields disappear; the panels are kept.</item>
/// <item><c>pack()</c> → the explicit <see cref="Form.ClientSize"/>; <c>setPreferredSize(Dimension)</c> on the message →
/// <see cref="Control.Size"/>.</item>
/// <item><c>ActionListener</c> → the port's <see cref="AppsAction.ActionListenerHandler"/> shape,
/// <see cref="ActionPerformed"/>(<see cref="string"/>?, <see cref="Control"/>?): WinForms events carry neither the action
/// command nor the source, so both are parameters (the idiom of <c>VString</c>/<c>VImageDialog</c>).
/// <c>actionCombo.addActionListener(this)</c> → <see cref="ListControl.SelectedIndexChanged"/> (<see cref="CComboBox"/>
/// raises it where Swing raised <c>actionPerformed</c>); <c>confirmPanel.addActionListener(this)</c> →
/// <see cref="ConfirmPanel.AddActionListener"/>; <c>confirmPanel.addButton(batchButton)</c> →
/// <see cref="ConfirmPanel.AddComponent"/> plus <see cref="ConfirmPanel.WireButton"/> with
/// <see cref="ConfirmPanel.A_PROCESS"/> (the command the created process button carries), and
/// <c>batchButton.addActionListener(this)</c> is covered by that wiring.</item>
/// <item><c>ADialog.error(windowNo, parent, "WFActiveForRecord", wfStatus)</c>: the ported <see cref="ADialog.Error"/> has no
/// message-argument overload, so the argument is substituted into the message with
/// <see cref="Msg.GetMsg(System.Collections.Generic.IDictionary{string,object},string,object[])"/> before the call.</item>
/// <item><c>DocumentEngine.ACTION_Close</c> is <see cref="DocAction.ACTION_Close"/>: C# does not inherit interface
/// constants, so the Java inherited constant is qualified with the interface (the same substitution the ported
/// <see cref="DocumentEngine"/> records).</item>
/// <item><c>Env.getContextAsInt(ctx, WindowNo, context)</c> has no counterpart on the ported <see cref="Env"/> (only the
/// global-context overload exists); <see cref="GetContextAsInt"/> implements it locally with
/// <see cref="Env.GetContext(System.Collections.Generic.IDictionary{string,object},int,string)"/> and
/// <see cref="int.TryParse(string,out int)"/> — Java's own body.</item>
/// <item><c>String</c> → <see cref="string"/>; <c>Integer</c> → <see cref="int"/>? (the boxed values the tab returns are
/// cast with <c>as int?</c>); <c>ArrayList</c> → <see cref="List{T}"/>; <c>m_mTab.getValue</c>/<c>setValue</c> →
/// <see cref="GridTab.GetValue(string)"/>/<see cref="GridTab.SetValue(string,object)"/>; <c>MTable.get</c>/<c>getPO</c> →
/// <see cref="MTable.Get(System.Collections.Generic.IDictionary{string,object},int)"/>/<see cref="MTable.GetPO(int,string)"/>;
/// <c>MWFActivity.getActiveInfo</c> → <see cref="MWFActivity.GetActiveInfo"/>; <c>DocumentEngine.getValidActions</c>/
/// <c>readReferenceList</c>/<c>checkActionAccess</c> → <see cref="DocumentEngine.GetValidActions"/>/
/// <see cref="DocumentEngine.ReadReferenceList"/>/<see cref="DocumentEngine.CheckActionAccess"/>.</item>
/// <item><c>e.getActionCommand().equals(...)</c> → <see cref="string.Equals(string,string,StringComparison)"/> with
/// <see cref="StringComparison.Ordinal"/> (null-safe, where Java's command was never null).</item>
/// <item>The Java constructor's <c>VButton button</c> argument is not used by the Java body either; the port keeps it for
/// signature parity and records that.</item>
/// </list>
/// </remarks>
public class VDocAction : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -7800828832602048052L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VDocAction));

    /// <summary>The window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The base table id (Java <c>m_AD_Table_ID</c>).</summary>
    private int m_AD_Table_ID;

    /// <summary>Whether OK was pressed (Java <c>m_OKpressed</c>).</summary>
    private bool m_OKpressed;

    /// <summary>Whether the process should run in the background (Java <c>m_batch</c>).</summary>
    private bool m_batch;

    /// <summary>The tab the action is chosen for (Java <c>m_mTab</c>).</summary>
    private GridTab m_mTab;

    /// <summary>Reference values of DocAction (135), static cache (Java <c>s_value</c>).</summary>
    private static string?[]? s_value;

    /// <summary>Reference names of DocAction (135), static cache (Java <c>s_name</c>).</summary>
    private static string?[]? s_name;

    /// <summary>Reference descriptions of DocAction (135), static cache (Java <c>s_description</c>).</summary>
    private static string?[]? s_description;

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The north panel holding the label and the combo (Java <c>northPanel</c>).</summary>
    private readonly CPanel northPanel = new();

    /// <summary>The action combo box (Java <c>actionCombo</c>).</summary>
    private readonly CComboBox actionCombo = new();

    /// <summary>The action label (Java <c>actionLabel</c>).</summary>
    private readonly CLabel actionLabel = new();

    /// <summary>The message area showing the selected action's description (Java <c>message</c>).</summary>
    private readonly CTextArea message = new();

    /// <summary>The scroll pane around the message (Java <c>centerPane</c>; declared after the message it hosts).</summary>
    private readonly CScrollPane centerPane;

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>
    /// The "start in background" button (Java <c>batchButton</c>, created with
    /// <c>ConfirmPanel.createProcessButton(Msg.getMsg(ctx, "StartBackground"))</c>).
    /// </summary>
    private readonly CButton batchButton = ConfirmPanel.CreateProcessButton(Msg.GetMsg(Env.GetCtx(), "StartBackground"));

    /// <summary>
    /// Creates the dialog (Java <c>VDocAction(int, GridTab, VButton, int)</c>). Started from <c>APanel</c>;
    /// <see cref="GetNumberOfOptions"/> is used to decide whether to show it.
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="mTab">the tab.</param>
    /// <param name="button">the button that started the dialog (unused, as in Java).</param>
    /// <param name="Record_ID">the record id.</param>
    public VDocAction(int WindowNo, GridTab mTab, VButton button, int Record_ID)
        : base(Form.ActiveForm, Msg.Translate(Env.GetCtx(), "DocAction"), true)
    {
        _ = button;
        centerPane = new CScrollPane(message);
        log.Config("");
        m_WindowNo = WindowNo;
        m_mTab = mTab;
        //
        try
        {
            JbInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "", ex);
        }

        //	Dynamic init preparation.
        m_AD_Table_ID = GetContextAsInt(WindowNo, "BaseTable_ID");
        if (s_value is null)
        {
            ReadReference();
        }

        //
        DynInit(Record_ID);
        //
        AEnv.PositionCenterScreen(this);
    }

    /// <summary>Static layout (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        actionLabel.Text = Msg.Translate(Env.GetCtx(), "DocAction");
        actionCombo.SelectedIndexChanged += OnActionComboChanged;

        //	Java: message.setLineWrap(true); setWrapStyleWord(true); setBackground(inactive); setEditable(false).
        message.SetLineWrap(true);
        message.SetWrapStyleWord(true);
        message.BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        message.SetEditable(false);
        message.Size = new Size(350, 35);   //	Java: setPreferredSize(new Dimension(350, 35))
        message.Dock = DockStyle.Fill;

        //	Java's right-aligned FlowLayout: the flow panel is right-to-left so the pair stays at the right edge.
        var north = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            Dock = DockStyle.Fill,
        };
        north.Controls.Add(actionCombo);
        north.Controls.Add(actionLabel);
        northPanel.Dock = DockStyle.Top;
        northPanel.AutoSize = true;
        northPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        northPanel.Controls.Add(north);

        //	Center: the message in the scroll pane (Java: centerPane.getViewport().add(message)).
        centerPane.Dock = DockStyle.Fill;
        centerPane.AutoScroll = false;      //	the ported CTextArea scrolls internally (see the class remarks)

        //	Bottom: the confirm panel with the additional process button.
        confirmPanel.Dock = DockStyle.Bottom;
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.AddComponent(batchButton);
        confirmPanel.WireButton(batchButton, ConfirmPanel.A_PROCESS);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);

        //	Docking order: the fill is added first, then the top/bottom bands.
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(centerPane);
        mainPanel.Controls.Add(northPanel);
        mainPanel.Controls.Add(confirmPanel);
        Controls.Add(mainPanel);
        ClientSize = new Size(380, 160);
    }

    /// <summary>
    /// Dynamic init: determines the valid document actions from the document status for the different documents and fills
    /// the combo (Java <c>dynInit</c>). The Java Javadoc's DocStatus (131) / DocAction (135) reference tables are part of the
    /// model's reference data and are not repeated in the port.
    /// </summary>
    /// <param name="Record_ID">the record id.</param>
    private void DynInit(int Record_ID)
    {
        var docStatus = m_mTab.GetValue("DocStatus") as string;
        var docAction = m_mTab.GetValue("DocAction") as string;
        //
        var processing = m_mTab.GetValue("Processing");
        var orderType = Env.GetContext(Env.GetCtx(), m_WindowNo, "OrderType");
        var isSOTrx = Env.GetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx");

        if (docStatus is null)
        {
            message.SetText("*** ERROR ***");
            return;
        }

        log.Fine("DocStatus=" + docStatus
                 + ", DocAction=" + docAction + ", OrderType=" + orderType
                 + ", IsSOTrx=" + isSOTrx + ", Processing=" + processing
                 + ", AD_Table_ID=" + m_AD_Table_ID + ", Record_ID=" + Record_ID);

        var values = s_value ?? [];
        var names = s_name ?? [];
        var options = new string?[values.Length];
        var index = 0;

        /*
         * 	Check Existence of Workflow Activities
         */
        var wfStatus = MWFActivity.GetActiveInfo(Env.GetCtx(), m_AD_Table_ID, Record_ID);
        if (wfStatus is not null)
        {
            //	Java: ADialog.error(m_WindowNo, this, "WFActiveForRecord", wfStatus).
            ADialog.Error(m_WindowNo, this, Msg.GetMsg(Env.GetCtx(), "WFActiveForRecord", new object?[] { wfStatus }));
            return;
        }

        //	Status Change
        var tableName = m_mTab.GetTableName() ?? string.Empty;
        if (!CheckStatus(tableName, Record_ID, docStatus))
        {
            ADialog.Error(m_WindowNo, this, "DocumentStatusChanged");
            return;
        }

        /*******************
         *  General Actions
         */
        var docActionHolder = new string?[] { docAction };
        index = DocumentEngine.GetValidActions(docStatus, processing, orderType, isSOTrx, m_AD_Table_ID,
            docActionHolder, options);

        var table = MTable.Get(Env.GetCtx(), m_AD_Table_ID);
        var po = table?.GetPO(Record_ID, null);
        if (po is DocOptions docOptions)
        {
            index = docOptions.CustomizeValidActions(docStatus, processing, orderType, isSOTrx,
                m_AD_Table_ID, docActionHolder, options, index);
        }

        var doctypeId = m_mTab.GetValue("C_DocType_ID") as int?;
        if (doctypeId is null || doctypeId.Value == 0)
        {
            doctypeId = m_mTab.GetValue("C_DocTypeTarget_ID") as int?;
        }

        log.Fine("get doctype: " + (doctypeId?.ToString(CultureInfo.InvariantCulture) ?? "null"));
        if (doctypeId is not null)
        {
            index = DocumentEngine.CheckActionAccess(Env.GetAD_Client_ID(Env.GetCtx()),
                Env.GetAD_Role_ID(Env.GetCtx()),
                doctypeId.Value, options, index);
        }

        docAction = docActionHolder[0];

        /*
         * 	Fill actionCombo
         */
        for (var i = 0; i < index; i++)
        {
            //	Search for option and add it
            var added = false;
            for (var j = 0; j < values.Length && !added; j++)
            {
                if (string.Equals(options[i], values[j], StringComparison.Ordinal))
                {
                    actionCombo.AddElement(names[j]);
                    added = true;
                }
            }
        }

        //	setDefault
        if (string.Equals(docAction, DocAction.ACTION_None, StringComparison.Ordinal))
        {
            //	If None, suggest closing
            docAction = DocAction.ACTION_Close;
        }

        var defaultV = "";
        for (var i = 0; i < values.Length && defaultV.Length == 0; i++)
        {
            if (string.Equals(docAction, values[i], StringComparison.Ordinal))
            {
                defaultV = names[i] ?? string.Empty;
            }
        }

        if (defaultV.Length != 0)
        {
            actionCombo.SetSelectedItem(defaultV);
        }
    }

    /// <summary>
    /// Checks whether the record's document status is still the one the dialog was opened with (Java <c>checkStatus</c>).
    /// </summary>
    /// <param name="TableName">the table name.</param>
    /// <param name="Record_ID">the record id.</param>
    /// <param name="DocStatus">the current document status.</param>
    /// <returns><see langword="true"/> when the status has not changed.</returns>
    private bool CheckStatus(string TableName, int Record_ID, string DocStatus)
    {
        var sql = "SELECT 2 FROM " + TableName
                  + " WHERE " + TableName + "_ID=" + Record_ID.ToString(CultureInfo.InvariantCulture)
                  + " AND DocStatus='" + DocStatus + "'";
        var result = DB.GetSQLValue(null, sql);
        return result == 2;
    }

    /// <summary>The number of options available, used to decide whether to display the dialog (Java <c>getNumberOfOptions</c>).</summary>
    /// <returns>the item count.</returns>
    public int GetNumberOfOptions() => actionCombo.GetItemCount();

    /// <summary>Whether the process should be started (Java <c>isStartProcess</c>).</summary>
    /// <returns>whether OK was pressed.</returns>
    public bool IsStartProcess() => m_OKpressed;

    /// <summary>Whether the process should be started in the background (Java <c>isBatch</c>).</summary>
    /// <returns>the batch flag.</returns>
    public bool IsBatch() => m_batch;

    /// <summary>Fills the static DocAction Ref_List (135) value/name/description arrays (Java <c>readReference</c>).</summary>
    private void ReadReference()
    {
        var valueList = new List<string?>();
        var nameList = new List<string?>();
        var descriptionList = new List<string?>();

        DocumentEngine.ReadReferenceList(valueList, nameList, descriptionList);

        //	Convert to arrays.
        var size = valueList.Count;
        s_value = new string?[size];
        s_name = new string?[size];
        s_description = new string?[size];
        for (var i = 0; i < size; i++)
        {
            s_value[i] = valueList[i];
            s_name[i] = nameList[i];
            s_description[i] = descriptionList[i];
        }
    }

    /// <summary>
    /// Handles the confirm panel, the batch button and the action combo (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command (<see cref="ConfirmPanel.A_OK"/>, <see cref="ConfirmPanel.A_CANCEL"/>,
    /// <see cref="ConfirmPanel.A_PROCESS"/>), or <see langword="null"/> for the combo.</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        m_batch = ReferenceEquals(source, batchButton);
        if (m_batch || string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            if (Save())
            {
                Dispose();
                m_OKpressed = true;
                return;
            }
        }
        else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            Dispose();
            return;
        }
        else if (!ReferenceEquals(source, actionCombo))
        {
            return;
        }

        /*
         * 	ActionCombo: display the description for the selection
         */
        var index = GetSelectedIndex();

        //	Display description
        if (index != -1)
        {
            var descriptions = s_description ?? [];
            message.SetText(index < descriptions.Length ? descriptions[index] ?? string.Empty : string.Empty);
        }
    }

    /// <summary>The index of the selected choice in the reference arrays (Java <c>getSelectedIndex</c>).</summary>
    /// <returns>the index, or -1 when nothing matches.</returns>
    private int GetSelectedIndex()
    {
        var index = -1;

        //	get Selection
        var sel = actionCombo.SelectedItem as string;
        if (sel is null)
        {
            return index;
        }

        //	find it in the reference names
        var names = s_name ?? [];
        for (var i = 0; i < names.Length && index == -1; i++)
        {
            if (sel.Equals(names[i], StringComparison.Ordinal))
            {
                index = i;
            }
        }

        //
        return index;
    }

    /// <summary>Saves the selection to the tab (Java <c>save</c>).</summary>
    /// <returns><see langword="true"/> when the selection was saved to the tab.</returns>
    private bool Save()
    {
        var index = GetSelectedIndex();
        if (index == -1)
        {
            return false;
        }

        //	Save Selection
        var values = s_value ?? [];
        log.Config("DocAction=" + values[index]);
        _ = m_mTab.SetValue("DocAction", values[index]);
        return true;
    }

    /// <summary>Handles a combo-box selection change by showing the selected action's description.</summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnActionComboChanged(object? sender, EventArgs e)
    {
        _ = sender;
        ActionPerformed(null, actionCombo);
    }

    /// <summary>
    /// Returns a window-scoped context value as an integer (Java <c>Env.getContextAsInt(ctx, WindowNo, context)</c>),
    /// implemented locally because the ported <see cref="Env"/> only has the global-context overload.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or 0 when unset or unparsable.</returns>
    private static int GetContextAsInt(int windowNo, string? context)
    {
        var s = Env.GetContext(Env.GetCtx(), windowNo, context);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, CultureInfo.InvariantCulture);
        }
        catch (FormatException ex)
        {
            log.Log(LogLevel.Severe, "(" + context + ") = " + s, ex);
            return 0;
        }
    }
}
