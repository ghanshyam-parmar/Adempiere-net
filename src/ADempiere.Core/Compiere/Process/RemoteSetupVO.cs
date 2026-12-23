using System.Data;

namespace Compiere.Process;

/// <summary>
/// Remote Setup VO.
/// Port of <c>org.compiere.process.RemoteSetupVO</c> (59 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Line-for-line port of the transfer object: the same public fields in the same order and the same <c>toString()</c>.
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>javax.sql.RowSet</c> is not ported: the cached, scrollable row set becomes a <see cref="DataTable"/>
/// snapshot, the same substitution the ported <c>Compiere.Process.ReplicationLocal</c>/<c>ReplicationRemote</c> and
/// <see cref="RemoteMergeDataVO"/> use.</item>
/// <item>Java's boxed <c>Boolean Test = Boolean.FALSE</c> becomes <see cref="bool"/> (<see langword="false"/> is the
/// default, so the initializer is redundant); <c>BigDecimal</c> → <see cref="decimal"/>?; <c>String</c> stays a
/// nullable <see cref="string"/>.</item>
/// <item><c>implements Serializable</c> and <c>serialVersionUID</c> have no C# counterpart here; the payload is handed
/// to <see cref="ProcessInfo.SetSerializableObject(object?)"/>, which takes <see cref="object"/>. No
/// <c>[Serializable]</c> attribute is added because the port has no binary-serialization path.</item>
/// </list>
/// <para>
/// Note on type identity: <c>ReplicationLocal</c> and <c>ReplicationRemote</c> predate this port and each carries its
/// own nested <c>RemoteSetupVO</c> copy (they are distinct types, not this top-level one); the same duplication exists
/// for the already-ported <see cref="RemoteMergeDataVO"/>. Callers that need the package-level VO use this class.
/// </para>
/// <para>Omitted Java members: none (the class has no others).</para>
/// </remarks>
public class RemoteSetupVO
{
    /// <summary>Test flag.</summary>
    public bool Test;

    /// <summary>Replication table rows (Java <c>RowSet ReplicationTable</c> → snapshot).</summary>
    public DataTable? ReplicationTable;

    /// <summary>ID range start.</summary>
    public decimal? IDRangeStart;

    /// <summary>ID range end.</summary>
    public decimal? IDRangeEnd;

    /// <summary>Remote client (Java default <c>-1</c>).</summary>
    public int AD_Client_ID = -1;

    /// <summary>Remote organization (Java default <c>-1</c>).</summary>
    public int AD_Org_ID = -1;

    /// <summary>Prefix.</summary>
    public string? Prefix;

    /// <summary>Suffix.</summary>
    public string? Suffix;

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
        => "RemoteSetupVO[test=" + (Test ? "true" : "false")
                                  + ",IDRange=" + IDRangeStart + "-" + IDRangeEnd
                                  + ",AD_Client_ID=" + AD_Client_ID + ",AD_Org_ID=" + AD_Org_ID
                                  + ",Prefix=" + Prefix + ",Suffix=" + Suffix
                                  + "]";
} //	RemoteSetupVO
