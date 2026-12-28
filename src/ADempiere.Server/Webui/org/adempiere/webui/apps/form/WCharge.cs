using Compiere.Apps.Forms;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WCharge</c> (Java 464 lines): the "generate charges from natural accounts"
/// custom form. The non-visual half is the shared <see cref="Charge"/> controller (element values of the primary
/// accounting schema, charge creation and charge-account update); this class builds the ZK layout (new-charge grid on
/// North, account table on Center, confirmation grid on South), feeds the account table from the controller and handles
/// the Create / Create-from-account / OK events.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>ListModelTable(data)</c> (row-vector constructor) is built row by row into the ported
/// <c>ListModelTable&lt;object?&gt;</c> (<see cref="newListModelTable"/>), and <c>WListbox.setData(model, names)</c>
/// re-renders as in Java.</item>
/// <item>ZK's <c>WrongValueException</c> is the local stand-in (declared with the ported LoginPanel, same assembly).
/// </item>
/// <item>The C# port has no ZK event bus: <see cref="onEvent"/> accepts a <see cref="ZkEvent"/> (or the raw target),
/// the confirm panel's OK id is read through <c>getId()</c>.</item>
/// <item><see cref="GetForm()"/> implements <see cref="IFormController"/> with the <see cref="ADForm"/> return type (Java
/// <c>ADForm getForm()</c>).</item>
/// </list>
/// </remarks>
public class WCharge : Charge, IFormController
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = 4210542409436277344L;

    /// <summary>The form window (Java <c>CustomForm form</c>).</summary>
    private readonly CustomForm form = new();

    /// <summary>AD_Message for "Create" (Java <c>AD_MESSAGE_CREATE</c>).</summary>
    private const string AD_MESSAGE_CREATE = "Create";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private new static readonly CLogger log = CLogger.GetCLogger(typeof(WCharge));

    //  New panel.
    /// <summary>Grid for the components that create a new charge account (Java <c>m_grdNew</c>).</summary>
    private readonly Grid m_grdNew = GridFactory.newGridLayout();

    /// <summary>Value (key) field label (Java <c>m_lblValue</c>).</summary>
    private readonly Label m_lblValue = new();

    /// <summary>Field for the value (key) of the new account (Java <c>m_txbValueField</c>).</summary>
    private readonly Textbox m_txbValueField = new();

    /// <summary>Whether the new account is an expense account (Java <c>m_chbIsExpense</c>).</summary>
    private readonly Checkbox m_chbIsExpense = new();

    /// <summary>Name field label (Java <c>m_lblName</c>).</summary>
    private readonly Label m_lblName = new();

    /// <summary>Field for the name of the new account (Java <c>m_txbNameField</c>).</summary>
    private readonly Textbox m_txbNameField = new();

    /// <summary>Button that creates the new account (Java <c>m_btnNew</c>).</summary>
    private readonly Button m_btnNew = new();

    //  Account panel.
    /// <summary>Panel that hosts the account table and the Create-from-account button (Java <c>m_pnlAccount</c>).
    /// </summary>
    private readonly Panel m_pnlAccount = new();

    /// <summary>Button that creates charges from the selected account (Java <c>m_btnAccount</c>).</summary>
    private readonly Button m_btnAccount = new();

    /// <summary>The account table (Java <c>m_tblData</c>).</summary>
    private readonly WListbox m_tblData = new();

    /// <summary>The confirmation panel (Java <c>m_pnlConfirm</c>).</summary>
    private readonly ConfirmPanel m_pnlConfirm = new();

    /// <summary>The confirmation grid (Java <c>m_grdConfirm</c>).</summary>
    private readonly Grid m_grdConfirm = GridFactory.newGridLayout();

    /// <summary>
    /// Java nested enum <c>EColumn</c>: the column indices and titles of the account table.
    /// </summary>
    private sealed class EColumn
    {
        private readonly int m_index;
        private readonly string m_title;

        /// <summary>Select column.</summary>
        public static readonly EColumn SELECT = new(0, "Select");

        /// <summary>Value column.</summary>
        public static readonly EColumn VALUE = new(1, "Value");

        /// <summary>Name column.</summary>
        public static readonly EColumn NAME = new(2, "Name");

        /// <summary>Expense column.</summary>
        public static readonly EColumn EXPENSE = new(3, "Expense");

        private EColumn(int index, string title)
        {
            m_index = index;
            m_title = title;
        }

        /// <summary>Java <c>index()</c>: the column index.</summary>
        public int index() => m_index;

        /// <summary>Java <c>title()</c>: the column title.</summary>
        public string title() => m_title;

        /// <summary>Java <c>count()</c>: the number of columns.</summary>
        public static int count() => 4;
    }

    /// <summary>Java default constructor: <c>super(); initForm();</c>.</summary>
    public WCharge()
    {
        initForm();
    }

    /// <summary>Java <c>initForm()</c>: static components, dynamic data and the ZK layout.</summary>
    protected void initForm()
    {
        log.Info("");
        try
        {
            staticInitialise();
            dynamicInitialise();
            zkInit();
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", e);
        }
    }

    /// <summary>Java <c>staticInitialise()</c>: creates the new-charge / account / confirm panels.</summary>
    private void staticInitialise()
    {
        createNewChargePanel();
        createAccountPanel();
        createConfirmPanel();
    }

    /// <summary>Java <c>zkInit()</c>: the form's border layout (new-charge grid North, account panel Center,
    /// confirm grid South).</summary>
    private void zkInit()
    {
        var contentPane = new Borderlayout();
        form.appendChild(contentPane);

        var north = new North();
        contentPane.appendChild(north);
        north.appendChild(m_grdNew);

        var center = new Center();
        contentPane.appendChild(center);
        center.appendChild(m_pnlAccount);

        var south = new South();
        contentPane.appendChild(south);
        var southPanel = new Panel();
        south.appendChild(southPanel);
        southPanel.appendChild(new Separator());
        southPanel.appendChild(m_grdConfirm);
    }

    /// <summary>Java <c>createAccountPanel()</c>: the account table panel and its "Create From Account" button.
    /// </summary>
    private void createAccountPanel()
    {
        var borderlayout = new Borderlayout();
        borderlayout.setStyle("position: absolute");
        borderlayout.setWidth("100%");
        borderlayout.setHeight("100%");
        m_pnlAccount.appendChild(borderlayout);

        var north = new North();
        north.setBorder("none");
        borderlayout.appendChild(north);
        var label = new Label(Msg.GetMsg(Env.GetCtx(), "ChargeFromAccount"));
        label.setStyle("font-weight: bold;");
        north.appendChild(label);

        var center = new Center();
        center.setBorder("none");
        center.setFlex(true);
        center.setAutoscroll(true);
        borderlayout.appendChild(center);
        center.appendChild(m_tblData);

        var south = new South();
        south.setBorder("none");
        borderlayout.appendChild(south);
        var southPanel = new Panel();
        southPanel.setAlign("right");
        south.appendChild(southPanel);
        m_btnAccount.setLabel(Msg.GetMsg(Env.GetCtx(), AD_MESSAGE_CREATE) + " " + Msg.GetMsg(Env.GetCtx(), "From")
            + " " + Msg.GetElement(Env.GetCtx(), "Account_ID"));
        m_btnAccount.addEventListener("onClick", this);
        southPanel.appendChild(m_btnAccount);
    }

    /// <summary>Java <c>createNewChargePanel()</c>: the grid for a new chargeable account (value, name, expense).
    /// </summary>
    private void createNewChargePanel()
    {
        const int nameFieldColumns = 20;
        const int valueFieldColumns = 10;

        //  Top row.
        m_lblValue.setValue(Msg.Translate(Env.GetCtx(), EColumn.VALUE.title()));
        m_txbValueField.setCols(valueFieldColumns);
        m_chbIsExpense.setChecked(true);
        m_chbIsExpense.setLabel(Msg.GetMsg(Env.GetCtx(), EColumn.EXPENSE.title()));

        //  Bottom row.
        m_lblName.setValue(Msg.Translate(Env.GetCtx(), EColumn.NAME.title()));
        m_txbNameField.setCols(nameFieldColumns);
        m_btnNew.setLabel(Msg.GetMsg(Env.GetCtx(), AD_MESSAGE_CREATE) + " "
            + Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "New")));
        m_btnNew.addEventListener("onClick", this);

        var rows = new Rows();
        m_grdNew.appendChild(rows);

        var row = new Row();
        rows.appendChild(row);
        row.setSpans("3");
        var label = new Label(Msg.GetMsg(Env.GetCtx(), "ChargeNewAccount"));
        label.setStyle("font-weight: bold;");
        row.appendChild(label);

        row = new Row();
        rows.appendChild(row);
        row.appendChild(m_lblValue);
        row.appendChild(m_txbValueField);
        row.appendChild(m_chbIsExpense);

        row = new Row();
        rows.appendChild(row);
        row.appendChild(m_lblName);
        row.appendChild(m_txbNameField);
        row.appendChild(m_btnNew);

        row = new Row();
        rows.appendChild(row);
        row.setSpans("3");
        row.appendChild(new Separator());
    }

    /// <summary>Java <c>dynamicInitialise()</c>: finds the charge element, loads the account data and sets the column
    /// classes / tax category.</summary>
    private void dynamicInitialise()
    {
        FindChargeElementID();
        var model = newListModelTable(GetData());
        m_tblData.setData(model, GetColumnNames());
        SetColumnClass(m_tblData);
        FindTaxCategoryID();
    }

    /// <summary>Java <c>new ListModelTable(data)</c>: the ported collection constructor stores each element in a single
    /// cell, so the rows/cells are copied one by one.</summary>
    private static ListModelTable<object?> newListModelTable(List<List<object?>> rows)
    {
        var columns = 0;
        foreach (var row in rows)
        {
            columns = Math.Max(columns, row.Count);
        }

        var model = new ListModelTable<object?>();
        model.setNoColumns(columns);
        model.setNoRows(rows.Count);
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            for (var columnIndex = 0; columnIndex < row.Count; columnIndex++)
            {
                model.setDataAt(row[columnIndex], rowIndex, columnIndex);
            }
        }

        return model;
    }

    /// <summary>Java <c>onEvent(Event)</c>: OK (or no charge element) closes the form, the Create buttons create the
    /// new account / charges.</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        var target = evt?.getTarget() ?? eventArg;
        log.Info(evt?.getName() ?? "");
        //
        var targetId = target switch
        {
            ConfirmPanel panel => panel.getId(),
            Button button => button.getId(),
            string text => text,
            _ => null,
        };
        if (targetId == ConfirmPanel.A_OK || m_C_Element_ID == 0)
        {
            close();
        }
        //  New account.
        else if (ReferenceEquals(target, m_btnNew))
        {
            createNew();
        }
        else if (ReferenceEquals(target, m_btnAccount))
        {
            createAccount();
        }
    }

    /// <summary>Java <c>createNew()</c>: creates the element value and the charge for the entered value/name; reports
    /// missing mandatory fields and the FDialog result.</summary>
    private void createNew()
    {
        log.Config("");
        //  Get input.
        var value = m_txbValueField.getValue();
        if (value is null || value.Length == 0)
        {
            throw new WrongValueException(m_txbValueField,
                Msg.GetMsg(Env.GetCtx(), "FillMandatory") + m_lblValue.getValue());
        }

        var name = m_txbNameField.getText();
        if (name is null || name.Length == 0)
        {
            throw new WrongValueException(m_txbNameField,
                Msg.GetMsg(Env.GetCtx(), "FillMandatory") + m_lblName.getValue());
        }

        //  Create element.
        var elementValueId = CreateElementValue(value, name, m_chbIsExpense.isChecked());
        if (elementValueId == 0)
        {
            FDialog.error(form.getWindowNo(), form, "ChargeNotCreated", name);
            return;
        }

        //  Create charge.
        var chargeId = CreateCharge(name, elementValueId);
        if (chargeId == 0)
        {
            FDialog.error(form.getWindowNo(), form, "ChargeNotCreated", name);
            return;
        }

        FDialog.info(form.getWindowNo(), form, "ChargeCreated", name);
    }

    /// <summary>Java <c>createAccount()</c>: creates charges for the selected accounts and reports the created /
    /// rejected lists.</summary>
    private void createAccount()
    {
        CreateAccount(m_tblData);
        if (listCreated is { Length: > 0 })
        {
            FDialog.info(form.getWindowNo(), form, "ChargeCreated", listCreated.ToString());
        }

        if (listRejected is { Length: > 0 })
        {
            FDialog.error(form.getWindowNo(), form, "ChargeNotCreated", listRejected.ToString());
        }
    }

    /// <summary>Java <c>createConfirmPanel()</c>: the confirmation panel with its OK listener in the confirm grid.
    /// </summary>
    public void createConfirmPanel()
    {
        var rows = new Rows();
        var row = new Row();
        m_pnlConfirm.addActionListener(this);
        row.appendChild(m_pnlConfirm);
        rows.appendChild(row);
        m_grdConfirm.appendChild(rows);
    }

    /// <summary>Java <c>close()</c>: closes the active desktop window.</summary>
    public void close()
    {
        if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }

    /// <summary>Java <c>getForm()</c>: the custom form.</summary>
    public ADForm getForm() => form;

    /// <inheritdoc />
    ADForm? IFormController.GetForm() => form;
}
