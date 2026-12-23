using Adempiere.Core.Domains.Models;
using Adempiere.Process;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Process.Rpl.Exp;

/// <summary>
/// Generated process (Test Replication Strategy): exports every record of the strategy's replication tables and
/// documents that changed within the requested date range.
/// Port of <c>org.spin.process.rpl.exp.TestReplicationStrategy</c> (101 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b>: the Java stream pipelines become <c>foreach</c> loops;
/// <c>AtomicInteger</c> → <see cref="int"/> counter; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>Env.getAD_Role_ID(getCtx())</c> → <see cref="Env.GetAD_Role_ID(IDictionary{string,object?})"/>;
/// <c>log.severe(getLocalizedMessage())</c> → <see cref="CLogger.Severe(string)"/> with
/// <see cref="Exception.Message"/>.</para>
/// <para><b>Documented substitution</b>: the ported
/// <c>MReplicationStrategy.GetReplicationTables()/GetReplicationDocuments()</c> return the generated
/// <c>X_AD_ReplicationTable</c>/<c>X_AD_ReplicationDocument</c> rows, while
/// <c>ExportHelper.ExportRecord</c> takes the model types. The rows are therefore re-loaded as
/// <see cref="MReplicationTable"/>/<see cref="MReplicationDocument"/> by id before exporting — the same records Java
/// passes (Java's accessors already return the model types).</para>
/// </remarks>
public class TestReplicationStrategy : TestReplicationStrategyAbstract
{
    /// <summary>Logger (Java inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(TestReplicationStrategy));

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var replicationStrategy = new MReplicationStrategy(GetCtx(), GetReplicationStrategyId(), Get_TrxName());
        //	Validate role access
        if (!replicationStrategy.ValidateRole(Env.GetAD_Role_ID(GetCtx())))
        {
            throw new Adempiere.Exceptions.AdempiereException(
                "@AD_ReplicationStrategy_ID@ @AD_ReplicationRoleAccess_ID@ @Notfound@");
        }

        var orgAccess = new System.Text.StringBuilder();
        foreach (var organizationAccess in replicationStrategy.GetOrgAccess())
        {
            if (orgAccess.Length > 0)
            {
                orgAccess.Append(", ");
            }

            //	Add to criteria
            orgAccess.Append(organizationAccess.GetAD_Org_ID());
        }

        //
        if (orgAccess.Length == 0)
        {
            throw new Adempiere.Exceptions.AdempiereException(
                "@AD_ReplicationStrategy_ID@ @AD_ReplicationOrgAccess_ID@ @IsMandatory@");
        }

        //	Get client
        var client = MClient.Get(GetCtx());
        var replicated = 0;
        var whereClause = "Updated >= ? AND Updated <= ? AND AD_Org_ID IN(" + orgAccess + ")";
        //	Test It
        foreach (var replicationTable in replicationStrategy.GetReplicationTables())
        {
            var table = MTable.Get(GetCtx(), replicationTable.AD_Table_ID)!;
            var entityIds = new Query(GetCtx(), table.GetTableName()!, whereClause, Get_TrxName())
                .SetParameters(GetUpdatedDate(), GetUpdatedDateTo())
                .SetClient_ID()
                .GetIDsAsList();
            foreach (var entityId in entityIds)
            {
                var replicationTableRow = new MReplicationTable(GetCtx(),
                    replicationTable.AD_ReplicationTable_ID, Get_TrxName());
                var exportHelper = new ExportHelper(client, replicationStrategy);
                try
                {
                    exportHelper.ExportRecord(table.GetPO(entityId, Get_TrxName())!, replicationTableRow,
                        ModelValidator.TYPE_AFTER_CHANGE);
                    replicated++;
                }
                catch (Exception exception)
                {
                    Log.Severe(exception.Message);
                }
            }
        }

        //	Documents
        foreach (var replicationDocument in replicationStrategy.GetReplicationDocuments())
        {
            var table = MTable.Get(GetCtx(), replicationDocument.AD_Table_ID)!;
            var entityIds = new Query(GetCtx(), table.GetTableName()!, whereClause, Get_TrxName())
                .SetParameters(GetUpdatedDate(), GetUpdatedDateTo())
                .SetClient_ID()
                .GetIDsAsList();
            foreach (var entityId in entityIds)
            {
                var replicationDocumentRow = new MReplicationDocument(GetCtx(),
                    replicationDocument.AD_ReplicationDocument_ID, Get_TrxName());
                var exportHelper = new ExportHelper(client, replicationStrategy);
                try
                {
                    exportHelper.ExportRecord(table.GetPO(entityId, Get_TrxName())!, replicationDocumentRow,
                        ModelValidator.TYPE_AFTER_CHANGE);
                    replicated++;
                }
                catch (Exception exception)
                {
                    Log.Severe(exception.Message);
                }
            }
        }

        return "@Exported@: " + replicated;
    }
}
