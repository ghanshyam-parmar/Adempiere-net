namespace Compiere.Apps;

/// <summary>
/// Application keyboard focus manager: the process-wide holder of the <see cref="AFocusTraversalPolicy"/> that decides
/// which control receives the focus next. Port of <c>org.compiere.apps.AKeyboardFocusManager</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.DefaultKeyboardFocusManager</c> and its only behaviour is the constructor statement
/// <c>setDefaultFocusTraversalPolicy(AFocusTraversalPolicy.get())</c>: it installs the application's traversal policy as the
/// global focus policy of the JVM. WinForms has no keyboard-focus manager and no global focus-traversal policy — focus moves
/// through <see cref="Control.SelectNextControl"/> and each control's tab order — so the port keeps what the class actually
/// owns:</para>
/// <list type="bullet">
/// <item>The singleton (<see cref="Get"/>) and the eager initialisation Java performs on the static field.</item>
/// <item>The installed policy, exposed through <see cref="GetFocusTraversalPolicy"/>: this is the value Java pushed into the
/// global manager, and it is the object a caller must consult (or install on a container) to get the same traversal.</item>
/// <item>Thin helpers (<see cref="SelectNext"/>, <see cref="GetDefaultComponent"/>) that run the ported policy over a
/// container, which is the WinForms equivalent of leaving the policy installed on the global manager: in Java, Tab/navigation
/// came from the manager calling the policy; in WinForms the caller drives it with
/// <see cref="Control.SelectNextControl"/>, as documented in <see cref="AFocusTraversalPolicy"/>.</item>
/// </list>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>DefaultKeyboardFocusManager</c> → no base type: WinForms has no focus manager to derive from, so the port keeps
/// the state as a plain class.</item>
/// <item><c>setDefaultFocusTraversalPolicy</c> → assignment to the <c>m_focusTraversalPolicy</c> field (there is no global
/// manager to receive it).</item>
/// <item><c>KeyboardFocusManager</c>/<c>FocusTraversalPolicy</c> → no counterpart; traversal is
/// <see cref="AFocusTraversalPolicy"/> over <see cref="Control.SelectNextControl"/> (see <see cref="SelectNext"/>).</item>
/// <item>The class is not <c>final</c> in Java and is not sealed here, so the two <c>Get*</c> helpers stay overridable.</item>
/// </list>
/// </remarks>
public class AKeyboardFocusManager
{
    /// <summary>
    /// The singleton, created eagerly exactly like Java's <c>s_kfm</c> field initialiser (Java keeps both the eager field
    /// and the lazy null check in <see cref="Get"/>).
    /// </summary>
    private static AKeyboardFocusManager? s_kfm = new();

    /// <summary>The installed traversal policy (Java's global default focus traversal policy).</summary>
    private readonly AFocusTraversalPolicy m_focusTraversalPolicy;

    /// <summary>
    /// Constructor: takes the application traversal policy (Java <c>AKeyboardFocusManager()</c>, which called
    /// <c>setDefaultFocusTraversalPolicy(AFocusTraversalPolicy.get())</c>).
    /// </summary>
    public AKeyboardFocusManager()
    {
        m_focusTraversalPolicy = AFocusTraversalPolicy.Get();
    }

    /// <summary>Gets the default keyboard focus manager (Java <c>get</c>).</summary>
    /// <returns>the singleton.</returns>
    public static AKeyboardFocusManager Get()
    {
        s_kfm ??= new AKeyboardFocusManager();
        return s_kfm;
    }

    /// <summary>
    /// The traversal policy this manager installed (the port's stand-in for Java's global
    /// <c>getDefaultFocusTraversalPolicy</c>).
    /// </summary>
    /// <returns>the policy.</returns>
    public AFocusTraversalPolicy GetFocusTraversalPolicy() => m_focusTraversalPolicy;

    /// <summary>
    /// Moves the focus to the next control the policy accepts (the WinForms use of the manager's installed policy: Java's
    /// manager did this while processing Tab, the port calls it through the policy).
    /// </summary>
    /// <param name="container">the container whose tab order is traversed.</param>
    /// <param name="current">the current control, or <see langword="null"/> to start at the beginning.</param>
    /// <returns><see langword="true"/> when a control was selected.</returns>
    public bool SelectNext(Control container, Control? current = null)
        => m_focusTraversalPolicy.SelectNext(container, current);

    /// <summary>
    /// The control that should receive the default focus (Java's manager delegated this to the installed policy).
    /// </summary>
    /// <param name="container">the container to search.</param>
    /// <returns>the first acceptable control in tab order, or <see langword="null"/>.</returns>
    public Control? GetDefaultComponent(Control container) => m_focusTraversalPolicy.GetDefaultComponent(container);
}
