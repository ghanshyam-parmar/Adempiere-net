using System.Text;
using Adempiere.Exceptions;

namespace Compiere.Util;

/// <summary>
/// Adempiere System Error. Error caused by invalid configurations, etc. (No program error.)
/// Port of <c>org.compiere.util.AdempiereSystemError</c> (98 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java extends <c>java.lang.Exception</c>. The port's exception hierarchy is rooted at
/// <see cref="AdempiereException"/>, and the port convention throws <see cref="AdempiereException"/> for both user and
/// system errors, so this type extends <see cref="AdempiereException"/>: existing <c>catch (AdempiereException)</c> sites
/// keep handling it, and no existing throw is changed (nothing references these two Java exception types yet).
/// </para>
/// <list type="bullet">
/// <item><c>AdempiereSystemError(String, Object)</c> → <see cref="AdempiereSystemError(string, object?)"/>: the detail.
/// <c>getDetail()</c>/<c>setDetail(Object)</c> → <see cref="GetDetail"/>/<see cref="SetDetail(object?)"/>.</item>
/// <item><c>AdempiereSystemError(String, Throwable)</c> → <see cref="AdempiereSystemError(string, Exception?)"/>, which
/// maps onto the ported base's message+cause constructor.</item>
/// <item><c>toString()</c> → <see cref="ToString"/>: Java's ignored <c>super.toString()</c> call is dropped; the text is
/// <c>SystemError: &lt;message&gt; (&lt;detail&gt;)</c>. Java calls <c>getLocalizedMessage()</c>, which for its plain
/// <c>Exception</c> base is just <c>getMessage()</c> (these two classes do not run messages through the
/// <c>AdempiereException</c> translation), so the port uses <see cref="Exception.Message"/> rather than
/// <see cref="AdempiereException.GetLocalizedMessage"/>.</item>
/// <item><c>serialVersionUID</c> dropped (no binary serialization in this port).</item>
/// </list>
/// </remarks>
public class AdempiereSystemError : AdempiereException
{
    /// <summary>
    /// Adempiere System Error.
    /// </summary>
    /// <param name="message">message.</param>
    public AdempiereSystemError(string message)
        : base(message)
    {
    }	//	AdempiereSystemError

    /// <summary>
    /// Adempiere System Error.
    /// </summary>
    /// <param name="message">message.</param>
    /// <param name="detail">detail.</param>
    public AdempiereSystemError(string message, object? detail)
        : base(message)
    {
        SetDetail(detail);
    }	//	AdempiereSystemError

    /// <summary>
    /// Adempiere System Error.
    /// </summary>
    /// <param name="message">message.</param>
    /// <param name="cause">cause.</param>
    public AdempiereSystemError(string message, Exception? cause)
        : base(message, cause)
    {
    }	//	AdempiereSystemError

    /// <summary>Details.</summary>
    private object? m_detail = null;

    /// <summary>
    /// Gets the detail.
    /// </summary>
    /// <returns>The detail.</returns>
    public object? GetDetail()
    {
        return m_detail;
    }

    /// <summary>
    /// Sets the detail.
    /// </summary>
    /// <param name="detail">The detail to set.</param>
    public void SetDetail(object? detail)
    {
        m_detail = detail;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("SystemError: ");
        sb.Append(Message);
        if (m_detail is not null)
        {
            sb.Append(" (").Append(m_detail).Append(')');
        }

        return sb.ToString();
    }	//	toString
}	//	AdempiereSystemError
