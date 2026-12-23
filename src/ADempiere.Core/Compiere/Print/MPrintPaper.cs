using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// AD_PrintPaper Print Paper Model.
/// Port of <c>org.compiere.print.MPrintPaper</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>javax.print.attribute.standard.MediaSize</c> → <see cref="Compiere.Util.MediaSize"/> and
/// <c>MediaSizeName</c> → its <see cref="Compiere.Util.MediaSize.Name"/> string; the two sizes declared on the
/// substitute (<see cref="MediaSize.ISO"/>.A4, <see cref="MediaSize.NA"/>.LETTER) are the lookup table for the
/// <c>Code</c> search. Java's synthetic <c>new MediaSize(x, y, getUnitsInt(), MediaSizeName.A)</c> branch cannot be
/// reproduced because the substitute is sealed with a private constructor and only those two instances, so a code
/// that is not one of them falls back to <see cref="GetMediaSizeDefault"/> (the gap is logged); custom codes
/// (<c>custom*</c>) still take the direct <see cref="CPaper"/> double constructor in <see cref="GetCPaper"/>.</item>
/// <item>The private <c>CMediaSizeName extends MediaSizeName</c> helper class is omitted with that type: it only
/// exposed the protected <c>javax.print</c> string/enum tables, which the substitute lookup above replaces.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/> (the generated <c>SizeX</c>/<c>SizeY</c> are nullable, Java's
/// getters fall back to <c>Env.ZERO</c>, so a missing value is read as 0); Java's generated <c>int</c> margin getters
/// are the generated <c>int</c> properties here; <c>ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>Properties ctx</c> → <see cref="IDictionary{TKey, TValue}"/> of string/object.</item>
/// <item>Java generated flag setters take <c>boolean</c> and store <c>Y</c>/<c>N</c>; the generated C# properties are
/// the flag text, so the constructor assigns <c>"N"</c>/<c>"Y"</c> for <c>IsDefault</c>/<c>IsLandscape</c>.</item>
/// <item><c>DIMENSIONUNITS_MM</c> (<c>"M"</c>) and <c>DIMENSIONUNITS_Inch</c> (<c>"I"</c>) are declared here because
/// the generator does not emit the <c>X_AD_PrintPaper</c> reference-list constants; the values match Java.</item>
/// <item>Java's inherited PO logger calls (<c>log.finer</c>/<c>log.fine</c> in <see cref="GetMediaSize"/>) use the
/// class logger <c>s_log</c> here, the same convention as the other ported model classes.</item>
/// <item>Omitted, as test harness / side effect only: <c>create(String, boolean)</c> (a developer helper that saves a
/// row; the model constructor + <c>SaveEx</c> cover it) and <c>main(String[])</c> (calls
/// <c>Adempiere.startupEnvironment</c>). The Java <c>serialVersionUID</c> has no .NET serialization counterpart.</item>
/// </list>
/// </remarks>
public class MPrintPaper : X_AD_PrintPaper
{
    /// <summary>DimensionUnits value: millimetres (Java's <c>X_AD_PrintPaper.DIMENSIONUNITS_MM</c>).</summary>
    public const string DIMENSIONUNITS_MM = "M";

    /// <summary>DimensionUnits value: inches (Java's <c>X_AD_PrintPaper.DIMENSIONUNITS_Inch</c>).</summary>
    public const string DIMENSIONUNITS_Inch = "I";

    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MPrintPaper));

    /// <summary>Cached papers.</summary>
    private static readonly CCache<int, MPrintPaper> s_papers = new("AD_PrintPaper", 5);

    /// <summary>The media-size names known to the substitute <see cref="Compiere.Util.MediaSize"/>.</summary>
    private static readonly MediaSize[] s_mediaSizeNames = [MediaSize.ISO.A4, MediaSize.NA.LETTER];

    /// <summary>Media Size.</summary>
    private MediaSize? m_mediaSize;

    /// <summary>
    /// Get Paper.
    /// </summary>
    /// <param name="AD_PrintPaper_ID">id.</param>
    /// <returns>Paper.</returns>
    public static MPrintPaper Get(int AD_PrintPaper_ID)
    {
        var pp = s_papers.Get(AD_PrintPaper_ID);
        if (pp is null)
        {
            pp = new MPrintPaper(Env.GetCtx(), AD_PrintPaper_ID, null);
            s_papers.Put(AD_PrintPaper_ID, pp);
        }
        else
        {
            s_log.Config("AD_PrintPaper_ID=" + AD_PrintPaper_ID);
        }

        return pp;
    }   //	get

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_PrintPaper_ID">ID if 0 A4.</param>
    /// <param name="trxName">transaction.</param>
    public MPrintPaper(IDictionary<string, object?> ctx, int AD_PrintPaper_ID, string? trxName)
        : base(ctx, AD_PrintPaper_ID, trxName)
    {
        if (AD_PrintPaper_ID == 0)
        {
            IsDefault = "N";
            IsLandscape = "Y";
            Code = "iso-a4";
            MarginTop = 36;
            MarginBottom = 36;
            MarginLeft = 36;
            MarginRight = 36;
        }
    }   //	MPrintPaper

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MPrintPaper(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }   //	MPrintPaper

    /// <summary>
    /// Get Media Size.
    /// The search is hard coded as the javax.print.MediaSize* info is private.
    /// </summary>
    /// <returns>MediaSize from Code.</returns>
    public MediaSize GetMediaSize()
    {
        if (m_mediaSize is not null)
        {
            return m_mediaSize;
        }

        //
        var nameCode = Code;
        if (nameCode is not null)
        {
            //	Get Name
            MediaSize? nameMedia = null;
            foreach (var candidate in s_mediaSizeNames)
            {
                if (string.Equals(candidate.Name, nameCode, StringComparison.OrdinalIgnoreCase))
                {
                    nameMedia = candidate;
                    s_log.Finer("Name=" + nameMedia);
                    break;
                }
            }

            if (nameMedia is not null)
            {
                m_mediaSize = nameMedia;
                s_log.Fine("Name->Size=" + m_mediaSize);
            }
        }

        //	Create New Media Size
        if (m_mediaSize is null)
        {
            var x = (float)(SizeX ?? 0m);
            var y = (float)(SizeY ?? 0m);
            if (x > 0 && y > 0 && x <= y)
            {
                //	Java: new MediaSize(x, y, getUnitsInt(), MediaSizeName.A). The substitute has no public
                //	constructor and only the ISO A4 / NA Letter instances; see the type remarks.
                s_log.Warning("Cannot create custom MediaSize " + x + "x" + y
                              + " - Compiere.Util.MediaSize has no custom instance");
            }
        }

        //	Fallback
        return m_mediaSize ?? GetMediaSizeDefault();
    }   //	getMediaSize

    /// <summary>
    /// Get Media Size.
    /// </summary>
    /// <returns>Default Media Size based on Language.</returns>
    public MediaSize GetMediaSizeDefault()
    {
        var mediaSize = Language.GetLoginLanguage().GetMediaSize();
        if (mediaSize is null)
        {
            mediaSize = MediaSize.ISO.A4;
        }

        m_mediaSize = mediaSize;
        s_log.Fine("Size=" + mediaSize);
        return mediaSize;
    }   //	getMediaSizeDefault

    /// <summary>
    /// Get Units Int.
    /// </summary>
    /// <returns>units.</returns>
    public int GetUnitsInt()
    {
        var du = DimensionUnits;
        if (du is null || DIMENSIONUNITS_MM.Equals(du))
        {
            return CPaper.Size2DSyntax_MM;
        }

        if (DIMENSIONUNITS_Inch.Equals(du))
        {
            return CPaper.Size2DSyntax_INCH;
        }

        throw new AdempiereException("@NotSupported@ @DimensionUnit@ : " + du);
    }   //	getUnits

    /// <summary>
    /// Get CPaper (AA Goodwill: Custom Paper Support).
    /// </summary>
    /// <returns>CPaper.</returns>
    public CPaper GetCPaper()
    {
        CPaper retValue;
        if (Code!.ToLowerInvariant().StartsWith("custom", StringComparison.Ordinal))
        {
            retValue = new CPaper((double)(SizeX ?? 0m), (double)(SizeY ?? 0m), GetUnitsInt(),
                IsLandscape == "Y",
                MarginLeft, MarginTop, MarginRight, MarginBottom);
        }
        else
        {
            retValue = new CPaper(GetMediaSize(), IsLandscape == "Y",
                MarginLeft, MarginTop, MarginRight, MarginBottom);
        }

        return retValue;
    }   //	getCPaper

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Check all settings are correct by reload all data
        m_mediaSize = null;
        GetMediaSize();
        GetCPaper();

        return true;
    }
}   //	MPrintPaper
