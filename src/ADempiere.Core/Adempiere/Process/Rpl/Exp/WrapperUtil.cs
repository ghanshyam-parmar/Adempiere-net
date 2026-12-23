using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Process.Rpl;
using Adempiere.Util.Rpl;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process.Rpl.Exp;

/// <summary>
/// Util class for import/export of records based on a wrapper.
/// Line-for-line port of <c>org.adempiere.process.rpl.exp.WrapperUtil</c> (161 Java lines); Java package
/// <c>org.adempiere.process.rpl.exp</c> → C# namespace <see cref="Adempiere.Process.Rpl.Exp"/>.
/// </summary>
/// <remarks>
/// <para><b>Dependencies that are already ported</b> (unlike the older notes in <c>EntityWrapperFactory</c>/
/// <c>ExportHelper</c>/<c>IExportProcessorAsWrapper</c>, which recorded them as absent): <see cref="EntityWrapper"/> and
/// <see cref="EntityWrapperFactory"/> (<c>Adempiere.Util.Rpl</c>), <see cref="IExportProcessorAsWrapper"/>
/// (<c>Adempiere.Process.Rpl</c>), <see cref="IExportProcessorDefinition"/> (<c>Compiere.Process</c>),
/// <see cref="MEXPProcessor"/>/<see cref="MEXPProcessorType"/>/<see cref="MEXPFormat"/>/<see cref="MClient"/>/
/// <see cref="MReplicationStrategy"/>/<see cref="Query"/> (<c>Compiere.Model</c>), <see cref="Util.IsEmpty"/> and
/// <see cref="CLogger"/> (<c>Compiere.Util</c>), <see cref="AdempiereException"/> (<c>Adempiere.Exceptions</c>) and
/// <see cref="I_AD_Client"/> (<c>Adempiere.Core.Domains.Models</c>).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; Java <c>String</c> transaction names → <see cref="string"/>? (the port
/// types every trx name nullable).</description></item>
/// <item><description><c>Integer</c> replication mode/event → <see cref="int"/>?; Java's untyped <c>Query.first()</c>
/// over <c>AD_Client</c> → <see cref="Query.First{T}"/> with <see cref="MClient"/> (Java infers the same PO type from
/// the assignment).</description></item>
/// <item><description><c>IExportProcessorAsWrapper.class.isAssignableFrom(processorInstance.getClass())</c> and the
/// following cast → the pattern <c>processorInstance is IExportProcessorAsWrapper exportProcessorInstance</c> (identical
/// runtime test); <c>exportProcessorInstance.process(...)</c> → <see cref="IExportProcessorAsWrapper.Process"/>.</description></item>
/// <item><description><c>MClient.getAD_Client_ID()</c> → the generated <see cref="X_AD_Client.AD_Client_ID"/> property
/// (Java's <c>MClient</c>/<c>X_AD_Client</c> expose the same getter; the port has no separate method);
/// <c>replicationStrategy.getEXP_Processor_ID()</c> and <c>exportFormat.getEXP_Format_ID()</c> → the generated
/// <c>EXP_Processor_ID</c>/<c>EXP_Format_ID</c> properties; <c>wrapper.toString()</c>/<c>client/systemClient.toString()</c>
/// and <c>exportFormat.toString()</c> → <see cref="object.ToString"/> overrides.</description></item>
/// <item><description><c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>;
/// <c>log.fine/info</c> → the named <see cref="CLogger"/> field (Java <c>CLogger log</c>);
/// <c>new AdempiereException(e.getLocalizedMessage())</c> → <see cref="AdempiereException(string)"/> with
/// <see cref="Exception.Message"/> (the same substitution used elsewhere in the port).</description></item>
/// <item><description>Java's <c>MClient.get(context, 0)</c> is null-checked; the ported
/// <see cref="MClient.Get(IDictionary{string,object?},int)"/> is declared non-null, so the check is kept as the Java
/// defensive branch (it can no longer fire, which does not change the successful path).</description></item>
/// <item><description><c>EntityWrapper wrapper</c> parameter is nullable in C# because Java is explicitly coded against
/// a <c>null</c> wrapper (first guard of <c>importWrapper</c>).</description></item>
/// </list>
/// <para><b>Location</b>: staging folder <c>Compiere/Model/Staging</c> (compile-isolated); eventual home
/// <c>Adempiere/Process/Rpl/Exp/WrapperUtil.cs</c> in namespace <see cref="Adempiere.Process.Rpl.Exp"/>, next to
/// <c>TopicExportProcessor</c>.</para>
/// </remarks>
public class WrapperUtil
{
    /// <summary>Logger (Java <c>private static CLogger log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(WrapperUtil));

    /// <summary>
    /// Export record based on entity and client (Java <c>exportRecord</c>).
    /// </summary>
    /// <param name="entity">Persistent entity to export.</param>
    /// <param name="client">Client.</param>
    /// <param name="replicationMode">Replication mode.</param>
    /// <param name="replicationType">Replication type.</param>
    /// <param name="replicationEvent">Replication event.</param>
    /// <param name="replicationStrategy">Replication strategy (its export processor is used).</param>
    /// <param name="exportFormat">Export format.</param>
    /// <returns>The document as a string.</returns>
    public static string ExportRecord(PO entity, MClient client, int? replicationMode, string? replicationType,
        int? replicationEvent, MReplicationStrategy replicationStrategy, MEXPFormat exportFormat)
    {
        try
        {
            //	Build Wrapper
            var wrapper = EntityWrapperFactory.Create()
                .WithClient(client)
                .WithExportFormat(exportFormat)
                .WithReplicationEvent(replicationEvent)
                .WithReplicationMode(replicationMode)
                .WithReplicationType(replicationType)
                .WithEntity(entity)
                .BuildWrapper();
            //
            var exportProcessor = new MEXPProcessor(entity.GetCtx(), replicationStrategy.EXP_Processor_ID,
                entity.Get_TrxName());
            Log.Fine("ExportProcessor = " + exportProcessor);
            var expProcessorType = new MEXPProcessorType(entity.GetCtx(), exportProcessor.EXP_Processor_Type_ID,
                entity.Get_TrxName());
            IExportProcessorDefinition processorInstance = expProcessorType.GetProcessorInstance();
            if (processorInstance is IExportProcessorAsWrapper exportProcessorInstance)
            {
                exportProcessorInstance.Process(entity.GetCtx(), exportProcessor, wrapper, entity.Get_TrxName());
            }

            //	Return document as String
            return wrapper.ToString();
        }
        catch (Exception e)
        {
            throw new AdempiereException(e.Message);
        }
    }

    /// <summary>
    /// Import based on wrapper (Java <c>importWrapper</c>).
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="wrapper">The entity wrapper to import.</param>
    /// <param name="trxName">Transaction.</param>
    public static void ImportWrapper(IDictionary<string, object?> context, EntityWrapper? wrapper, string? trxName)
    {
        try
        {
            //	Validate Wrapper
            if (wrapper is null)
            {
                throw new AdempiereException("@Wrapper@ @NotFound@");
            }

            wrapper.SetContext(context);
            wrapper.SetTransactionName(trxName);
            //	Validate version
            if (global::Compiere.Util.Util.IsEmpty(wrapper.GetExportFormatVersion()))
            {
                throw new AdempiereException("@EXP_Format_ID@ @Version@ @NotFound@");
            }

            //	Validate Export format
            if (global::Compiere.Util.Util.IsEmpty(wrapper.GetExportFormatUuid()) && global::Compiere.Util.Util.IsEmpty(wrapper.GetExportFormatValue()))
            {
                throw new AdempiereException("@EXP_Format_ID@ (@UUID@ / @Value@) @NotFound@");
            }

            //
            if (global::Compiere.Util.Util.IsEmpty(wrapper.GetClientUuid()) && global::Compiere.Util.Util.IsEmpty(wrapper.GetClientValue()))
            {
                throw new AdempiereException("@AD_Client_ID@ (@UUID@ / @Value@) @NotFound@");
            }

            MClient? client;
            if (!global::Compiere.Util.Util.IsEmpty(wrapper.GetClientUuid()))
            {
                client = new Query(context, I_AD_Client.Table_Name, I_AD_Client.COLUMNNAME_UUID + " = ?", trxName)
                    .SetParameters(wrapper.GetClientUuid())
                    .First<MClient>();
            }
            else
            {
                client = new Query(context, I_AD_Client.Table_Name, I_AD_Client.COLUMNNAME_Value + " = ?", trxName)
                    .SetParameters(wrapper.GetClientValue())
                    .First<MClient>();
            }

            if (client is null)
            {
                throw new AdempiereException("@AD_Client_ID@ (@UUID@ / @Value@) @NotFound@");
            }

            //
            Log.Info("EXP_Format_Value = " + wrapper.GetExportFormatValue());
            MEXPFormat? exportFormat;
            //	Get Export format
            if (!global::Compiere.Util.Util.IsEmpty(wrapper.GetExportFormatUuid()))
            {
                exportFormat = MEXPFormat.GetFormatByUuid(context, wrapper.GetExportFormatUuid(), trxName);
            }
            else
            {
                exportFormat = MEXPFormat.GetFormatByValueAD_Client_IDAndVersion(context,
                    wrapper.GetExportFormatValue(), client.AD_Client_ID, wrapper.GetExportFormatVersion(), trxName);
            }

            //	Default
            if (exportFormat is null || exportFormat.EXP_Format_ID == 0)
            {
                // Fall back to SYSTEM Client.
                // Try to search Export format defined for SYSTEM Client!!!
                var systemClient = MClient.Get(context, 0);
                if (systemClient is null)
                {
                    throw new AdempiereException("@XMLClientNotFound@");
                }

                Log.Info("SYSTEM Client = " + systemClient.ToString());
                exportFormat = MEXPFormat.GetFormatByValueAD_Client_IDAndVersion(context,
                    wrapper.GetExportFormatValue(), systemClient.AD_Client_ID, wrapper.GetExportFormatVersion(),
                    trxName);
            }

            //	No default
            if (exportFormat is null || exportFormat.EXP_Format_ID == 0)
            {
                throw new AdempiereException("@EXPFormatNotFound@");
            }

            Log.Info("exportFormat = " + exportFormat.ToString());
            //	TODO: Import it
            EntityWrapperFactory.Create()
                .WithClient(client)
                .WithExportFormat(exportFormat)
                .WithWrapper(wrapper)
                .BuildEntity()
                .SaveEntity();
        }
        catch (Exception e)
        {
            throw new AdempiereException(e.Message);
        }
    }
}
