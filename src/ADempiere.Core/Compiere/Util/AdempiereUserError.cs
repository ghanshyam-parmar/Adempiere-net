using System.Text;
using Adempiere.Exceptions;

namespace Compiere.Util;

/// <summary>
/// Adempiere User Error. Caused by (lack of) user input/selection. (No program error.)
/// Port of <c>org.compiere.util.AdempiereUserError</c> (100 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java extends <c>java.lang.Exception</c>. The port's exception hierarchy is rooted at
/// <see cref="AdempiereException"/>, and the port convention throws <see cref="AdempiereException"/> for both user and
/// system errors, so this type extends <see cref="AdempiereException"/>: existing <c>catch (AdempiereException)</c> sites
/// keep handling it, and no existing throw is changed (nothing references these two Java exception types yet).
/// </para>
/// <list type="bullet">
/// <item><c>AdempiereUserError(String, String)</c> → <see cref="AdempiereUserError(string, string?)"/>: the fix hint.
/// <c>getFixHint()</c>/<c>setFixHint(String)</c> → <see cref="GetFixHint"/>/<see cref="SetFixHint(string?)"/>.</item>
/// <item><c>AdempiereUserError(String, Throwable)</c> → <see cref="AdempiereUserError(string, Exception?)"/>, which maps
/// onto the ported base's message+cause constructor.</item>
/// <item><c>toString()</c> → <see cref="ToString"/>: Java's ignored <c>super.toString()</c> call is dropped; the text is
/// <c>UserError: &lt;message&gt; (&lt;fix hint&gt;)</c> when the hint is not empty. Java calls
/// <c>getLocalizedMessage()</c>, which for its plain <c>Exception</c> base is just <c>getMessage()</c> (these two
/// classes do not run messages through the <c>AdempiereException</c> translation), so the port uses
/// <see cref="Exception.Message"/>; the port's <c>Util.IsEmpty</c> replaces Java's
/// <c>fixHint != null &amp;&amp; fixHint.length() &gt; 0</c>.</item>
/// <item><c>serialVersionUID</c> dropped (no binary serialization in this port).</item>
/// </list>
/// </remarks>
public class AdempiereUserError : AdempiereException
{
    /// <summary>
    /// Adempiere User Error.
    /// </summary>
    /// <param name="message">message.</param>
    public AdempiereUserError(string message)
        : base(message)
    {
    }	//	AdempiereUserError

    /// <summary>
    /// Adempiere User Error.
    /// </summary>
    /// <param name="message">message.</param>
    /// <param name="fixHint">fix hint.</param>
    public AdempiereUserError(string message, string? fixHint)
        : base(message)
    {
        SetFixHint(fixHint);
    }	//	AdempiereUserError

    /// <summary>
    /// AdempiereUserError.
    /// </summary>
    /// <param name="message">message.</param>
    /// <param name="cause">cause.</param>
    public AdempiereUserError(string message, Exception? cause)
        : base(message, cause)
    {
    }	//	AdempiereUserError

    /// <summary>Additional info how to fix.</summary>
    private string? m_fixHint = null;

    /// <summary>
    /// Gets the fix hint.
    /// </summary>
    /// <returns>The fix hint.</returns>
    public string? GetFixHint()
    {
        return m_fixHint;
    }	//	getFixHint

    /// <summary>
    /// Set Fix Hint.
    /// </summary>
    /// <param name="fixHint">fix hint.</param>
    public void SetFixHint(string? fixHint)
    {
        m_fixHint = fixHint;
    }	//	setFixHint

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("UserError: ");
        sb.Append(Message);
        if (!global::Compiere.Util.Util.IsEmpty(m_fixHint))
        {
            sb.Append(" (").Append(m_fixHint).Append(')');
        }

        return sb.ToString();
    }	//	toString
}	//	AdempiereUserError
