using System.Media;

namespace Compiere.Swing;

/// <summary>
/// Base class of a pluggable look-and-feel. Port of <c>javax.swing.LookAndFeel</c>.
/// </summary>
/// <remarks>
/// <para>Java's class installs a set of <c>ComponentUI</c> delegates that paint every Swing component. WinForms controls
/// paint themselves, so the port keeps the <b>data</b> half of a look-and-feel — its name, description and
/// <see cref="GetDefaults"/> table — and drops the delegate plumbing, which has no counterpart. That is the same
/// substitution the client already uses for <c>CompiereTheme</c> (a theme is the colour/font source, not a painter).</para>
/// <para><c>provideErrorFeedback</c> in Java flashes the window or rings the visual bell; the port rings
/// <see cref="SystemSounds.Beep"/>, the closest desktop-independent equivalent.</para>
/// </remarks>
public abstract class LookAndFeel
{
    /// <summary>The look-and-feel name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public virtual string GetName() => GetType().Name;

    /// <summary>The look-and-feel id (Java <c>getID</c>).</summary>
    /// <returns>the id.</returns>
    public virtual string GetId() => GetName();

    /// <summary>The look-and-feel description (Java <c>getDescription</c>).</summary>
    /// <returns>the description.</returns>
    public virtual string GetDescription() => string.Empty;

    /// <summary>
    /// The UI-property table of this look-and-feel (Java <c>getDefaults</c>). Java build the table here (and calls
    /// <c>initClassDefaults</c>/<c>initComponentDefaults</c>); the port returns the same table so colour/font lookups
    /// work.
    /// </summary>
    /// <returns>the table.</returns>
    public virtual UIDefaults GetDefaults() => new();

    /// <summary>Whether the platform supports this look-and-feel (Java <c>isSupportedLookAndFeel</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    public virtual bool IsSupportedLookAndFeel() => true;

    /// <summary>Whether this look-and-feel is natively supported (Java <c>isNativeLookAndFeel</c>).</summary>
    /// <returns><see langword="false"/>; the controls are WinForms, not a native Swing L&amp;F.</returns>
    public virtual bool IsNativeLookAndFeel() => false;

    /// <summary>
    /// Error feedback (Java <c>provideErrorFeedback</c>): Java flashes the component's window; the port rings the system
    /// beep.
    /// </summary>
    /// <param name="component">the component the error occurred in, or <see langword="null"/>.</param>
    public virtual void ProvideErrorFeedback(Control? component)
    {
        _ = component;
        SystemSounds.Beep.Play();
    }
}
