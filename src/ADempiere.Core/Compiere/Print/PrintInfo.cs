using Compiere.Process;

namespace Compiere.Print;

/// <summary>
/// Describes what is to be printed (report or document), with printer options.
/// Port of <c>org.compiere.print.PrintInfo</c>.
/// </summary>
public class PrintInfo
{
    private bool m_withDialog;
    private bool m_async = true;
    private int m_copies = 1;
    private bool m_isDocumentCopy;
    private string? m_printerName;

    private string? m_Name;
    private string? m_Description;
    private string? m_Help;
    private int m_AD_Process_ID;
    private int m_AD_Table_ID;
    private int m_Record_ID;
    private int m_C_BPartner_ID;
    private int m_AD_PInstance_ID;
    private string? m_drillSource;

    /// <summary>Creates print info from a process instance.</summary>
    public PrintInfo(ProcessInfo pi)
    {
        SetName(pi.GetTitle());
        SetAD_Process_ID(pi.GetAD_Process_ID());
        SetAD_Table_ID(pi.GetTable_ID());
        SetRecord_ID(pi.GetRecord_ID());
        SetAD_PInstance_ID(pi.GetAD_PInstance_ID());
        SetDrillSource(pi.GetDrillSource());
    }

    /// <summary>Creates document print info.</summary>
    public PrintInfo(string? name, int adTableId, int recordId, int cBPartnerId)
    {
        SetName(name);
        SetAD_Table_ID(adTableId);
        SetRecord_ID(recordId);
        SetC_BPartner_ID(cBPartnerId);
    }

    /// <summary>Creates report print info.</summary>
    public PrintInfo(string? name, int adTableId, int recordId)
    {
        SetName(name);
        SetAD_Table_ID(adTableId);
        SetRecord_ID(recordId);
    }

    /// <summary>Whether this is a report (not a document).</summary>
    public bool IsReport() => m_AD_Process_ID != 0 || m_C_BPartner_ID == 0;

    /// <summary>Whether this is a document.</summary>
    public bool IsDocument() => m_C_BPartner_ID != 0;

    /// <summary>The number of copies.</summary>
    public int GetCopies() => m_copies;

    /// <summary>Sets the number of copies.</summary>
    public void SetCopies(int copies) => m_copies = copies;

    /// <summary>The printer name.</summary>
    public string? GetPrinterName() => m_printerName;

    /// <summary>Sets the printer name.</summary>
    public void SetPrinterName(string? printerName) => m_printerName = printerName;

    /// <summary>Whether a print dialog is shown.</summary>
    public bool IsWithDialog() => m_withDialog;

    /// <summary>Sets whether a print dialog is shown.</summary>
    public void SetWithDialog(bool withDialog) => m_withDialog = withDialog;

    /// <summary>Whether printing is asynchronous.</summary>
    public bool IsAsync() => m_async;

    /// <summary>Sets asynchronous printing.</summary>
    public void SetAsync(bool async) => m_async = async;

    /// <summary>Marks this as a document copy.</summary>
    public void SetDocumentCopy(bool isDocumentCopy) => m_isDocumentCopy = isDocumentCopy;

    /// <summary>Whether this is a document copy.</summary>
    public bool IsDocumentCopy() => m_isDocumentCopy;

    /// <summary>The process id.</summary>
    public int GetAD_Process_ID() => m_AD_Process_ID;

    /// <summary>Sets the process id.</summary>
    public void SetAD_Process_ID(int processId) => m_AD_Process_ID = processId;

    /// <summary>The table id.</summary>
    public int GetAD_Table_ID() => m_AD_Table_ID;

    /// <summary>Sets the table id.</summary>
    public void SetAD_Table_ID(int tableId) => m_AD_Table_ID = tableId;

    /// <summary>The business partner id.</summary>
    public int GetC_BPartner_ID() => m_C_BPartner_ID;

    /// <summary>Sets the business partner id.</summary>
    public void SetC_BPartner_ID(int partnerId) => m_C_BPartner_ID = partnerId;

    /// <summary>The description.</summary>
    public string? GetDescription() => m_Description;

    /// <summary>Sets the description.</summary>
    public void SetDescription(string? description) => m_Description = description;

    /// <summary>The help text.</summary>
    public string? GetHelp() => m_Help;

    /// <summary>Sets the help text.</summary>
    public void SetHelp(string? help) => m_Help = help;

    /// <summary>The name ("Unknown" when empty, as Java returns).</summary>
    public string GetName() => string.IsNullOrEmpty(m_Name) ? "Unknown" : m_Name!;

    /// <summary>Sets the name.</summary>
    public void SetName(string? name) => m_Name = name;

    /// <summary>The record id.</summary>
    public int GetRecord_ID() => m_Record_ID;

    /// <summary>Sets the record id.</summary>
    public void SetRecord_ID(int recordId) => m_Record_ID = recordId;

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("PrintInfo[");
        sb.Append(GetName());
        if (GetAD_Process_ID() != 0)
        {
            sb.Append(",AD_Process_ID=").Append(GetAD_Process_ID());
        }

        if (GetAD_Table_ID() != 0)
        {
            sb.Append(",AD_Table_ID=").Append(GetAD_Table_ID());
        }

        if (GetRecord_ID() != 0)
        {
            sb.Append(",Record_ID=").Append(GetRecord_ID());
        }

        if (GetC_BPartner_ID() != 0)
        {
            sb.Append(",C_BPartner_ID=").Append(GetC_BPartner_ID());
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>The process instance id.</summary>
    public int GetAD_PInstance_ID() => m_AD_PInstance_ID;

    /// <summary>Sets the process instance id.</summary>
    public void SetAD_PInstance_ID(int adPInstanceId) => m_AD_PInstance_ID = adPInstanceId;

    /// <summary>The drill source.</summary>
    public string? GetDrillSource() => m_drillSource;

    /// <summary>Sets the drill source.</summary>
    public void SetDrillSource(string? drillSource) => m_drillSource = drillSource;
}
