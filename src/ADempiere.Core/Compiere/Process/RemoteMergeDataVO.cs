using System.Data;

namespace Compiere.Process;

/// <summary>
/// Merge New Data To/From Remote.
/// Port of <c>org.compiere.process.RemoteMergeDataVO</c> (55 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Line-for-line port of the transfer object: the same public fields in the same order (<c>Test</c>, <c>TableName</c>,
/// <c>Sql</c>, <c>KeyColumns</c>, <c>CentralData</c>) and the same <c>toString()</c>, including the Java class's
/// original <c>"RemoteNewDataVO[...]"</c> label (kept verbatim, as the sibling <c>ReplicationLocal</c> port does).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item>Java's boxed <c>Boolean Test = Boolean.FALSE</c> becomes <see cref="bool"/> (<see langword="false"/> is the
/// default and the initializer is therefore redundant); <c>String</c> stays a nullable <see cref="string"/>;
/// <c>String[]</c> becomes <see cref="string"/>[].</item>
/// <item><c>javax.sql.RowSet</c> is not ported: the cached, scrollable row set becomes a <see cref="DataTable"/>
/// snapshot, the same substitution the ported <c>Compiere.Process.ReplicationLocal</c> uses for the
/// <c>getRowSet</c>/<c>CentralData</c> payload.</item>
/// <item><c>implements Serializable</c> and <c>serialVersionUID</c> have no C# counterpart here; the payload is handed to
/// <see cref="ProcessInfo.SetSerializableObject(object?)"/>, which takes <see cref="object"/>. No
/// <c>[Serializable]</c> attribute is added because the port has no binary-serialization path (the sibling
/// <c>ReplicationLocal</c> nested transfer objects carry none either).</item>
/// <item>Java's commented-out <c>// + "," + Sql</c> fragment in <c>toString()</c> is not reproduced (it is not code).</item>
/// </list>
/// <para>Omitted Java members: none (the commented-out <c>Sql</c> fragment is not a member).</para>
/// </remarks>
public class RemoteMergeDataVO
{
    /// <summary>Test flag.</summary>
    public bool Test;

    /// <summary>Table name.</summary>
    public string? TableName;

    /// <summary>SQL.</summary>
    public string? Sql;

    /// <summary>Key columns.</summary>
    public string[]? KeyColumns;

    /// <summary>Central data.</summary>
    public DataTable? CentralData;

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
        => "RemoteNewDataVO[test=" + Test
                                 + "-" + TableName
                                 + "]";
}
