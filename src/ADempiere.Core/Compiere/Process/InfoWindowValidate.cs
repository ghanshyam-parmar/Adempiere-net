namespace Compiere.Process;

/// <summary>
/// Validate Info Window SQL.
/// Port of <c>org.compiere.process.InfoWindowValidate</c> (49 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>getRecord_ID()</c> → <see cref="SvrProcess.GetRecord_ID"/>. The Java field
/// <c>p_AD_InfoWindow_ID</c> is assigned in <c>prepare()</c> and never read anywhere in the class; it is omitted
/// under the no-unused-members rule (CS0414 would be an error under <c>-warnaserror</c>) and the assignment is kept
/// as a discard so the call still happens exactly as in Java.</item>
/// <item>Java <c>doIt()</c> returns <c>null</c>; the port's <c>DoIt</c> returns <see langword="null"/>.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the <c>throws Exception</c>
/// declaration has no C# counterpart.</para>
/// </remarks>
public class InfoWindowValidate : SvrProcess
{
    /// <summary>
    /// Prepare.
    /// </summary>
    /// <remarks>Java: <c>p_AD_InfoWindow_ID = getRecord_ID();</c> — the field is write-only and omitted.</remarks>
    protected override void Prepare()
    {
        _ = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns><see langword="null"/>, as in Java.</returns>
    protected override string? DoIt() => null;   //	doIt
}   //	InfoWindowValidate
