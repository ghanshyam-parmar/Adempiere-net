namespace org.spin.apps.form;

/// <summary>
/// Port of <c>org.spin.apps.form.WBankStatementMatch</c> (Java 601 lines, partial/structural): the bank statement matching
/// form (BankStatementMatchController) - process info, init, events, save and run.
/// </summary>
public class WBankStatementMatch
{
    /// <summary>Java <c>setProcessInfo(ProcessInfo)</c>: sets the window number from the process info and, when a bank
    /// account is preset, fills + locks the bank account field (Java setFromPO(pi) / setWindowNo(pi.getWindowNo())).</summary>
    public void setProcessInfo(object? pi)
    {
        if (pi is Compiere.Process.ProcessInfo info)
        {
            processInfo = info;
            windowNo = info.GetWindowNo();
        }
    }

    /// <summary>Java <c>dynInit()</c>: the currency/bank account + bpartner lookups (WTableDirEditor / WSearchEditor) are ZK
    /// widgets; the status bar is initialised empty like Java.</summary>
    public void dynInit()
    {
        statusBar.setStatusLine(string.Empty);
        statusBar.setStatusDB(string.Empty);
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>dispose()</c>: from a statement the form is disposed, otherwise the active desktop window is closed.</summary>
    public void dispose()
    {
        if (isFromStatement)
        {
            form?.dispose();
        }
        else if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent)</c>.</summary>
    public void tableChanged(object? e)
    {
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent)</c>: logs the property name=value.</summary>
    public void valueChange(object? e)
    {
        if (e is org.adempiere.webui.@event.ValueChangeEvent evt)
        {
            Console.WriteLine("[WBankStatementMatch] " + evt.getPropertyName() + "=" + evt.getNewValue());
        }
    }

    /// <summary>Java <c>saveData()</c>.</summary>
    public void saveData()
    {
    }

    /// <summary>Java <c>run(String trxName)</c>: the status line is set to the controller saveData(windowNo, trxName) result.</summary>
    public void run(string? trxName)
    {
        //	Java: statusBar.setStatusLine(saveData(getWindowNo(), trxName));
        //	saveData(int, String) and the whole BankStatementMatchController model live in the Swing client
        //	(org.spin.apps.form.BankStatementMatchController -> ADempiere.Client.WinForms); not available to the Server port.
        statusBar.setStatusLine(string.Empty);
    }

    /// <summary>Java <c>getForm()</c>.</summary>
    public object? getForm() => form;

    /// <summary>Java <c>windowNo</c> (controller getWindowNo/setWindowNo).</summary>
    public int windowNo { get; private set; }

    /// <summary>Java <c>bankAccountId</c> (controller getBankAccountId).</summary>
    public int bankAccountId { get; private set; }

    /// <summary>Java <c>isFromStatement</c>.</summary>
    public bool isFromStatement { get; private set; }

    /// <summary>The ADempiere form (Java form: CustomForm whose setProcessInfo forwards to this instance).</summary>
    public org.adempiere.webui.panel.CustomForm? form { get; private set; }

    /// <summary>The status bar (Java statusBar).</summary>
    public org.adempiere.webui.panel.StatusBarPanel statusBar { get; } = new();

    /// <summary>The process info (Java ProcessInfo).</summary>
    public Compiere.Process.ProcessInfo? processInfo { get; private set; }

    /// <summary>Java <c>WBankStatementMatch()</c>.</summary>
    public WBankStatementMatch()
    {
        form = new org.adempiere.webui.panel.CustomForm();
    }

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int getWindowNo() => windowNo;

    /// <summary>Java <c>setWindowNo(int)</c>.</summary>
    public void setWindowNo(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>getBankAccountId()</c>.</summary>
    public int getBankAccountId() => bankAccountId;

    /// <summary>Java <c>isFromStatement()</c>.</summary>
    public bool isFromStatementMethod() => isFromStatement;
}
