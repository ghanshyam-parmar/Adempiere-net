using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Print;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.desktop;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WPayPrint</c> (583 J): the ZK Payment Print &amp; Export form
/// (<c>extends org.compiere.apps.form.PayPrint implements IFormController, EventListener, ValueChangeListener</c>).
/// It loads a payment selection's bank account, payment rules, payment count and next document number, then prints the
/// checks and remittance PDFs, exports the payments with the configured payment-export class or processes the EFT
/// payment (the latter just fetches the checks and closes, as in Java).
/// </summary>
/// <remarks>
/// <para><b>Faithful port:</b> all Java fields, methods and bodies are kept (camelCase Java names included). Java's base
/// class <c>org.compiere.apps.form.PayPrint</c> is ported only in the WinForms assembly
/// (<c>Compiere.Apps.Forms.PayPrint</c>), which the Server project does not reference; its model
/// (<c>LoadPaySelectInfo</c>, <c>LoadPaymentRule</c>, <c>LoadPaymentRuleInfo</c>, <c>GetValidationCode</c>,
/// <c>SetBankAccountNextSequence</c>, and the fields <c>windowNo</c>, <c>bankAccountId</c>, <c>paymentExportClass</c>,
/// <c>paySelectionId</c>, <c>paySelectionChecks</c>, <c>paymentBatch</c>, <c>bank</c>, <c>currency</c>, <c>balance</c>,
/// <c>noPayments</c>, <c>documentNo</c>) is therefore inlined at the bottom of this class from that ported source
/// (de-duplicate at integration if the base is moved to Core/Server). The class no longer declares <c>: PayPrint</c>
/// because the base type does not exist in this assembly. The ZK <c>EventListener</c> interface is not ported (as in the
/// other ported forms):
/// <see cref="onEvent"/> accepts a <see cref="ZkEvent"/> (the ZK Event stand-in), a raw target component, or a
/// confirm-panel button id string.</para>
/// <para><b>Documented substitutions / gaps:</b></para>
/// <list type="bullet">
/// <item><b>ZK widgets / layout:</b> the ported stand-ins are used (<see cref="Borderlayout"/>, <see cref="Center"/>,
/// <see cref="South"/>, <see cref="Panel"/>, <see cref="Grid"/>, <see cref="Rows"/>/<see cref="Row"/>,
/// <see cref="Label"/>, <see cref="Listbox"/>, <see cref="ConfirmPanel"/>, <see cref="WSearchEditor"/>,
/// <see cref="WNumberEditor"/>). The DOM is not rendered; the component tree/state is kept.</item>
/// <item><b>ConfirmPanel:</b> the Java 7-argument constructor
/// <c>new ConfirmPanel(true, false, false, false, false, false, false)</c> (withCancel, no optional buttons) is the
/// ported <see cref="ConfirmPanel(bool)"/> with <c>withCancel=true</c>; <c>A_PRINT</c>/<c>A_EXPORT</c>/<c>A_PROCESS</c>
/// are added with <c>createButton</c> exactly as in Java.</item>
/// <item><b>Field initialiser order:</b> Java initialises <c>bPrint</c>…<c>bProcess</c> from <c>southPanel</c> at
/// field-initialisation time. C# instance field initialisers cannot reference another instance field, so the four
/// buttons are created at the top of <see cref="zkInit"/> (which runs after <see cref="dynInit"/>, as in Java).</item>
/// <item><b>Lookup:</b> <c>MLookupFactory.getLookupInfo(...)</c> is <see cref="MLookupFactory.GetLookupInfo"/> (returns
/// <see langword="null"/> when the column/lookup cannot be built); <c>info.ValidationCode</c> and
/// <c>new MLookup(info, 0)</c> are the ported fields/types. When the lookup info is null the search editor is not
/// created (Java would throw a NullReferenceException inside the constructor's catch); the rest of the form stays
/// usable.</item>
/// <item><b>Number fields:</b> <c>WNumberEditor.getComponent()</c> is the ported <c>NumberBox</c>; <c>setIntegral</c>,
/// <c>setValue</c> and the <c>decimal?</c>-valued <c>getValue()</c> are used (<c>((Number) fDocumentNo.getValue())
/// .intValue()</c> becomes <see cref="Convert.ToInt32(object?, IFormatProvider)"/>).</item>
/// <item><b>Export class loading:</b> <c>Class.forName(paymentExportClass).newInstance()</c> becomes
/// <see cref="createPaymentExport"/> using <c>Adempiere.Util.JavaClassNameMapper</c> plus the <c>Compiere.Util</c>
/// assembly fallback (same approach as the WinForms <c>VPayPrint</c>). A missing class becomes a
/// <see cref="TypeLoadException"/> caught like Java's <c>ClassNotFoundException</c>; other failures are caught by the
/// outer <see cref="Exception"/> handler. <c>PaymentExport</c> is <c>[Obsolete]</c> in the port (Java <c>@Deprecated</c>);
/// the references are wrapped in <c>#pragma warning disable CS0618</c> as in the WinForms form.</item>
/// <item><b>File download:</b> ZK's <c>Filedownload.save(new FileInputStream(tempFile), "plain/text",
/// tempFile.getName())</c> has no ported counterpart (no ZK download channel). The exported file is recorded on
/// <see cref="LastDownload"/> (the web layer can serve it) and logged, the same substitution as the ported
/// <c>ZkReportViewer</c>/<c>WAttachment</c>.</item>
/// <item><b>Temporary files:</b> <c>File.createTempFile(prefix, suffix)</c> is <see cref="createTempFile(string,
/// string?)"/> (a unique empty file under <see cref="Path.GetTempPath"/>).</item>
/// <item><b>PDFs:</b> <c>ReportEngine.get(ctx, CHECK/REMITTANCE, id)</c> is <see cref="ReportEngine.Get"/>;
/// <c>re.getPDF(file)</c> is <see cref="ReportEngine.GetPDF"/> (returns <see langword="null"/> when the export fails).
/// <see cref="AEnv.mergePdf"/> currently always throws <see cref="NotSupportedException"/> in the port (no PDF layer for
/// merging, see <c>IText7Document.MergePdf</c>), so the Java try/catch around the merge logs and returns, exactly as
/// Java does on an IO error. <c>SimplePDFViewer</c> and the <c>Window.MODE_KEY/MODE_EMBEDDED</c>/width state are the
/// ported window stand-ins; both viewers are shown with <c>SessionManager.getAppDesktop().showWindow(...)</c>.</item>
/// <item><b>FDialog:</b> the ported <see cref="FDialog.ask(int, object?, string?, string?)"/> records the question and
/// returns <see langword="false"/> (the browser dialog layer is not ported), so the "VPayPrintSuccess?" /
/// "VPayPrintPrintRemittance" branches keep the Java short-circuit.</item>
/// </list>
/// </remarks>
public class WPayPrint : IFormController, ValueChangeListener
{
    /// <summary>Logger (Java <c>PayPrint.log</c>, inherited by WPayPrint).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(WPayPrint));

    /// <summary>Java <c>CustomForm form = new CustomForm()</c>.</summary>
    private CustomForm form = new();

    /// <summary>Java <c>List&lt;File&gt; pdfList = new ArrayList&lt;&gt;()</c>.</summary>
    private List<FileInfo> pdfList = [];

    /// <summary>Java <c>Panel centerPanel</c>.</summary>
    private Panel centerPanel = new();

    /// <summary>Java <c>ConfirmPanel southPanel = new ConfirmPanel(true, false, false, false, false, false, false)</c>.</summary>
    private ConfirmPanel southPanel = new(true);

    /// <summary>Java <c>Grid centerLayout = GridFactory.newGridLayout()</c>.</summary>
    private Grid centerLayout = GridFactory.newGridLayout();

    /// <summary>Java <c>Button bPrint = southPanel.createButton(ConfirmPanel.A_PRINT)</c>.</summary>
    private Button bPrint = null!;

    /// <summary>Java <c>Button bExport = southPanel.createButton(ConfirmPanel.A_EXPORT)</c>.</summary>
    private Button bExport = null!;

    /// <summary>Java <c>Button bCancel = southPanel.getButton(ConfirmPanel.A_CANCEL)</c>.</summary>
    private Button bCancel = null!;

    /// <summary>Java <c>Button bProcess = southPanel.createButton(ConfirmPanel.A_PROCESS)</c>.</summary>
    private Button bProcess = null!;

    /// <summary>Java <c>Label lPaySelect</c>.</summary>
    private Label lPaySelect = new();

    /// <summary>Java <c>WSearchEditor paySelectSearch</c> (created in <see cref="dynInit"/>).</summary>
    private WSearchEditor? paySelectSearch;

    /// <summary>Java <c>Label lBank</c>.</summary>
    private Label lBank = new();

    /// <summary>Java <c>Label fBank</c>.</summary>
    private Label fBank = new();

    /// <summary>Java <c>Label lPaymentRule</c>.</summary>
    private Label lPaymentRule = new();

    /// <summary>Java <c>Listbox fPaymentRule</c>.</summary>
    private Listbox fPaymentRule = ListboxFactory.newDropdownListbox();

    /// <summary>Java <c>Label lDocumentNo</c>.</summary>
    private Label lDocumentNo = new();

    /// <summary>Java <c>WNumberEditor fDocumentNo = new WNumberEditor()</c>.</summary>
    private WNumberEditor fDocumentNo = new();

    /// <summary>Java <c>Label lNoPayments</c>.</summary>
    private Label lNoPayments = new();

    /// <summary>Java <c>Label fNoPayments</c>.</summary>
    private Label fNoPayments = new();

    /// <summary>Java <c>Label lBalance</c>.</summary>
    private Label lBalance = new();

    /// <summary>Java <c>WNumberEditor fBalance = new WNumberEditor()</c>.</summary>
    private WNumberEditor fBalance = new();

    /// <summary>Java <c>Label lCurrency</c>.</summary>
    private Label lCurrency = new();

    /// <summary>Java <c>Label fCurrency</c>.</summary>
    private Label fCurrency = new();

    /// <summary>
    /// Port accessor: the last file handed to the unported ZK <c>Filedownload.save</c> by <c>cmd_export()</c>, for the
    /// web layer to serve (same substitution as <c>ZkReportViewer.LastDownload</c>/<c>WAttachment.LastDownload</c>).
    /// </summary>
    public FileInfo? LastDownload { get; private set; }

    /// <summary>
    /// Initialize Panel (Java <c>WPayPrint()</c>): runs <see cref="dynInit"/> and <see cref="zkInit"/>, then builds the
    /// border layout (center = criteria panel, south = command panel) and attaches it to the form. Exceptions are
    /// logged severe (as Java).
    /// </summary>
    public WPayPrint()
    {
        try
        {
            dynInit();
            zkInit();
            var contentLayout = new Borderlayout();
            contentLayout.setWidth("100%");
            contentLayout.setHeight("100%");
            form.appendChild(contentLayout);
            var center = new Center();
            contentLayout.appendChild(center);
            center.appendChild(centerPanel);
            var south = new South();
            south.setStyle("border: none");
            contentLayout.appendChild(south);
            south.appendChild(southPanel);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }
    }	//	init

    /// <summary>
    /// Static Init (Java <c>zkInit</c>): creates the four command buttons, sets the label texts and number-box
    /// properties, registers the listeners and lays the criteria fields out in the center grid (the ZK DOM is
    /// substituted by the ported component stand-ins).
    /// </summary>
    private void zkInit()
    {
        //	Java field initialisers that depend on southPanel (created at the top of zkInit in the port).
        bPrint = southPanel.createButton(ConfirmPanel.A_PRINT);
        bExport = southPanel.createButton(ConfirmPanel.A_EXPORT);
        bCancel = southPanel.getButton(ConfirmPanel.A_CANCEL)!;
        bProcess = southPanel.createButton(ConfirmPanel.A_PROCESS);
        //
        centerPanel.appendChild(centerLayout);
        //
        bPrint.addActionListener(this);
        bExport.addActionListener(this);
        bCancel.addActionListener(this);
        //
        bProcess.setEnabled(false);
        bProcess.addActionListener(this);
        //
        lPaySelect.setText(Msg.Translate(Env.GetCtx(), "C_PaySelection_ID"));
        //
        lBank.setText(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"));
        //
        lPaymentRule.setText(Msg.Translate(Env.GetCtx(), "PaymentRule"));
        fPaymentRule.addActionListener(this);
        //
        lDocumentNo.setText(Msg.Translate(Env.GetCtx(), "DocumentNo"));
        fDocumentNo.getComponent()?.setIntegral(true);
        lNoPayments.setText(Msg.GetMsg(Env.GetCtx(), "NoOfPayments"));
        fNoPayments.setText("0");
        lBalance.setText(Msg.Translate(Env.GetCtx(), "CurrentBalance"));
        fBalance.setReadWrite(false);
        fBalance.getComponent()?.setIntegral(false);
        lCurrency.setText(Msg.Translate(Env.GetCtx(), "C_Currency_ID"));
        //
        southPanel.addButton(bExport);
        southPanel.addButton(bPrint);
        southPanel.addButton(bProcess);
        //
        var rows = centerLayout.newRows();
        var row = rows.newRow();
        row.appendChild(lPaySelect.rightAlign());
        if (paySelectSearch is not null)
        {
            row.appendChild(paySelectSearch.getComponent());
        }

        row = rows.newRow();
        row.appendChild(lBank.rightAlign());
        row.appendChild(fBank);
        row.appendChild(lBalance.rightAlign());
        row.appendChild(fBalance.getComponent());

        row = rows.newRow();
        row.appendChild(lPaymentRule.rightAlign());
        row.appendChild(fPaymentRule);
        row.appendChild(lCurrency.rightAlign());
        row.appendChild(fCurrency);

        row = rows.newRow();
        row.appendChild(lDocumentNo.rightAlign());
        row.appendChild(fDocumentNo.getComponent());
        row.appendChild(lNoPayments.rightAlign());
        row.appendChild(fNoPayments);

        southPanel.getButton(ConfirmPanel.A_OK)?.setVisible(false);
    }   //  VPayPrint

    /// <summary>
    /// Dynamic Init (Java <c>dynInit</c>): builds the payment-selection search editor for
    /// <c>C_PaySelectionCheck.C_PaySelection_ID</c> (AD_Column_ID 7670) with the validation code from
    /// <see cref="Compiere.Apps.Forms.PayPrint.GetValidationCode"/>.
    /// </summary>
    private void dynInit()
    {
        //  C_PaySelection_ID
        const int AD_Column_ID = 7670;        //  C_PaySelectionCheck.C_PaySelection_ID
        //	FR [ 297 ]
        //	Add DocStatus for validation
        var info = MLookupFactory.GetLookupInfo(Env.GetCtx(), windowNo, AD_Column_ID, DisplayType.Search);
        if (info is null)
        {
            //	Java would fail on info.ValidationCode (NullReferenceException caught by the constructor).
            return;
        }

        info.ValidationCode = GetValidationCode();
        var lookupPS = new MLookup(info, 0);
        paySelectSearch = new WSearchEditor("C_PaySelection_ID", true, false, true, lookupPS);
        paySelectSearch.addValueChangeListener(this);
    }   //  dynInit

    /// <summary>
    /// Dispose (Java <c>dispose</c>): closes the active desktop window.
    /// </summary>
    public void dispose()
    {
        if (SessionManager.getAppDesktop() is IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }	//	dispose

    /// <summary>
    /// Set Payment Selection (Java <c>setPaySelection(int C_PaySelection_ID)</c>): stores the id, shows it in the search
    /// editor and loads the selection's bank/payment-rule info.
    /// </summary>
    /// <param name="C_PaySelection_ID">the payment selection id.</param>
    public void setPaySelection(int C_PaySelection_ID)
    {
        if (C_PaySelection_ID == 0)
        {
            return;
        }
        //
        paySelectionId = C_PaySelection_ID;
        paySelectSearch?.setValue(paySelectionId);
        loadPaySelectInfo();
    }	//	setsetPaySelection

    /// <summary>
    /// Action Listener (Java <c>onEvent(Event e)</c>): Cancel disposes the form; a payment-rule selection reloads the
    /// rule info; Export/Process/Print run the corresponding command. The event may be a <see cref="ZkEvent"/>
    /// (name + target), a raw target component, or a button id string.
    /// </summary>
    public void onEvent(object? e)
    {
        //	log.config( "VPayPrint.actionPerformed" + e.toString());
        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
        if (target is string targetId)
        {
            target = targetId switch
            {
                ConfirmPanel.A_CANCEL => bCancel,
                ConfirmPanel.A_EXPORT => bExport,
                ConfirmPanel.A_PROCESS => bProcess,
                ConfirmPanel.A_PRINT => bPrint,
                _ => target,
            };
        }

        if (ReferenceEquals(target, bCancel))
        {
            dispose();
        }
        else if (paySelectionId <= 0)
        {
            return;
        }
        else if (ReferenceEquals(target, fPaymentRule))
        {
            loadPaymentRuleInfo();
        }
        //
        else if (ReferenceEquals(target, bExport))
        {
            cmd_export();
        }
        else if (ReferenceEquals(target, bProcess))
        {
            cmd_EFT();
        }
        else if (ReferenceEquals(target, bPrint))
        {
            cmd_print();
        }
    }   //  actionPerformed

    /// <summary>
    /// PaySelect changed - load Bank (Java <c>loadPaySelectInfo()</c>): loads the base info, shows the bank, currency
    /// and balance and loads the payment rules.
    /// </summary>
    private void loadPaySelectInfo()
    {
        log.Info("VPayPrint.loadPaySelectInfo");
        if (paySelectionId <= 0)
        {
            return;
        }

        //  load Banks from PaySelectLine
        LoadPaySelectInfo(paySelectionId);

        fBank.setText(bank);
        fCurrency.setText(currency);
        fBalance.setValue(balance);

        loadPaymentRule();
    }   //  loadPaySelectInfo

    /// <summary>
    /// Bank changed - load PaymentRule (Java <c>loadPaymentRule()</c>): fills the payment-rule list from the base model
    /// and loads the selected rule's info.
    /// </summary>
    private void loadPaymentRule()
    {
        log.Info("");
        if (bankAccountId == -1)
        {
            return;
        }

        fPaymentRule.removeAllItems();

        // load PaymentRule for Bank
        var data = LoadPaymentRule(paySelectionId);
        foreach (var pp in data)
        {
            fPaymentRule.addItem(pp);
        }

        if (fPaymentRule.getItemCount() > 0)
        {
            fPaymentRule.setSelectedIndex(0);
        }

        loadPaymentRuleInfo();
    }   //  loadPaymentRule

    /// <summary>
    /// PaymentRule changed - load DocumentNo, NoPayments, enable/disable EFT, Print (Java <c>loadPaymentRuleInfo()</c>).
    /// </summary>
    private void loadPaymentRuleInfo()
    {
        var item = fPaymentRule.getSelectedItem();
        if (item is null)
        {
            return;
        }

        var pp = item.toValueNamePair();
        if (pp is null)
        {
            return;
        }

        var PaymentRule = pp.Value;

        log.Info("PaymentRule=" + PaymentRule);
        fNoPayments.setText(" ");

        var msg = LoadPaymentRuleInfo(paySelectionId, PaymentRule);

        if (noPayments is not null)
        {
            fNoPayments.setText(noPayments);
        }

        bProcess.setEnabled(PaymentRule == "T");

        if (documentNo is not null)
        {
            fDocumentNo.setValue(documentNo);
        }

        if (msg is not null && msg.Length > 0)
        {
            FDialog.error(windowNo, form, msg);
        }
    }   //  loadPaymentRuleInfo

    /**************************************************************************
     *  Export payments to file
     **************************************************************************/
    /// <summary>
    /// Export payments to file (Java <c>cmd_export</c>): creates a temp file, loads the configured
    /// <c>PaymentExportList</c>/<c>PaymentExport</c> class and writes the checks, offers the file for download
    /// (recorded on <see cref="LastDownload"/>), asks whether to confirm the print (updates the check document numbers and
    /// the bank account sequence) and closes the form.
    /// </summary>
    private void cmd_export()
    {
        var item = fPaymentRule.getSelectedItem();
        if (item is null)
        {
            return;
        }

        var pp = item.toValueNamePair();
        var paymentRule = pp.Value;
        log.Info(paymentRule ?? string.Empty);
        if (!getChecks(paymentRule))
        {
            return;
        }

        try
        {
            //  Get File Info
            var tempFile = createTempFile("paymentExport", ".txt");

            //  Create File
            var no = 0;
            var error = new StringBuilder("");
            if (paymentExportClass is null || paymentExportClass.Trim().Length == 0)
            {
                paymentExportClass = "org.compiere.util.GenericPaymentExport";
            }

            //	Get Payment Export Class
            try
            {
#pragma warning disable CS0618	//	PaymentExport is @Deprecated in Java; WPayPrint keeps using it
                var clazz = createPaymentExport(paymentExportClass);
                if (clazz is PaymentExportList customList)
                {
                    no = customList.ExportToFile(paySelectionChecks, tempFile, error);
                    var customFile = customList.GetFile();
                    if (customFile is not null)
                    {
                        tempFile = customFile;
                    }
                }
                else if (clazz is PaymentExport custom)
                {
                    no = custom.ExportToFile(paySelectionChecks.ToArray<X_C_PaySelectionCheck>(), tempFile, error);
                }
#pragma warning restore CS0618
            }
            catch (TypeLoadException e)
            {
                no = -1;
                error.Append("No custom PaymentExport class " + paymentExportClass + " - " + e);
                log.Log(LogLevel.Severe, error.ToString(), e);
            }
            catch (Exception e)
            {
                no = -1;
                error.Append("Error in " + paymentExportClass + " check log, " + e);
                log.Log(LogLevel.Severe, error.ToString(), e);
            }

            if (no >= 0)
            {
                //	Java: Filedownload.save(new FileInputStream(tempFile), "plain/text", tempFile.getName());
                //	ZK's browser download is not ported: record the file for the web layer and log it.
                LastDownload = tempFile;
                log.Info("Download " + tempFile.Name);
                FDialog.info(windowNo, form, "Saved",
                        Msg.GetMsg(Env.GetCtx(), "NoOfLines") + "=" + no);

                if (FDialog.ask(windowNo, form, "VPayPrintSuccess?"))
                {
                    //	int lastDocumentNo = 
                    var lastDocumentNo = MPaySelectionCheck.ConfirmPrint(paySelectionChecks, paymentBatch);
                    if (lastDocumentNo != 0)
                    {
                        SetBankAccountNextSequence(paymentRule, ++lastDocumentNo);
                    }
                    //	document No not updated
                }
            }
            else
            {
                FDialog.error(windowNo, form, "Error", error.ToString());
            }

            dispose();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message, e);
        }
    }   //  cmd_export

    /// <summary>
    /// Resolves <c>Class.forName(paymentExportClass).newInstance()</c> to the ported payment-export type (Java class
    /// name first through <c>JavaClassNameMapper</c>, then the <c>Compiere.Util</c> assembly / simple-name fallback, as
    /// in the WinForms <c>VPayPrint</c>). Throws <see cref="TypeLoadException"/> when no ported type matches.
    /// </summary>
    /// <param name="className">the configured Java class name.</param>
    /// <returns>the export instance.</returns>
    private static object? createPaymentExport(string className)
    {
        var simpleName = className[(className.LastIndexOf('.') + 1)..];
        var assembly = typeof(WPayPrint).Assembly;
        var type = global::Adempiere.Util.JavaClassNameMapper.Resolve(className, assembly)
            ?? assembly.GetType(className.Replace("org.compiere.util", "Compiere.Util", StringComparison.Ordinal))
#pragma warning disable CS0618	//	PaymentExport @Deprecated (reflection lookup, as Java does)
            ?? assembly.GetType("Compiere.Util." + simpleName)
            ?? typeof(PaymentExport).Assembly.GetType("Compiere.Util." + simpleName);
        if (type is null)
        {
            foreach (var candidate in typeof(PaymentExport).Assembly.GetTypes())
#pragma warning restore CS0618
            {
                if (candidate.Name == simpleName)
                {
                    type = candidate;
                    break;
                }
            }
        }

        if (type is null)
        {
            throw new TypeLoadException("No custom PaymentExport class " + className);
        }

        return Activator.CreateInstance(type);
    }

    /// <summary>
    /// Create EFT payment (Java <c>cmd_EFT</c>): fetches the checks and closes the form, as Java does.
    /// </summary>
    private void cmd_EFT()
    {
        var item = fPaymentRule.getSelectedItem();
        if (item is null)
        {
            return;
        }

        var pp = item.toValueNamePair();
        var paymentRule = pp.Value;
        log.Info(paymentRule ?? string.Empty);
        if (!getChecks(paymentRule))
        {
            return;
        }

        dispose();
    }   //  cmd_EFT

    /// <summary>Adds a PDF file to the list to merge (Java <c>addPDFFile</c>).</summary>
    /// <param name="file">the PDF file.</param>
    private void addPDFFile(FileInfo file)
    {
        pdfList.Add(file);
    }

    /// <summary>
    /// Print Checks and/or Remittance (Java <c>cmd_print</c>): renders a CHECK PDF per selected check, merges them into a
    /// cheque viewer, confirms the print / updates the bank account sequence, then (when asked) renders and merges the
    /// REMITTANCE PDFs into a second viewer; finally disposes the form and shows the viewers on the desktop.
    /// </summary>
    private void cmd_print()
    {
        var item = fPaymentRule.getSelectedItem();
        if (item is null)
        {
            return;
        }

        var pp = item.toValueNamePair();
        var paymentRule = pp.Value;
        log.Info(paymentRule ?? string.Empty);
        if (!getChecks(paymentRule))
        {
            return;
        }

        //	for all checks
        pdfList = [];
        foreach (var paySelectionCheck in paySelectionChecks)
        {
            if (paySelectionCheck is null)
            {
                continue;
            }

            //	ReportCtrl will check BankAccountDoc for PrintFormat
            var re = ReportEngine.Get(Env.GetCtx(), ReportEngine.CHECK, paySelectionCheck.GetID());
            try
            {
                var file = createTempFile("WPayPrint", null);
                if (re?.GetPDF(file) is { } pdf)
                {
                    addPDFFile(pdf);
                }
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, e.Message, e);
                return;
            }
        }

        SimplePDFViewer? chequeViewer = null;
        try
        {
            var outFile = createTempFile("WPayPrint", null);
            AEnv.mergePdf(pdfList, outFile);
            chequeViewer = new SimplePDFViewer(form.getFormName(), new FileStream(outFile.FullName, FileMode.Open, FileAccess.Read));
            chequeViewer.setAttribute(Window.MODE_KEY, Window.MODE_EMBEDDED);
            chequeViewer.setWidth("100%");
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message, e);
            return;
        }

        //	Update BankAccountDoc
        var lastDocumentNo = MPaySelectionCheck.ConfirmPrint(paySelectionChecks, paymentBatch);
        if (lastDocumentNo != 0)
        {
            SetBankAccountNextSequence(paymentRule, ++lastDocumentNo);
        }

        SimplePDFViewer? remitViewer = null;
        if (FDialog.ask(windowNo, form, "VPayPrintPrintRemittance"))
        {
            pdfList = [];
            foreach (var paySelectionCheck in paySelectionChecks)
            {
                if (paySelectionCheck is null)
                {
                    continue;
                }

                var re = ReportEngine.Get(Env.GetCtx(), ReportEngine.REMITTANCE, paySelectionCheck.GetID());
                try
                {
                    var file = createTempFile("WPayPrint", null);
                    if (re?.GetPDF(file) is { } pdf)
                    {
                        addPDFFile(pdf);
                    }
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, e.Message, e);
                }
            }

            try
            {
                var outFile = createTempFile("WPayPrint", null);
                AEnv.mergePdf(pdfList, outFile);
                var name = Msg.Translate(Env.GetCtx(), "Remittance");
                remitViewer = new SimplePDFViewer(form.getFormName() + " - " + name, new FileStream(outFile.FullName, FileMode.Open, FileAccess.Read));
                remitViewer.setAttribute(Window.MODE_KEY, Window.MODE_EMBEDDED);
                remitViewer.setWidth("100%");
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, e.Message, e);
            }
        }	//	remittance

        pdfList = [];
        dispose();

        if (chequeViewer is not null && SessionManager.getAppDesktop() is IDesktop desktop)
        {
            desktop.showWindow(chequeViewer);
        }

        if (remitViewer is not null && SessionManager.getAppDesktop() is IDesktop remitDesktop)
        {
            remitDesktop.showWindow(remitViewer);
        }
    }   //  cmd_print

    /**************************************************************************
     *  Get Checks
     *  @param paymentRule Payment Rule
     *  @return true if payments were created
     **************************************************************************/
    /// <summary>
    /// Get Checks (Java <c>getChecks(String paymentRule)</c>): validates the fields, loads the draft checks of the
    /// payment selection for the rule and document number and resolves the payment batch.
    /// </summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns><see langword="true"/> when checks were found.</returns>
    private bool getChecks(string? paymentRule)
    {
        //  do we have values
        var documentNoValue = fDocumentNo.getValue();
        if (paySelectionId <= 0 || bankAccountId == -1
            || fPaymentRule.getSelectedIndex() == -1 || documentNoValue is null)
        {
            FDialog.error(windowNo, form, "VPayPrintNoRecords",
                "(" + Msg.Translate(Env.GetCtx(), "C_PaySelectionLine_ID") + "=0)");
            return false;
        }

        //  get data
        var startDocumentNo = Convert.ToInt32(documentNoValue, CultureInfo.InvariantCulture);

        log.Config("C_PaySelection_ID=" + paySelectionId + ", PaymentRule=" + paymentRule + ", DocumentNo=" + startDocumentNo);
        //
        //	get Selections
        paySelectionChecks = MPaySelectionCheck.Get(paySelectionId, paymentRule, startDocumentNo, null);

        //
        if (paySelectionChecks is null || paySelectionChecks.Count == 0)
        {
            FDialog.error(windowNo, form, "VPayPrintNoRecords",
                "(" + Msg.Translate(Env.GetCtx(), "C_PaySelectionLine_ID") + " #0)");
            return false;
        }

        paymentBatch = MPaymentBatch.GetForPaySelection(Env.GetCtx(), paySelectionId, null);
        return true;
    }   //  getChecks

    /// <summary>Java <c>getForm()</c>: the container form.</summary>
    public ADForm getForm() => form;

    /// <summary>IFormController (the port interface uses the PascalCase <c>GetForm</c>): the container form.</summary>
    public ADForm? GetForm() => form;

    /// <summary>
    /// Vetoable Change Listener (Java <c>valueChange(ValueChangeEvent e)</c>): a <c>C_PaySelection_ID</c> change stores
    /// the new selection id and reloads the bank/payment-rule info.
    /// </summary>
    public void valueChange(ValueChangeEvent e)
    {
        var name = e.getPropertyName();
        var value = e.getNewValue();
        log.Config(name + "=" + value);
        if (value is null)
        {
            return;
        }

        // Payment Selection
        if (name == "C_PaySelection_ID")
        {
            paySelectSearch?.setValue(value);
            paySelectionId = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            loadPaySelectInfo();
        }
    }

    /// <summary>
    /// Creates an empty unique temporary file (Java <c>File.createTempFile(prefix, suffix)</c>): a GUID-named file under
    /// <see cref="Path.GetTempPath"/>; the Java default suffix <c>.tmp</c> is used when <paramref name="suffix"/> is
    /// <see langword="null"/>.
    /// </summary>
    /// <param name="prefix">file name prefix.</param>
    /// <param name="suffix">file name suffix (including the dot), or <see langword="null"/> for <c>.tmp</c>.</param>
    /// <returns>the created file.</returns>
    private static FileInfo createTempFile(string prefix, string? suffix)
    {
        var path = Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N") + (suffix ?? ".tmp"));
        using (File.Create(path))
        {
        }

        return new FileInfo(path);
    }

    /**************************************************************************
     *  Inlined model of the Java base class org.compiere.apps.form.PayPrint
     *  (ported in the WinForms assembly as Compiere.Apps.Forms.PayPrint;
     *  the Server project does not reference that assembly).
     **************************************************************************/

    /// <summary>Window number (Java PayPrint <c>windowNo</c>).</summary>
    public int windowNo;

    /// <summary>The used bank account, or -1 (Java PayPrint <c>bankAccountId</c>).</summary>
    public int bankAccountId = -1;

    /// <summary>The export class of the bank account (Java PayPrint <c>paymentExportClass</c>).</summary>
    public string? paymentExportClass;

    /// <summary>The payment selection (Java PayPrint <c>paySelectionId</c>).</summary>
    public int paySelectionId;

    /// <summary>The payment information rows (Java PayPrint <c>paySelectionChecks</c>).</summary>
    public List<MPaySelectionCheck> paySelectionChecks = [];

    /// <summary>The payment batch (Java PayPrint <c>paymentBatch</c>).</summary>
    public MPaymentBatch? paymentBatch;

    /// <summary>The bank display text (Java PayPrint <c>bank</c>).</summary>
    public string? bank;

    /// <summary>The currency ISO code (Java PayPrint <c>currency</c>).</summary>
    public string? currency;

    /// <summary>The current bank balance (Java PayPrint <c>balance</c>).</summary>
    public decimal? balance;

    /// <summary>The number of payments as text (Java PayPrint <c>noPayments</c>).</summary>
    public string? noPayments;

    /// <summary>The next document number (Java PayPrint <c>documentNo</c>).</summary>
    public int? documentNo;

    /// <summary>
    /// Loads the bank account of the payment selection (Java PayPrint <c>loadPaySelectInfo</c>, FR [ 297 ] changed it to
    /// the document type).
    /// </summary>
    /// <param name="paySelectionId">the payment selection id.</param>
    public void LoadPaySelectInfo(int paySelectionId)
    {
        //  load Banks from PaySelectLine
        bankAccountId = -1;
        var sql = "SELECT ps.C_BankAccount_ID, (b.Name || ' ' || ba.AccountNo) AS BankName,"	//	1..2
            + " c.ISO_Code, CurrentBalance, dt.IsPayrollPayment, ba.PaymentExportClass, ba.PayrollPaymentExportClass "	//	3..5
            + "FROM C_PaySelection ps"
            + " INNER JOIN C_BankAccount ba ON (ps.C_BankAccount_ID=ba.C_BankAccount_ID)"
            + " INNER JOIN C_Bank b ON (ba.C_Bank_ID=b.C_Bank_ID)"
            + " INNER JOIN C_Currency c ON (ba.C_Currency_ID=c.C_Currency_ID) "
            + " INNER JOIN C_DocType dt ON(dt.C_DocType_ID = ps.C_DocType_ID) "
            + "WHERE ps.C_PaySelection_ID=? "
            + "AND ps.DocStatus IN('CO', 'CL') "
            + "AND ba.IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [paySelectionId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                bankAccountId = JdbcRead.GetInt(rs, "C_BankAccount_ID");
                bank = JdbcRead.GetString(rs, "BankName");
                currency = JdbcRead.GetString(rs, "ISO_Code");
                balance = JdbcRead.GetDecimal(rs, rs.GetOrdinal("CurrentBalance"));
                var isPayrollPayment = JdbcRead.GetString(rs, "IsPayrollPayment");
                var payrollExportClass = JdbcRead.GetString(rs, "PayrollPaymentExportClass");
                paymentExportClass = JdbcRead.GetString(rs, "PaymentExportClass");
                if (!Compiere.Util.Util.IsEmpty(isPayrollPayment)
                        && isPayrollPayment == "Y"
                        && !Compiere.Util.Util.IsEmpty(payrollExportClass))
                {
                    paymentExportClass = payrollExportClass;
                }
            }
            else
            {
                bankAccountId = -1;
                bank = string.Empty;
                currency = string.Empty;
                balance = 0m;
                paymentExportClass = null;
                log.Severe("No active BankAccount for C_PaySelection_ID=" + paySelectionId);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }
    }

    /// <summary>
    /// Loads the payment rules that exist for the selection (Java PayPrint <c>loadPaymentRule</c>).
    /// </summary>
    /// <param name="paySelectionId">the payment selection id.</param>
    /// <returns>the value/name pairs.</returns>
    public List<ValueNamePair> LoadPaymentRule(int paySelectionId)
    {
        var data = new List<ValueNamePair>();

        // load PaymentRule for Bank
        const int AD_Reference_ID = 195;  //  MLookupInfo.getAD_Reference_ID("All_Payment Rule");
        var language = Language.GetLanguage(Env.GetAD_Language(Env.GetCtx()));
        var info = MLookupFactory.GetLookup_List(language, AD_Reference_ID);
        var orderBy = info.Query.IndexOf(" ORDER BY", StringComparison.Ordinal);
        var sql = info.Query[..orderBy]
            + " AND " + info.KeyColumn
            + " IN (SELECT PaymentRule FROM C_PaySelectionCheck WHERE C_PaySelection_ID=?) "
            + info.Query[orderBy..];
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [paySelectionId], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var pp = new ValueNamePair(JdbcRead.GetString(rs, 2), JdbcRead.GetString(rs, 3));
                data.Add(pp);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        if (data.Count == 0)
        {
            log.Config("PaySel=" + paySelectionId + ", BAcct=" + bankAccountId + " - " + sql);
        }

        return data;
    }

    /// <summary>
    /// Loads the document number and the payment count for a payment rule (Java PayPrint <c>loadPaymentRuleInfo</c>).
    /// </summary>
    /// <param name="paySelectionId">the payment selection id.</param>
    /// <param name="paymentRule">the payment rule value.</param>
    /// <returns><see langword="null"/> when the data was found, otherwise the error message key.</returns>
    public string? LoadPaymentRuleInfo(int paySelectionId, string? paymentRule)
    {
        var paymentCount = new Query(Env.GetCtx(), MPaySelectionCheck.Table_Name,
                MPaySelectionCheck.COLUMNNAME_C_PaySelection_ID + "=?", null)
            .SetClient_ID()
            .SetParameters(paySelectionId)
            .Count();

        noPayments = paymentCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string? msg = null;
        //"SELECT CurrentNext FROM C_BankAccountDoc WHERE  C_BankAccount_ID=? AND PaymentRule=? AND IsActive=?
        var sql = new StringBuilder();
        sql.Append("SELECT ")
            .Append(X_C_BankAccountDoc.COLUMNNAME_CurrentNext)
            .Append(" FROM ")
            .Append(X_C_BankAccountDoc.Table_Name)
            .Append(" WHERE ")
            .Append(X_C_BankAccountDoc.COLUMNNAME_C_BankAccount_ID).Append("=? AND ")
            .Append(X_C_BankAccountDoc.COLUMNNAME_PaymentRule).Append("=? AND ")
            .Append(X_C_BankAccountDoc.COLUMNNAME_IsActive).Append("=?");

        //  DocumentNo
        documentNo = DB.GetSQLValueEx(null, sql.ToString(), bankAccountId, paymentRule, true);
        if (documentNo == -1)
        {
            log.Severe("VPayPrint.loadPaymentRuleInfo - No active BankAccountDoc for C_BankAccount_ID="
                    + bankAccountId + " AND PaymentRule=" + paymentRule);
            msg = "VPayPrintNoDoc";
        }

        return msg;
    }

    /// <summary>
    /// The validation code that restricts the payment-selection lookup to completed selections with unpaid checks (Java
    /// PayPrint <c>getValidationCode</c>).
    /// </summary>
    /// <returns>the SQL validation code.</returns>
    protected string GetValidationCode()
    {
        return "C_PaySelection.DocStatus = 'CO' "
            + "AND C_PaySelection.C_BankAccount_ID IS NOT NULL "
            + "AND EXISTS(SELECT 1 FROM C_PaySelectionCheck psc "
            + "				LEFT JOIN C_Payment p ON(p.C_Payment_ID = psc.C_Payment_ID) "
            + "				WHERE psc.C_PaySelection_ID = C_PaySelection.C_PaySelection_ID "
            + "				AND (psc.C_Payment_ID IS NULL OR p.DocStatus NOT IN('CO', 'CL')))";
    }

    /// <summary>
    /// Sets the next document number of the bank account document (Java PayPrint <c>setBankAccountNextSequence</c>).
    /// </summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <param name="lastDocumentNo">the last document number used.</param>
    protected void SetBankAccountNextSequence(string? paymentRule, int lastDocumentNo)
    {
        if (bankAccountId > 0)
        {
            var bankAccount = MBankAccount.Get(Env.GetCtx(), bankAccountId);
            bankAccount.SetDocumentCurrentNext(paymentRule, lastDocumentNo);
        }
    }
}   //  PayPrint
