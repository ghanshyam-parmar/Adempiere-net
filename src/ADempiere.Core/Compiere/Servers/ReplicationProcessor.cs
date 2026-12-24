using Adempiere.Core.Domains.Models;
using Adempiere.Server.Rpl;
using Adempiere.Util;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// Replication (import) processor background server: loads the <c>IMP_Processor_Type.JavaClass</c> import plugin of the
/// <c>IMP_Processor</c> row, runs it and writes the <c>IMP_ProcessorLog</c> row.
/// </summary>
/// <remarks>
/// <para>Port of <c>org.compiere.server.ReplicationProcessor</c> (serverRoot, 184 Java lines). Java's reflection
/// <c>Class.forName(javaClass).newInstance()</c> is the ported <see cref="JavaClassNameMapper.Resolve"/> (the Java class name mapping used by
/// the model validators); the plugin interface is <see cref="IImportProcessor"/>.</para>
/// <para><b>Reduction</b>: the two Java plugin implementations (<c>FileImportProcessor</c>, <c>TopicImportProcessor</c> - 89/124 Java lines
/// with the JMS/XML replication support classes) are not ported, so an active <c>IMP_Processor</c> whose type names them logs the
/// "Class not found" error row and continues, as Java does when the class cannot be instantiated. The server itself, the plugin loading and
/// the log rows are complete.</para>
/// </remarks>
public class ReplicationProcessor : AdempiereServer
{
    /// <summary>The <c>IMP_Processor</c> row (Java <c>mImportProcessor</c>).</summary>
    private readonly MIMPProcessor m_importProcessor;

    /// <summary>The client of the row (Java <c>m_client</c>).</summary>
    private readonly MClient m_client;

    /// <summary>Last summary (Java <c>m_summary</c>).</summary>
    private string m_summary = string.Empty;

    /// <summary>Whether a run is in progress (Java <c>isProcessRunning</c>).</summary>
    private bool m_isProcessRunning;

    /// <summary>Creates the replication processor for its dictionary row (Java <c>ReplicationProcessor(AdempiereProcessor)</c>: super(model, 30)).</summary>
    /// <param name="model">the <c>IMP_Processor</c> row.</param>
    public ReplicationProcessor(MIMPProcessor model)
        : base(model.Name)
    {
        m_importProcessor = model;
        SetProcessor(model);
        //	Java: super(model, 30) - 30 second delay.
        SetSleepSeconds(30);
        m_client = MClient.Get(Env.GetCtx(), model.AD_Client_ID);
    }

    /// <summary>The dictionary row (port-only accessor).</summary>
    public MIMPProcessor GetModel() => m_importProcessor;

    /// <summary>The client of the row (port-only accessor; Java <c>m_client</c>).</summary>
    public MClient GetClient() => m_client;

    /// <inheritdoc />
    public override string? GetProcessorName() => m_importProcessor.Name;

    /// <inheritdoc />
    public override bool CanDoWork()
    {
        //	Java AdempiereServer.run: nextWork comes from getDateNextRun(true).
        var dateNextRun = m_importProcessor.GetDateNextRun(true);
        return dateNextRun is null || DateTime.Now >= dateNextRun.Value;
    }

    /// <summary>Whether a run is in progress (Java <c>isProcessRunning</c>).</summary>
    public bool IsProcessRunning() => m_isProcessRunning;

    /// <summary>Sets the running flag (Java <c>setProcessRunning</c>).</summary>
    /// <param name="isProcessRunning">the flag.</param>
    public void SetProcessRunning(bool isProcessRunning) => m_isProcessRunning = isProcessRunning;

    /// <inheritdoc />
    public override bool DoWork()
    {
        if (m_isProcessRunning)
        {
            //	process is already started successfully!
            return true;
        }

        m_summary = string.Empty;
        var trxName = m_importProcessor.Get_TrxName();
        if (string.IsNullOrEmpty(trxName))
        {
            //	Java has the commented-out "ImportProcessor-" + currentTimeMillis() here - no behaviour.
        }

        Log.Fine("trxName = " + trxName);
        Log.Fine("ImportProcessor = " + m_importProcessor);

        var impProcessorTypeId = m_importProcessor.IMP_Processor_Type_ID;
        var impProcessorType = new X_IMP_Processor_Type(m_importProcessor.GetCtx(), impProcessorTypeId, trxName);
        Log.Fine("impProcessor_Type = " + impProcessorType);

        var javaClass = impProcessorType.JavaClass;
        IImportProcessor? importProcessor = null;
        try
        {
            var clazz = JavaClassNameMapper.Resolve(javaClass);
            if (clazz is null)
            {
                throw new InvalidOperationException("Class not found: " + javaClass);
            }

            importProcessor = (IImportProcessor)(Activator.CreateInstance(clazz)
                ?? throw new InvalidOperationException("Cannot create " + javaClass));
            importProcessor.Process(m_importProcessor.GetCtx(), this, trxName);
        }
        catch (Exception exception)
        {
            m_isProcessRunning = false;
            Log.Fine("ReplicationProcessor caught an exception !!!");
            Log.Severe(exception.Message);
            var processorLog = new MIMPProcessorLog(m_importProcessor, exception.Message, trxName);
            processorLog.Reference = "#" + GetWorkCount() + " - " + TimeUtil.FormatElapsed(GetStart());
            processorLog.SaveEx();
            try
            {
                importProcessor?.Stop();
            }
            catch (Exception stopException)
            {
                Log.Warning(stopException.Message);
                var stopLog = new MIMPProcessorLog(m_importProcessor, stopException.Message, trxName);
                stopLog.SaveEx();
            }
        }

        var deleted = m_importProcessor.DeleteLog();
        m_summary += "Logs Records deleted=" + deleted + "; ";
        var log = new MIMPProcessorLog(m_importProcessor, m_summary, trxName);
        log.Reference = "#" + GetWorkCount() + " - " + TimeUtil.FormatElapsed(GetStart());
        log.SaveEx();
        return true;
    }

    /// <summary>The server info line (Java <c>getServerInfo</c>).</summary>
    public string GetServerInfo() => "#" + GetWorkCount() + " - Last=" + m_summary;

    /// <inheritdoc />
    public override string ToString() => "ReplicationProcessor[" + m_importProcessor.Name + ", " + GetStatistics() + "]";
}
