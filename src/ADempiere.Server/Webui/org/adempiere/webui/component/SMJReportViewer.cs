namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.SMJReportViewer</c> (285 J, partial): the Jasper report viewer window
/// (AD_PInstance_ID, nameTrx, idReport, C_Period_ID). The ZK iframe/event UI is not ported yet.
/// </summary>
public class SMJReportViewer : Window
{
    /// <summary>AD_PInstance_ID.</summary>
    public int? AD_PInstance_ID { get; }

    /// <summary>The transaction name.</summary>
    public string? nameTrx { get; }

    /// <summary>The report id.</summary>
    public int? idReport { get; }

    /// <summary>C_Period_ID.</summary>
    public int? C_Period_ID { get; }

    /// <summary>Java ctor.</summary>
    public SMJReportViewer(int? adPInstanceId, string? nameTrx, int? idReport, int? cPeriodId)
    {
        AD_PInstance_ID = adPInstanceId;
        this.nameTrx = nameTrx;
        this.idReport = idReport;
        C_Period_ID = cPeriodId;
    }

    /// <summary>Java <c>onClose()</c>.</summary>
    public void onClose()
    {
        dispose();
    }

    /// <summary>Java <c>onEvent(Event)</c> (the ZK event type is not ported; the listener bodies are substituted by the
    /// component's public API).</summary>
    public void onEvent(object? eventArg)
    {
    }
}
