using System.Globalization;
using Adempiere.Core.Domains.Models;

namespace Compiere.Util;

/// <summary>
/// Print colour entry.
/// Port of <c>org.compiere.print.MPrintColor</c>.
/// </summary>
/// <remarks>
/// Java exposes <c>java.awt.Color</c>; the port uses <see cref="Rgb"/> (see its remarks for the rationale). Everything
/// else — the code/hex encoding, caching and defaults — follows the Java implementation.
/// </remarks>
public class MPrintColor : X_AD_PrintColor
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPrintColor));
    private static readonly CCache<int, MPrintColor> s_colors = new("AD_PrintColor", 20);

    /// <summary>Dark green.</summary>
    public static readonly Rgb darkGreen = new(0, 128, 0);

    /// <summary>Black green.</summary>
    public static readonly Rgb blackGreen = new(0, 64, 0);

    /// <summary>Dark blue.</summary>
    public static readonly Rgb darkBlue = new(0, 0, 128);

    /// <summary>Black blue.</summary>
    public static readonly Rgb blackBlue = new(0, 0, 64);

    /// <summary>White gray.</summary>
    public static readonly Rgb whiteGray = new(224, 224, 224);

    /// <summary>Brown.</summary>
    public static readonly Rgb brown = new(153, 102, 51);

    /// <summary>Dark brown.</summary>
    public static readonly Rgb darkBrown = new(102, 51, 0);

    private Rgb? m_cacheColor;

    /// <summary>Loads a print colour by ID.</summary>
    public MPrintColor(IDictionary<string, object?> ctx, int adPrintColorId, string? trxName = null)
        : base(ctx, adPrintColorId, trxName)
    {
        if (adPrintColorId == 0)
        {
            IsDefault = "N";
        }
    }

    /// <summary>Creates a print colour from the current reader row.</summary>
    public MPrintColor(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached print colour, loading it when needed.</summary>
    public static MPrintColor Get(IDictionary<string, object?> ctx, int adPrintColorId)
    {
        var cached = s_colors.Get(adPrintColorId);
        if (cached is null)
        {
            cached = new MPrintColor(ctx, adPrintColorId, null);
            s_colors.Put(adPrintColorId, cached);
        }

        return cached;
    }

    /// <summary>Returns the cached print colour from a text ID, or <see langword="null"/>.</summary>
    public static MPrintColor? Get(IDictionary<string, object?> ctx, string? adPrintColorId)
    {
        if (string.IsNullOrEmpty(adPrintColorId))
        {
            return null;
        }

        try
        {
            var id = int.Parse(adPrintColorId, CultureInfo.InvariantCulture);
            return Get(ctx, id);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "AD_PrintColor_ID=" + adPrintColorId + " - " + ex.Message);
        }

        return null;
    }

    /// <summary>Creates a print colour from a colour and a name.</summary>
    internal static MPrintColor Create(Rgb color, string name)
    {
        var pc = new MPrintColor(Env.GetCtx(), 0, null);
        pc.Name = name;
        pc.SetColor(color);
        pc.SaveEx();
        return pc;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_colors.Clear();

    /// <summary>The colour value.</summary>
    public Rgb GetColor()
    {
        if (m_cacheColor is not null)
        {
            return m_cacheColor.Value;
        }

        var code = Code;
        if (code is null || code == ".")
        {
            m_cacheColor = Rgb.Black;
        }

        try
        {
            if (code is not null && code != ".")
            {
                var rgba = int.Parse(code, CultureInfo.InvariantCulture);
                m_cacheColor = Rgb.FromArgb(rgba);
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "MPrintColor.getColor", ex);
        }

        if (code is null)
        {
            m_cacheColor = Rgb.Black;
        }

        return m_cacheColor ?? Rgb.Black;
    }

    /// <summary>Sets the colour value.</summary>
    public void SetColor(Rgb color) => Code = color.Rgba.ToString(CultureInfo.InvariantCulture);

    /// <summary>The colour as RRGGBB.</summary>
    public string GetRRGGBB()
    {
        var color = GetColor();
        return color.Red.ToString("X2", CultureInfo.InvariantCulture)
               + color.Green.ToString("X2", CultureInfo.InvariantCulture)
               + color.Blue.ToString("X2", CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public override string ToString()
        => "MPrintColor[" + "ID=" + GetID()
           + ",Name=" + Name
           + ",RGB=" + Code
           + "," + GetColor()
           + "]";
}
