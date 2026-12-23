using Adempiere.Util;

namespace Adempiere.Ad.Services;

/// <summary>
/// Contract of the Developer Mode business logic: creates the <c>AD_Message</c>/<c>AD_Element</c> rows a developer
/// references from user mode.
/// Line-for-line port of <c>org.adempiere.ad.services.IDeveloperModeBL</c> (66 Java lines); Java package
/// <c>org.adempiere.ad.services</c> → C# namespace <see cref="Adempiere.Ad.Services"/>.
/// </summary>
/// <remarks>
/// <para><b>Rebase note - can <c>Adempiere.Ad.Services.Impl.DeveloperModeBL</c> implement this interface as written?
/// Not yet, without one edit.</b> The class exposes <c>IsEnabled()</c>, <c>IsJailedSysContext(...)</c> and
/// <c>CreateMessageOrElement(...)</c> with compatible signatures (its nullable <c>ctx</c> parameter is an allowed
/// widening of this interface's non-null parameter), and it already implements <see cref="ISingletonService"/>, which
/// this interface extends. The mismatch is the callback type: the class declares its own nested delegate
/// <c>DeveloperModeBL.ContextRunnable</c>, while this interface declares <see cref="ContextRunnable"/> below. Delegates
/// are nominal in C#, so <c>ExecuteAsSystem(DeveloperModeBL.ContextRunnable)</c> does not implement
/// <c>ExecuteAsSystem(IDeveloperModeBL.ContextRunnable)</c> even though both delegate signatures are identical. The
/// required edit is to drop the class's nested delegate and bind <c>ContextRunnable</c> to this interface's (e.g.
/// <c>using ContextRunnable = IDeveloperModeBL.ContextRunnable;</c>, keeping the lambda call sites unchanged), after
/// which the class declaration becomes <c>: IDeveloperModeBL</c> with no other change (its
/// <c>ContextRunnable</c> parameter and lambda body stay valid).</para>
/// <para><b>Documented substitutions</b>: the Java nested SAM <c>interface ContextRunnable { void run(Properties
/// sysCtx); }</c> → the nested <see cref="ContextRunnable"/> delegate (same single-method contract, and the C#
/// construct that a lambda or method group binds to - the shape the existing implementation already uses);
/// <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</para>
/// </remarks>
public interface IDeveloperModeBL : ISingletonService
{
    /// <summary>
    /// Execute a block in SysAdm context (Java nested <c>ContextRunnable</c>).
    /// </summary>
    /// <param name="sysCtx">The jailed system context.</param>
    delegate void ContextRunnable(IDictionary<string, object?> sysCtx);

    /// <summary>
    /// Returns whether developer mode is enabled.
    /// </summary>
    /// <returns><see langword="true"/> if developer mode is enabled.</returns>
    bool IsEnabled();

    /// <summary>
    /// Returns whether the given context is just a jailed sysadm context used to generate system entries from user mode.
    /// </summary>
    /// <param name="ctx">The context to test.</param>
    /// <returns><see langword="true"/> when the system-context marker is set.</returns>
    bool IsJailedSysContext(IDictionary<string, object?> ctx);

    /// <summary>
    /// Execute the <paramref name="runnable"/> in a SysAdm context (Java <c>executeAsSystem</c>).
    /// </summary>
    /// <param name="runnable">The block to execute.</param>
    void ExecuteAsSystem(ContextRunnable runnable);

    /// <summary>
    /// Create AD_Message or AD_Element (Java <c>createMessageOrElement</c>).
    /// </summary>
    /// <param name="adLanguage">The language the translation is checked in.</param>
    /// <param name="text">The message value / column name.</param>
    /// <param name="checkMessage">Try creating a message (if valid).</param>
    /// <param name="checkElement">Try creating an element (if valid).</param>
    /// <returns><see langword="true"/> if created or updated.</returns>
    bool CreateMessageOrElement(string? adLanguage, string? text, bool checkMessage, bool checkElement);
}
