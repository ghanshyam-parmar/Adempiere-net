using Adempiere.Core.Domains.Models;

namespace Compiere.Model.Core;

/// <summary>
/// Boolean accessors for the role's information-window permissions. Port of the <c>isAllow_Info_*</c>/<c>isShowAcct</c>
/// accessors that Java's <c>MRole</c> inherits from the generated <c>X_AD_Role</c>.
/// </summary>
/// <remarks>
/// The Adempiere code generator emits a <c>boolean isAllow_Info_X()</c> accessor next to every <c>Y</c>/<c>N</c> column; the
/// port's generated <c>X_AD_Role</c> only carries the string property (<c>Allow_Info_X</c>). Java's <c>MRole</c> and every
/// caller (<c>AMenu</c>, <c>APanel</c>) use the boolean form, so it is supplied here as a partial of the ported
/// <see cref="MRole"/> — the same mapping the generator would have produced:
/// <c>"Y".equals(get_Value("Allow_Info_X"))</c> → <c>Allow_Info_X == "Y"</c>. No new state is introduced.
/// </remarks>
public partial class MRole
{
    /// <summary>Permission to open the product info window (Java <c>isAllow_Info_Product</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_Product() => IsYes(Allow_Info_Product);

    /// <summary>Permission to open the business-partner info window (Java <c>isAllow_Info_BPartner</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_BPartner() => IsYes(Allow_Info_BPartner);

    /// <summary>Permission to open the account info window (Java <c>isAllow_Info_Account</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_Account() => IsYes(Allow_Info_Account);

    /// <summary>Permission to open the schedule info window (Java <c>isAllow_Info_Schedule</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_Schedule() => IsYes(Allow_Info_Schedule);

    /// <summary>Permission to open the MRP info window (Java <c>isAllow_Info_MRP</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_MRP() => IsYes(Allow_Info_MRP);

    /// <summary>Permission to open the CRP info window (Java <c>isAllow_Info_CRP</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_CRP() => IsYes(Allow_Info_CRP);

    /// <summary>Permission to open the order info window (Java <c>isAllow_Info_Order</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_Order() => IsYes(Allow_Info_Order);

    /// <summary>Permission to open the invoice info window (Java <c>isAllow_Info_Invoice</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_Invoice() => IsYes(Allow_Info_Invoice);

    /// <summary>Permission to open the receipt/shipment info window (Java <c>isAllow_Info_InOut</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_InOut() => IsYes(Allow_Info_InOut);

    /// <summary>Permission to open the payment info window (Java <c>isAllow_Info_Payment</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_Payment() => IsYes(Allow_Info_Payment);

    /// <summary>Permission to open the cash-journal info window (Java <c>isAllow_Info_CashJournal</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_CashJournal() => IsYes(Allow_Info_CashJournal);

    /// <summary>Permission to open the resource-assignment info window (Java <c>isAllow_Info_Resource</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_Resource() => IsYes(Allow_Info_Resource);

    /// <summary>Permission to open the asset info window (Java <c>isAllow_Info_Asset</c>).</summary>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public bool IsAllow_Info_Asset() => IsYes(Allow_Info_Asset);

    /// <summary>Java's <c>"Y".equals(value)</c> test for a generated <c>Y</c>/<c>N</c> column.</summary>
    /// <param name="value">the column value.</param>
    /// <returns><see langword="true"/> when it is <c>Y</c>.</returns>
    private static bool IsYes(string? value) => string.Equals(value, "Y", StringComparison.Ordinal);
}
