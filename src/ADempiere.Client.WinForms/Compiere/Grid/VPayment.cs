using Adempiere.Controller;
using Adempiere.Controller.Ed;
using Compiere.Apps;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Display (and process) the payment options of an order/invoice: payment-rule panel, currency/amount/date/cash-book
/// fields, credit-card, direct-debit and check data, plus the online processing path. Port of
/// <c>org.compiere.grid.VPayment</c>.
/// </summary>
/// <remarks>
/// <para>Java is a <c>CDialog</c> implementing <c>ActionListener</c> and the <c>CPaymentEditor</c> contract; the port keeps
/// the dialog base and the editor interface (which is what the ported <see cref="PaymentFormController"/> calls) and
/// replaces the listener interface with the <see cref="ActionPerformed"/> method, the same transport the port uses for
/// <c>ConfirmPanel</c>/<c>AppsAction</c> listeners.</para>
/// <para>This class is in <see cref="Compiere.Grid"/> because the Java source is <c>org.compiere.grid.VPayment</c> (the
/// lead's task text named <c>apps/form/VPayment.java</c>, which does not exist; the tracker also lists it under
/// <c>org.compiere.grid</c>). The namespace therefore mirrors the Java package, as CLIENT_PORT_PLAN.md requires.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → <see cref="CDialog"/>, and <c>getContentPane().add(mainPanel)</c> → <c>Controls.Add(mainPanel)</c>
/// (the ported dialog is its own content pane).</item>
/// <item><c>Env.getWindow(WindowNo)</c> has no port in the ported <see cref="Env"/>: the opened <see cref="AWindow"/>
/// carrying that window number is looked up in <see cref="Application.OpenForms"/> with
/// <see cref="Form.ActiveForm"/> as fallback (the substitute <c>ValuePreference</c>/<c>RecordInfo</c> established);
/// <c>AEnv.positionCenterWindow(owner, dialog)</c> → <see cref="AEnv.PositionCenterScreen"/>.</item>
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/> (the main panel is filled; the north panel is top-docked and the
/// confirm panel bottom-docked). <c>FlowLayout</c> (north) → <see cref="FlowLayoutPanel"/>.
/// <c>GridBagLayout</c> → <see cref="TableLayoutPanel"/> (one per Java panel, with the Java grid coordinates and the
/// <c>Insets</c> mapped to <see cref="Padding"/> as (left, top, right, bottom)); <c>GridBagConstraints.anchor</c> EAST/WEST
/// becomes <see cref="AnchorStyles.Right"/>/<see cref="AnchorStyles.Left"/> and CENTER becomes
/// <see cref="AnchorStyles.None"/>.</item>
/// <item><c>CardLayout</c> has no WinForms counterpart: the nested <see cref="CardLayout"/> keeps Java's
/// <c>addLayoutComponent</c>/<c>show</c> API and implements it by toggling <see cref="Control.Visible"/> on the card the
/// name selects (the card panels carry the Java card names in <see cref="Control.Name"/>).</item>
/// <item><c>setPreferredSize(Dimension)</c> has no WinForms setter (PreferredSize is read-only): the port assigns
/// <see cref="Control.Size"/> (the repeated, documented deviation of the editor wave).</item>
/// <item><c>setColumns(int)</c> → <see cref="CTextField.SetColumns"/>; <c>setToolTipText</c> → a
/// <see cref="ToolTip"/> component (a WinForms control has no tooltip property), disposed with the dialog.</item>
/// <item><c>ActionListener</c> → <see cref="ActionPerformed"/> taking the Java action command and the source control; the
/// confirm panel delivers its commands through <see cref="ConfirmPanel.AddActionListener"/> and
/// <see cref="ConfirmPanel.WireButton"/>, while the combos/buttons deliver through their .NET events with an empty
/// command (Java switched on <c>getSource()</c> for them, which is exactly what the port does too).</item>
/// <item><c>JComboBox</c> → <see cref="CComboBox"/>: <c>addItem</c> → <see cref="CComboBox.AddElement"/>,
/// <c>getSelectedItem</c>/<c>setSelectedItem</c> → <see cref="ListControl.SelectedItem"/>/<see cref="CComboBox.SetSelectedItem"/>,
/// <c>setMandatory</c>/<c>setBackground(boolean)</c> → the ported editor members. Java's <c>addActionListener</c> fires
/// on <c>setSelectedItem</c>; the port wires <see cref="ListControl.SelectedIndexChanged"/> at the same points in the
/// method, so the selection made during <c>dynInit</c> drives the same follow-up calls.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/> (<c>setText</c> → <see cref="Control.Text"/>, <c>setVisible</c> →
/// <see cref="Control.Visible"/>); <c>JButton</c> → <see cref="CButton"/>; <c>JTextField</c> → <see cref="CTextField"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?. Java's unguarded casts of
/// the selected items are written with <c>as</c> plus a default, because a <see cref="CComboBox"/> selection can be
/// empty where Java would have thrown a <see cref="NullReferenceException"/>.</item>
/// <item><c>Env.ZERO</c> has no port in the ported <see cref="Env"/>; the amount fallback is <see cref="decimal.Zero"/>
/// (the same value).</item>
/// <item>Java's 4-argument <c>ADialog.error/info(WindowNo, Component, AD_Message, detail)</c> is not declared by the
/// ported <see cref="ADialog"/>; the private <see cref="ShowError"/>/<see cref="ShowInfo"/> helpers fold the translated
/// message and the detail into the 3-argument call, the same substitution <c>VCreateFromPanel</c>/<c>ValuePreference</c>
/// use.</item>
/// <item><c>PaymentFormController</c> and <c>CPaymentEditor</c> are the ported types
/// (<see cref="PaymentFormController"/>, <see cref="CPaymentEditor"/>); the controller constructor takes an
/// <c>IDictionary&lt;string, string?&gt;</c>, so <c>button.getValues()</c> (a <c>Dictionary&lt;string, string&gt;</c>) is
/// copied into that shape by <see cref="ToButtonValues"/>.</item>
/// <item><c>dispose()</c> → <see cref="Form.Dispose()"/>; the Java <c>serialVersionUID</c> is kept as a constant; the
/// log is created with <c>getCLogger(getClass())</c> → <see cref="CLogger.GetCLogger(Type)"/>.</item>
/// </list>
/// <para>The class has no nested type except the port-only <see cref="CardLayout"/> (the <c>java.awt.CardLayout</c>
/// counterpart) and no constant other than <see cref="SerialVersionUid"/>.</para>
/// </remarks>
public class VPayment : CDialog, CPaymentEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -7931457502030396154L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VPayment));

    /// <summary>Own window number (Java <c>windowNo</c>).</summary>
    private readonly int windowNo;

    /// <summary>The payment form controller (Java <c>controller</c>).</summary>
    private readonly PaymentFormController controller;

    /// <summary>Whether the dynamic initialisation succeeded (Java <c>m_initOK</c>).</summary>
    private bool m_initOK;

    /// <summary>Whether the record must be saved for the payment (Java <c>m_needSave</c>, never set in Java either).</summary>
    private bool m_needSave = false;

    //	Display
    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>North panel holding the payment-rule row (Java <c>northPanel</c>).</summary>
    private readonly CPanel northPanel = new();

    /// <summary>Centre panel holding the payment-rule cards (Java <c>centerPanel</c>).</summary>
    private readonly CPanel centerPanel = new();

    /// <summary>Payment rule combo (Java <c>paymentCombo</c>).</summary>
    private readonly CComboBox paymentCombo = new();

    /// <summary>Payment rule label (Java <c>paymentLabel</c>).</summary>
    private readonly CLabel paymentLabel = new();

    /// <summary>Cash card panel (Java <c>bPanel</c>).</summary>
    private readonly CPanel bPanel = new();

    /// <summary>Cash date field (Java <c>bDateField</c>).</summary>
    private readonly VDate bDateField = new("DateAcct", false, false, true, DisplayType.Date, "DateAcct");

    /// <summary>Cash currency label (Java <c>bCurrencyLabel</c>).</summary>
    private readonly CLabel bCurrencyLabel = new();

    /// <summary>Cash currency combo (Java <c>bCurrencyCombo</c>).</summary>
    private readonly CComboBox bCurrencyCombo = new();

    /// <summary>Cash amount label (Java <c>bAmountLabel</c>).</summary>
    private readonly CLabel bAmountLabel = new();

    /// <summary>Cash amount field (Java <c>bAmountField</c>).</summary>
    private readonly VNumber bAmountField = new();

    /// <summary>Credit-card card panel (Java <c>kPanel</c>).</summary>
    private readonly CPanel kPanel = new();

    /// <summary>Credit-card type label (Java <c>kTypeLabel</c>).</summary>
    private readonly CLabel kTypeLabel = new();

    /// <summary>Credit-card type combo (Java <c>kTypeCombo</c>).</summary>
    private readonly CComboBox kTypeCombo = new();

    /// <summary>Credit-card number label (Java <c>kNumberLabel</c>).</summary>
    private readonly CLabel kNumberLabel = new();

    /// <summary>Credit-card number field (Java <c>kNumberField</c>).</summary>
    private readonly CTextField kNumberField = new();

    /// <summary>Credit-card holder label (Java <c>kNameLabel</c>).</summary>
    private readonly CLabel kNameLabel = new();

    /// <summary>Credit-card holder field (Java <c>kNameField</c>).</summary>
    private readonly CTextField kNameField = new();

    /// <summary>Credit-card expiry label (Java <c>kExpLabel</c>).</summary>
    private readonly CLabel kExpLabel = new();

    /// <summary>Credit-card expiry field (Java <c>kExpField</c>).</summary>
    private readonly CTextField kExpField = new();

    /// <summary>Credit-card approval-code label (Java <c>kApprovalLabel</c>).</summary>
    private readonly CLabel kApprovalLabel = new();

    /// <summary>Credit-card approval-code field (Java <c>kApprovalField</c>).</summary>
    private readonly CTextField kApprovalField = new();

    /// <summary>Credit-card amount label (Java <c>kAmountLabel</c>).</summary>
    private readonly CLabel kAmountLabel = new();

    /// <summary>Credit-card amount field (Java <c>kAmountField</c>).</summary>
    private readonly VNumber kAmountField = new();

    /// <summary>Direct-debit card panel (Java <c>tPanel</c>).</summary>
    private readonly CPanel tPanel = new();

    /// <summary>Direct-debit account label (Java <c>tAccountLabel</c>).</summary>
    private readonly CLabel tAccountLabel = new();

    /// <summary>Direct-debit account combo (Java <c>tAccountCombo</c>).</summary>
    private readonly CComboBox tAccountCombo = new();

    /// <summary>Direct-debit amount label (Java <c>tAmountLabel</c>).</summary>
    private readonly CLabel tAmountLabel = new();

    /// <summary>Direct-debit amount field (Java <c>tAmountField</c>).</summary>
    private readonly VNumber tAmountField = new();

    /// <summary>Check card panel (Java <c>sPanel</c>).</summary>
    private readonly CPanel sPanel = new();

    /// <summary>Check account-number label (Java <c>sAccountNumberLabel</c>).</summary>
    private readonly CLabel sAccountNumberLabel = new();

    /// <summary>Check account-number field (Java <c>sAccountNumberField</c>).</summary>
    private readonly CTextField sAccountNumberField = new();

    /// <summary>Check routing label (Java <c>sRoutingLabel</c>).</summary>
    private readonly CLabel sRoutingLabel = new();

    /// <summary>Check routing field (Java <c>sRoutingField</c>).</summary>
    private readonly CTextField sRoutingField = new();

    /// <summary>Check currency label (Java <c>sCurrencyLabel</c>).</summary>
    private readonly CLabel sCurrencyLabel = new();

    /// <summary>Check currency combo (Java <c>sCurrencyCombo</c>).</summary>
    private readonly CComboBox sCurrencyCombo = new();

    /// <summary>Payment-term card panel (Java <c>pPanel</c>).</summary>
    private readonly CPanel pPanel = new();

    /// <summary>Payment-term label (Java <c>pTermLabel</c>).</summary>
    private readonly CLabel pTermLabel = new();

    /// <summary>Payment-term combo (Java <c>pTermCombo</c>).</summary>
    private readonly CComboBox pTermCombo = new();

    /// <summary>Check amount label (Java <c>sAmountLabel</c>).</summary>
    private readonly CLabel sAmountLabel = new();

    /// <summary>Check amount field (Java <c>sAmountField</c>).</summary>
    private readonly VNumber sAmountField = new();

    /// <summary>Cash date label (Java <c>bDateLabel</c>).</summary>
    private readonly CLabel bDateLabel = new();

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>Check number field (Java <c>sCheckNumberField</c>).</summary>
    private readonly CTextField sCheckNumberField = new();

    /// <summary>Check number label (Java <c>sCheckNumberLabel</c>).</summary>
    private readonly CLabel sCheckNumberLabel = new();

    /// <summary>Credit-card online button (Java <c>kOnline</c>).</summary>
    private readonly CButton kOnline = new();

    /// <summary>Check online button (Java <c>sOnline</c>).</summary>
    private readonly CButton sOnline = new();

    /// <summary>Check bank-account combo (Java <c>sBankAccountCombo</c>).</summary>
    private readonly CComboBox sBankAccountCombo = new();

    /// <summary>Check bank-account label (Java <c>sBankAccountLabel</c>).</summary>
    private readonly CLabel sBankAccountLabel = new();

    /// <summary>Cash book label (Java <c>bCashBookLabel</c>).</summary>
    private readonly CLabel bCashBookLabel = new();

    /// <summary>Cash book combo (Java <c>bCashBookCombo</c>).</summary>
    private readonly CComboBox bCashBookCombo = new();

    /// <summary>Direct-debit online button (Java <c>tOnline</c>).</summary>
    private readonly CButton tOnline = new();

    /// <summary>Credit-card status line (Java <c>kStatus</c>).</summary>
    private readonly CLabel kStatus = new();

    /// <summary>Direct-debit status line (Java <c>tStatus</c>).</summary>
    private readonly CLabel tStatus = new();

    /// <summary>Check status line (Java <c>sStatus</c>).</summary>
    private readonly CLabel sStatus = new();

    /// <summary>Tooltip component for the cash-book combo (port-only substitute for <c>setToolTipText</c>).</summary>
    private readonly ToolTip m_toolTip = new();

    //	Port-only layout fields replacing the Java layout managers (see the class remarks).

    /// <summary>Grid of the cash card (Java <c>bPanelLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel bPanelLayout = new();

    /// <summary>Grid of the credit-card card (Java <c>kLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel kLayout = new();

    /// <summary>Grid of the check card (Java <c>sPanelLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel sPanelLayout = new();

    /// <summary>Grid of the payment-term card (Java <c>pPanelLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel pPanelLayout = new();

    /// <summary>Grid of the direct-debit card (Java <c>tPanelLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel tPanelLayout = new();

    /// <summary>Flow of the payment-rule row (Java <c>northLayout</c>, a <c>FlowLayout</c>).</summary>
    private readonly FlowLayoutPanel northLayout = new();

    /// <summary>Card layout of the centre panel (Java <c>centerLayout</c>).</summary>
    private readonly CardLayout centerLayout = new();

    /// <summary>
    /// Creates the payment dialog for an order/invoice tab (Java <c>VPayment(int, GridTab, VButton)</c>).
    /// </summary>
    /// <param name="WindowNo">the owning window.</param>
    /// <param name="mTab">the owning tab.</param>
    /// <param name="button">the button, whose values carry the allowed payment rules.</param>
    public VPayment(int WindowNo, GridTab mTab, VButton button)
        : base(FindWindow(WindowNo), Msg.GetMsg(Env.GetCtx(), "Payment"), true)
    {
        windowNo = WindowNo;
        controller = new PaymentFormController(this, WindowNo, mTab, ToButtonValues(button.GetValues()));

        try
        {
            JbInit();
            m_initOK = DynInit(button);     //  Null Pointer if order/invoice not saved yet
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "VPayment", ex);
            m_initOK = false;
        }

        //
        AEnv.PositionCenterScreen(this);
    }   //	VPayment

    /// <summary>
    /// Static layout (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        centerPanel.SetBorder(BorderFactory.CreateRaisedBevelBorder());
        Controls.Add(mainPanel);
        mainPanel.Dock = DockStyle.Fill;
        //	Java BorderLayout: CENTER first, then NORTH (and SOUTH at the end of jbInit).
        centerPanel.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(centerPanel);
        //
        northPanel.Dock = DockStyle.Top;
        northPanel.AutoSize = true;
        northLayout.Dock = DockStyle.Fill;
        northLayout.AutoSize = true;
        northLayout.FlowDirection = FlowDirection.LeftToRight;
        northLayout.WrapContents = false;
        paymentLabel.Text = Msg.Translate(Env.GetCtx(), "PaymentRule");
        mainPanel.Controls.Add(northPanel);
        northPanel.Controls.Add(northLayout);
        northLayout.Controls.Add(paymentLabel);
        northLayout.Controls.Add(paymentCombo);
        //
        //	Java: centerPanel.setLayout(centerLayout) — the cards are toggled by the nested CardLayout.
        //      CreditCard
        kLayout.AutoSize = true;
        kLayout.Dock = DockStyle.Top;
        kLayout.ColumnCount = 3;
        kLayout.RowCount = 7;
        for (var column = 0; column < 3; column++)
        {
            kLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        for (var row = 0; row < 7; row++)
        {
            kLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        kPanel.Dock = DockStyle.Fill;
        kPanel.Controls.Add(kLayout);
        kNumberField.Size = new Size(160, 21);
        kNameField.Size = new Size(160, 21);
        kExpField.Size = new Size(40, 21);
        kApprovalField.Size = new Size(120, 21);
        kTypeLabel.Text = Msg.Translate(Env.GetCtx(), "CreditCardType");
        kNumberLabel.Text = Msg.Translate(Env.GetCtx(), "CreditCardNumber");
        kNameLabel.Text = Msg.Translate(Env.GetCtx(), "Name");
        kExpLabel.Text = Msg.GetMsg(Env.GetCtx(), "Expires");
        kApprovalLabel.Text = Msg.Translate(Env.GetCtx(), "VoiceAuthCode");
        kAmountLabel.Text = Msg.GetMsg(Env.GetCtx(), "Amount");
        kAmountField.SetDisplayType(DisplayType.Amount);
        kOnline.Text = Msg.GetMsg(Env.GetCtx(), "Online");
        kOnline.Click += OnOnlineButtonClick;
        kStatus.Text = " ";
        centerPanel.Controls.Add(kPanel);
        centerLayout.AddLayoutComponent(kPanel, "kPanel");
        AddCell(kLayout, kTypeLabel, 0, 0, new Padding(0, 2, 0, 2), AnchorStyles.Right);
        AddCell(kLayout, kTypeCombo, 1, 0, new Padding(5, 2, 5, 2), AnchorStyles.Left);
        AddCell(kLayout, kNumberLabel, 0, 1, new Padding(0, 2, 0, 2), AnchorStyles.Right);
        AddCell(kLayout, kNumberField, 1, 1, new Padding(5, 2, 5, 2), AnchorStyles.Left | AnchorStyles.Top);
        AddCell(kLayout, kNameLabel, 0, 2, new Padding(0, 2, 0, 2), AnchorStyles.Right);
        AddCell(kLayout, kNameField, 1, 2, new Padding(5, 2, 5, 2), AnchorStyles.Left | AnchorStyles.Top);
        AddCell(kLayout, kExpLabel, 0, 3, new Padding(0, 2, 0, 2), AnchorStyles.Right);
        AddCell(kLayout, kExpField, 1, 3, new Padding(5, 2, 5, 2), AnchorStyles.Left);
        AddCell(kLayout, kAmountLabel, 0, 4, new Padding(0, 2, 0, 5), AnchorStyles.Right);
        AddCell(kLayout, kAmountField, 1, 4, new Padding(5, 2, 5, 5), AnchorStyles.Left);
        AddCell(kLayout, kApprovalLabel, 0, 5, new Padding(5, 5, 0, 5), AnchorStyles.Right);
        AddCell(kLayout, kApprovalField, 1, 5, new Padding(5, 5, 5, 5), AnchorStyles.Left);
        AddCell(kLayout, kStatus, 0, 6, new Padding(5), AnchorStyles.None, columnSpan: 2);
        AddCell(kLayout, kOnline, 2, 5, new Padding(5), AnchorStyles.Right);
        //	DircetDebit/Credit
        tPanelLayout.AutoSize = true;
        tPanelLayout.Dock = DockStyle.Top;
        tPanelLayout.ColumnCount = 4;
        tPanelLayout.RowCount = 4;
        for (var column = 0; column < 4; column++)
        {
            tPanelLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        for (var row = 0; row < 4; row++)
        {
            tPanelLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        tPanel.Dock = DockStyle.Fill;
        tPanel.Controls.Add(tPanelLayout);
        tAccountLabel.Text = Msg.Translate(Env.GetCtx(), "C_BP_BankAccount_ID");
        tAmountLabel.Text = Msg.Translate(Env.GetCtx(), "Amount");
        tAmountField.SetDisplayType(DisplayType.Amount);
        tOnline.Text = Msg.GetMsg(Env.GetCtx(), "Online");
        tOnline.Click += OnOnlineButtonClick;
        tStatus.Text = " ";
        centerPanel.Controls.Add(tPanel);
        centerLayout.AddLayoutComponent(tPanel, "tPanel");
        AddCell(tPanelLayout, tAccountLabel, 0, 0, new Padding(5, 5, 0, 5), AnchorStyles.Right);
        AddCell(tPanelLayout, tAccountCombo, 1, 0, new Padding(5), AnchorStyles.Left);
        AddCell(tPanelLayout, tAmountLabel, 0, 1, new Padding(5, 5, 0, 0), AnchorStyles.Right);
        AddCell(tPanelLayout, tAmountField, 1, 1, new Padding(5, 5, 5, 0), AnchorStyles.Left, columnSpan: 2);
        AddCell(tPanelLayout, tStatus, 0, 3, new Padding(5), AnchorStyles.None, columnSpan: 2);
        AddCell(tPanelLayout, tOnline, 3, 2, new Padding(5), AnchorStyles.Right | AnchorStyles.Top);
        //	Cheque
        sPanelLayout.AutoSize = true;
        sPanelLayout.Dock = DockStyle.Top;
        sPanelLayout.ColumnCount = 4;
        sPanelLayout.RowCount = 8;
        for (var column = 0; column < 4; column++)
        {
            sPanelLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        for (var row = 0; row < 8; row++)
        {
            sPanelLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        sPanel.Dock = DockStyle.Fill;
        sPanel.Controls.Add(sPanelLayout);
        sBankAccountLabel.Text = Msg.Translate(Env.GetCtx(), "C_BankAccount_ID");
        sAmountLabel.Text = Msg.GetMsg(Env.GetCtx(), "Amount");
        sAmountField.SetDisplayType(DisplayType.Amount);
        sRoutingLabel.Text = Msg.Translate(Env.GetCtx(), "RoutingNo");
        sAccountNumberLabel.Text = Msg.Translate(Env.GetCtx(), "AccountNo");
        sCheckNumberLabel.Text = Msg.Translate(Env.GetCtx(), "CheckNo");
        sCheckNumberField.SetColumns(8);
        sCurrencyLabel.Text = Msg.Translate(Env.GetCtx(), "C_Currency_ID");
        sAccountNumberField.Size = new Size(100, 21);
        sRoutingField.Size = new Size(70, 21);
        sStatus.Text = " ";
        sOnline.Text = Msg.GetMsg(Env.GetCtx(), "Online");
        sOnline.Click += OnOnlineButtonClick;
        centerPanel.Controls.Add(sPanel);
        centerLayout.AddLayoutComponent(sPanel, "sPanel");
        AddCell(sPanelLayout, sBankAccountLabel, 0, 0, new Padding(0, 5, 0, 2), AnchorStyles.Right);
        AddCell(sPanelLayout, sBankAccountCombo, 1, 0, new Padding(5, 5, 5, 2), AnchorStyles.Left);
        AddCell(sPanelLayout, sCurrencyLabel, 0, 1, new Padding(0, 2, 0, 2), AnchorStyles.Right);
        AddCell(sPanelLayout, sCurrencyCombo, 1, 1, new Padding(5, 2, 5, 2), AnchorStyles.Left);
        AddCell(sPanelLayout, sAmountLabel, 0, 2, new Padding(0, 2, 0, 5), AnchorStyles.Right);
        AddCell(sPanelLayout, sAmountField, 1, 2, new Padding(5, 2, 5, 5), AnchorStyles.Left);
        AddCell(sPanelLayout, sRoutingLabel, 0, 3, new Padding(0, 0, 0, 2), AnchorStyles.Right, rowSpan: 2);
        AddCell(sPanelLayout, sRoutingField, 1, 3, new Padding(5, 0, 0, 2), AnchorStyles.Left, columnSpan: 2);
        AddCell(sPanelLayout, sAccountNumberLabel, 0, 5, new Padding(0, 2, 0, 2), AnchorStyles.Right);
        AddCell(sPanelLayout, sAccountNumberField, 1, 5, new Padding(5, 0, 0, 2), AnchorStyles.Left, columnSpan: 2);
        AddCell(sPanelLayout, sCheckNumberLabel, 0, 6, new Padding(0, 2, 0, 2), AnchorStyles.Right);
        AddCell(sPanelLayout, sCheckNumberField, 1, 6, new Padding(5, 2, 0, 2), AnchorStyles.Left);
        AddCell(sPanelLayout, sOnline, 3, 6, new Padding(5), AnchorStyles.None);
        AddCell(sPanelLayout, sStatus, 0, 7, new Padding(5), AnchorStyles.None, columnSpan: 3);

        //	Payment Term
        pPanelLayout.AutoSize = true;
        pPanelLayout.Dock = DockStyle.Top;
        pPanelLayout.ColumnCount = 2;
        pPanelLayout.RowCount = 1;
        for (var column = 0; column < 2; column++)
        {
            pPanelLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        pPanelLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pPanel.Dock = DockStyle.Fill;
        pPanel.Controls.Add(pPanelLayout);
        pTermLabel.Text = Msg.Translate(Env.GetCtx(), "C_PaymentTerm_ID");
        centerPanel.Controls.Add(pPanel);
        centerLayout.AddLayoutComponent(pPanel, "pPanel");
        AddCell(pPanelLayout, pTermLabel, 0, 0, new Padding(5, 2, 0, 2), AnchorStyles.Right);
        AddCell(pPanelLayout, pTermCombo, 1, 0, new Padding(5, 2, 5, 2), AnchorStyles.Left);

        //	Cash
        bCurrencyLabel.Text = Msg.Translate(Env.GetCtx(), "C_Currency_ID");
        bPanelLayout.AutoSize = true;
        bPanelLayout.Dock = DockStyle.Top;
        bPanelLayout.ColumnCount = 3;
        bPanelLayout.RowCount = 4;
        for (var column = 0; column < 3; column++)
        {
            bPanelLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        for (var row = 0; row < 4; row++)
        {
            bPanelLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        bPanel.Dock = DockStyle.Fill;
        bPanel.Controls.Add(bPanelLayout);
        bAmountLabel.Text = Msg.GetMsg(Env.GetCtx(), "Amount");
        bAmountField.SetDisplayType(DisplayType.Amount);
        bDateLabel.Text = Msg.Translate(Env.GetCtx(), "DateAcct");
        centerLayout.AddLayoutComponent(bPanel, "bPanel");
        centerPanel.Controls.Add(bPanel);

        bCashBookLabel.Text = Msg.Translate(Env.GetCtx(), PaymentFormController.MSG_CashJournal);
        m_toolTip.SetToolTip(bCashBookCombo, Msg.Translate(Env.GetCtx(), PaymentFormController.MSG_CashJournalTip));
        AddCell(bPanelLayout, bCashBookLabel, 0, 0, new Padding(0, 2, 0, 2), AnchorStyles.Right);
        AddCell(bPanelLayout, bCashBookCombo, 1, 0, new Padding(5, 2, 5, 2), AnchorStyles.Left, columnSpan: 2);

        AddCell(bPanelLayout, bCurrencyLabel, 0, 1, new Padding(0, 2, 0, 2), AnchorStyles.Right);
        AddCell(bPanelLayout, bCurrencyCombo, 1, 1, new Padding(5, 2, 5, 2), AnchorStyles.Left);
        AddCell(bPanelLayout, bDateLabel, 0, 2, new Padding(0, 5, 0, 2), AnchorStyles.Right);
        AddCell(bPanelLayout, bDateField, 1, 2, new Padding(5, 5, 5, 2), AnchorStyles.Left, columnSpan: 2);
        AddCell(bPanelLayout, bAmountLabel, 0, 3, new Padding(0, 5, 0, 2), AnchorStyles.Right);
        AddCell(bPanelLayout, bAmountField, 1, 3, new Padding(5, 5, 5, 2), AnchorStyles.Left);

        //	Java CardLayout shows the first added card ("kPanel") until the payment rule selects another one.
        centerLayout.Show(centerPanel, "kPanel");
        //
        mainPanel.Controls.Add(confirmPanel);
        confirmPanel.Dock = DockStyle.Bottom;
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        //	Java's pack() (inside AEnv's centring) has no counterpart: the client area is sized from the Java preferred
        //	sizes and the card that is visible.
        ClientSize = new Size(430, 340);
    }   //	jbInit

    /// <summary>
    /// Dynamic init: fills the editors from the controller (Java <c>dynInit</c>, declared <c>throws Exception</c>).
    /// </summary>
    /// <param name="button">the payment type button (kept for signature parity; Java does not use it either).</param>
    /// <returns>whether the initialisation succeeded.</returns>
    private bool DynInit(VButton button)
    {
        _ = button;
        if (!controller.Init() && !string.IsNullOrEmpty(controller.GetErrorMsg()))
        {
            ADialog.Error(0, this, controller.GetErrorMsg());
            return false;
        }

        centerPanel.Visible = !controller.IsOnlyChangePaymentRule();

        var amount = controller.GetPaymentAmount();
        bAmountField.SetValue(amount);
        sAmountField.SetValue(amount);
        kAmountField.SetValue(amount);
        tAmountField.SetValue(amount);

        //	For payments, use today's date
        bDateField.SetValue(controller.GetDate());

        if (controller.IsEMUCurrency())
        {
            foreach (var key in controller.GetCurrencies().Keys)
            {
                bCurrencyCombo.AddElement(controller.GetCurrencies()[key]);
                sCurrencyCombo.AddElement(controller.GetCurrencies()[key]);
            }

            sCurrencyCombo.SelectedIndexChanged += OnComboSelectionChanged;
            sCurrencyCombo.SetSelectedItem(controller.GetCurrentCurrency());
            bCurrencyCombo.SelectedIndexChanged += OnComboSelectionChanged;
            bCurrencyCombo.SetSelectedItem(controller.GetCurrentCurrency());
        }
        else    //	No EMU Currency
        {
            bCurrencyLabel.Visible = false;     //	Cash
            bCurrencyCombo.Visible = false;
            sCurrencyLabel.Visible = false;     //	Check
            sCurrencyCombo.Visible = false;
        }

        /*
         *	Payment Combo
         */
        foreach (var paymentRule in controller.GetPaymentRules())
        {
            paymentCombo.AddElement(paymentRule);
        }

        /*
         * 	Load Payment Terms
         */
        foreach (var paymentTerm in controller.GetPaymentTerms())
        {
            pTermCombo.AddElement(paymentTerm);
        }

        //	Set Selection
        if (controller.GetSelectedPaymentTerm() is not null)
        {
            pTermCombo.SetSelectedItem(controller.GetSelectedPaymentTerm());
        }

        /*
         * 	Load BP Accounts
         */
        foreach (var account in controller.GetBPAccounts())
        {
            tAccountCombo.AddElement(account);
        }

        /*
         *	Load Credit Cards
         */
        foreach (var card in controller.GetCreditCards())
        {
            kTypeCombo.AddElement(card);
        }

        //	Set Selection
        if (controller.GetSelecteCreditCard() is not null)
        {
            kTypeCombo.SetSelectedItem(controller.GetSelecteCreditCard());
        }

        /*
         *  Load Bank Accounts
         */
        foreach (var account in controller.GetBankAccounts())
        {
            sBankAccountCombo.AddElement(account);
        }

        //	Set Selection
        if (controller.GetSelectedBankAccount() is not null)
        {
            sBankAccountCombo.SetSelectedItem(controller.GetSelectedBankAccount());
        }

        /*
         *  Load Cash Books
         */
        foreach (var cashBook in controller.GetCashBooks())
        {
            bCashBookCombo.AddElement(cashBook);
        }

        if (controller.GetSelectedCashBook() is not null)
        {
            bCashBookCombo.SetSelectedItem(controller.GetSelectedCashBook());
        }

        //	Set PaymentRule do this last as the action will trigger other events
        paymentCombo.SelectedIndexChanged += OnComboSelectionChanged;
        if (controller.GetSelectedPaymentRule() is not null)
        {
            paymentCombo.SetSelectedItem(controller.GetSelectedPaymentRule());
        }

        //
        return true;
    }   //	dynInit

    /// <summary>
    /// Whether the initialisation succeeded, so changes can be made (Java <c>isInitOK</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsInitOK() => m_initOK;

    /// <summary>
    /// Handles the confirm-panel commands and the change/click events of the payment editors (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command (empty for the controls that only identify themselves).</param>
    /// <param name="source">the control that raised the event, or <see langword="null"/>.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        log.Fine("VPayment.actionPerformed - " + actionCommand);

        //	Finish
        if (actionCommand == ConfirmPanel.A_OK)
        {
            if (controller.IsOnlyChangePaymentRule()
                || ADialog.Ask(windowNo, this, PaymentFormController.MSG_PaymentCreateConfirmation))
            {
                if (SaveChanges())
                {
                    Dispose();
                }
            }
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }

        //	Payment Method Change
        else if (source == paymentCombo)
        {
            OnPaymentComboSelection();
        }

        //	Check Currency change
        else if (source == sCurrencyCombo)
        {
            var pp = sCurrencyCombo.SelectedItem as KeyNamePair;
            sAmountField.SetValue(controller.GetConvertedAmount(pp?.Key ?? 0));
        }
        //	Cash Currency change
        else if (source == bCurrencyCombo)
        {
            var pp = bCurrencyCombo.SelectedItem as KeyNamePair;
            bAmountField.SetValue(controller.GetConvertedAmount(pp?.Key ?? 0));
        }

        //  Online
        else if (source == kOnline || source == sOnline || source == tOnline)
        {
            ProcessOnline();
            if (controller.GetErrorMsg().Length == 0)
            {
                Dispose();
            }
        }
    }   //	actionPerformed

    /// <summary>
    /// Switches to the card of the selected payment rule (Java <c>onPaymentComboSelection</c>).
    /// </summary>
    private void OnPaymentComboSelection()
    {
        //	get selection
        var pp = paymentCombo.SelectedItem as ValueNamePair;
        if (pp is not null)
        {
            bAmountField.SetValue(controller.GetPaymentAmount());
            sAmountField.SetValue(controller.GetPaymentAmount());
            kAmountField.SetValue(controller.GetPaymentAmount());
            centerLayout.Show(centerPanel, controller.WhichPanel(pp));  //	switch to panel
            controller.CheckMandatory();
        }
    }

    /// <summary>
    /// Saves the payment and reports the outcome (Java <c>saveChanges</c>).
    /// </summary>
    /// <returns>whether the window can be closed.</returns>
    private bool SaveChanges()
    {
        if (!controller.SaveChanges())
        {
            ShowError(PaymentFormController.MSG_PaymentError, controller.GetErrorMsg());
            return false;
        }

        // Check the message in case
        if (!string.IsNullOrEmpty(controller.GetErrorMsg()))
        {
            ShowError(PaymentFormController.MSG_PaymentError, controller.GetErrorMsg());
        }

        if (!string.IsNullOrEmpty(controller.GetPaymentDocNumber()))
        {
            ShowInfo(PaymentFormController.MSG_PaymentCreated, controller.GetPaymentDocNumber());
        }

        return true;
    } // saveChanges

    /// <summary>
    /// Processes the payment online (sales only) (Java <c>processOnline</c>).
    /// </summary>
    private void ProcessOnline()
    {
        log.Config("");

        if (!controller.ProcessOnline())
        {
            ShowError(PaymentFormController.MSG_PaymentError, controller.GetErrorMsg());
        }
        else
        {
            var info = controller.GetOnlineInfo();
            ShowInfo(PaymentFormController.MSG_PaymentProcessed,
                info + "\n" + controller.GetPaymentDocNumber());
            Dispose();
        }
    }   //  online

    /// <summary>
    /// Whether the record must be saved (payment with waiting order) (Java <c>needSave</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool NeedSave() => m_needSave;

    /// <inheritdoc />
    public string? GetPaymentRule() => (paymentCombo.SelectedItem as ValueNamePair)?.Value;

    /// <inheritdoc />
    public int GetBankAccount(string? paymentRule)
    {
        KeyNamePair? kp = null;

        if (string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase))
        {
            kp = sBankAccountCombo.SelectedItem as KeyNamePair;
        }

        return kp?.Key ?? 0;
    }

    /// <inheritdoc />
    public int GetCashBook(string? paymentRule)
    {
        KeyNamePair? kp = null;

        if (string.Equals(paymentRule, "B", StringComparison.OrdinalIgnoreCase))
        {
            kp = bCashBookCombo.SelectedItem as KeyNamePair;
        }

        return kp?.Key ?? 0;
    }

    /// <inheritdoc />
    public DateTime? GetDateAcct(string? paymentRule)
    {
        // There is only one date
        if (string.Equals(paymentRule, "B", StringComparison.OrdinalIgnoreCase))
        {
            return bDateField.GetValue() as DateTime?;
        }

        return null;
    }

    /// <inheritdoc />
    public decimal? GetPaymentAmount(string? paymentRule)
    {
        decimal? amount = null;

        if (string.Equals(paymentRule, "B", StringComparison.OrdinalIgnoreCase))
        {
            amount = bAmountField.GetValue() as decimal?;
        }
        else if (string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase))
        {
            amount = sAmountField.GetValue() as decimal?;
        }
        else if (string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase))
        {
            amount = kAmountField.GetValue() as decimal?;
        }
        else if (string.Equals(paymentRule, "T", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(paymentRule, "D", StringComparison.OrdinalIgnoreCase))
        {
            return tAmountField.GetValue() as decimal?;
        }

        return amount ?? decimal.Zero;
    }

    /// <inheritdoc />
    public string? GetCreditCardType(string? paymentRule)
    {
        ValueNamePair? vp = null;

        if (string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase))
        {
            vp = kTypeCombo.SelectedItem as ValueNamePair;
        }

        return vp?.Value ?? "";
    }

    /// <inheritdoc />
    public int GetBPBankAccount(string? paymentRule)
    {
        KeyNamePair? kp = null;

        if (string.Equals(paymentRule, "T", StringComparison.OrdinalIgnoreCase)
            || string.Equals(paymentRule, "D", StringComparison.OrdinalIgnoreCase))
        {
            kp = tAccountCombo.SelectedItem as KeyNamePair;
        }

        return kp?.Key ?? 0;
    }

    /// <inheritdoc />
    public int GetPaymentTerm(string? paymentRule)
    {
        KeyNamePair? kp = null;

        if (string.Equals(paymentRule, "P", StringComparison.OrdinalIgnoreCase))
        {
            kp = pTermCombo.SelectedItem as KeyNamePair;
        }

        return kp?.Key ?? 0;
    }

    /// <inheritdoc />
    public string? GetCreditCardNumber(string? paymentRule)
    {
        if (string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase))
        {
            return kNumberField.Text;
        }

        return "";
    }

    /// <inheritdoc />
    public string? GetCreditCardExpiry(string? paymentRule)
    {
        if (string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase))
        {
            return kExpField.Text;
        }

        return "";
    }

    /// <inheritdoc />
    public string? GetCreditCardName(string? paymentRule)
    {
        if (string.Equals(paymentRule, "K", StringComparison.OrdinalIgnoreCase))
        {
            return kNameField.Text;
        }

        return "";
    }

    /// <inheritdoc />
    public string? GetCheckAccountNumber(string? paymentRule)
    {
        if (string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase))
        {
            return sAccountNumberField.Text;
        }

        return "";
    }

    /// <inheritdoc />
    public string? GetCheckRoutingNumber(string? paymentRule)
    {
        if (string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase))
        {
            return sRoutingField.Text;
        }

        return "";
    }

    /// <inheritdoc />
    public string? GetCheckNumber(string? paymentRule)
    {
        if (string.Equals(paymentRule, "S", StringComparison.OrdinalIgnoreCase))
        {
            return sCheckNumberField.Text;
        }

        return "";
    }

    /// <inheritdoc />
    public void SetMandatory(string field, bool mandatory)
    {
        if (field == CPaymentEditor.FIELD_payment)
        {
            paymentCombo.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_kType)
        {
            kTypeCombo.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_kNumber)
        {
            kNumberField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_kName)
        {
            kNameField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_kExp)
        {
            kExpField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_kApproval)
        {
            kApprovalField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_kAmount)
        {
            kAmountField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_tAccount)
        {
            tAccountCombo.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_sCheckNumber)
        {
            sCheckNumberField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_sAccountNumber)
        {
            sAccountNumberField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_sRouting)
        {
            sRoutingField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_sCurrency)
        {
            sCurrencyCombo.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_bCurrency)
        {
            bCurrencyCombo.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_pTerm)
        {
            pTermCombo.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_bAmount)
        {
            bAmountField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_sAmount)
        {
            sAmountField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_bDate)
        {
            bDateField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_sCheck)
        {
            sCheckNumberField.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_sBankAccount)
        {
            sBankAccountCombo.SetMandatory(mandatory);
        }

        if (field == CPaymentEditor.FIELD_bCashBook)
        {
            bCashBookCombo.SetMandatory(mandatory);
        }
    }

    /// <inheritdoc />
    public void SetError(string field, bool error)
    {
        if (field == CPaymentEditor.FIELD_payment)
        {
            paymentCombo.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_kType)
        {
            kTypeCombo.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_kNumber)
        {
            kNumberField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_kName)
        {
            kNameField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_kExp)
        {
            kExpField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_kApproval)
        {
            kApprovalField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_kAmount)
        {
            kAmountField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_tAccount)
        {
            tAccountCombo.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_sCheckNumber)
        {
            sCheckNumberField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_sAccountNumber)
        {
            sAccountNumberField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_sRouting)
        {
            sRoutingField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_sCurrency)
        {
            sCurrencyCombo.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_bCurrency)
        {
            bCurrencyCombo.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_pTerm)
        {
            pTermCombo.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_bAmount)
        {
            bAmountField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_sAmount)
        {
            sAmountField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_bDate)
        {
            bDateField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_sCheck)
        {
            sCheckNumberField.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_sBankAccount)
        {
            sBankAccountCombo.SetBackground(error);
        }

        if (field == CPaymentEditor.FIELD_bCashBook)
        {
            bCashBookCombo.SetBackground(error);
        }
    }

    /// <summary>
    /// Disposes the tooltip component with the dialog.
    /// </summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Adds a control to a cell of a grid, mapping the Java <c>GridBagConstraints</c> anchor/insets (port-only helper).
    /// </summary>
    /// <param name="layout">the grid.</param>
    /// <param name="control">the control.</param>
    /// <param name="column">the grid column.</param>
    /// <param name="row">the grid row.</param>
    /// <param name="margin">the Java insets as a margin.</param>
    /// <param name="anchor">the Java anchor.</param>
    /// <param name="columnSpan">the number of columns to span.</param>
    /// <param name="rowSpan">the number of rows to span.</param>
    private static void AddCell(TableLayoutPanel layout, Control control, int column, int row, Padding margin,
        AnchorStyles anchor, int columnSpan = 1, int rowSpan = 1)
    {
        control.Margin = margin;
        control.Anchor = anchor;
        layout.Controls.Add(control, column, row);
        if (columnSpan > 1)
        {
            layout.SetColumnSpan(control, columnSpan);
        }

        if (rowSpan > 1)
        {
            layout.SetRowSpan(control, rowSpan);
        }
    }

    /// <summary>
    /// Combo selection handler: forwards the changed combo as the action source (port counterpart of Java's
    /// <c>addActionListener</c> on the combos).
    /// </summary>
    /// <param name="sender">the combo.</param>
    /// <param name="e">the event arguments (unused).</param>
    private void OnComboSelectionChanged(object? sender, EventArgs e)
    {
        _ = e;
        ActionPerformed(string.Empty, sender as Control);
    }

    /// <summary>
    /// Click handler of the three online buttons (port counterpart of Java's <c>addActionListener(this)</c>).
    /// </summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments (unused).</param>
    private void OnOnlineButtonClick(object? sender, EventArgs e)
    {
        _ = e;
        ActionPerformed(string.Empty, sender as Control);
    }

    /// <summary>
    /// Shows an error with the message and the controller detail (substitute for the unported 4-argument
    /// <c>ADialog.error</c>).
    /// </summary>
    /// <param name="adMessage">the message or <c>@AD_Message@</c> token.</param>
    /// <param name="detail">the additional detail, or <see langword="null"/>.</param>
    private void ShowError(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += "\n" + detail;
        }

        ADialog.Error(windowNo, this, text);
    }

    /// <summary>
    /// Shows an information message with the message and the detail (substitute for the unported 4-argument
    /// <c>ADialog.info</c>).
    /// </summary>
    /// <param name="adMessage">the message or <c>@AD_Message@</c> token.</param>
    /// <param name="detail">the additional detail, or <see langword="null"/>.</param>
    private void ShowInfo(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += "\n" + detail;
        }

        ADialog.Info(windowNo, this, text);
    }

    /// <summary>
    /// Returns the opened window carrying <paramref name="windowNo"/>, the substitute for Java's
    /// <c>Env.getWindow(WindowNo)</c> that <c>ValuePreference</c>/<c>RecordInfo</c> established.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the owner form, or <see langword="null"/> when none is open.</returns>
    private static Form? FindWindow(int windowNo)
    {
        Form? frame = null;
        foreach (Form openForm in Application.OpenForms)
        {
            if (openForm is AWindow aWindow && aWindow.GetWindowNo() == windowNo)
            {
                frame = aWindow;
                break;
            }
        }

        frame ??= Form.ActiveForm;
        return frame;
    }

    /// <summary>
    /// Copies the button's payment-rule values into the nullable-value dictionary the ported
    /// <see cref="PaymentFormController"/> takes (port-only helper for Java's <c>HashMap</c> argument).
    /// </summary>
    /// <param name="values">the button values, or <see langword="null"/>.</param>
    /// <returns>the copied dictionary.</returns>
    private static IDictionary<string, string?> ToButtonValues(Dictionary<string, string>? values)
    {
        var result = new Dictionary<string, string?>();
        if (values is not null)
        {
            foreach (var pair in values)
            {
                result[pair.Key] = pair.Value;
            }
        }

        return result;
    }

    /// <summary>
    /// The <c>java.awt.CardLayout</c> counterpart: keeps the card names and shows one card at a time by toggling
    /// <see cref="Control.Visible"/> (WinForms has no card layout manager). Port-only nested type; it reproduces the two
    /// Java calls the dialog makes (<c>addLayoutComponent</c> and <c>show</c>).
    /// </summary>
    private sealed class CardLayout
    {
        /// <summary>The card names by component (Java's <c>Hashtable</c> of components to names).</summary>
        private readonly Dictionary<Control, string> m_cards = new();

        /// <summary>
        /// Registers a component under a card name (Java <c>addLayoutComponent(Component, Object)</c>); the name is also
        /// stored in <see cref="Control.Name"/> so the card can be found again.
        /// </summary>
        /// <param name="component">the card.</param>
        /// <param name="name">the card name.</param>
        public void AddLayoutComponent(Control component, string name)
        {
            m_cards[component] = name;
            component.Name = name;
        }

        /// <summary>
        /// Shows the named card and hides the others (Java <c>show(Container, String)</c>).
        /// </summary>
        /// <param name="parent">the container holding the cards.</param>
        /// <param name="name">the card name.</param>
        public void Show(Control parent, string name)
        {
            foreach (Control control in parent.Controls)
            {
                control.Visible = m_cards.TryGetValue(control, out var cardName)
                                  && string.Equals(cardName, name, StringComparison.Ordinal);
                if (control.Visible)
                {
                    control.BringToFront();
                }
            }
        }
    }
}	//	VPayment
