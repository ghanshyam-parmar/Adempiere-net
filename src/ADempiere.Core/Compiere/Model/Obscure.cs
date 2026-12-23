using System.Globalization;
using System.Text;

namespace Compiere.Model;

/// <summary>
/// Obscure Strings (e.g. Credit Card Numbers). Obscure Type defined in AD_Field.
/// Line-for-line port of <c>org.compiere.model.Obscure</c> (202 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Compiere.Model</c> files of the same batch; the namespace (not the folder) follows the Java
/// package.</para>
/// <para><b>Ported members</b> (Java line ranges): the two static <c>obscure</c> factories (35-53), the three
/// constructors (59-82), the four <c>OBSCURETYPE_*</c> reference-list constants (85-91), the three fields (94-98),
/// <c>setType</c>/<c>getType</c> (104-122), <c>getClearValue</c>/<c>setClearValue</c> (128-141),
/// <c>getObscuredValue(String)</c>/<c>getObscuredValue()</c> (148-189).</para>
/// <para><b>Renamed members (C# restrictions — the two deviations from the Java names)</b>:</para>
/// <list type="bullet">
/// <item>The static factories <c>obscure(String)</c>/<c>obscure(String, String)</c> cannot keep their Java name: C#
/// forbids a member with the same name as its enclosing type (CS0542), so they are exposed as
/// <see cref="ObscureValue(string?)"/>/<see cref="ObscureValue(string?,string?)"/>.</item>
/// <item><c>getType()</c>/<c>setType(String)</c> are exposed as <see cref="GetObscureType"/>/
/// <see cref="SetObscureType"/>: a method named <c>GetType</c> would hide <see cref="object.GetType"/> (CS0108) and
/// break reflection/type checks on every instance. The pair is renamed symmetrically; the validation of
/// <see cref="SetObscureType"/> is the Java validation, including the exception text.</item>
/// </list>
/// <para><b>Java → C# substitutions</b> (house rules): <c>String.charAt(i)</c> → the string indexer; <c>Character</c>
/// <c>.isDigit</c> → <see cref="char.IsDigit(char)"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>Integer.parseInt(String)</c> → <see cref="int.Parse(string, IFormatProvider)"/> with
/// <see cref="CultureInfo.InvariantCulture"/>; <c>IllegalArgumentException</c> → <see cref="ArgumentException"/> (the
/// port's house rule for Java's unchecked argument exception); <c>String.length()</c> → <see cref="string.Length"/>;
/// Java's null/empty checks on strings → <see cref="string.IsNullOrEmpty(string?)"/>. The Java fields are declared
/// nullable because <c>setType(null)</c> is accepted by the Java code (and later fails on <c>charAt(0)</c>, which is the
/// same <see cref="NullReferenceException"/> point as the Java <c>NullPointerException</c>).</para>
/// <para><b>Omitted Java member</b>: <c>public static void main(String[] args)</c> is a test harness that only prints
/// the obscured value of a sample string; a class library has no entry point for it (the same rule the ported
/// <c>ProcessBuilder</c> documents).</para>
/// <para><b>Rebase note</b>: the compiled <c>MPayment</c> carries a private static <c>Obscure(String)</c> that reproduces
/// the default "obscure digits but last 4" behaviour and documents this class as missing; it can now delegate to
/// <see cref="ObscureValue(string?)"/>. <c>GridField.GetObscureType()</c> only carries the type code and needs no
/// change.</para>
/// </remarks>
public class Obscure
{
    /// <summary>Obscure Digits but last 4 = 904 (default).</summary>
    public const string OBSCURETYPE_ObscureDigitsButLast4 = "904";

    /// <summary>Obscure Digits but first/last 4 = 944.</summary>
    public const string OBSCURETYPE_ObscureDigitsButFirstLast4 = "944";

    /// <summary>Obscure AlphaNumeric but first/last 4 = A44.</summary>
    public const string OBSCURETYPE_ObscureAlphaNumericButFirstLast4 = "A44";

    /// <summary>Obscure AlphaNumeric but last 4 = A04.</summary>
    public const string OBSCURETYPE_ObscureAlphaNumericButLast4 = "A04";

    /// <summary>Obscure Type (Java <c>private String m_type = OBSCURETYPE_ObscureDigitsButLast4</c>).</summary>
    private string? m_type = OBSCURETYPE_ObscureDigitsButLast4;

    /// <summary>Clear Value.</summary>
    private string? m_clearValue;

    /// <summary>Obscured Value.</summary>
    private string? m_obscuredValue;

    /// <summary>Obscure clear value; obscure digits but the last 4 (Java <c>obscure(String)</c>).</summary>
    /// <param name="clearValue">clear value.</param>
    /// <returns>obscured value or <c>"-"</c>.</returns>
    public static string? ObscureValue(string? clearValue)
    {
        if (string.IsNullOrEmpty(clearValue))
        {
            return "-";
        }

        var ob = new Obscure(clearValue);
        return ob.GetObscuredValue();
    } //	obscure

    /// <summary>Obscure clear value (Java <c>obscure(String, String)</c>).</summary>
    /// <param name="clearValue">clear value.</param>
    /// <param name="obscureType">Obscure Type.</param>
    /// <returns>obscured value.</returns>
    public static string? ObscureValue(string? clearValue, string? obscureType)
    {
        var ob = new Obscure(clearValue, obscureType);
        return ob.GetObscuredValue();
    } //	obscure

    /// <summary>Obscure (Java no-argument constructor).</summary>
    public Obscure()
    {
    } //	Obscure

    /// <summary>Obscure; obscure digits but the last 4 (Java <c>Obscure(String)</c>).</summary>
    /// <param name="clearValue">clear value.</param>
    public Obscure(string? clearValue)
    {
        SetClearValue(clearValue);
    } //	Obscure

    /// <summary>Obscure (Java <c>Obscure(String, String)</c>).</summary>
    /// <param name="clearValue">clear value.</param>
    /// <param name="obscureType">Obscure Type.</param>
    public Obscure(string? clearValue, string? obscureType)
    {
        SetClearValue(clearValue);
        SetObscureType(obscureType);
    } //	Obscure

    /// <summary>Set Type (Java <c>setType</c>).</summary>
    /// <param name="obscureType">Obscure Type.</param>
    /// <exception cref="ArgumentException">the type is not one of <c>904</c>, <c>944</c>, <c>A44</c>, <c>A04</c>.</exception>
    public void SetObscureType(string? obscureType)
    {
        if (obscureType is null || obscureType == "904" || obscureType == "944"
            || obscureType == "A44" || obscureType == "A04")
        {
            m_type = obscureType;
            m_obscuredValue = null;
            return;
        }

        throw new ArgumentException("ObscureType Invalid value - Reference_ID=291 - 904 - 944 - A44 - A04");
    } //	setType

    /// <summary>Get Obscure Type (Java <c>getType</c>).</summary>
    /// <returns>type.</returns>
    public string? GetObscureType()
    {
        return m_type;
    } //	getType

    /// <summary>Get Clear Value (Java <c>getClearValue</c>).</summary>
    /// <returns>the clear value.</returns>
    public string? GetClearValue()
    {
        return m_clearValue;
    } //	getClearValue

    /// <summary>Set Clear Value (Java <c>setClearValue</c>).</summary>
    /// <param name="clearValue">the clear value to set.</param>
    public void SetClearValue(string? clearValue)
    {
        m_clearValue = clearValue;
        m_obscuredValue = null;
    } //	setClearValue

    /// <summary>Get Obscured Value for a clear value (Java <c>getObscuredValue(String)</c>).</summary>
    /// <param name="clearValue">the clear value to set.</param>
    /// <returns>the obscured value.</returns>
    public string? GetObscuredValue(string? clearValue)
    {
        SetClearValue(clearValue);
        return GetObscuredValue();
    } //	getObscuredValue

    /// <summary>Get Obscured Value (Java <c>getObscuredValue()</c>).</summary>
    /// <returns>the obscured value.</returns>
    public string? GetObscuredValue()
    {
        if (m_obscuredValue is not null)
        {
            return m_obscuredValue;
        }

        if (string.IsNullOrEmpty(m_clearValue))
        {
            return m_clearValue;
        }

        //
        var type = m_type!;
        var alpha = type[0] == 'A';
        var clearStart = int.Parse(type.Substring(1, 1), CultureInfo.InvariantCulture);
        var clearEnd = int.Parse(type.Substring(2), CultureInfo.InvariantCulture);
        //
        var chars = m_clearValue.ToCharArray();
        var length = chars.Length;
        var sb = new StringBuilder(length);
        for (var i = 0; i < length; i++)
        {
            var c = chars[i];
            if (i < clearStart)
            {
                sb.Append(c);
            }
            else if (i >= length - clearEnd)
            {
                sb.Append(c);
            }
            else
            {
                if (!alpha && !char.IsDigit(c))
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append('*');
                }
            }
        }

        m_obscuredValue = sb.ToString();
        return m_obscuredValue;
    } //	getObscuredValue
} //	Obscrure
