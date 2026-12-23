using Compiere.Model.Documents;
using Compiere.Process;

namespace Adempiere.Process;

/// <summary>
/// Generated Process for (CreateProductEntriesInPriceList).
/// Port of <c>org.adempiere.process.CreateProductEntriesInPriceList</c> (58 Java lines, <c>org.adempiere.process</c>).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Stage6</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Stage6\**\*.cs</c> from compilation.</para>
/// <para>Line-for-line port: the same <c>prepare()</c> (delegating to the generated abstract), and the same
/// <c>doIt()</c> selection loop that loads-or-creates one <c>MProductPrice</c> per selection key, copies the price-list
/// version's organisation, reads the three selection values and saves.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>getSelectionKeys().stream().forEach(...)</c> → <c>foreach</c> over
/// <see cref="SvrProcess.GetSelectionKeys"/> (<c>null</c> treated as empty, as the <c>SvrProcess</c> remarks
/// document).</item>
/// <item><c>Optional.ofNullable(MProductPrice.get(...)).orElseGet(() -> new MProductPrice(...))</c> →
/// <c>?? new MProductPrice(...)</c>; the three-argument constructor <c>(ctx, M_PriceList_Version_ID, M_Product_ID,
/// trxName)</c> is the one Java's lambda calls.</item>
/// <item><c>productPrice.getM_PriceList_Version().getAD_Org_ID()</c> - the ported <c>MProductPrice</c> exposes the
/// getter-only generated column <c>M_PriceList_Version_ID</c> instead of a version object (see its type remarks), so the
/// version is loaded with <see cref="MPriceListVersion"/> and the same <c>getAD_Org_ID()</c> value is assigned. The
/// generated column <c>AD_Org_ID</c> is getter-only here, so the Java setter becomes
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> with the generated column-name constant.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> is not declared by the ported
/// <see cref="Compiere.Util.Env"/>, so the same zero is written as <see cref="decimal.Zero"/>.</item>
/// <item><c>getCtx/getRecord_ID/get_TrxName/saveEx/doIt</c> → the ported <c>SvrProcess</c>/<c>PO</c> members.</item>
/// </list>
/// </remarks>
public class CreateProductEntriesInPriceList : CreateProductEntriesInPriceListAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        foreach (var key in GetSelectionKeys() ?? [])
        {
            var productPrice = MProductPrice.Get(GetCtx(), GetRecord_ID(), key, Get_TrxName())
                               ?? new MProductPrice(GetCtx(), GetRecord_ID(), key, Get_TrxName());
            var priceListVersion = new MPriceListVersion(GetCtx(), productPrice.M_PriceList_Version_ID, Get_TrxName());
            productPrice.Set_ValueOfColumn(MProductPrice.COLUMNNAME_AD_Org_ID, priceListVersion.AD_Org_ID);
            decimal? priceList = GetSelectionAsBigDecimal(key, "PP_PriceList");
            decimal? priceStd = GetSelectionAsBigDecimal(key, "PP_PriceStd");
            decimal? priceLimit = GetSelectionAsBigDecimal(key, "PP_PriceLimit");

            productPrice.SetPrices(priceList ?? decimal.Zero,
                priceStd ?? decimal.Zero,
                priceLimit ?? decimal.Zero);
            productPrice.SaveEx();
        }   //  for all rows

        return "";
    }
}
