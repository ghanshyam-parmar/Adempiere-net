using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Performance Color Schema.
/// Line-for-line port of <c>org.compiere.model.MColorSchema</c> (214 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file into the compiled <c>Compiere/Model</c> folder at integration.</para>
/// <para><b>Absent <c>java.awt.Color</c> — colour substitution (the only render/awt contact of this class).</b>
/// Java returns <c>java.awt.Color</c> from <c>getColor</c> and uses <c>Color.black</c> as its fallback. The port has no
/// <c>java.awt</c>; it substitutes the immutable colour value type <see cref="Rgb"/>
/// (<c>Compiere.Util.Rgb</c>), the replacement already established by the ported print layer
/// (<c>MPrintColor</c>/<c>MPrintFont</c> expose <c>Rgb</c>/<c>FontSpec</c> instead of <c>java.awt.Color</c>/<c>Font</c> —
/// README deviation 10). Mapping applied here, exactly and only:</para>
/// <list type="bullet">
/// <item><description>every <c>java.awt.Color</c> return value/expression → <see cref="Rgb"/>;</description></item>
/// <item><description><c>Color.black</c> (RGB 0,0,0) → <see cref="Rgb.Black"/> (also RGB 0,0,0);</description></item>
/// <item><description>Java <c>org.compiere.print.MPrintColor</c> → the ported <see cref="MPrintColor"/> (it lives in
/// <c>Compiere.Util</c> in this port, not <c>Compiere.Print</c>); its <c>get</c> → <see cref="MPrintColor.Get"/> and its
/// <c>getColor</c> → <see cref="MPrintColor.GetColor()"/>, which already returns <see cref="Rgb"/> (so the value is passed
/// through unchanged).</description></item>
/// </list>
/// <para><b>What the render gap does and does not cover.</b> This class contains no drawing code: every member is data
/// logic — the cache, <c>setDefault</c>, the mark clamping in <c>beforeSave</c>, the percent→<c>AD_PrintColor_ID</c>
/// selection with its fallback order, and the final <c>AD_PrintColor</c> row lookup — and the colour is an opaque value
/// that is only chosen and returned. Therefore <b>no member of this class is omitted</b> for the missing AWT/render layer;
/// the gap that remains in the port is entirely downstream (the chart/print renderers that would paint the returned colour
/// are unported, the same pure-render gap documented on <see cref="MChartDatasource"/> for JFreeChart/Java2D). When a
/// renderer lands it consumes <see cref="Rgb"/>; nothing in this model needs to change.</para>
/// <para><b>Data-logic type substitutions</b>: <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Env.ONEHUNDRED</c> → <c>100m</c> and <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> declares neither
/// constant); <c>BigDecimal.divide(target, 0, RoundingMode.HALF_UP)</c> → decimal division followed by
/// <see cref="decimal.Round(decimal,int,MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/> (the CLR
/// nearest to HALF_UP), then the same <c>intValue()</c> conversion (one edge: Java's <c>BigDecimal.intValue()</c> truncates
/// an out-of-<c>int</c>-range percentile to its low-order bits, while the C# cast throws
/// <see cref="OverflowException"/>); Java's <c>signum() != 0</c> → <c>!= 0m</c>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>serialVersionUID</c> omitted (no Java serialization), and
/// <c>get_ID()</c> → <see cref="PO.GetID"/>. The generated <c>X_PA_ColorSchema</c> properties
/// (<c>Name</c>, <c>Mark1Percent</c> … <c>Mark4Percent</c>, <c>AD_PrintColor1_ID</c> … <c>AD_PrintColor4_ID</c>) are the
/// Java generated accessors, so no <c>Set_ValueOfColumn</c> workaround is needed here (all are read/write). The
/// <c>AD_PrintColor.Code</c> → RGB data path inside <see cref="MPrintColor.GetColor()"/> (a string code parsed to
/// <see cref="Rgb"/>) is the already-verified ported implementation and is not touched by this class.</para>
/// <para><b>Java bugs reproduced, not corrected</b>: in <c>beforeSave</c> the third clamp is
/// <c>if (getMark3Percent() &gt; getMark4Percent() &amp;&amp; getMark4Percent() != 0) setMark4Percent(getMark4Percent());</c>
/// — a self-assignment with no effect (Java lines 163-164). It is kept as the same generated-setter call (the
/// <c>Mark4Percent</c> property, whose setter is Java's <c>setMark4Percent</c>); the local exists only to avoid C#'s
/// CS1717 "assignment to same variable" warning, which is a warning-as-error in this workspace. The
/// <c>Mark2Percent</c> clamp also keeps Java's guard (<c>Mark3Percent != 0</c>).</para>
/// <para><b>Cache</b>: <c>CCache&lt;Integer, MColorSchema&gt;("PA_ColorSchema", 20)</c> → <see cref="CCache{TKey,TValue}"/>
/// with the same name/capacity; the id-0 path creates and initialises the default schema without caching it, exactly as
/// Java does.</para>
/// </remarks>
public class MColorSchema : X_PA_ColorSchema
{
    /// <summary>Cache (Java <c>s_cache</c>).</summary>
    private static readonly CCache<int, MColorSchema> s_cache = new("PA_ColorSchema", 20);

    /// <summary>
    /// Get Color.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_ColorSchema_ID">id.</param>
    /// <param name="target">target value.</param>
    /// <param name="actual">actual value.</param>
    /// <returns>color.</returns>
    public static Rgb GetColor(IDictionary<string, object?> ctx, int PA_ColorSchema_ID,
        decimal? target, decimal? actual)
    {
        var percent = 0;
        if (actual is decimal actualValue && actualValue != 0m
            && target is decimal targetValue && targetValue != 0m)
        {
            var pp = actualValue * 100m / targetValue;
            //	Java: actual.multiply(Env.ONEHUNDRED).divide(target, 0, RoundingMode.HALF_UP).intValue()
            percent = (int)decimal.Round(pp, 0, MidpointRounding.AwayFromZero);
        }

        return GetColor(ctx, PA_ColorSchema_ID, percent);
    }	//	getColor

    /// <summary>
    /// Get Color.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_ColorSchema_ID">id.</param>
    /// <param name="percent">percent.</param>
    /// <returns>color.</returns>
    public static Rgb GetColor(IDictionary<string, object?> ctx, int PA_ColorSchema_ID, int percent)
    {
        var cs = Get(ctx, PA_ColorSchema_ID);
        return cs.GetColor(percent);
    }	//	getColor

    /// <summary>
    /// Get MColorSchema from Cache.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_ColorSchema_ID">id.</param>
    /// <returns>MColorSchema.</returns>
    public static MColorSchema Get(IDictionary<string, object?> ctx, int PA_ColorSchema_ID)
    {
        if (PA_ColorSchema_ID == 0)
        {
            var defaultValue = new MColorSchema(ctx, 0, null);
            defaultValue.SetDefault();
            return defaultValue;
        }

        var key = PA_ColorSchema_ID;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MColorSchema(ctx, PA_ColorSchema_ID, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(key, retValue);
        }

        return retValue;
    }	//	get

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_ColorSchema_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MColorSchema(IDictionary<string, object?> ctx, int PA_ColorSchema_ID, string? trxName)
        : base(ctx, PA_ColorSchema_ID, trxName)
    {
        if (PA_ColorSchema_ID == 0)
        {
            //	setName (null);
            //	setMark1Percent (50);
            //	setAD_PrintColor1_ID (102);		//	red
            //	setMark2Percent (100);
            //	setAD_PrintColor2_ID (113);		//	yellow
        }
    }	//	MColorSchema

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MColorSchema(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MColorSchema

    /// <summary>
    /// Set Default. Red (50) - Yellow (100) - Green.
    /// </summary>
    public void SetDefault()
    {
        Name = "Default";
        Mark1Percent = 50;
        AD_PrintColor1_ID = 102;		//	red
        Mark2Percent = 100;
        AD_PrintColor2_ID = 113;		//	yellow
        Mark3Percent = 9999;
        AD_PrintColor3_ID = 103;		//	green
    }	//	setDefault

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (Mark1Percent > Mark2Percent)
        {
            Mark1Percent = Mark2Percent;
        }

        if (Mark2Percent > Mark3Percent && Mark3Percent != 0)
        {
            Mark2Percent = Mark3Percent;
        }

        if (Mark3Percent > Mark4Percent && Mark4Percent != 0)
        {
            //	Java (lines 163-164): setMark4Percent(getMark4Percent()); a self-assignment with no effect. The local keeps
            //	the same generated-setter call without triggering C# CS1717 on the identical get/set variable.
            var mark4Percent = Mark4Percent;
            Mark4Percent = mark4Percent;
        }

        //
        return true;
    }	//	beforeSave

    /// <summary>
    /// Get Color.
    /// </summary>
    /// <param name="percent">percent.</param>
    /// <returns>color.</returns>
    public Rgb GetColor(int percent)
    {
        var adPrintColorId = 0;
        if (percent <= Mark1Percent || Mark2Percent == 0)
        {
            adPrintColorId = AD_PrintColor1_ID;
        }
        else if (percent <= Mark2Percent || Mark3Percent == 0)
        {
            adPrintColorId = AD_PrintColor2_ID;
        }
        else if (percent <= Mark3Percent || Mark4Percent == 0)
        {
            adPrintColorId = AD_PrintColor3_ID;
        }
        else
        {
            adPrintColorId = AD_PrintColor4_ID;
        }

        if (adPrintColorId == 0)
        {
            if (AD_PrintColor3_ID != 0)
            {
                adPrintColorId = AD_PrintColor3_ID;
            }
            else if (AD_PrintColor2_ID != 0)
            {
                adPrintColorId = AD_PrintColor2_ID;
            }
            else if (AD_PrintColor1_ID != 0)
            {
                adPrintColorId = AD_PrintColor1_ID;
            }
        }

        if (adPrintColorId == 0)
        {
            return Rgb.Black; //	Color.black
        }

        //
        var pc = MPrintColor.Get(GetCtx(), adPrintColorId);
        if (pc is not null)
        {
            return pc.GetColor();
        }

        return Rgb.Black;
    }	//	getColor

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MColorSchema[");
        sb.Append(GetID()).Append('-').Append(Name).Append(']');
        return sb.ToString();
    }	//	toString
}	//	MColorSchema
