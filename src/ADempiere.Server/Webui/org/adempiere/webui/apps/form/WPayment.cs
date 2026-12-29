using Adempiere.Controller;
using Adempiere.Controller.Ed;
using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WPayment</c> (Java 1106 lines): the payment dialog. The dialog shows the
/// payment-rule selector and one panel per payment rule (credit card K, direct debit/credit T/D, cheque S, cash B, payment
/// term P); all model/validation behaviour is in the ported <see cref="PaymentFormController"/>
/// (<c>org.adempiere.controller.PaymentFormController</c>, moved to Core), and this class implements the Java
/// <c>CPaymentEditor</c> contract so the controller can read the edited values.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ZK widgets are the port's component stand-ins (<see cref="Window"/>, <see cref="Borderlayout"/>,
/// <see cref="North"/>/<see cref="Center"/>/<see cref="South"/>, <see cref="Panel"/>, <see cref="Grid"/>/
/// <see cref="Rows"/>/<see cref="Row"/>, <see cref="Label"/>, <see cref="Listbox"/>, <see cref="Textbox"/>,
/// <see cref="Button"/>, <see cref="ConfirmPanel"/>). ZK <c>Space</c> spacers become <see cref="Separator"/>;
/// <c>LayoutUtils.addSclass</c> is omitted (cosmetic).</item>
/// <item><c>WButtonEditor button</c> is the typed ported editor; its <c>getValues()</c> dictionary is copied into
/// <c>IDictionary&lt;string, string?&gt;</c> for the controller.</item>
/// <item>ZK events are dispatched through <see cref="onEvent"/> with a <see cref="ZkEvent"/> (or the raw target / button
/// id string); <c>AuEcho("runProcessOnline")</c> calls <see cref="runProcessOnline"/> synchronously.</item>
/// <item><c>BusyDialog</c> is created/disposed as a marker (no ZK page highlight); <c>FDialog.ask</c> in the port always
/// answers no, so the "PaymentCreateConfirmation" question follows the Java short-circuit when the answer is false.</item>
/// </list>
/// </remarks>
public class WPayment : Component.Window, CPaymentEditor
{
    /// <summary>Java FIELD_payment ("paymentCombo", from CPaymentEditor).</summary>
    public const string FIELD_payment = "paymentCombo";

    /// <summary>Java FIELD_kType.</summary>
    public const string FIELD_kType = "kTypeCombo";

    /// <summary>Java FIELD_kNumber.</summary>
    public const string FIELD_kNumber = "kNumberField";

    /// <summary>Java FIELD_kName.</summary>
    public const string FIELD_kName = "kNameField";

    /// <summary>Java FIELD_kExp.</summary>
    public const string FIELD_kExp = "kExpField";

    /// <summary>Java FIELD_kApproval.</summary>
    public const string FIELD_kApproval = "kApprovalField";

    /// <summary>Java FIELD_kAmount.</summary>
    public const string FIELD_kAmount = "kAmountField";

    /// <summary>Java FIELD_tAccount.</summary>
    public const string FIELD_tAccount = "tAccountCombo";

    /// <summary>Java FIELD_sCheckNumber.</summary>
    public const string FIELD_sCheckNumber = "sCheckNumberField";

    /// <summary>Java FIELD_sAccountNumber.</summary>
    public const string FIELD_sAccountNumber = "sAccountNumberField";

    /// <summary>Java FIELD_sRouting.</summary>
    public const string FIELD_sRouting = "sRoutingField";

    /// <summary>Java FIELD_sCurrency.</summary>
    public const string FIELD_sCurrency = "sCurrencyCombo";

    /// <summary>Java FIELD_bCurrency.</summary>
    public const string FIELD_bCurrency = "bCurrencyCombo";

    /// <summary>Java FIELD_pTerm.</summary>
    public const string FIELD_pTerm = "pTermCombo";

    /// <summary>Java FIELD_bAmount.</summary>
    public const string FIELD_bAmount = "bAmountField";

    /// <summary>Java FIELD_sAmount.</summary>
    public const string FIELD_sAmount = "sAmountField";

    /// <summary>Java FIELD_bDate.</summary>
    public const string FIELD_bDate = "bDateField";

    /// <summary>Java FIELD_sCheck.</summary>
    public const string FIELD_sCheck = "sCheckField";

    /// <summary>Java FIELD_sBankAccount.</summary>
    public const string FIELD_sBankAccount = "sBankAccountCombo";

    /// <summary>Java FIELD_bCashBook.</summary>
    public const string FIELD_bCashBook = "bCashBookCombo";

    /// <summary>Java FIELD_tAmount.</summary>
    public const string FIELD_tAmount = "tAmountField";

    /// <summary>Java <c>windowNo</c>.</summary>
    public int windowNo { get; }

    /// <summary>Java <c>m_initOK</c>.</summary>
    public bool initOK { get; private set; }

    /// <summary>Java <c>m_needSave</c>.</summary>
    public bool m_needSave { get; set; }

    /// <summary>Java <c>m_isLocked</c>.</summary>
    private bool m_isLocked;

    /// <summary>Java <c>log</c>.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WPayment));

    /// <summary>Java <c>controller</c>: the payment form controller (moved to Core).</summary>
    private PaymentFormController controller = null!;

    //  Layout
    /// <summary>Java <c>mainPanel</c>.</summary>
    public Panel mainPanel { get; } = new();

    /// <summary>Java <c>mainLayout</c>.</summary>
    public Borderlayout mainLayout { get; } = new();

    /// <summary>Java <c>northPanel</c>.</summary>
    public Panel northPanel { get; } = new();

    /// <summary>Java <c>centerPanel</c>.</summary>
    public Panel centerPanel { get; } = new();

    /// <summary>Java <c>centerLayout</c>: the payment-rule panels (kPanel, tPanel, sPanel, pPanel, bPanel).</summary>
    public List<Panel> centerLayout { get; } = [];

    /// <summary>Java <c>bPanel</c>.</summary>
    public Panel bPanel { get; } = new();

    /// <summary>Java <c>kPanel</c>.</summary>
    public Panel kPanel { get; } = new();

    /// <summary>Java <c>tPanel</c>.</summary>
    public Panel tPanel { get; } = new();

    /// <summary>Java <c>sPanel</c>.</summary>
    public Panel sPanel { get; } = new();

    /// <summary>Java <c>pPanel</c>.</summary>
    public Panel pPanel { get; } = new();

    /// <summary>Java <c>northLayout</c>.</summary>
    public Grid northLayout { get; } = GridFactory.newGridLayout();

    /// <summary>Java <c>kLayout</c>.</summary>
    public Grid kLayout { get; } = GridFactory.newGridLayout();

    /// <summary>Java <c>sPanelLayout</c>.</summary>
    public Grid sPanelLayout { get; } = GridFactory.newGridLayout();

    /// <summary>Java <c>bPanelLayout</c>.</summary>
    public Grid bPanelLayout { get; } = GridFactory.newGridLayout();

    /// <summary>Java <c>tPanelLayout</c>.</summary>
    public Grid tPanelLayout { get; } = GridFactory.newGridLayout();

    /// <summary>Java <c>pPanelLayout</c>.</summary>
    public Grid pPanelLayout { get; } = GridFactory.newGridLayout();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    //  Fields
    /// <summary>Java <c>paymentCombo</c>.</summary>
    public Component.Listbox paymentCombo { get; } = new();

    /// <summary>Java <c>paymentLabel</c>.</summary>
    public Component.Label paymentLabel { get; } = new();

    /// <summary>Java <c>kTypeCombo</c>.</summary>
    public Component.Listbox kTypeCombo { get; } = new();

    /// <summary>Java <c>kTypeLabel</c>.</summary>
    public Component.Label kTypeLabel { get; } = new();

    /// <summary>Java <c>kNameField</c>.</summary>
    public Component.Textbox kNameField { get; } = new();

    /// <summary>Java <c>kNameLabel</c>.</summary>
    public Component.Label kNameLabel { get; } = new();

    /// <summary>Java <c>kNumberField</c>.</summary>
    public Component.Textbox kNumberField { get; } = new();

    /// <summary>Java <c>kNumberLabel</c>.</summary>
    public Component.Label kNumberLabel { get; } = new();

    /// <summary>Java <c>kExpField</c>.</summary>
    public Component.Textbox kExpField { get; } = new();

    /// <summary>Java <c>kExpLabel</c>.</summary>
    public Component.Label kExpLabel { get; } = new();

    /// <summary>Java <c>kApprovalField</c>.</summary>
    public Component.Textbox kApprovalField { get; } = new();

    /// <summary>Java <c>kApprovalLabel</c>.</summary>
    public Component.Label kApprovalLabel { get; } = new();

    /// <summary>Java <c>kAmountField</c>.</summary>
    public WNumberEditor kAmountField { get; private set; } = new();

    /// <summary>Java <c>kAmountLabel</c>.</summary>
    public Component.Label kAmountLabel { get; } = new();

    /// <summary>Java <c>tAccountCombo</c>.</summary>
    public Component.Listbox tAccountCombo { get; } = new();

    /// <summary>Java <c>tAccountLabel</c>.</summary>
    public Component.Label tAccountLabel { get; } = new();

    /// <summary>Java <c>tAmountField</c>.</summary>
    public WNumberEditor tAmountField { get; private set; } = new();

    /// <summary>Java <c>tAmountLabel</c>.</summary>
    public Component.Label tAmountLabel { get; } = new();

    /// <summary>Java <c>sAccountNumberField</c>.</summary>
    public Component.Textbox sAccountNumberField { get; } = new();

    /// <summary>Java <c>sAccountNumberLabel</c>.</summary>
    public Component.Label sAccountNumberLabel { get; } = new();

    /// <summary>Java <c>sRoutingField</c>.</summary>
    public Component.Textbox sRoutingField { get; } = new();

    /// <summary>Java <c>sRoutingLabel</c>.</summary>
    public Component.Label sRoutingLabel { get; } = new();

    /// <summary>Java <c>sCheckNumberField</c>.</summary>
    public Component.Textbox sCheckNumberField { get; } = new();

    /// <summary>Java <c>sCheckNumberLabel</c>.</summary>
    public Component.Label sCheckNumberLabel { get; } = new();

    /// <summary>Java <c>sCurrencyCombo</c>.</summary>
    public Component.Listbox sCurrencyCombo { get; } = new();

    /// <summary>Java <c>sCurrencyLabel</c>.</summary>
    public Component.Label sCurrencyLabel { get; } = new();

    /// <summary>Java <c>sAmountField</c>.</summary>
    public WNumberEditor sAmountField { get; private set; } = new();

    /// <summary>Java <c>sAmountLabel</c>.</summary>
    public Component.Label sAmountLabel { get; } = new();

    /// <summary>Java <c>sBankAccountCombo</c>.</summary>
    public Component.Listbox sBankAccountCombo { get; } = new();

    /// <summary>Java <c>sBankAccountLabel</c>.</summary>
    public Component.Label sBankAccountLabel { get; } = new();

    /// <summary>Java <c>bCurrencyCombo</c>.</summary>
    public Component.Listbox bCurrencyCombo { get; } = new();

    /// <summary>Java <c>bCurrencyLabel</c>.</summary>
    public Component.Label bCurrencyLabel { get; } = new();

    /// <summary>Java <c>pTermCombo</c>.</summary>
    public Component.Listbox pTermCombo { get; } = new();

    /// <summary>Java <c>pTermLabel</c>.</summary>
    public Component.Label pTermLabel { get; } = new();

    /// <summary>Java <c>bAmountField</c>.</summary>
    public WNumberEditor bAmountField { get; private set; } = new();

    /// <summary>Java <c>bAmountLabel</c>.</summary>
    public Component.Label bAmountLabel { get; } = new();

    /// <summary>Java <c>bDateField</c>.</summary>
    public WDateEditor bDateField { get; private set; } = new();

    /// <summary>Java <c>bDateLabel</c>.</summary>
    public Component.Label bDateLabel { get; } = new();

    /// <summary>Java <c>bCashBookCombo</c>.</summary>
    public Component.Listbox bCashBookCombo { get; } = new();

    /// <summary>Java <c>bCashBookLabel</c>.</summary>
    public Component.Label bCashBookLabel { get; } = new();

    /// <summary>Java <c>kOnline</c>: the credit card online-processing button.</summary>
    public Button kOnline { get; } = new();

    /// <summary>Java <c>sOnline</c>: the cheque online-processing button.</summary>
    public Button sOnline { get; } = new();

    /// <summary>Java <c>tOnline</c>: the direct-debit online-processing button.</summary>
    public Button tOnline { get; } = new();

    /// <summary>Java <c>kStatus</c>.</summary>
    public Component.Label kStatus { get; } = new();

    /// <summary>Java <c>tStatus</c>.</summary>
    public Component.Label tStatus { get; } = new();

    /// <summary>Java <c>sStatus</c>.</summary>
    public Component.Label sStatus { get; } = new();

    /// <summary>Java <c>progressWindow</c>: the busy dialog while online processing runs.</summary>
    private object? progressWindow;

    /// <summary>Java <c>KEYBOARD_KEY_RETURN</c>.</summary>
    private const int KEYBOARD_KEY_RETURN = 13;

    /// <summary>Java <c>WPayment(int WindowNo, GridTab mTab, WButtonEditor button)</c>.</summary>
    public WPayment(int windowNo, GridTab mTab, WButtonEditor button)
    {
        this.windowNo = windowNo;
        var buttonValues = new Dictionary<string, string?>();
        foreach (var entry in button.getValues() ?? [])
        {
            buttonValues[entry.Key] = entry.Value;
        }

        controller = new PaymentFormController(this, windowNo, mTab, buttonValues);
        setTitle(Msg.GetMsg(Env.GetCtx(), "Payment"));
        setAttribute("mode", "modal");
        try
        {
            zkInit();
            initOK = dynInit(button);   //  Null Pointer if order/invoice not saved yet
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "VPayment", ex);
            initOK = false;
        }

        setBorder("normal");
    }

    /// <summary>Java <c>zkInit()</c> (the Java <c>jbInit</c>): builds the payment-rule combo row and the five
    /// payment-rule panels (primary key fields, credit card, direct debit/credit, cheque, payment term, cash) inside the
    /// centre panel, the confirm panel in the south, and wires the listeners.</summary>
    private void zkInit()
    {
        appendChild(mainPanel);
        mainPanel.appendChild(mainLayout);
        mainPanel.setStyle("width: 100%; height: 100%; padding: 0; margin: 0");
        mainLayout.setHeight("100%");
        mainLayout.setWidth("100%");
        var center = new Center();
        mainLayout.appendChild(center);
        center.appendChild(centerPanel);
        //
        paymentLabel.setText(Msg.Translate(Env.GetCtx(), "PaymentRule"));
        var north = new North();
        north.setStyle("border: none");
        mainLayout.appendChild(north);
        north.appendChild(northPanel);
        northPanel.appendChild(northLayout);
        var rows = northLayout.newRows();
        var row = rows.newRow();
        row.appendChild(paymentLabel.rightAlign());
        row.appendChild(paymentCombo);
        row.appendChild(new Separator());
        row.appendChild(new Separator());
        //
        //  Get the display format for amounts
        bAmountField = new WNumberEditor("Amount", true, false, true, DisplayType.Amount, Msg.Translate(Env.GetCtx(), "Amount"));
        kAmountField = new WNumberEditor("Amount", true, false, true, DisplayType.Amount, Msg.Translate(Env.GetCtx(), "Amount"));
        sAmountField = new WNumberEditor("Amount", true, false, true, DisplayType.Amount, Msg.Translate(Env.GetCtx(), "Amount"));
        tAmountField = new WNumberEditor("Amount", true, false, true, DisplayType.Amount, Msg.Translate(Env.GetCtx(), "Amount"));

        //  CreditCard
        kPanel.appendChild(kLayout);
        kNumberField.setWidth("160pt");
        kExpField.setWidth("40pt");
        kApprovalField.setWidth("120pt");
        kTypeLabel.setText(Msg.Translate(Env.GetCtx(), "CreditCardType"));
        kNameLabel.setText(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Name")));
        kNumberLabel.setText(Msg.Translate(Env.GetCtx(), "CreditCardNumber"));
        kExpLabel.setText(Msg.GetMsg(Env.GetCtx(), "Expires"));
        kApprovalLabel.setText(Msg.Translate(Env.GetCtx(), "VoiceAuthCode"));
        kAmountLabel.setText(Msg.GetMsg(Env.GetCtx(), "Amount"));
        kOnline.setLabel(Msg.GetMsg(Env.GetCtx(), "Online"));   //  Check online processing not enabled
        kOnline.addActionListener(this);
        kStatus.setText(" ");
        kPanel.setId("kPanel");
        centerPanel.appendChild(kPanel);
        centerLayout.Add(kPanel);

        rows = kLayout.newRows();
        row = rows.newRow();
        row.appendChild(kTypeLabel.rightAlign());
        row.appendChild(kTypeCombo);
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(kNameLabel.rightAlign());
        row.appendChild(kNameField);
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(kNumberLabel.rightAlign());
        row.appendChild(kNumberField);
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(kExpLabel.rightAlign());
        row.appendChild(kExpField);
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(kAmountLabel.rightAlign());
        row.appendChild(kAmountField.getComponent());
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(kApprovalLabel.rightAlign());
        row.appendChild(kApprovalField);
        row.appendChild(new Separator());
        row.appendChild(kOnline);   //  check online processing not enabled

        row = rows.newRow();
        row.setSpans("3,1");
        row.appendChild(kStatus);
        row.appendChild(new Separator());

        //  DirectDebit/Credit
        tPanel.appendChild(tPanelLayout);
        tAccountLabel.setText(Msg.Translate(Env.GetCtx(), "C_BP_BankAccount_ID"));
        tAmountLabel.setText(Msg.Translate(Env.GetCtx(), "Amount"));
        tOnline.setLabel(Msg.GetMsg(Env.GetCtx(), "Online"));
        tStatus.setText(" ");
        tPanel.setId("tPanel");
        centerPanel.appendChild(tPanel);
        centerLayout.Add(tPanel);

        rows = tPanelLayout.newRows();
        row = rows.newRow();
        row.appendChild(tAccountLabel.rightAlign());
        row.appendChild(tAccountCombo);
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(tAmountLabel.rightAlign());
        row.appendChild(tAmountField.getComponent());
        row.appendChild(new Separator());
        row.appendChild(tOnline);

        row = rows.newRow();
        row.setSpans("3,1");
        row.appendChild(tStatus);
        row.appendChild(new Separator());

        //  Cheque
        sPanel.appendChild(sPanelLayout);
        sBankAccountLabel.setText(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"));
        sAmountLabel.setText(Msg.GetMsg(Env.GetCtx(), "Amount"));
        sRoutingLabel.setText(Msg.Translate(Env.GetCtx(), "RoutingNo"));
        sAccountNumberLabel.setText(Msg.Translate(Env.GetCtx(), "AccountNo"));
        sCheckNumberLabel.setText(Msg.Translate(Env.GetCtx(), "CheckNo"));
        sCheckNumberField.setCols(8);
        sCurrencyLabel.setText(Msg.Translate(Env.GetCtx(), "C_Currency_ID"));
        sAccountNumberField.setWidth("100pt");
        sRoutingField.setWidth("70pt");
        sStatus.setText(" ");
        sOnline.setLabel(Msg.GetMsg(Env.GetCtx(), "Online"));
        sOnline.addActionListener(this);
        sPanel.setId("sPanel");
        centerPanel.appendChild(sPanel);
        centerLayout.Add(sPanel);

        rows = sPanelLayout.newRows();
        row = rows.newRow();
        row.appendChild(sBankAccountLabel.rightAlign());
        row.appendChild(sBankAccountCombo);
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        if (controller.IsEMUCurrency())
        {
            row = rows.newRow();
            row.appendChild(sCurrencyLabel.rightAlign());
            row.appendChild(sCurrencyCombo);
            row.appendChild(new Separator());
            row.appendChild(new Separator());
        }

        row = rows.newRow();
        row.appendChild(sAmountLabel.rightAlign());
        row.appendChild(sAmountField.getComponent());
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(sRoutingLabel.rightAlign());
        row.appendChild(sRoutingField);
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(sAccountNumberLabel.rightAlign());
        row.appendChild(sAccountNumberField);
        row.appendChild(new Separator());
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(sCheckNumberLabel.rightAlign());
        row.appendChild(sCheckNumberField);
        row.appendChild(new Separator());
        row.appendChild(sOnline);

        row = rows.newRow();
        row.setSpans("3,1");
        row.appendChild(sStatus);
        row.appendChild(new Separator());

        //  Payment Term
        pPanel.appendChild(pPanelLayout);
        pTermLabel.setText(Msg.Translate(Env.GetCtx(), "C_PaymentTerm_ID"));
        pPanel.setId("pPanel");
        centerPanel.appendChild(pPanel);
        centerLayout.Add(pPanel);

        rows = pPanelLayout.newRows();
        row = rows.newRow();
        row.appendChild(pTermLabel.rightAlign());
        row.appendChild(pTermCombo);

        //  Cash
        bCashBookLabel.setText(Msg.Translate(Env.GetCtx(), PaymentFormController.MSG_CashJournal));
        bCurrencyLabel.setText(Msg.Translate(Env.GetCtx(), "C_Currency_ID"));
        bPanel.appendChild(bPanelLayout);
        bAmountLabel.setText(Msg.GetMsg(Env.GetCtx(), "Amount"));
        bDateLabel.setText(Msg.Translate(Env.GetCtx(), "DateAcct"));
        bDateField = new WDateEditor("DateAcct", false, false, true, "DateAcct");
        bPanel.setId("bPanel");
        centerPanel.appendChild(bPanel);
        centerLayout.Add(bPanel);

        rows = bPanelLayout.newRows();
        row = rows.newRow();
        row.appendChild(bCashBookLabel.rightAlign());
        row.appendChild(bCashBookCombo);

        row = rows.newRow();
        row.appendChild(bCurrencyLabel.rightAlign());
        row.appendChild(bCurrencyCombo);

        row = rows.newRow();
        row.appendChild(bDateLabel.rightAlign());
        row.appendChild(bDateField.getComponent());

        row = rows.newRow();
        row.appendChild(bAmountLabel.rightAlign());
        row.appendChild(bAmountField.getComponent());
        //
        var south = new South();
        south.setStyle("border: none");
        mainLayout.appendChild(south);
        south.appendChild(confirmPanel);
        confirmPanel.addActionListener(this);
    }

    /// <summary>Java <c>dynInit(WButtonEditor button)</c>: initialises the controller and loads the amounts, the
    /// accounting date, the currencies (when EMU), the payment rules, payment terms, BP accounts, credit cards, bank
    /// accounts and cash books into their combos.</summary>
    private bool dynInit(WButtonEditor button)
    {
        _ = button;
        if (!controller.Init() && (controller.GetErrorMsg() ?? string.Empty).Length > 0)
        {
            FDialog.error(0, this, controller.GetErrorMsg());
            return false;
        }

        centerPanel.setVisible(!controller.IsOnlyChangePaymentRule());

        var amount = controller.GetPaymentAmount();
        bAmountField.setValue(amount);
        sAmountField.setValue(amount);
        kAmountField.setValue(amount);
        tAmountField.setValue(amount);

        //  Accounting Date
        bDateField.setValue(controller.GetDate());

        if (controller.IsEMUCurrency())
        {
            foreach (var entry in controller.GetCurrencies())
            {
                bCurrencyCombo.addItem(entry.Value);
                sCurrencyCombo.addItem(entry.Value);
            }

            sCurrencyCombo.addActionListener(this);
            sCurrencyCombo.setSelectedKeyNamePair(controller.GetCurrentCurrency());
            bCurrencyCombo.addActionListener(this);
            bCurrencyCombo.setSelectedKeyNamePair(controller.GetCurrentCurrency());
        }
        else    //  No EMU Currency
        {
            bCurrencyLabel.setVisible(false);   //  Cash
            bCurrencyCombo.setVisible(false);
            sCurrencyLabel.setVisible(false);   //  Check
            sCurrencyCombo.setVisible(false);
        }

        /**
         *  Payment Combo
         */
        foreach (var paymentRule in controller.GetPaymentRules())
        {
            paymentCombo.addItem(paymentRule);
        }

        //  Set PaymentRule
        paymentCombo.addActionListener(this);
        if (controller.GetSelectedPaymentRule() is not null)
        {
            paymentCombo.setSelectedValueNamePair(controller.GetSelectedPaymentRule());
        }
        else
        {
            paymentCombo.setSelectedIndex(0);   //  pick the first by default
        }

        onPaymentComboSelection();   //  Sets the window size based on the selection

        /**
         *  Load Payment Terms
         */
        foreach (var paymentTerm in controller.GetPaymentTerms())
        {
            pTermCombo.addItem(paymentTerm);
        }

        //  Set Selection
        if (controller.GetSelectedPaymentTerm() is not null)
        {
            pTermCombo.setSelectedKeyNamePair(controller.GetSelectedPaymentTerm());
        }

        /**
         *  Load BP Accounts
         */
        foreach (var account in controller.GetBPAccounts())
        {
            tAccountCombo.addItem(account);
        }

        /**
         *  Load Credit Cards
         */
        foreach (var card in controller.GetCreditCards())
        {
            kTypeCombo.addItem(card);
        }

        //  Set Selection
        if (controller.GetSelecteCreditCard() is not null)
        {
            kTypeCombo.setSelectedValueNamePair(controller.GetSelecteCreditCard());
        }

        /**
         *  Load Bank Accounts
         */
        foreach (var account in controller.GetBankAccounts())
        {
            sBankAccountCombo.addItem(account);
        }

        //  Set Selection
        if (controller.GetSelectedBankAccount() is not null)
        {
            sBankAccountCombo.setSelectedKeyNamePair(controller.GetSelectedBankAccount());
        }

        /**
         *  Load Cash Books
         */
        foreach (var cashBook in controller.GetCashBooks())
        {
            bCashBookCombo.addItem(cashBook);
        }

        if (controller.GetSelectedCashBook() is not null)
        {
            bCashBookCombo.setSelectedKeyNamePair(controller.GetSelectedCashBook());
        }

        //
        return true;
    }

    /// <summary>Java <c>isInitOK()</c>.</summary>
    public bool isInitOK() => initOK;

    /// <summary>Java <c>onEvent(Event e)</c>: OK (or Enter) asks to create the payment and saves; Cancel closes;
    /// payment-rule change re-selects the panel; currency changes convert the amount; online buttons start the online
    /// process.</summary>
    public void onEvent(object? e)
    {
        var target = e is ZkEvent zk ? zk.getTarget() : e;
        var name = e is ZkEvent zkEvent ? zkEvent.getName() : null;
        log.Fine("WPayment.actionPerformed - " + target);
        var code = 0;
        if (name == "onCtrlKey" && target is null)
        {
            code = KEYBOARD_KEY_RETURN;
        }

        var id = target switch
        {
            ConfirmPanel panel => panel.getId(),
            Button button => button.getId() ?? button.getName(),
            string text => text,
            _ => null,
        };

        //  Finish
        if (id == ConfirmPanel.A_OK || code == KEYBOARD_KEY_RETURN)
        {
            if (controller.IsOnlyChangePaymentRule()
                || FDialog.ask(windowNo, this, PaymentFormController.MSG_PaymentCreateConfirmation))
            {
                if (saveChanges())
                {
                    dispose();
                }
            }
        }
        else if (id == ConfirmPanel.A_CANCEL || name == "onCancel")
        {
            dispose();
        }

        //  Payment Method Change
        else if (ReferenceEquals(target, paymentCombo))
        {
            onPaymentComboSelection();
        }

        //  Check Currency change
        else if (ReferenceEquals(target, sCurrencyCombo))
        {
            if (sCurrencyCombo.getSelectedItem()?.toKeyNamePair() is { } pp)
            {
                sAmountField.setValue(controller.GetConvertedAmount(pp.Key));
            }
        }

        //  Cash Currency change
        else if (ReferenceEquals(target, bCurrencyCombo))
        {
            if (bCurrencyCombo.getSelectedItem()?.toKeyNamePair() is { } pp)
            {
                bAmountField.setValue(controller.GetConvertedAmount(pp.Key));
            }
        }

        //  Online
        else if (ReferenceEquals(target, kOnline) || ReferenceEquals(target, sOnline))
        {
            lockUI();
            runProcessOnline();
        }
    }

    /// <summary>Java <c>lockUI()</c>: sets the locked flag and shows the busy dialog.</summary>
    public void lockUI()
    {
        if (m_isLocked)
        {
            return;
        }

        m_isLocked = true;

        showBusyDialog();
    }

    /// <summary>Java <c>showBusyDialog()</c>: creates the busy dialog (the ZK highlight is a page effect).</summary>
    private void showBusyDialog()
    {
        progressWindow = new BusyDialog();
    }

    /// <summary>Java <c>runProcessOnline()</c>: runs the online process and unlocks the UI.</summary>
    public void runProcessOnline()
    {
        try
        {
            processOnline();
        }
        finally
        {
            unlockUI();
        }
    }

    /// <summary>Java <c>unlockUI()</c>: clears the locked flag, hides the busy dialog and updates the UI.</summary>
    public void unlockUI()
    {
        if (!m_isLocked)
        {
            return;
        }

        m_isLocked = false;
        hideBusyDialog();
        updateUI();
    }

    /// <summary>Java <c>hideBusyDialog()</c>.</summary>
    private void hideBusyDialog()
    {
        if (progressWindow is not null)
        {
            if (progressWindow is Component.Window window)
            {
                window.dispose();
            }

            progressWindow = null;
        }
    }

    /// <summary>Java <c>updateUI()</c>: closes the dialog when the controller has no error message.</summary>
    private void updateUI()
    {
        if (string.IsNullOrEmpty(controller.GetErrorMsg()))
        {
            dispose();
        }
    }

    /// <summary>Java <c>onPaymentComboSelection()</c>: re-applies the payment amount, switches to the selected rule's
    /// panel and checks the mandatory fields.</summary>
    private void onPaymentComboSelection()
    {
        //  get selection
        var selectedItem = paymentCombo.getSelectedItem();
        var pp = selectedItem?.toValueNamePair();
        if (pp is not null)
        {
            bAmountField.setValue(controller.GetPaymentAmount());
            sAmountField.setValue(controller.GetPaymentAmount());
            kAmountField.setValue(controller.GetPaymentAmount());
            show(controller.WhichPanel(pp));    //  switch to panel
            controller.CheckMandatory();
        }
    }

    /// <summary>Java <c>show(String s)</c>: shows only the panel with the given id and resizes the dialog for it.</summary>
    private void show(string? s)
    {
        foreach (var p in centerLayout)
        {
            if (p.getId() == s)
            {
                if (!p.isVisible())
                {
                    p.setVisible(true);
                }
            }
            else if (p.isVisible())
            {
                p.setVisible(false);
            }
        }

        if (controller.IsOnlyChangePaymentRule() || s == "pPanel")
        {
            setWidth("420px");
            setHeight("150px");
        }
        else if (s == "bPanel")
        {
            setWidth("420px");
            setHeight("200px");
        }
        else if (s == "sPanel")
        {
            setWidth("470px");
            setHeight("300px");
        }
        else if (s == "tPanel")
        {
            setWidth("470px");
            setHeight("215px");
        }
        else if (s == "kPanel")
        {
            setWidth("500px");
            setHeight("300px");
        }
    }

    /// <summary>Java <c>saveChanges()</c>: lets the controller save the payment; errors and the created payment document
    /// number are reported through FDialog and the dialog closes.</summary>
    private bool saveChanges()
    {
        if (!controller.SaveChanges())
        {
            FDialog.error(windowNo, this, PaymentFormController.MSG_PaymentError, controller.GetErrorMsg());
            return false;
        }

        //  Check the message in case
        if (!string.IsNullOrEmpty(controller.GetErrorMsg()))
        {
            FDialog.error(windowNo, this, PaymentFormController.MSG_PaymentError, controller.GetErrorMsg());
        }

        if (!string.IsNullOrEmpty(controller.GetPaymentDocNumber()))
        {
            FDialog.info(windowNo, this, PaymentFormController.MSG_PaymentCreated, controller.GetPaymentDocNumber());
        }

        return true;
    }

    /// <summary>Java <c>processOnline()</c>: processes the payment online (sales only); on error shows the error,
    /// otherwise reports the online info/document number and closes.</summary>
    private void processOnline()
    {
        log.Config("");

        if (!controller.ProcessOnline())
        {
            FDialog.error(windowNo, this, "PaymentError", controller.GetErrorMsg());
        }
        else
        {
            var info = controller.GetOnlineInfo();
            FDialog.info(windowNo, this, "PaymentProcessed", info + "\n" + controller.GetPaymentDocNumber());
            dispose();
        }
    }

    /// <summary>Java <c>needSave()</c>: whether the payment was saved with a waiting order.</summary>
    public bool needSave() => m_needSave;

    /// <summary>Java <c>getPaymentRule()</c>: the value of the selected payment rule item.</summary>
    public string? getPaymentRule() => paymentCombo.getSelectedItem()?.toValueNamePair()?.Value;

    /// <summary>Java <c>getBankAccount(String paymentRule)</c>: the S bank account key (0 when none selected).</summary>
    public int getBankAccount(string? paymentRule)
    {
        Component.ListItem? li = null;
        if (string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase))
        {
            li = sBankAccountCombo.getSelectedItem();
        }

        return li?.toKeyNamePair().Key ?? 0;
    }

    /// <summary>Java <c>getBPBankAccount(String paymentRule)</c>: the T/D account key.</summary>
    public int getBPBankAccount(string? paymentRule)
    {
        Component.ListItem? li = null;
        if (string.Equals(paymentRule, "T", StringComparison.OrdinalIgnoreCase)
            || string.Equals(paymentRule, "D", StringComparison.OrdinalIgnoreCase))
        {
            li = tAccountCombo.getSelectedItem();
        }

        return li?.toKeyNamePair().Key ?? 0;
    }

    /// <summary>Java <c>getCashBook(String paymentRule)</c>: the B cash book key.</summary>
    public int getCashBook(string? paymentRule)
    {
        Component.ListItem? li = null;
        if (string.Equals(paymentRule, "B", StringComparison.OrdinalIgnoreCase))
        {
            li = bCashBookCombo.getSelectedItem();
        }

        return li?.toKeyNamePair().Key ?? 0;
    }

    /// <summary>Java <c>getPaymentTerm(String paymentRule)</c>: the P payment term key.</summary>
    public int getPaymentTerm(string? paymentRule)
    {
        Component.ListItem? li = null;
        if (string.Equals(paymentRule, "P", StringComparison.OrdinalIgnoreCase))
        {
            li = pTermCombo.getSelectedItem();
        }

        return li?.toKeyNamePair().Key ?? 0;
    }

    /// <summary>Java <c>getDateAcct(String paymentRule)</c>: only the B payment rule has a date.</summary>
    public DateTime? getDateAcct(string? paymentRule)
    {
        if (string.Equals(paymentRule, "B", StringComparison.OrdinalIgnoreCase))
        {
            return bDateField.getValue() as DateTime?;
        }

        return null;
    }

    /// <summary>Java <c>getPaymentAmount(String paymentRule)</c>: the amount of the rule's field (0 when null).</summary>
    public decimal getPaymentAmount(string? paymentRule)
    {
        object? amount = null;
        if (string.Equals(paymentRule, "B", StringComparison.OrdinalIgnoreCase))
        {
            amount = bAmountField.getValue();
        }
        else if (string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase))
        {
            amount = sAmountField.getValue();
        }
        else if (string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase))
        {
            amount = kAmountField.getValue();
        }
        else if (string.Equals(paymentRule, "T", StringComparison.OrdinalIgnoreCase)
            || string.Equals(paymentRule, "D", StringComparison.OrdinalIgnoreCase))
        {
            amount = tAmountField.getValue();
        }

        return amount is decimal value ? value : 0m;
    }

    /// <summary>Java <c>getCreditCardType(String paymentRule)</c>: the K card type value.</summary>
    public string getCreditCardType(string? paymentRule)
    {
        Component.ListItem? li = null;
        if (string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase))
        {
            li = kTypeCombo.getSelectedItem();
        }

        return li?.toValueNamePair()?.Value ?? string.Empty;
    }

    /// <summary>Java <c>getCreditCardNumber(String paymentRule)</c>.</summary>
    public string getCreditCardNumber(string? paymentRule)
        => string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase) ? (kNumberField.getText() ?? string.Empty) : string.Empty;

    /// <summary>Java <c>getCreditCardExpiry(String paymentRule)</c>.</summary>
    public string getCreditCardExpiry(string? paymentRule)
        => string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase) ? (kNumberField.getText() ?? string.Empty) : string.Empty;

    /// <summary>Java <c>getCreditCardName(String paymentRule)</c>.</summary>
    public string getCreditCardName(string? paymentRule)
        => string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase) ? (kNameField.getText() ?? string.Empty) : string.Empty;

    /// <summary>Java <c>getCheckAccountNumber(String paymentRule)</c>.</summary>
    public string getCheckAccountNumber(string? paymentRule)
        => string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase) ? (sAccountNumberField.getText() ?? string.Empty) : string.Empty;

    /// <summary>Java <c>getCheckRoutingNumber(String paymentRule)</c>.</summary>
    public string getCheckRoutingNumber(string? paymentRule)
        => string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase) ? (sRoutingField.getText() ?? string.Empty) : string.Empty;

    /// <summary>Java <c>getCheckNumber(String paymentRule)</c>.</summary>
    public string getCheckNumber(string? paymentRule)
        => string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase) ? (sCheckNumberField.getText() ?? string.Empty) : string.Empty;

    /// <summary>Java <c>setMandatory(String field, boolean mandatory)</c>: marks the label of the named field mandatory.</summary>
    public void setMandatory(string field, bool mandatory)
    {
        if (field == FIELD_payment) paymentLabel.setMandatory(mandatory);
        if (field == FIELD_kType) kTypeLabel.setMandatory(mandatory);
        if (field == FIELD_kNumber) kNumberLabel.setMandatory(mandatory);
        if (field == FIELD_kName) kNameLabel.setMandatory(mandatory);
        if (field == FIELD_kExp) kExpLabel.setMandatory(mandatory);
        if (field == FIELD_kApproval) kApprovalLabel.setMandatory(mandatory);
        if (field == FIELD_kAmount) kAmountLabel.setMandatory(mandatory);
        if (field == FIELD_tAccount) tAccountLabel.setMandatory(mandatory);
        if (field == FIELD_sAccountNumber) sAccountNumberLabel.setMandatory(mandatory);
        if (field == FIELD_sCheckNumber) sCheckNumberLabel.setMandatory(mandatory);
        if (field == FIELD_sRouting) sRoutingLabel.setMandatory(mandatory);
        if (field == FIELD_sCurrency) sCurrencyLabel.setMandatory(mandatory);
        if (field == FIELD_bCurrency) bCurrencyLabel.setMandatory(mandatory);
        if (field == FIELD_pTerm) pTermLabel.setMandatory(mandatory);
        if (field == FIELD_bAmount) bAmountLabel.setMandatory(mandatory);
        if (field == FIELD_sAmount) sAmountLabel.setMandatory(mandatory);
        if (field == FIELD_bDate) bDateLabel.setMandatory(mandatory);
        if (field == FIELD_sCheck) sCheckNumberLabel.setMandatory(mandatory);
        if (field == FIELD_sBankAccount) sBankAccountLabel.setMandatory(mandatory);
        if (field == FIELD_bCashBook) bCashBookLabel.setMandatory(mandatory);
        if (field == FIELD_tAmount) tAmountLabel.setMandatory(mandatory);
    }

    /// <summary>Java <c>setError(String field, boolean error)</c>: marks the field label as error (mandatory style).</summary>
    public void setError(string field, bool error) => setMandatory(field, error);

    //	--- CPaymentEditor: the controller reads the edited payment-rule values through these explicitly implemented
    //	Java-signature (PascalCase) contract members. ---

    /// <inheritdoc />
    string? CPaymentEditor.GetPaymentRule() => getPaymentRule();

    /// <inheritdoc />
    int CPaymentEditor.GetBankAccount(string? paymentRule) => getBankAccount(paymentRule);

    /// <inheritdoc />
    int CPaymentEditor.GetCashBook(string? paymentRule) => getCashBook(paymentRule);

    /// <inheritdoc />
    DateTime? CPaymentEditor.GetDateAcct(string? paymentRule) => getDateAcct(paymentRule);

    /// <inheritdoc />
    decimal? CPaymentEditor.GetPaymentAmount(string? paymentRule) => getPaymentAmount(paymentRule);

    /// <inheritdoc />
    string? CPaymentEditor.GetCreditCardType(string? paymentRule) => getCreditCardType(paymentRule);

    /// <inheritdoc />
    int CPaymentEditor.GetBPBankAccount(string? paymentRule) => getBPBankAccount(paymentRule);

    /// <inheritdoc />
    int CPaymentEditor.GetPaymentTerm(string? paymentRule) => getPaymentTerm(paymentRule);

    /// <inheritdoc />
    string? CPaymentEditor.GetCreditCardNumber(string? paymentRule) => getCreditCardNumber(paymentRule);

    /// <inheritdoc />
    string? CPaymentEditor.GetCreditCardExpiry(string? paymentRule) => getCreditCardExpiry(paymentRule);

    /// <inheritdoc />
    string? CPaymentEditor.GetCreditCardName(string? paymentRule) => getCreditCardName(paymentRule);

    /// <inheritdoc />
    string? CPaymentEditor.GetCheckAccountNumber(string? paymentRule) => getCheckAccountNumber(paymentRule);

    /// <inheritdoc />
    string? CPaymentEditor.GetCheckRoutingNumber(string? paymentRule) => getCheckRoutingNumber(paymentRule);

    /// <inheritdoc />
    string? CPaymentEditor.GetCheckNumber(string? paymentRule) => getCheckNumber(paymentRule);

    /// <inheritdoc />
    void CPaymentEditor.SetMandatory(string field, bool mandatory) => setMandatory(field, mandatory);

    /// <inheritdoc />
    void CPaymentEditor.SetError(string field, bool error) => setError(field, error);
}
