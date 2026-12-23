using System.Globalization;
using System.Text.RegularExpressions;

namespace Compiere.Util;

/// <summary>
/// Language management: display name, Application Dictionary language, locale, date pattern and page size.
/// Port of <c>org.compiere.util.Language</c>.
/// </summary>
/// <remarks>
/// Java dependencies replaced by documented stand-ins:
/// <list type="bullet">
/// <item><c>java.util.Locale</c> → <see cref="CultureInfo"/>.</item>
/// <item><c>java.text.SimpleDateFormat</c> → <see cref="SimpleDateFormat"/>.</item>
/// <item><c>javax.print.attribute.standard.MediaSize</c> → <see cref="MediaSize"/>.</item>
/// <item><c>java.awt.ComponentOrientation</c> → <see cref="ComponentOrientation"/>.</item>
/// </list>
/// The language table, ordering and values mirror the Java source one-to-one. <c>equals</c>/<c>hashCode</c> key on
/// <c>AD_Language</c>, as in Java. Java reassigns its <c>languages</c> array when adding a language; the port keeps a
/// list instead, with identical observable behavior.
/// </remarks>
public class Language
{
    /// <summary>Base language (Java's <c>AD_Language_en_US</c>).</summary>
    public const string AD_Language_en_US = "en_US";

    private static readonly List<Language> Languages =
    [
        new("English", AD_Language_en_US, Culture("en", "US"), null, null, MediaSize.NA.LETTER), // Base language
        new("\uFE94\uFEF4\uFE91\uFEAE\uFECC\uFEDF\uFE8D (AR)", "ar_TN", Culture("ar", "TN"), true, "dd.MM.yyyy", MediaSize.ISO.A4),
        new("\u0411\u044A\u043B\u0433\u0430\u0440\u0441\u043A\u0438 (BG)", "bg_BG", Culture("bg", "BG"), false, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("Catal\u00e0", "ca_ES", Culture("ca", "ES"), null, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("Deutsch", "de_DE", Culture("de", "DE"), true, "dd.MM.yyyy", MediaSize.ISO.A4),
        new("Dansk", "da_DK", Culture("da", "DK"), false, "dd-MM-yyyy", MediaSize.ISO.A4),
        new("English (AU)", "en_AU", Culture("en", "AU"), null, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("English (UK)", "en_GB", Culture("en", "GB"), null, null, MediaSize.ISO.A4),
        new("English (CA)", "en_CA", Culture("en", "CA"), null, "MM/dd/yyyy", MediaSize.NA.LETTER),
        new("Espa\u00f1ol", "es_ES", Culture("es", "ES"), false, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("Espa\u00f1ol (SV)", "es_SV", Culture("es", "SV"), true, "dd/MM/yyyy", MediaSize.NA.LETTER),
        new("Espa\u00f1ol (MX)", "es_MX", Culture("es", "MX"), true, "dd/MM/yyyy", MediaSize.NA.LETTER),
        new("Espa\u00f1ol (CL)", "es_CL", Culture("es", "CL"), false, "dd/MM/yyyy", MediaSize.NA.LETTER),
        // Java maps es_CO to the es_ES locale.
        new("Espa\u00f1ol (CO)", "es_CO", Culture("es", "ES"), false, "dd/MM/yyyy", MediaSize.NA.LETTER),
        new("Espa\u00f1ol (VE)", "es_VE", Culture("es", "VE"), false, "dd/MM/yyyy", MediaSize.NA.LETTER),
        new("Espa\u00f1ol (PA)", "es_PA", Culture("es", "PA"), true, "dd/MM/yyyy", MediaSize.NA.LETTER),
        // Java repeats AD_Language es_ES for Ecuador.
        new("Espa\u00f1ol (EC)", "es_ES", Culture("es", "ES"), false, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("Espa\u00f1ol (DO)", "es_DO", Culture("es", "DO"), true, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("\u0395\u03bb\u03bb\u03b7\u03bd\u03b9\u03ba\u03ac (GR)", "el_GR", Culture("el", "GR"), false, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("Farsi", "fa_IR", Culture("fa", "IR"), false, "dd-MM-yyyy", MediaSize.ISO.A4),
        new("Finnish", "fi_FI", Culture("fi", "FI"), true, "dd.MM.yyyy", MediaSize.ISO.A4),
        new("Fran\u00e7ais", "fr_FR", Culture("fr", "FR"), true, "dd-MM-yyyy", MediaSize.ISO.A4),
        new("Fran\u00e7ais (CA)", "fr_CA", Culture("fr", "CA"), false, "MM/dd/yyyy", MediaSize.NA.LETTER),
        new("Hrvatski", "hr_HR", Culture("hr", "HR"), null, "dd.MM.yyyy", MediaSize.ISO.A4),
        new("Indonesia Bahasa", "in_ID", Culture("id", "ID"), false, "dd-MM-yyyy", MediaSize.ISO.A4),
        new("Italiano", "it_IT", Culture("it", "IT"), true, "dd.MM.yyyy", MediaSize.ISO.A4),
        new("\u65e5\u672c\u8a9e (JP)", "ja_JP", Culture("ja", "JP"), null, null, MediaSize.ISO.A4),
        new("Malaysian", "ms_MY", Culture("ms", "MY"), false, "dd-MM-yyyy", MediaSize.ISO.A4),
        new("Magyar (HU)", "hu_HU", Culture("hu", "HU"), false, "yyyy.MM.dd", MediaSize.ISO.A4),
        new("Nederlands", "nl_NL", Culture("nl", "NL"), false, "dd-MM-yyyy", MediaSize.ISO.A4),
        new("Norsk", "no_NO", Culture("nb", "NO"), false, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("Polski", "pl_PL", Culture("pl", "PL"), false, "dd-MM-yyyy", MediaSize.ISO.A4),
        new("Portuguese (BR)", "pt_BR", Culture("pt", "BR"), false, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("Rom\u00e2n\u0103", "ro_RO", Culture("ro", "RO"), false, "dd.MM.yyyy", MediaSize.ISO.A4),
        new("\u0420\u0443\u0441\u0441\u043A\u0438\u0439 (Russian)", "ru_RU", Culture("ru", "RU"), false, "dd-MM-yyyy", MediaSize.ISO.A4),
        new("Slovenski", "sl_SI", Culture("sl", "SI"), null, "dd.MM.yyyy", MediaSize.ISO.A4),
        new("\u0421\u0440\u043F\u0441\u043A\u0438 (RS)", "sr_RS", Culture("sr", "RS"), null, "dd.MM.yyyy", MediaSize.ISO.A4),
        new("Svenska", "sv_SE", Culture("sv", "SE"), false, "yyyy-MM-dd", MediaSize.ISO.A4),
        new("\u0e44\u0e17\u0e22 (TH)", "th_TH", Culture("th", "TH"), false, "dd/MM/yyyy", MediaSize.ISO.A4),
        new("Vi\u1EC7t Nam", "vi_VN", Culture("vi", "VN"), false, "dd-MM-yyyy", MediaSize.ISO.A4),
        new("\u7b80\u4f53\u4e2d\u6587 (CN)", "zh_CN", Culture("zh", "CN"), null, "yyyy-MM-dd", MediaSize.ISO.A4),
        new("\u7e41\u9ad4\u4e2d\u6587 (TW)", "zh_TW", Culture("zh", "TW"), null, null, MediaSize.ISO.A4),
    ];

    private static Language loginLanguage = Languages[0];

    private readonly string name;
    private string language;
    private CultureInfo locale;
    private bool? decimalPoint;
    private bool? leftToRight;
    private SimpleDateFormat? dateFormat;
    private MediaSize mediaSize = MediaSize.ISO.A4;

    /// <summary>Defines a language.</summary>
    public Language(string name, string adLanguage, CultureInfo locale, bool? decimalPoint, string? javaDatePattern, MediaSize? mediaSize)
    {
        if (name is null || adLanguage is null || locale is null)
        {
            throw new ArgumentException("Language - parameter is null");
        }

        this.name = name;
        language = adLanguage;
        this.locale = locale;
        this.decimalPoint = decimalPoint;
        SetDateFormat(javaDatePattern);
        SetMediaSize(mediaSize);
    }

    /// <summary>Defines a language with A4 and default decimal point and date format.</summary>
    public Language(string name, string adLanguage, CultureInfo locale)
        : this(name, adLanguage, locale, null, null, null)
    {
    }

    /// <summary>Returns the number of supported languages.</summary>
    public static int GetLanguageCount() => Languages.Count;

    /// <summary>Returns the language at <paramref name="index"/>, or the login language when out of range.</summary>
    public static Language GetLanguage(int index)
        => index < 0 || index >= Languages.Count ? loginLanguage : Languages[index];

    /// <summary>Adds a supported language.</summary>
    public static void AddLanguage(Language? language)
    {
        if (language is null)
        {
            return;
        }

        Languages.Add(language);
    }

    /// <summary>
    /// Returns a language by display name, language code or AD_Language; creates an unknown
    /// <c>xx_YY</c> on the fly, otherwise returns the login language.
    /// </summary>
    public static Language GetLanguage(string? langInfo)
    {
        var lang = langInfo;
        if (string.IsNullOrEmpty(lang))
        {
            lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        }

        foreach (var candidate in Languages)
        {
            if (lang == candidate.GetName()
                || lang == candidate.GetLanguageCode()
                || lang == candidate.GetAD_Language())
            {
                return candidate;
            }
        }

        if (lang!.Length == 5)
        {
            var language = lang[..2];
            var country = lang[3..];
            var created = new Language(lang, lang, Culture(language, country));
            Languages.Add(created);
            return created;
        }

        return loginLanguage;
    }

    /// <summary>Returns whether <paramref name="langInfo"/> denotes the base language.</summary>
    public static bool IsBaseLanguage(string? langInfo)
        => string.IsNullOrEmpty(langInfo)
           || langInfo == Languages[0].GetName()
           || langInfo == Languages[0].GetLanguageCode()
           || langInfo == Languages[0].GetAD_Language();

    /// <summary>Returns the base language.</summary>
    public static Language GetBaseLanguage() => Languages[0];

    /// <summary>Returns the base language code, e.g. <c>en_US</c>.</summary>
    public static string GetBaseAD_Language() => Languages[0].GetAD_Language();

    /// <summary>Returns the locale for <paramref name="langInfo"/>.</summary>
    public static CultureInfo GetLocale(string? langInfo) => GetLanguage(langInfo).GetLocale();

    /// <summary>Returns the AD_Language for <paramref name="langInfo"/>.</summary>
    public static string GetAD_Language(string? langInfo) => GetLanguage(langInfo).GetAD_Language();

    /// <summary>Returns the AD_Language for <paramref name="locale"/>.</summary>
    public static string GetAD_Language(CultureInfo? locale)
    {
        if (locale is not null)
        {
            foreach (var candidate in Languages)
            {
                if (locale.TwoLetterISOLanguageName == candidate.GetLocale().TwoLetterISOLanguageName)
                {
                    return candidate.GetAD_Language();
                }
            }
        }

        return loginLanguage.GetAD_Language();
    }

    /// <summary>Returns the display name for <paramref name="langInfo"/>.</summary>
    public static string GetName(string? langInfo) => GetLanguage(langInfo).GetName();

    /// <summary>Returns whether <paramref name="langInfo"/> uses a decimal point.</summary>
    public static bool IsDecimalPoint(string? langInfo) => GetLanguage(langInfo).IsDecimalPoint();

    /// <summary>Returns the display names of the supported languages.</summary>
    public static string[] GetNames()
    {
        var names = new string[Languages.Count];
        for (var i = 0; i < Languages.Count; i++)
        {
            names[i] = Languages[i].GetName();
        }

        return names;
    }

    /// <summary>Returns the default login language.</summary>
    public static Language GetLoginLanguage() => Env.GetLanguage(Env.GetCtx());

    /// <summary>Sets the default login language.</summary>
    public static void SetLoginLanguage(Language? language)
    {
        if (language is null)
        {
            return;
        }

        loginLanguage = language;
        CLogger.GetCLogger("org.compiere.util.Language").Config(loginLanguage.ToString()!);
    }

    /// <summary>The display name, e.g. English.</summary>
    public string GetName() => name;

    /// <summary>The Application Dictionary language, e.g. <c>en_US</c>.</summary>
    public string GetAD_Language() => language;

    /// <summary>Sets the Application Dictionary language.</summary>
    public void SetAD_Language(string? adLanguage)
    {
        if (adLanguage is not null)
        {
            language = adLanguage;
            CLogger.GetCLogger("org.compiere.util.Language").Config(ToString()!);
        }
    }

    /// <summary>The locale.</summary>
    public CultureInfo GetLocale() => locale;

    /// <summary>Overwrites the locale and resets the decimal-point override.</summary>
    public void SetLocale(CultureInfo? newLocale)
    {
        if (newLocale is null)
        {
            return;
        }

        locale = newLocale;
        decimalPoint = null;
    }

    /// <summary>The language code derived from the locale, e.g. <c>en</c>.</summary>
    public string GetLanguageCode() => locale.TwoLetterISOLanguageName;

    /// <summary>Returns whether the language is left-to-right.</summary>
    public bool IsLeftToRight()
    {
        leftToRight ??= ComponentOrientation.GetOrientation(locale).IsLeftToRightOrientation;
        return leftToRight.Value;
    }

    /// <summary>Returns whether the language uses a decimal point (rather than a comma).</summary>
    public bool IsDecimalPoint()
    {
        decimalPoint ??= locale.NumberFormat.NumberDecimalSeparator == ".";
        return decimalPoint.Value;
    }

    /// <summary>Returns whether this is the base language.</summary>
    public bool IsBaseLanguage() => Equals(GetBaseLanguage());

    /// <summary>Sets the date pattern (not validated for correctness).</summary>
    public void SetDateFormat(string? javaDatePattern)
    {
        if (javaDatePattern is null)
        {
            return;
        }

        try
        {
            dateFormat = new SimpleDateFormat(javaDatePattern);
        }
        catch (Exception ex)
        {
            CLogger.GetCLogger("org.compiere.util.Language").Severe($"{javaDatePattern} - {ex.Message}");
            dateFormat = null;
        }
    }

    /// <summary>Returns the (short) date format.</summary>
    public SimpleDateFormat GetDateFormat()
    {
        if (dateFormat is null)
        {
            // java.text.DateFormat.SHORT uses a two-digit year; .NET's ShortDatePattern may use four.
            var pattern = locale.DateTimeFormat.ShortDatePattern.Replace("yyyy", "yy", StringComparison.Ordinal);

            // Some short formats have only one M and/or d.
            if (!pattern.Contains("MM", StringComparison.Ordinal) || !pattern.Contains("dd", StringComparison.Ordinal))
            {
                pattern = Regex.Replace(pattern, "d+", "dd", RegexOptions.None, TimeSpan.FromSeconds(1));
                pattern = Regex.Replace(pattern, "M+", "MM", RegexOptions.None, TimeSpan.FromSeconds(1));
            }

            // Unknown short format => use the JDBC format.
            if (pattern.Length != 8)
            {
                pattern = "yyyy-MM-dd";
            }

            // Ensure a four-digit year.
            if (!pattern.Contains("yyyy", StringComparison.Ordinal))
            {
                var doubled = new System.Text.StringBuilder(pattern.Length);
                foreach (var ch in pattern)
                {
                    doubled.Append(ch == 'y' ? "yy" : ch.ToString());
                }

                pattern = doubled.ToString();
            }

            dateFormat = new SimpleDateFormat(pattern);
        }

        return dateFormat;
    }

    /// <summary>Returns the date-time format (display only).</summary>
    public SimpleDateFormat GetDateTimeFormat() => new(locale.DateTimeFormat.LongDatePattern + " " + locale.DateTimeFormat.LongTimePattern);

    /// <summary>Returns the time format (display only).</summary>
    public SimpleDateFormat GetTimeFormat() => new(locale.DateTimeFormat.LongTimePattern);

    /// <summary>Returns the database date pattern (upper case of the display pattern).</summary>
    public string GetDBdatePattern() => GetDateFormat().ToPattern().ToUpper(locale);

    /// <summary>The default media size.</summary>
    public MediaSize GetMediaSize() => mediaSize;

    /// <summary>Sets the default media size.</summary>
    public void SetMediaSize(MediaSize? size)
    {
        if (size is not null)
        {
            mediaSize = size;
        }
    }

    /// <inheritdoc />
    public override string ToString()
        => $"Language=[{name},Locale={locale.Name},AD_Language={language},DatePattern={GetDBdatePattern()},DecimalPoint={IsDecimalPoint()}]";

    /// <inheritdoc />
    public override int GetHashCode() => language.GetHashCode(StringComparison.Ordinal);

    /// <inheritdoc />
    public override bool Equals(object? obj)
        => obj is Language other && other.GetAD_Language() == language;

    /// <summary>Creates a culture, tolerating locales that the platform does not define.</summary>
    private static CultureInfo Culture(string language, string country)
    {
        // Java and .NET differ on a few legacy ISO codes.
        var normalizedLanguage = language switch
        {
            "in" => "id",
            "iw" => "he",
            _ => language
        };

        string[] candidates = [normalizedLanguage + "-" + country, normalizedLanguage, "en-US"];

        foreach (var candidate in candidates)
        {
            try
            {
                return CultureInfo.GetCultureInfo(candidate);
            }
            catch (CultureNotFoundException)
            {
                // try the next candidate
            }
        }

        return CultureInfo.InvariantCulture;
    }
}
