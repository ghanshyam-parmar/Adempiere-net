using Component = org.adempiere.webui.component;
using org.adempiere.webui.editor;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WPayment</c> (1106 J, partial): the payment dialog. The ZK
    /// layout and the PaymentFormController are not ported; the widget state and all getters/setters follow Java.</summary>
    public class WPayment : Component.Window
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

        /// <summary>The window number.</summary>
        public int windowNo { get; }

        /// <summary>Init OK (Java isInitOK).</summary>
        public bool initOK { get; private set; }

        /// <summary>Java boolean m_needSave.</summary>
        public bool m_needSave { get; set; }

        /// <summary>Java boolean m_isLocked.</summary>
        private bool m_isLocked;

        /// <summary>Java paymentCombo.</summary>
        public Component.Listbox paymentCombo { get; } = new();

        /// <summary>Java paymentLabel.</summary>
        public Component.Label paymentLabel { get; } = new();

        /// <summary>Java kTypeCombo.</summary>
        public Component.Listbox kTypeCombo { get; } = new();

        /// <summary>Java kTypeLabel.</summary>
        public Component.Label kTypeLabel { get; } = new();

        /// <summary>Java kNameField.</summary>
        public Component.Textbox kNameField { get; } = new();

        /// <summary>Java kNameLabel.</summary>
        public Component.Label kNameLabel { get; } = new();

        /// <summary>Java kNumberField.</summary>
        public Component.Textbox kNumberField { get; } = new();

        /// <summary>Java kNumberLabel.</summary>
        public Component.Label kNumberLabel { get; } = new();

        /// <summary>Java kExpField.</summary>
        public Component.Textbox kExpField { get; } = new();

        /// <summary>Java kExpLabel.</summary>
        public Component.Label kExpLabel { get; } = new();

        /// <summary>Java kApprovalField.</summary>
        public Component.Textbox kApprovalField { get; } = new();

        /// <summary>Java kApprovalLabel.</summary>
        public Component.Label kApprovalLabel { get; } = new();

        /// <summary>Java kAmountField.</summary>
        public WNumberEditor kAmountField { get; } = new();

        /// <summary>Java kAmountLabel.</summary>
        public Component.Label kAmountLabel { get; } = new();

        /// <summary>Java tAccountCombo.</summary>
        public Component.Listbox tAccountCombo { get; } = new();

        /// <summary>Java tAccountLabel.</summary>
        public Component.Label tAccountLabel { get; } = new();

        /// <summary>Java tAmountField.</summary>
        public WNumberEditor tAmountField { get; } = new();

        /// <summary>Java tAmountLabel.</summary>
        public Component.Label tAmountLabel { get; } = new();

        /// <summary>Java sAccountNumberField.</summary>
        public Component.Textbox sAccountNumberField { get; } = new();

        /// <summary>Java sAccountNumberLabel.</summary>
        public Component.Label sAccountNumberLabel { get; } = new();

        /// <summary>Java sRoutingField.</summary>
        public Component.Textbox sRoutingField { get; } = new();

        /// <summary>Java sRoutingLabel.</summary>
        public Component.Label sRoutingLabel { get; } = new();

        /// <summary>Java sCheckNumberField.</summary>
        public Component.Textbox sCheckNumberField { get; } = new();

        /// <summary>Java sCheckNumberLabel.</summary>
        public Component.Label sCheckNumberLabel { get; } = new();

        /// <summary>Java sCurrencyCombo.</summary>
        public Component.Listbox sCurrencyCombo { get; } = new();

        /// <summary>Java sCurrencyLabel.</summary>
        public Component.Label sCurrencyLabel { get; } = new();

        /// <summary>Java sAmountField.</summary>
        public WNumberEditor sAmountField { get; } = new();

        /// <summary>Java sAmountLabel.</summary>
        public Component.Label sAmountLabel { get; } = new();

        /// <summary>Java sBankAccountCombo.</summary>
        public Component.Listbox sBankAccountCombo { get; } = new();

        /// <summary>Java sBankAccountLabel.</summary>
        public Component.Label sBankAccountLabel { get; } = new();

        /// <summary>Java bCurrencyCombo.</summary>
        public Component.Listbox bCurrencyCombo { get; } = new();

        /// <summary>Java bCurrencyLabel.</summary>
        public Component.Label bCurrencyLabel { get; } = new();

        /// <summary>Java pTermCombo.</summary>
        public Component.Listbox pTermCombo { get; } = new();

        /// <summary>Java pTermLabel.</summary>
        public Component.Label pTermLabel { get; } = new();

        /// <summary>Java bAmountField.</summary>
        public WNumberEditor bAmountField { get; } = new();

        /// <summary>Java bAmountLabel.</summary>
        public Component.Label bAmountLabel { get; } = new();

        /// <summary>Java bDateField.</summary>
        public WDateEditor bDateField { get; } = new();

        /// <summary>Java bDateLabel.</summary>
        public Component.Label bDateLabel { get; } = new();

        /// <summary>Java bCashBookCombo.</summary>
        public Component.Listbox bCashBookCombo { get; } = new();

        /// <summary>Java bCashBookLabel.</summary>
        public Component.Label bCashBookLabel { get; } = new();

        /// <summary>Java ctor.</summary>
        public WPayment(int windowNo, object? mTab, object? button)
        {
            this.windowNo = windowNo;
            initOK = true;
        }

        /// <summary>Java <c>isInitOK()</c>.</summary>
        public bool isInitOK() => initOK;

        /// <summary>Java <c>needSave()</c>.</summary>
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

        /// <summary>Java <c>lockUI()</c>: sets the locked flag and shows the busy dialog (BusyDialog is not ported).</summary>
        public void lockUI()
        {
            if (m_isLocked)
            {
                return;
            }

            m_isLocked = true;
        }

        /// <summary>Java <c>unlockUI()</c>: clears the locked flag and refreshes the UI.</summary>
        public void unlockUI()
        {
            if (!m_isLocked)
            {
                return;
            }

            m_isLocked = false;
        }

        /// <summary>Java <c>runProcessOnline()</c>.</summary>
        public void runProcessOnline()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    }
