using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Creates expense type products from a given range of expense account elements.
/// With all expense accounts from the chart of accounts added as expense type products, every vendor invoice can be
/// registered without having to register additional products.
/// FR 2619262.
/// Port of <c>org.adempiere.process.ExpenseTypesFromAccounts</c> (235 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into the compile-isolated staging folder <c>Adempiere\Process\Staging</c>, which is
/// excluded from <c>ADempiere.Core.csproj</c> compilation until integration.</para>
/// <para><b>Language mappings</b> (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>String</c> → <see cref="string"/>?; <c>BigDecimal</c> →
/// <see cref="decimal"/>; <c>TreeMap</c> → <see cref="SortedDictionary{TKey,TValue}"/> (same sorted, no-null-key
/// semantics); <c>List&lt;T&gt;</c> stays <see cref="List{T}"/>; <c>Iterator</c> loops → <c>foreach</c>;
/// <c>saveEx(get_TrxName())</c> → <see cref="PO.SaveEx(string?)"/>, <c>get_ID()</c> → <see cref="PO.GetID"/>.</para>
/// <para><b>Generated columns</b>: the Java <c>set*</c> calls of the generated rows are the generated property
/// setters here (<c>MProduct</c>, <c>MProductPrice</c>, <c>X_M_Product_Acct</c>). Columns that the generated rows expose
/// getter-only (<c>AD_Client_ID</c>, <c>AD_Org_ID</c>, <c>C_AcctSchema_ID</c> of <c>C_ValidCombination</c>) are written
/// through the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> with the generated column-name constant - the
/// same column write, not a cross-instance <c>Set_ValueNoCheck</c>. <c>MAccount.setAccount_ID</c> has the hand-written
/// <see cref="MAccount.SetAccount_ID(int)"/> and is used.</para>
/// <para><b>Generated setters → Y/N</b>: <c>setIsActive(true)</c>, <c>setIsStocked(false)</c>, <c>setIsPurchased(true)</c>,
/// <c>setIsSold(false)</c> become the <c>"Y"</c>/<c>"N"</c> generated column assignments (house Y/N rule).</para>
/// <para><b>Substitutions</b>: <c>Integer.valueOf(m_clientId)</c> → the <see cref="int"/> itself; Java's
/// <c>if (para[i].getParameter() == null); else if (...)</c> empty-then branch becomes an empty block followed by
/// <c>else if</c> (house rule forbids <c>if (x) ; else</c>); <c>Env.ZERO</c> is not declared by the ported
/// <see cref="Env"/>, so the same zero is <see cref="decimal.Zero"/>. The Java <c>MProduct product;</c> variable that is
/// reused for the map lookup and the new row becomes an <c>out var</c> per iteration (same single-variable behaviour).
/// <c>Query.first()</c> returns <c>null</c> in the port, and Java dereferences it unconditionally, so the result is taken
/// with the null-forgiving operator at the same failure point. <c>productMap.get(key)</c> /
/// <c>validCombMap.get(key)</c> → <see cref="SortedDictionary{TKey,TValue}.TryGetValue"/> with the same null test; Java's
/// <c>TreeMap</c> rejects a null key, so the product value is indexed with the null-forgiving operator.
/// </para>
/// <para><b>Nullability</b>: the two text parameters (<c>StartElement</c>, <c>EndElement</c>) are nullable
/// <see cref="string"/>? because a parameter can be absent; they are only consumed as query parameters.</para>
/// </remarks>
public class ExpenseTypesFromAccounts : SvrProcess
{
    /// <summary>Client of the price list.</summary>
    private int m_clientId;

    /// <summary>Accounting schema.</summary>
    private int m_acctSchemaId;

    /// <summary>Price list.</summary>
    private int m_priceListId;

    /// <summary>Product value prefix.</summary>
    private string m_productValuePrefix = "";

    /// <summary>Product value suffix.</summary>
    private string m_productValueSuffix = "";

    /// <summary>First account element value.</summary>
    private string? m_startElement;

    /// <summary>Last account element value.</summary>
    private string? m_endElement;

    /// <summary>Product category.</summary>
    private int m_productCategoryId;

    /// <summary>Tax category.</summary>
    private int m_taxCategoryId;

    /// <summary>Unit of measure.</summary>
    private int m_uomId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        // Get parameters
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("M_Product_Category_ID".Equals(name))
            {
                m_productCategoryId = para[i].GetParameterAsInt();
            }
            else if ("C_AcctSchema_ID".Equals(name))
            {
                m_acctSchemaId = para[i].GetParameterAsInt();
            }
            else if ("M_PriceList_ID".Equals(name))
            {
                m_priceListId = para[i].GetParameterAsInt();
            }
            else if ("C_UOM_ID".Equals(name))
            {
                m_uomId = para[i].GetParameterAsInt();
            }
            else if ("C_TaxCategory_ID".Equals(name))
            {
                m_taxCategoryId = para[i].GetParameterAsInt();
            }
            else if ("ProductValuePrefix".Equals(name))
            {
                m_productValuePrefix = para[i].GetParameter()!.ToString()!;
            }
            else if ("ProductValueSuffix".Equals(name))
            {
                m_productValueSuffix = para[i].GetParameter()!.ToString()!;
            }
            else if ("StartElement".Equals(name))
            {
                m_startElement = para[i].GetParameter()!.ToString();
            }
            else if ("EndElement".Equals(name))
            {
                m_endElement = para[i].GetParameter()!.ToString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <summary>
    /// Creates the expense type products of the account elements in range.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        // Fetch price list
        var priceList = new MPriceList(GetCtx(), m_priceListId, Get_TrxName());
        // Get current client id from price list since I for some reason can't read it from context.
        m_clientId = priceList.GetAD_Client_ID();

        // Get active price list version
        var pv = priceList.GetPriceListVersion(null);
        if (pv is null)
        {
            throw new Exception("Pricelist " + priceList.Name + " has no default version.");
        }

        // Read all existing applicable products into memory for quick comparison.
        var products = new Query(GetCtx(), I_M_Product.Table_Name, "ProductType=?", Get_TrxName())
            .SetParameters(MProduct.PRODUCTTYPE_ExpenseType)
            .List<MProduct>();

        var productMap = new SortedDictionary<string, MProduct>();
        foreach (var existingProduct in products)
        {
            productMap[existingProduct.Value!] = existingProduct;
        }

        // Read all existing valid combinations comparison
        var validCombs = new Query(
                GetCtx(),
                I_C_ValidCombination.Table_Name,
                "C_AcctSchema_ID=? and AD_Client_ID=? and AD_Org_ID=0",
                Get_TrxName())
            .SetParameters(m_acctSchemaId, m_clientId)
            .List<MAccount>();

        var validCombMap = new SortedDictionary<int, MAccount>();
        foreach (var existingValidComb in validCombs)
        {
            validCombMap[existingValidComb.Account_ID] = existingValidComb;
        }

        // Read all accounttypes that fit the given criteria.
        var result = new Query(
                GetCtx(),
                I_C_ElementValue.Table_Name,
                "AccountType=? and isSummary='N' and Value>=? and Value<=? and AD_Client_ID=?",
                Get_TrxName())
            .SetParameters(MElementValue.ACCOUNTTYPE_Expense, m_startElement, m_endElement, m_clientId)
            .List<MElementValue>();

        var zero = decimal.Zero;
        var addCount = 0;
        var skipCount = 0;

        foreach (var elem in result)
        {
            var expenseItemValue = m_productValuePrefix + elem.Value + m_productValueSuffix;
            // See if a product with this key already exists
            productMap.TryGetValue(expenseItemValue, out var product);
            if (product is null)
            {
                // Create a new product from the account element
                product = new MProduct(GetCtx(), 0, Get_TrxName());
                product.Set_ValueOfColumn(X_M_Product.COLUMNNAME_AD_Client_ID, m_clientId);
                product.Value = expenseItemValue;
                product.Name = elem.Name;
                product.Description = elem.Description;
                product.IsActive = "Y";
                product.ProductType = MProduct.PRODUCTTYPE_ExpenseType;
                product.M_Product_Category_ID = m_productCategoryId;
                product.C_UOM_ID = m_uomId;
                product.C_TaxCategory_ID = m_taxCategoryId;
                product.IsStocked = "N";
                product.IsPurchased = "Y";
                product.IsSold = "N";
                // Save the product
                product.SaveEx(Get_TrxName());

                // Add a zero product price to the price list so it shows up in the price list
                var priceRec = new MProductPrice(GetCtx(), pv.GetID(), product.GetID(), Get_TrxName());
                priceRec.Set_ValueOfColumn(X_M_ProductPrice.COLUMNNAME_AD_Client_ID, m_clientId);
                priceRec.SetPrices(zero, zero, zero);
                priceRec.SaveEx(Get_TrxName());

                // Set the revenue and expense accounting of the product to the given account element
                // Get the valid combination
                validCombMap.TryGetValue(elem.C_ElementValue_ID, out var validComb);
                if (validComb is null)
                {
                    // Create new valid combination
                    validComb = new MAccount(GetCtx(), 0, Get_TrxName());
                    validComb.Set_ValueOfColumn(X_C_ValidCombination.COLUMNNAME_AD_Client_ID, m_clientId);
                    validComb.Set_ValueOfColumn(X_C_ValidCombination.COLUMNNAME_AD_Org_ID, 0);
                    validComb.Alias = elem.Value;
                    validComb.SetAccount_ID(elem.GetID());
                    validComb.Set_ValueOfColumn(X_C_ValidCombination.COLUMNNAME_C_AcctSchema_ID, m_acctSchemaId);
                    validComb.SaveEx(Get_TrxName());
                }

                // TODO: It might be needed to make the accounting more specific, but the purpose
                // of the process now is to create general accounts so this is intentional.
                var productAcct = new Query(GetCtx(), I_M_Product_Acct.Table_Name,
                        "M_Product_ID=? and C_AcctSchema_ID=?", Get_TrxName())
                    .SetParameters(product.GetID(), m_acctSchemaId)
                    .First<X_M_Product_Acct>()!;
                productAcct.P_Expense_Acct = validComb.GetID();
                productAcct.P_Revenue_Acct = validComb.GetID();
                productAcct.SaveEx(Get_TrxName());

                addCount++;
            }
            else
            {
                skipCount++;
            }
        }

        var returnStr = addCount + " products added.";
        if (skipCount > 0)
        {
            returnStr += " " + skipCount + " products skipped.";
        }

        return returnStr;
    }
}
