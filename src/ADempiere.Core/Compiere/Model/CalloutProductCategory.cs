namespace Compiere.Model;

/// <summary>
/// Product Category Callouts.
/// Line-for-line port of <c>org.compiere.model.CalloutProductCategory</c> (57 Java lines), Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere/Model/Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical
/// folder is shared by the <c>Compiere.Model</c>, <c>Adempiere.Model</c> and <c>Adempiere.Eevolution.Model</c> files of
/// this batch; the namespace (not the folder) follows the Java package.</para>
/// <para><b>Base class</b>: Java <c>extends CalloutEngine</c>; the ported <see cref="CalloutEngine"/> is the base, so
/// the inherited <see cref="CalloutEngine.Start"/> is the reflective entry point and <c>AD_Column.Callout</c>'s
/// <c>testForLoop</c> resolves to <see cref="TestForLoop"/> (Java lowerCamelCase -> port PascalCase).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><c>Integer productCategoryId = (Integer) mTab.getValue(...)</c> -> <c>as int?</c> followed by
/// <c>?? 0</c>; Java's explicit <c>Integer.valueOf(0)</c> fallback is that same coalesce. Reference types are never
/// unboxed through <c>.Value</c> in this port.</description></item>
/// <item><description><c>((Integer) value).intValue()</c> -> <c>value as int?</c> (the caller already proved
/// <c>value != null</c>); a non-integer tab value would use the <c>?? 0</c> fallback instead of Java's unboxing
/// failure.</description></item>
/// <item><description><c>new MProductCategory(ctx, id, null)</c> and
/// <c>pc.setM_Product_Category_Parent_ID(...)</c> are the ported <see cref="MProductCategory"/> constructor and the
/// generated <c>X_M_Product_Category.M_Product_Category_Parent_ID</c> property setter.</description></item>
/// <item><description><c>MProductCategory.COLUMNNAME_M_Product_Category_ID</c> is the generated constant inherited by
/// the ported model (same table/column name).</description></item>
/// </list>
/// </remarks>
public class CalloutProductCategory : CalloutEngine
{
    /// <summary>
    /// Loop detection of product category tree (Java <c>testForLoop</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="WindowNo">current Window No.</param>
    /// <param name="mTab">Grid Tab.</param>
    /// <param name="mField">Grid Field.</param>
    /// <param name="value">New Value.</param>
    /// <param name="oldValue">Old Value (unused by the Java body, as in Java).</param>
    /// <returns><c>""</c> or error message.</returns>
    public string TestForLoop(IDictionary<string, object?> ctx, int WindowNo, GridTab mTab, GridField mField,
        object? value, object? oldValue)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var productCategoryId = mTab.GetValue(MProductCategory.COLUMNNAME_M_Product_Category_ID) as int? ?? 0;
        if (productCategoryId > 0)
        {
            var pc = new MProductCategory(ctx, productCategoryId, null);
            pc.M_Product_Category_Parent_ID = value as int? ?? 0;
            if (pc.HasLoopInTree())
            {
                return "ProductCategoryLoopDetected";
            }
        }

        return "";
    }   //  testForLoop

}   //  CalloutProductCategory
