namespace Compiere.Process;

/// <summary>
/// Validate Support.
/// Port of <c>org.compiere.process.SystemValidate</c> (46 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java process does nothing but return <c>"@OK@"</c>; both overrides are empty/constant. <c>prepare()</c> is an
/// empty override in Java as well, so it is kept (the base declares it abstract) with no body.
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// <item>The commented-out <c>import org.compiere.util.*;</c> in Java is not needed: the class references no helper.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only <c>prepare()</c> and <c>doIt()</c>).</para>
/// </remarks>
public class SystemValidate : SvrProcess
{
    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
    } //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Always <c>"@OK@"</c>.</returns>
    protected override string? DoIt()
    {
        return "@OK@";
    } //	doIt
} //	SystemValidate
