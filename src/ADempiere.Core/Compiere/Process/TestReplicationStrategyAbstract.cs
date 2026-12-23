namespace Compiere.Process;

/// <summary>
/// Generated Process for (Test Replication Strategy).
/// Port of <c>org.spin.process.rpl.exp.TestReplicationStrategyAbstract</c> (96 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para><b>Staged provenance</b>: the Java source lives in package <c>org.spin.process.rpl.exp</c>; this batch stages
/// every generated abstract class under <c>Compiere.Process</c> / <c>Compiere\Process\Staging</c> as instructed.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (the parameter
/// values are unset until <c>prepare()</c> reads them).</item>
/// <item><c>SvrProcess.getParameterAsInt/Timestamp(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> /
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/>; the "to" value
/// (<c>getParameterToAsTimestamp(UPDATEDDATE)</c>) → <see cref="SvrProcess.GetParameterToAsTimestamp(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> and the <c>import java.sql.Timestamp</c>/
/// <c>import org.compiere.process.SvrProcess</c> lines (no Java serialization; <see cref="SvrProcess"/> is in the same
/// namespace). None else in this class.</para>
/// </remarks>
public abstract class TestReplicationStrategyAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "AD_ReplicationStrategyTest";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Test Replication Strategy";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54421;

    /// <summary>Parameter Name for Replication Strategy.</summary>
    public const string AD_REPLICATIONSTRATEGY_ID = "AD_ReplicationStrategy_ID";

    /// <summary>Parameter Name for UpdatedDate.</summary>
    public const string UPDATEDDATE = "UpdatedDate";

    /// <summary>Parameter Value for Replication Strategy.</summary>
    private int replicationStrategyId;

    /// <summary>Parameter Value for UpdatedDate.</summary>
    private DateTime? updatedDate;

    /// <summary>Parameter Value for UpdatedDate(To).</summary>
    private DateTime? updatedDateTo;

    /// <inheritdoc />
    protected override void Prepare()
    {
        replicationStrategyId = GetParameterAsInt(AD_REPLICATIONSTRATEGY_ID);
        updatedDate = GetParameterAsTimestamp(UPDATEDDATE);
        updatedDateTo = GetParameterToAsTimestamp(UPDATEDDATE);
    }

    /// <summary>Getter Parameter Value for Replication Strategy.</summary>
    /// <returns>Replication strategy id.</returns>
    protected int GetReplicationStrategyId() => replicationStrategyId;

    /// <summary>Setter Parameter Value for Replication Strategy.</summary>
    /// <param name="replicationStrategyId">Replication strategy id.</param>
    protected void SetReplicationStrategyId(int replicationStrategyId)
        => this.replicationStrategyId = replicationStrategyId;

    /// <summary>Getter Parameter Value for UpdatedDate.</summary>
    /// <returns>Updated date.</returns>
    protected DateTime? GetUpdatedDate() => updatedDate;

    /// <summary>Setter Parameter Value for UpdatedDate.</summary>
    /// <param name="updatedDate">Updated date.</param>
    protected void SetUpdatedDate(DateTime? updatedDate) => this.updatedDate = updatedDate;

    /// <summary>Getter Parameter Value for UpdatedDate(To).</summary>
    /// <returns>Updated date (to).</returns>
    protected DateTime? GetUpdatedDateTo() => updatedDateTo;

    /// <summary>Setter Parameter Value for UpdatedDate(To).</summary>
    /// <param name="updatedDateTo">Updated date (to).</param>
    protected void SetUpdatedDateTo(DateTime? updatedDateTo) => this.updatedDateTo = updatedDateTo;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    /// <returns>Process id.</returns>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    /// <returns>Process value.</returns>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    /// <returns>Process name.</returns>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
