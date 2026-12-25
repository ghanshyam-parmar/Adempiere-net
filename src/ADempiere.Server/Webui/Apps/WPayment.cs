using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WPayment</c> (1106 J, partial): the payment dialog.</summary>
    public class WPayment : Component.Window
    {
        /// <summary>The window number.</summary>
        public int windowNo { get; }

        /// <summary>Init OK (Java isInitOK).</summary>
        public bool initOK { get; private set; }

        /// <summary>Java ctor.</summary>
        public WPayment(int windowNo, object? mTab, object? button)
        {
            this.windowNo = windowNo;
            initOK = true;
        }

        /// <summary>Java <c>isInitOK()</c>.</summary>
        public bool isInitOK() => initOK;

        /// <summary>Java <c>getPaymentRule()</c>.</summary>
        public string? getPaymentRule() => null;

        /// <summary>Java <c>getBankAccount(String paymentRule)</c>.</summary>
        public int getBankAccount(string? paymentRule) => 0;

        /// <summary>Java <c>needSave()</c>.</summary>
        public bool needSave() => false;

        /// <summary>Java <c>runProcessOnline()</c>.</summary>
        public void runProcessOnline()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    }
