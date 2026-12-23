using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Table-format definition for printed reports (fonts, colors, lines).
/// Port of <c>org.compiere.print.MPrintTableFormat</c>.
/// </summary>
/// <remarks>
/// Documented gaps and substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Font</c> → <see cref="FontSpec"/>; <c>java.awt.Color</c> → <see cref="Rgb"/>;
/// <c>java.awt.BasicStroke</c> → <see cref="StrokeSpec"/>.</item>
/// <item><c>getImage()</c> and <c>getImageWaterMark()</c> are omitted: Java builds an AWT image from an attachment or a
/// URL through <c>Toolkit</c>, which has no headless C# counterpart (<c>MAttachment</c> is also not ported yet).</item>
/// <item>The <c>HDRSTROKETYPE_*</c>/<c>LINESTROKETYPE_*</c> reference-list constants are not emitted by the generator and are
/// declared here with the Java values.</item>
/// </list>
/// </remarks>
public class MPrintTableFormat : X_AD_PrintTableFormat
{
    /// <summary>Header stroke type: solid.</summary>
    public const string HDRSTROKETYPE_SolidLine = "S";

    /// <summary>Header stroke type: dashed.</summary>
    public const string HDRSTROKETYPE_DashedLine = "D";

    /// <summary>Header stroke type: dotted.</summary>
    public const string HDRSTROKETYPE_DottedLine = "d";

    /// <summary>Header stroke type: dash-dotted.</summary>
    public const string HDRSTROKETYPE_Dash_DottedLine = "2";

    /// <summary>Line stroke type: solid.</summary>
    public const string LINESTROKETYPE_SolidLine = "S";

    /// <summary>Line stroke type: dashed.</summary>
    public const string LINESTROKETYPE_DashedLine = "D";

    /// <summary>Line stroke type: dotted.</summary>
    public const string LINESTROKETYPE_DottedLine = "d";

    /// <summary>Line stroke type: dash-dotted.</summary>
    public const string LINESTROKETYPE_Dash_DottedLine = "2";

    private static readonly CCache<int, MPrintTableFormat> s_cache = new("AD_PrintTableFormat", 3);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPrintTableFormat));

    private FontSpec standard_Font = FontSpec.Default;
    private FontSpec? pageHeader_Font;
    private FontSpec? pageFooter_Font;
    private Rgb? pageHeaderFG_Color;
    private Rgb? pageHeaderBG_Color;
    private Rgb? pageFooterFG_Color;
    private Rgb? pageFooterBG_Color;
    private FontSpec? parameter_Font;
    private Rgb? parameter_Color;
    private FontSpec? header_Font;
    private Rgb? headerFG_Color;
    private Rgb? headerBG_Color;
    private Rgb? hdrLine_Color;
    private StrokeSpec? header_Stroke;
    private FontSpec? funct_Font;
    private Rgb? functFG_Color;
    private Rgb? functBG_Color;
    private Rgb? lineH_Color;
    private Rgb? lineV_Color;
    private StrokeSpec? lineH_Stroke;
    private StrokeSpec? lineV_Stroke;

    /// <summary>Loads a table format by ID.</summary>
    public MPrintTableFormat(IDictionary<string, object?> ctx, int adPrintTableFormatId, string? trxName = null)
        : base(ctx, adPrintTableFormatId, trxName)
    {
        if (adPrintTableFormatId == 0)
        {
            IsDefault = "N";
            IsPaintHeaderLines = "Y";
            IsPaintBoundaryLines = "N";
            IsPaintHLines = "N";
            IsPaintVLines = "N";
            IsPrintFunctionSymbols = "Y";
        }
    }

    /// <summary>Creates a table format from the current reader row.</summary>
    public MPrintTableFormat(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the standard font.</summary>
    public void SetStandard_Font(FontSpec? standardFont)
    {
        if (standardFont is not null)
        {
            standard_Font = standardFont;
        }
    }

    /// <summary>The standard font.</summary>
    public FontSpec GetStandard_Font() => standard_Font;

    /// <summary>The header font.</summary>
    public FontSpec GetHeader_Font()
    {
        if (header_Font is not null)
        {
            return header_Font;
        }

        var i = Hdr_PrintFont_ID;
        if (i != 0)
        {
            header_Font = MPrintFont.Get(i).GetFont();
        }

        header_Font ??= new FontSpec(standard_Font.Family, FontSpec.BOLD, standard_Font.Size);
        return header_Font;
    }

    /// <summary>The header foreground color.</summary>
    public Rgb GetHeaderFG_Color()
    {
        if (headerFG_Color is not null)
        {
            return headerFG_Color.Value;
        }

        var i = HdrTextFG_PrintColor_ID;
        if (i != 0)
        {
            headerFG_Color = MPrintColor.Get(GetCtx(), i)?.GetColor();
        }

        return headerFG_Color ??= MPrintColor.blackBlue;
    }

    /// <summary>The header background color.</summary>
    public Rgb GetHeaderBG_Color()
    {
        if (headerBG_Color is not null)
        {
            return headerBG_Color.Value;
        }

        var i = HdrTextBG_PrintColor_ID;
        if (i != 0)
        {
            headerBG_Color = MPrintColor.Get(GetCtx(), i)?.GetColor();
        }

        return (headerBG_Color ??= new Rgb(0, 255, 255))!;
    }

    /// <summary>The header line color.</summary>
    public Rgb GetHeaderLine_Color()
    {
        if (hdrLine_Color is not null)
        {
            return hdrLine_Color.Value;
        }

        var i = HdrLine_PrintColor_ID;
        if (i != 0)
        {
            hdrLine_Color = MPrintColor.Get(GetCtx(), i)?.GetColor();
        }

        return hdrLine_Color ??= MPrintColor.blackBlue;
    }

    /// <summary>The header line stroke.</summary>
    public StrokeSpec GetHeader_Stroke()
    {
        if (header_Stroke is not null)
        {
            return header_Stroke;
        }

        var width = (float)GetHdrStroke();
        if (HdrStrokeType is null || HDRSTROKETYPE_SolidLine.Equals(HdrStrokeType))
        {
            header_Stroke = new StrokeSpec(width); // -
        }
        else if (HDRSTROKETYPE_DashedLine.Equals(HdrStrokeType))
        {
            header_Stroke = new StrokeSpec(width, GetPatternDashed(width)); // - -
        }
        else if (HDRSTROKETYPE_DottedLine.Equals(HdrStrokeType))
        {
            header_Stroke = new StrokeSpec(width, GetPatternDotted(width)); // . . .
        }
        else if (HDRSTROKETYPE_Dash_DottedLine.Equals(HdrStrokeType))
        {
            header_Stroke = new StrokeSpec(width, GetPatternDash_Dotted(width)); // - . -
        }

        // Default / fallback.
        header_Stroke ??= new StrokeSpec(width); // -
        return header_Stroke;
    }

    /// <summary>The header stroke width (2 when unset or negative).</summary>
    public decimal GetHdrStroke()
    {
        var retValue = HdrStroke;
        if (retValue is null || retValue.Value <= 0m)
        {
            retValue = 2.0m;
        }

        return retValue.Value;
    }

    /// <summary>The function font.</summary>
    public FontSpec GetFunct_Font()
    {
        if (funct_Font is not null)
        {
            return funct_Font;
        }

        var i = Funct_PrintFont_ID;
        if (i != 0)
        {
            funct_Font = MPrintFont.Get(i).GetFont();
        }

        funct_Font ??= new FontSpec(standard_Font.Family, FontSpec.BOLD | FontSpec.ITALIC, standard_Font.Size);
        return funct_Font;
    }

    /// <summary>The function background color.</summary>
    public Rgb GetFunctBG_Color()
    {
        if (functBG_Color is not null)
        {
            return functBG_Color.Value;
        }

        var i = FunctBG_PrintColor_ID;
        if (i != 0)
        {
            functBG_Color = MPrintColor.Get(GetCtx(), i)?.GetColor();
        }

        return functBG_Color ??= Rgb.White;
    }

    /// <summary>The function foreground color.</summary>
    public Rgb GetFunctFG_Color()
    {
        if (functFG_Color is not null)
        {
            return functFG_Color.Value;
        }

        var i = FunctFG_PrintColor_ID;
        if (i != 0)
        {
            functFG_Color = MPrintColor.Get(GetCtx(), i)?.GetColor();
        }

        return functFG_Color ??= MPrintColor.darkGreen;
    }

    /// <summary>The parameter font.</summary>
    public FontSpec GetParameter_Font()
        => parameter_Font ??= new FontSpec(standard_Font.Family, FontSpec.ITALIC, standard_Font.Size);

    /// <summary>The parameter color.</summary>
    public Rgb GetParameter_Color() => parameter_Color ??= new Rgb(64, 64, 64);

    /// <summary>The page-header font.</summary>
    public FontSpec GetPageHeader_Font()
        => pageHeader_Font ??= new FontSpec(standard_Font.Family, FontSpec.BOLD, standard_Font.Size);

    /// <summary>The page-header foreground color.</summary>
    public Rgb GetPageHeaderFG_Color() => pageHeaderFG_Color ??= MPrintColor.blackBlue;

    /// <summary>The page-header background color.</summary>
    public Rgb GetPageHeaderBG_Color() => pageHeaderBG_Color ??= Rgb.White;

    /// <summary>The page-footer font.</summary>
    public FontSpec GetPageFooter_Font()
        => pageFooter_Font ??= new FontSpec(standard_Font.Family, FontSpec.PLAIN, standard_Font.Size - 2);

    /// <summary>The page-footer foreground color.</summary>
    public Rgb GetPageFooterFG_Color() => pageFooterFG_Color ??= MPrintColor.blackBlue;

    /// <summary>The page-footer background color.</summary>
    public Rgb GetPageFooterBG_Color() => pageFooterBG_Color ??= Rgb.White;

    /// <summary>The horizontal-line color.</summary>
    public Rgb GetHLine_Color()
    {
        if (lineH_Color is not null)
        {
            return lineH_Color.Value;
        }

        var i = Line_PrintColor_ID;
        if (i != 0)
        {
            lineH_Color = MPrintColor.Get(GetCtx(), i)?.GetColor();
        }

        return (lineH_Color ??= new Rgb(192, 192, 192))!;
    }

    /// <summary>The vertical-line color.</summary>
    public Rgb GetVLine_Color()
    {
        if (lineV_Color is not null)
        {
            return lineV_Color.Value;
        }

        var i = Line_PrintColor_ID;
        if (i != 0)
        {
            lineV_Color = MPrintColor.Get(GetCtx(), i)?.GetColor();
        }

        return (lineV_Color ??= new Rgb(192, 192, 192))!;
    }

    /// <summary>The horizontal-line stroke.</summary>
    public StrokeSpec GetHLine_Stroke()
    {
        if (lineH_Stroke is not null)
        {
            return lineH_Stroke;
        }

        var width = (float)GetLineStroke() / 2;
        if (HdrStrokeType is null || LINESTROKETYPE_DottedLine.Equals(LineStrokeType))
        {
            lineH_Stroke = new StrokeSpec(width, GetPatternDotted(width)); // . . .
        }
        else if (LINESTROKETYPE_SolidLine.Equals(LineStrokeType))
        {
            lineH_Stroke = new StrokeSpec(width); // -
        }
        else if (LINESTROKETYPE_DashedLine.Equals(LineStrokeType))
        {
            lineH_Stroke = new StrokeSpec(width, GetPatternDashed(width)); // - -
        }
        else if (LINESTROKETYPE_Dash_DottedLine.Equals(LineStrokeType))
        {
            lineH_Stroke = new StrokeSpec(width, GetPatternDash_Dotted(width)); // - . -
        }

        // Default / fallback.
        lineH_Stroke ??= new StrokeSpec(width, GetPatternDotted(width)); // . . .
        return lineH_Stroke;
    }

    /// <summary>The vertical-line stroke.</summary>
    public StrokeSpec GetVLine_Stroke()
    {
        if (lineV_Stroke is not null)
        {
            return lineV_Stroke;
        }

        var width = (float)GetLineStroke() / 2;
        if (HdrStrokeType is null || LINESTROKETYPE_DottedLine.Equals(LineStrokeType))
        {
            lineV_Stroke = new StrokeSpec(width, GetPatternDotted(width)); // . . .
        }
        else if (LINESTROKETYPE_SolidLine.Equals(LineStrokeType))
        {
            lineV_Stroke = new StrokeSpec(width); // -
        }
        else if (LINESTROKETYPE_DashedLine.Equals(LineStrokeType))
        {
            lineV_Stroke = new StrokeSpec(width, GetPatternDashed(width)); // - -
        }
        else if (LINESTROKETYPE_Dash_DottedLine.Equals(LineStrokeType))
        {
            lineV_Stroke = new StrokeSpec(width, GetPatternDash_Dotted(width)); // - . -
        }

        // Default / fallback.
        lineV_Stroke ??= new StrokeSpec(width, GetPatternDotted(width)); // . . .
        return lineV_Stroke;
    }

    /// <summary>The line stroke width (1 when unset or negative).</summary>
    public decimal GetLineStroke()
    {
        var retValue = LineStroke;
        if (retValue is null || retValue.Value <= 0m)
        {
            retValue = 1.0m;
        }

        return retValue.Value;
    }

    /// <summary>The vertical line stroke width (Java reads the horizontal value here; preserved).</summary>
    public decimal GetVLineStroke()
    {
        var retValue = LineStroke;
        if (retValue is null || retValue.Value <= 0m)
        {
            retValue = 1.0m;
        }

        return retValue.Value;
    }

    private static float[] GetPatternDotted(float width) => [2 * width, 2 * width];

    private static float[] GetPatternDashed(float width) => [10 * width, 4 * width];

    private static float[] GetPatternDash_Dotted(float width) => [10 * width, 2 * width, 2 * width, 2 * width];

    /// <summary>The cached table format (the default format when the id is 0).</summary>
    public static MPrintTableFormat? Get(IDictionary<string, object?> ctx, int adPrintTableFormatId,
        FontSpec? standardFont)
    {
        var cached = s_cache.Get(adPrintTableFormatId);
        if (cached is null)
        {
            cached = adPrintTableFormatId == 0
                ? GetDefault(ctx)
                : new MPrintTableFormat(ctx, adPrintTableFormatId, null);
            if (cached is not null)
            {
                s_cache.Put(adPrintTableFormatId, cached);
            }
        }

        cached?.SetStandard_Font(standardFont);
        return cached;
    }

    /// <summary>The cached table format, using a print font's font as the standard font.</summary>
    public static MPrintTableFormat? Get(IDictionary<string, object?> ctx, int adPrintTableFormatId,
        int adPrintFontId)
        => Get(ctx, adPrintTableFormatId, MPrintFont.Get(adPrintFontId).GetFont());

    /// <summary>The client's default table format, or <see langword="null"/>.</summary>
    public static MPrintTableFormat? GetDefault(IDictionary<string, object?> ctx)
    {
        const string Sql = "SELECT * FROM AD_PrintTableFormat "
                           + "WHERE AD_Client_ID IN (0,?) AND IsActive='Y' "
                           + "ORDER BY IsDefault DESC, AD_Client_ID DESC";
        var adClientId = Env.GetAD_Client_ID(ctx);
        try
        {
            using var statement = DB.PrepareStatement(Sql, [adClientId]);
            using var reader = statement.ExecuteReader();
            return reader.Read() ? new MPrintTableFormat(ctx, reader, null) : null;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return null;
        }
    }
}
