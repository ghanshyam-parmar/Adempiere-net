using Adempiere.Core.Domains.Models;

namespace Compiere.Util;

/// <summary>
/// Print font entry.
/// Port of <c>org.compiere.print.MPrintFont</c>.
/// </summary>
/// <remarks>
/// Java exposes <c>java.awt.Font</c>; the port uses <see cref="FontSpec"/> (see its remarks for the rationale). The
/// stored code keeps Java's <c>family-STYLE-size</c> encoding.
/// </remarks>
public class MPrintFont : X_AD_PrintFont
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPrintFont));
    private static readonly CCache<int, MPrintFont> s_fonts = new("AD_PrintFont", 20);

    private FontSpec? m_cacheFont;

    /// <summary>Loads a print font by ID.</summary>
    public MPrintFont(IDictionary<string, object?> ctx, int adPrintFontId, string? trxName = null)
        : base(ctx, adPrintFontId, trxName)
    {
        if (adPrintFontId == 0)
        {
            IsDefault = "N";
        }
    }

    /// <summary>Creates a print font from the current reader row.</summary>
    public MPrintFont(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached print font, loading it when needed.</summary>
    public static MPrintFont Get(int adPrintFontId)
    {
        var cached = s_fonts.Get(adPrintFontId);
        if (cached is null)
        {
            cached = new MPrintFont(Env.GetCtx(), adPrintFontId, null);
            s_fonts.Put(adPrintFontId, cached);
        }

        return cached;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_fonts.Clear();

    /// <summary>The font value.</summary>
    public FontSpec GetFont()
    {
        if (m_cacheFont is not null)
        {
            return m_cacheFont;
        }

        var code = Code;
        if (code is null || code == ".")
        {
            m_cacheFont = FontSpec.Default;
        }

        try
        {
            if (code is not null && code != ".")
            {
                m_cacheFont = FontSpec.Decode(code);
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "MPrintFont.getFont", ex);
        }

        if (code is null)
        {
            m_cacheFont = FontSpec.Default;
        }

        return m_cacheFont ?? FontSpec.Default;
    }

    /// <summary>Sets the font value.</summary>
    public void SetFont(FontSpec font) => Code = font.Encode();

    /// <summary>Creates a print font from a font and saves it.</summary>
    internal static MPrintFont Create(FontSpec font)
    {
        var pf = new MPrintFont(Env.GetCtx(), 0, null);
        var name = new System.Text.StringBuilder(font.GetName());
        if (font.IsBold)
        {
            name.Append(" bold");
        }

        if (font.IsItalic)
        {
            name.Append(" italic");
        }

        name.Append(' ').Append(font.Size);
        pf.Name = name.ToString();
        pf.SetFont(font);
        pf.SaveEx();
        return pf;
    }

    /// <summary>Dumps the font details to the console (Java's debug helper).</summary>
    internal static void Dump(FontSpec font)
    {
        Console.WriteLine("Family=" + font.Family);
        Console.WriteLine("FontName=" + font.GetName());
        Console.WriteLine("Name=" + font.GetName());
        Console.WriteLine("PSName=" + font.GetPSName());
        Console.WriteLine("Style=" + font.Style);
        Console.WriteLine("Size=" + font.Size);
        Console.WriteLine("Attributes:");
        Console.WriteLine(font);
    }

    /// <inheritdoc />
    public override string ToString()
        => "MPrintFont[" + "ID=" + GetID()
           + ",Name=" + Name
           + ",PSName=" + GetFont().GetPSName()
           + GetFont()
           + "]";

    /// <summary>The PostScript font selection string.</summary>
    public string ToPS()
    {
        var sb = new System.Text.StringBuilder("/");
        sb.Append(GetFont().GetPSName());
        if (GetFont().IsBold)
        {
            sb.Append(" Bold");
        }

        if (GetFont().IsItalic)
        {
            sb.Append(" Italic");
        }

        sb.Append(' ').Append(GetFont().Size).Append(" selectfont");
        return sb.ToString();
    }
}
