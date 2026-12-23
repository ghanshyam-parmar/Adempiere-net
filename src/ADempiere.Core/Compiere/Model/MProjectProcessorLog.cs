using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Model;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Project Processor Log.
/// Line-for-line port of <c>org.eevolution.model.MProjectProcessorLog</c> (104 Java lines); Java package
/// <c>org.eevolution.model</c> → C# namespace <see cref="Compiere.Model"/> (namespace directed by the batch
/// instructions; the parent <c>MProjectProcessor</c> is ported under <c>Adempiere.Eevolution.Model</c> and is referenced
/// through the <c>using</c> above — the namespace, not the Java package, decides the file's home at relocation).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c> (compile-isolated until integration); the lead
/// relocates it to its final model folder.</para>
/// <para><b>Base class and interface</b>: Java extends the generated <c>X_C_ProjectProcessorLog</c> and implements
/// <c>org.compiere.model.AdempiereProcessorLog</c>; the ported generated row <see cref="X_C_ProjectProcessorLog"/> is the
/// base and <see cref="Compiere.Util.AdempiereProcessorLog"/> is the interface, implemented explicitly with the six
/// one-line forwarders exactly as the sibling <c>MAcctProcessorLog</c> does (the generated <c>IsError</c> property is the
/// <c>"Y"</c>/<c>"N"</c> string, so <c>IsError()</c> is <c>IsError == "Y"</c> per the house Y/N rule). This is the model
/// whose absence left the documented gap in <c>MProjectProcessor</c>.</para>
/// <para><b>Ported members</b> (Java line ranges): the standard constructor (40-42), the load constructor (44-46), the
/// parent constructor (48-60), <c>getQueued</c> (62-82) and <c>getChange</c> (83-103).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/> (<c>list.toArray(...)</c> →
/// <see cref="List{T}.CopyTo(T[])"/>); <c>Query</c> fluent calls keep their Java names in PascalCase
/// (<see cref="Query.SetParameters(object?[])"/>, <see cref="Query.List{T}"/>); <c>serialVersionUID</c> is omitted (no
/// Java serialization).</para>
/// <para><b>Column-type substitution</b>: the generated <c>C_ProjectProcessor_ID</c> is getter-only, while Java's
/// generated <c>setC_ProjectProcessor_ID(int)</c> exists; the port uses
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> with the parent's id (the same helper <c>MBPBankAccount</c> uses
/// for a getter-only parent id), so no column is invented. <c>setSummary(...)</c> maps to the settable
/// <see cref="X_C_ProjectProcessorLog.Summary"/> property.</para>
/// <para><b>Omitted Java members</b>: only <c>serialVersionUID</c>; no member is dropped. The Java local
/// <c>retValue</c> arrays are kept.</para>
/// </remarks>
public class MProjectProcessorLog : X_C_ProjectProcessorLog, AdempiereProcessorLog
{
    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectProcessorLog_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectProcessorLog(IDictionary<string, object?> ctx, int C_ProjectProcessorLog_ID, string? trxName)
        : base(ctx, C_ProjectProcessorLog_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectProcessorLog(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">parent.</param>
    /// <param name="summary">summary.</param>
    /// <param name="trxName">transaction name.</param>
    public MProjectProcessorLog(MProjectProcessor parent, string? summary, string? trxName)
        : this(parent.GetCtx(), 0, trxName)
    {
        SetClientOrg(parent);
        Set_ValueOfColumn(COLUMNNAME_C_ProjectProcessor_ID, parent.C_ProjectProcessor_ID); //	setC_ProjectProcessor_ID (getter-only in the generated base)
        Summary = summary;
    }

    /// <summary>Get Queued (Java <c>getQueued</c>, FR [ 2202 ]).</summary>
    /// <param name="whereClause">where clause.</param>
    /// <returns>array of queued rows.</returns>
    public MProjectProcessorQueued[] GetQueued(string? whereClause)
    {
        if (whereClause is not null
            && !whereClause.Equals(""))
            whereClause += " AND ";
        else
            whereClause = "";

        whereClause += "C_ProjectProcessorLog_ID = ? ";
        var queued = new Query(GetCtx(), MProjectProcessorQueued.Table_Name, whereClause, Get_TrxName())
            .SetParameters(C_ProjectProcessorLog_ID)
            .List<MProjectProcessorQueued>();
        var retValue = new MProjectProcessorQueued[queued.Count];
        queued.CopyTo(retValue);
        return retValue;
    }

    /// <summary>Get Changes (Java <c>getChange</c>, FR [ 2202 ]).</summary>
    /// <param name="whereClause">where clause.</param>
    /// <returns>array of change rows.</returns>
    public MProjectProcessorChange[] GetChange(string? whereClause)
    {
        if (whereClause is not null
            && !whereClause.Equals(""))
            whereClause += " AND ";
        else
            whereClause = "";

        whereClause += "C_ProjectProcessorLog_ID = ? ";
        var changes = new Query(GetCtx(), MProjectProcessorChange.Table_Name, whereClause, Get_TrxName())
            .SetParameters(C_ProjectProcessorLog_ID)
            .List<MProjectProcessorChange>();
        var retValue = new MProjectProcessorChange[changes.Count];
        changes.CopyTo(retValue);
        return retValue;
    }

    DateTime? AdempiereProcessorLog.GetCreated() => Created;

    string? AdempiereProcessorLog.GetSummary() => Summary;

    string? AdempiereProcessorLog.GetDescription() => Description;

    bool AdempiereProcessorLog.IsError() => IsError == "Y";

    string? AdempiereProcessorLog.GetReference() => Reference;

    string? AdempiereProcessorLog.GetTextMsg() => TextMsg;
}
