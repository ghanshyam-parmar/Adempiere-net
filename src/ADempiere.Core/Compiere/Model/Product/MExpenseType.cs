using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Expense type, each backed by a generated product.
/// Port of <c>org.compiere.model.MExpenseType</c>.
/// </summary>
public class MExpenseType : X_S_ExpenseType
{
    private MProduct? m_product;

    /// <summary>Loads an expense type by ID.</summary>
    public MExpenseType(IDictionary<string, object?> ctx, int sExpenseTypeId, string? trxName = null)
        : base(ctx, sExpenseTypeId, trxName)
    {
    }

    /// <summary>Creates an expense type from the current reader row.</summary>
    public MExpenseType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The product of the expense type, or <see langword="null"/>.</summary>
    public MProduct? GetProduct()
    {
        if (m_product is null)
        {
            var products = MProduct.Get(GetCtx(),
                "S_ExpenseType_ID=" + Get_ValueAsInt(GetColumnIndex("S_ExpenseType_ID")), Get_TrxName());
            if (products.Length > 0)
            {
                m_product = products[0];
            }
        }

        return m_product;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord)
        {
            if (Value is null || Value.Length == 0)
            {
                Value = Name;
            }

            m_product = new MProduct(this);
            return m_product.Save(Get_TrxName());
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        var prod = GetProduct();
        if (prod is not null && prod.SetExpenseType(this))
        {
            prod.Save(Get_TrxName());
        }

        return success;
    }
}
