namespace Compiere.Util;

/// <summary>
/// An e-mail address with an optional personal name.
/// Substitute for <c>javax.mail.internet.InternetAddress</c> (JavaMail), which .NET does not provide with the same
/// lenient parsing: <see cref="System.Net.Mail.MailAddress"/> throws on formats Java accepts and cannot represent an
/// unchecked address, so the port keeps Java's parse rules here.
/// </summary>
public class EMailAddress
{
    /// <summary>The plain address.</summary>
    public string Address { get; }

    /// <summary>The personal (display) name, if any.</summary>
    public string? Personal { get; }

    /// <summary>Creates an address, parsing "<c>Personal &lt;addr&gt;</c>" when present.</summary>
    /// <param name="address">The address text.</param>
    /// <exception cref="ArgumentException">When the text is empty or (strict) not a plausible address.</exception>
    public EMailAddress(string? address)
        : this(address, true)
    {
    }

    /// <summary>Creates an address, optionally validating it like Java's <c>new InternetAddress(value, strict)</c>.</summary>
    public EMailAddress(string? address, bool strict)
    {
        if (string.IsNullOrEmpty(address))
        {
            if (strict)
            {
                throw new ArgumentException("Address is null or empty", nameof(address));
            }

            Address = address ?? "";
            return;
        }

        var text = address.Trim();
        var personal = (string?)null;

        // Java parses "Personal <addr>" (personal may be quoted).
        var open = text.LastIndexOf('<');
        var close = text.LastIndexOf('>');
        if (open >= 0 && close > open)
        {
            personal = text[..open].Trim().Trim('"');
            text = text[(open + 1)..close].Trim();
        }

        if (strict)
        {
            // Java's strict parser requires exactly one '@' and no spaces.
            var at = text.IndexOf('@');
            if (at <= 0 || at != text.LastIndexOf('@') || text.Contains(' '))
            {
                throw new ArgumentException("Invalid e-mail address: " + address, nameof(address));
            }
        }

        Address = text;
        Personal = string.IsNullOrEmpty(personal) ? null : personal;
    }

    /// <summary>The textual form (<c>Personal &lt;addr&gt;</c> or the plain address).</summary>
    public override string ToString()
        => Personal is null ? Address : Personal + " <" + Address + ">";

    /// <summary>Creates a <see cref="System.Net.Mail.MailAddress"/> for sending.</summary>
    public System.Net.Mail.MailAddress ToMailAddress()
        => Personal is null
            ? new System.Net.Mail.MailAddress(Address)
            : new System.Net.Mail.MailAddress(Address, Personal);
}
