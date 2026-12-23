using Adempiere.Apps;
using Adempiere.Exceptions;
using Adempiere.Spin.Util.Support.Mq;
using Compiere.Model;
using Compiere.Print;
using Compiere.Util;
using Compiere.Model.Core;

namespace Adempiere.Spin.Util;

/// <summary>
/// Dynamic report export action that renders the report as XML and publishes it to the printer message queue selected
/// by the current user's default printer registration.
/// Port of <c>org.spin.util.SendReportToQueue</c> (118 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.io.File</c> → <see cref="FileInfo"/>;
/// generated base class <c>AbstractExportFormat</c> → the ported <see cref="AbstractExportFormat"/>.</item>
/// <item><b>Exporter dependency</b>: Java renders the report through <c>ExportFormatXML</c>. That class was absent from
/// the port; it is staged alongside this one (<see cref="ExportFormatXML"/>), so the exact Java call
/// (<c>new ExportFormatXML(getCtx(), getReportEngine()).exportToFile(file)</c>) is preserved.</item>
/// <item><b>Message-queue abstraction</b>: Java tests and casts to <c>AbstractMessageQueue</c>. That base class is not
/// ported; its only ported implementation, <see cref="ActiveMQ"/>, already exposes <c>Connect</c>/<c>Publish</c>/
/// <c>Disconnect</c> as public members (see its remarks). The check <c>supportedApplication is ActiveMQ</c> therefore
/// reproduces Java's "is a message queue" test for every transport the port has, and the published payload is the
/// ported <see cref="PrinterMessage"/> (Java's <c>org.spin.util.support.mq.PrinterMessage</c>, ported as
/// <see cref="Compiere.Util.PrinterMessage"/>).</item>
/// <item><b>Absent helper</b>: Java's <c>PO.get_ValueAsInt(String)</c> (returns 0 when the column is unknown) has no
/// string overload in the ported <see cref="PO"/>; <see cref="GetValueAsInt(PO,string)"/> reproduces it exactly. The
/// <c>DefaultPrinter_ID</c> column of <c>AD_User</c>/<c>AD_PrintFormat</c> is not part of the generated dictionary in
/// this tree, so both Java and the port resolve it to 0.</item>
/// <item><c>Env.getContextAsInt(getCtx(), "#LocalPrinter_ID@")</c> →
/// <see cref="Env.GetContextAsInt(IDictionary{string,object?}?,string?)"/>; <c>MUser.get(getCtx())</c> →
/// <see cref="MUser.Get(IDictionary{string,object?})"/>; <c>MADAppRegistration.getById</c> →
/// <see cref="MADAppRegistration.GetById"/> (nullable in the port; Java's value is used the same way);
/// <c>AppSupportHandler.getInstance().getAppSupport(...)</c> →
/// <see cref="AppSupportHandler.GetInstance"/>.<see cref="AppSupportHandler.GetAppSupport"/>.</item>
/// <item><c>Util.isEmpty</c> → <see cref="Compiere.Util.Util.IsEmpty(string?)"/> (fully qualified to obey the port's
/// naming rule); <c>e</c> wrapped with <c>new AdempiereException(e)</c> →
/// <see cref="AdempiereException(Exception)"/> exactly as in Java; <c>setMessage("@Sent@")</c> →
/// <see cref="AbstractExportFormat.SetMessage"/>.</item>
/// </list>
/// </remarks>
public class SendReportToQueue : AbstractExportFormat
{
    /// <summary>
    /// Creates the "send report to queue" exporter.
    /// </summary>
    /// <param name="ctx">Context (Java accepts <see langword="null"/>).</param>
    /// <param name="reportEngine">Report engine (Java accepts <see langword="null"/>).</param>
    public SendReportToQueue(IDictionary<string, object?>? ctx, ReportEngine? reportEngine)
    {
        SetCtx(ctx);
        SetReportEngine(reportEngine);
    }

    /// <inheritdoc />
    public override string GetExtension() => "";

    /// <inheritdoc />
    public override string GetName() => Msg.GetMsg(Env.GetCtx(), "SendPDFToQueue");

    /// <inheritdoc />
    public override bool SendTo(FileInfo file)
    {
        if (GetReportEngine() is null
            || GetCtx() is null)
        {
            return false;
        }

        //	Export report
        var xmlExporter = new ExportFormatXML(GetCtx(), GetReportEngine());
        if (xmlExporter.ExportToFile(file))
        {
            try
            {
                //	Cable
                var appRegisteredId = Env.GetContextAsInt(GetCtx()!, "#LocalPrinter_ID@");
                if (appRegisteredId <= 0)
                {
                    var currentUser = MUser.Get(GetCtx()!);
                    appRegisteredId = GetValueAsInt(currentUser, "DefaultPrinter_ID");
                }

                if (appRegisteredId <= 0)
                {
                    var reportEngine = GetReportEngine();
                    if (reportEngine is not null)
                    {
                        var format = reportEngine.GetPrintFormat();
                        //	Get from format
                        if (format is not null)
                        {
                            appRegisteredId = GetValueAsInt(format, "DefaultPrinter_ID");
                        }
                    }
                }

                if (appRegisteredId <= 0)
                {
                    throw new AdempiereException("@AD_AppRegistration_ID@ @NotFound@");
                }

                var registeredApplication = MADAppRegistration.GetById(GetCtx()!, appRegisteredId, null);
                var supportedApplication = AppSupportHandler.GetInstance().GetAppSupport(registeredApplication);
                //	Exists a Application available for it?
                if (supportedApplication is ActiveMQ messageQueue)
                {
                    //	Send message
                    var messageToPrint = new PrinterMessage(file);
                    var channel = registeredApplication!.GetParameterValue("TargetChannel");
                    if (global::Compiere.Util.Util.IsEmpty(channel))
                    {
                        throw new AdempiereException("@PrintChannel@ @NotFound@");
                    }

                    messageQueue.Connect();
                    messageQueue.Publish(channel!, messageToPrint);
                    messageQueue.Disconnect();
                    //	Report Sent
                    SetMessage("@Sent@");
                    return true;
                }
            }
            catch (Exception e)
            {
                throw new AdempiereException(e);
            }
        }

        //	
        return false;
    }

    /// <inheritdoc />
    public override string GetAction() => SEND_FILE;

    /// <summary>
    /// Reproduces <c>PO.get_ValueAsInt(String)</c> from Java: 0 when the column is unknown, otherwise the column value.
    /// </summary>
    /// <param name="po">Persistent object.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The integer value, or 0.</returns>
    private static int GetValueAsInt(PO po, string columnName)
    {
        var index = po.GetColumnIndex(columnName);
        return index < 0 ? 0 : po.Get_ValueAsInt(index);
    }
} //	AbstractBatchImport
