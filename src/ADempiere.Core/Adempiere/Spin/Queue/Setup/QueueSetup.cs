using Adempiere.Apps;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Spin.Queue.Notification;
using Adempiere.Spin.Queue.Process;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Spin.Queue.Setup;

/// <summary>
/// Testing class for setup.
/// Port of <c>org.spin.queue.setup.QueueSetup</c> (150 Java lines); the Java package
/// <c>org.spin.queue.setup</c> maps to C# namespace <see cref="Adempiere.Spin.Queue.Setup"/> (the port's
/// <c>org.spin.*</c> → <c>Adempiere.Spin.*</c> convention, as in <c>FlushSystemQueueAbstract</c>).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>, the folder workers stage classes in before
/// integration; it is relocated to the folder that matches this namespace when the staged classes are integrated, and
/// the staging folder is excluded from compilation until then.</para>
/// <para><b>Line-for-line mapping</b>: the same <c>doIt(context, transactionName)</c> entry point, the same
/// <c>(*Created from Setup Automatically*)</c> description, the same e-mail/notes app-registration bootstrap, the same
/// scheduler delete-before-apply, scheduler header setup and the same three scheduler-parameter blocks, in the same
/// order. The Java <c>java.util.Properties</c> context becomes <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?.</para>
/// <para><b>Substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>org.spin.util.ISetupDefinition</c> is ported as <see cref="ISetupDefinition"/> in
/// <c>Compiere.Model</c>; its <c>doIt</c> becomes <see cref="ISetupDefinition.DoIt"/>.</item>
/// <item>Java's <c>org.spin.model.MADAppRegistration</c> / <c>MADAppSupport</c> are ported as
/// <see cref="MADAppRegistration"/> / <see cref="MADAppSupport"/> in <c>Adempiere.Apps</c> (same generated base classes
/// and the same cached <c>getByApplicationType</c> lookup used here).</item>
/// <item><c>FlushSystemQueue</c> (the concrete process) is not ported; its generated parent
/// <see cref="FlushSystemQueueAbstract"/> is ported and exposes the same static process identity accessors
/// (<see cref="FlushSystemQueueAbstract.GetProcessId"/>, <see cref="FlushSystemQueueAbstract.GetProcessName"/>) and the
/// same parameter-name constants (<c>BATCHSTOPROCESS</c>, <c>RECORDSBYBATCH</c>, <c>ISDELETEAFTERPROCESS</c>), so it is
/// used exactly where Java references the subclass.</item>
/// <item><c>MScheduler.FREQUENCYTYPE_Minute</c> is a generated <c>X_AD_Scheduler</c> reference constant in Java; the C#
/// generator does not emit reference constants, so it is declared privately with the Java value <c>"M"</c> (the same
/// approach <c>MScheduler</c> uses for <c>FREQUENCYTYPE_Day</c>).</item>
/// <item>Generated Java setters whose C# generated property is read-only are written through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> with the same column-name constant and value:
/// <c>setAD_Org_ID</c> / <c>setAD_Process_ID</c> on the scheduler, <c>setAD_Org_ID</c> /
/// <c>setAD_Scheduler_ID</c> / <c>setAD_Process_Para_ID</c> on the scheduler parameter, and the e-mail/notes
/// registration's <c>setApplicationType</c> / <c>setAD_AppSupport_ID</c>. Generated setters that exist in the port
/// (Name, Description, Value, VersionNo, Host, Port, Supervisor_ID, FrequencyType, Frequency, KeepLogDays,
/// DateNextRun, ParameterDefault) are used directly.</item>
/// <item><c>System.currentTimeMillis()</c> → <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/>; the ported
/// <see cref="TimeUtil.GetDay(long)"/> takes the same epoch-millisecond value, and
/// <c>TimeUtil.addMinutess</c> → <see cref="TimeUtil.AddMinutess(DateTime?, int)"/>.</item>
/// <item><c>query.list().forEach(scheduler -&gt; scheduler.delete(true))</c> → <see cref="Query.List{T}"/> followed by
/// <see cref="List{T}.ForEach"/>; <c>MProcess.getParametersAsList().stream().filter(...).findFirst().ifPresent(...)</c>
/// becomes <see cref="Enumerable.FirstOrDefault{T}(IEnumerable{T}, Func{T,bool})"/> followed by a null check (the
/// Java <c>getColumnName().equals(...)</c> is ordinal string equality here, with the same null-tolerant result).</item>
/// <item><c>AdempiereException</c> stays <see cref="AdempiereException"/>; <c>Env.getAD_User_ID(context)</c> →
/// <see cref="Env.GetAD_User_ID(IDictionary{string,object?}?)"/>; <c>MProcess.get</c> →
/// <see cref="MProcess.Get(IDictionary{string,object?},int)"/>.</item>
/// <item>Java declares <c>doIt</c> returning <c>String</c>; the ported interface returns <see cref="string"/>? because
/// the Java implementation always returns a message but the interface follows the port's nullable convention.</item>
/// </list>
/// </remarks>
public class QueueSetup : ISetupDefinition
{
    private const string SETUP_DESCRIPTION = "(*Created from Setup Automatically*)";

    /// <summary>Frequency type: minute (Java's generated <c>X_AD_Scheduler.FREQUENCYTYPE_Minute</c>).</summary>
    private const string FREQUENCYTYPE_Minute = "M";

    /// <inheritdoc />
    public string? DoIt(IDictionary<string, object?> context, string? transactionName)
    {
        //	App registration
        CreateDefaultNotifiers(context, transactionName);
        //	Scheduler
        CreateSchedule(context, transactionName);
        //	financial management
        return "@AD_SetupDefinition_ID@ @Ok@";
    }

    /// <summary>
    /// Create notifiers as app registration.
    /// </summary>
    /// <param name="context">context.</param>
    /// <param name="transactionName">transaction name.</param>
    private void CreateDefaultNotifiers(IDictionary<string, object?> context, string? transactionName)
    {
        var emailSender = MADAppRegistration.GetByApplicationType(context,
            DefaultNotifier.DefaultNotificationType_EMail, transactionName);
        if (emailSender is null
            || emailSender.AD_AppRegistration_ID <= 0)
        {
            var emailSupport = Adempiere.Apps.MADAppSupport.GetByApplicationType(context,
                DefaultNotifier.DefaultNotificationType_EMail, transactionName);
            if (emailSupport is null
                || emailSupport.AD_AppSupport_ID <= 0)
            {
                throw new AdempiereException("@AD_AppSupport_ID@ @EMail@ @NotFound@");
            }

            emailSender = new MADAppRegistration(context, 0, transactionName);
            emailSender.Value = "EMail";
            emailSender.Set_ValueOfColumn(MADAppRegistration.COLUMNNAME_ApplicationType,
                DefaultNotifier.DefaultNotificationType_EMail);
            emailSender.Set_ValueOfColumn(MADAppRegistration.COLUMNNAME_AD_AppSupport_ID,
                emailSupport.AD_AppSupport_ID);
            emailSender.Name = "Default EMail Sender";
            emailSender.VersionNo = "1.0";
            emailSender.Host = "localhost";
            emailSender.Port = 0;
            emailSender.SaveEx();
        }

        var notesSender = MADAppRegistration.GetByApplicationType(context,
            DefaultNotifier.DefaultNotificationType_Notes, transactionName);
        if (notesSender is null
            || notesSender.AD_AppRegistration_ID <= 0)
        {
            var notesSupport = Adempiere.Apps.MADAppSupport.GetByApplicationType(context,
                DefaultNotifier.DefaultNotificationType_Notes, transactionName);
            if (notesSupport is null
                || notesSupport.AD_AppSupport_ID <= 0)
            {
                throw new AdempiereException("@AD_AppSupport_ID@ @Note@ @NotFound@");
            }

            notesSender = new MADAppRegistration(context, 0, transactionName);
            notesSender.Value = "Notes";
            notesSender.Set_ValueOfColumn(MADAppRegistration.COLUMNNAME_ApplicationType,
                DefaultNotifier.DefaultNotificationType_Notes);
            notesSender.Set_ValueOfColumn(MADAppRegistration.COLUMNNAME_AD_AppSupport_ID,
                notesSupport.AD_AppSupport_ID);
            notesSender.Name = "Default Notes Sender";
            notesSender.VersionNo = "1.0";
            notesSender.Host = "localhost";
            notesSender.Port = 0;
            notesSender.SaveEx();
        }
    }

    /// <summary>
    /// Create Schedule for setup.
    /// </summary>
    /// <param name="context">context.</param>
    /// <param name="transactionName">transaction name.</param>
    private void CreateSchedule(IDictionary<string, object?> context, string? transactionName)
    {
        //	Delete before apply
        new Query(context, I_AD_Scheduler.Table_Name,
                I_AD_Scheduler.COLUMNNAME_AD_Process_ID + " = ?", transactionName)
            .SetParameters(FlushSystemQueueAbstract.GetProcessId())
            .SetClient_ID()
            .List<MScheduler>()
            .ForEach(scheduler => scheduler.Delete(true));
        var scheduler = new MScheduler(context, 0, transactionName);
        scheduler.Set_ValueOfColumn(MScheduler.COLUMNNAME_AD_Org_ID, 0);
        scheduler.Name = FlushSystemQueueAbstract.GetProcessName();
        scheduler.Description = SETUP_DESCRIPTION;
        scheduler.Set_ValueOfColumn(MScheduler.COLUMNNAME_AD_Process_ID,
            FlushSystemQueueAbstract.GetProcessId());
        scheduler.Supervisor_ID = Env.GetAD_User_ID(context);
        scheduler.FrequencyType = FREQUENCYTYPE_Minute;
        scheduler.Frequency = 5;
        scheduler.KeepLogDays = 7;
        scheduler.DateNextRun = TimeUtil.AddMinutess(
            TimeUtil.GetDay(DateTimeOffset.Now.ToUnixTimeMilliseconds()), scheduler.Frequency);
        scheduler.SaveEx();
        //	Get Process
        var process = MProcess.Get(context, FlushSystemQueueAbstract.GetProcessId());
        //	Batch Quantity
        var batchsToProcess = process.GetParametersAsList().FirstOrDefault(parameter
            => string.Equals(parameter.ColumnName, FlushSystemQueueAbstract.BATCHSTOPROCESS,
                StringComparison.Ordinal));
        if (batchsToProcess is not null)
        {
            var schedulerParameter = new MSchedulerPara(context, 0, transactionName);
            schedulerParameter.Set_ValueOfColumn(MSchedulerPara.COLUMNNAME_AD_Org_ID, 0);
            schedulerParameter.Set_ValueOfColumn(MSchedulerPara.COLUMNNAME_AD_Scheduler_ID,
                scheduler.AD_Scheduler_ID);
            schedulerParameter.Set_ValueOfColumn(MSchedulerPara.COLUMNNAME_AD_Process_Para_ID,
                batchsToProcess.AD_Process_Para_ID);
            schedulerParameter.ParameterDefault = "10";
            schedulerParameter.SaveEx();
        }

        //	Records Quantity
        var recordsByBatch = process.GetParametersAsList().FirstOrDefault(parameter
            => string.Equals(parameter.ColumnName, FlushSystemQueueAbstract.RECORDSBYBATCH,
                StringComparison.Ordinal));
        if (recordsByBatch is not null)
        {
            var schedulerParameter = new MSchedulerPara(context, 0, transactionName);
            schedulerParameter.Set_ValueOfColumn(MSchedulerPara.COLUMNNAME_AD_Org_ID, 0);
            schedulerParameter.Set_ValueOfColumn(MSchedulerPara.COLUMNNAME_AD_Scheduler_ID,
                scheduler.AD_Scheduler_ID);
            schedulerParameter.Set_ValueOfColumn(MSchedulerPara.COLUMNNAME_AD_Process_Para_ID,
                recordsByBatch.AD_Process_Para_ID);
            schedulerParameter.ParameterDefault = "100";
            schedulerParameter.SaveEx();
        }

        //	Delete records
        var isDeleteAfterProcess = process.GetParametersAsList().FirstOrDefault(parameter
            => string.Equals(parameter.ColumnName, FlushSystemQueueAbstract.ISDELETEAFTERPROCESS,
                StringComparison.Ordinal));
        if (isDeleteAfterProcess is not null)
        {
            var schedulerParameter = new MSchedulerPara(context, 0, transactionName);
            schedulerParameter.Set_ValueOfColumn(MSchedulerPara.COLUMNNAME_AD_Org_ID, 0);
            schedulerParameter.Set_ValueOfColumn(MSchedulerPara.COLUMNNAME_AD_Scheduler_ID,
                scheduler.AD_Scheduler_ID);
            schedulerParameter.Set_ValueOfColumn(MSchedulerPara.COLUMNNAME_AD_Process_Para_ID,
                isDeleteAfterProcess.AD_Process_Para_ID);
            schedulerParameter.ParameterDefault = "N";
            schedulerParameter.SaveEx();
        }
    }
}
