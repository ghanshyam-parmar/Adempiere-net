using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Payment Term Schedule Model.
/// Line-for-line port of <c>org.compiere.model.MPaySchedule</c> (127 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Properties</c> ->
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>; <c>getCtx()</c>/<c>get_TrxName()</c> ->
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>is_ValueChanged("...")</c> ->
/// <see cref="PO.Is_ValueChanged(string?)"/>; <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Env.ZERO</b>: <c>org.compiere.util.Env.ZERO</c> is not a member of the ported <see cref="Compiere.Util.Env"/>,
/// so the zero constant is <see cref="decimal.Zero"/> (same value).</para>
/// <para><b>Y/N flags</b>: <c>setIsValid(false)</c> is the generated <c>"Y"</c>/<c>"N"</c> string property
/// (<c>IsValid = "N"</c>), per the house rule.</para>
/// <para><b>Logger and parent validation</b>: Java uses the inherited <c>log</c>; the port declares its own
/// <see cref="CLogger"/>. The ported <see cref="MPaymentTerm.Validate"/> returns the Java validation message as a
/// <see cref="string"/> (Java returns void here), so the result is discarded exactly like Java's void call.</para>
/// </remarks>
public class MPaySchedule : X_C_PaySchedule
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MPaySchedule));

    /// <summary>Parent (Java's public <c>m_parent</c> field).</summary>
    public MPaymentTerm? m_parent;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_PaySchedule_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MPaySchedule(IDictionary<string, object?> ctx, int C_PaySchedule_ID, string? trxName)
        : base(ctx, C_PaySchedule_ID, trxName)
    {
        if (C_PaySchedule_ID == 0)
        {
            //	setC_PaymentTerm_ID (0);	//	Parent
            Percentage = decimal.Zero; //	setPercentage (Env.ZERO)
            Discount = decimal.Zero; //	setDiscount (Env.ZERO)
            DiscountDays = 0; //	setDiscountDays (0)
            GraceDays = 0; //	setGraceDays (0)
            NetDays = 0; //	setNetDays (0)
            IsValid = "N"; //	setIsValid (false)
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MPaySchedule(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Returns the parent.</summary>
    /// <returns>parent payment term.</returns>
    public MPaymentTerm? GetParent()
    {
        m_parent ??= new MPaymentTerm(GetCtx(), C_PaymentTerm_ID, Get_TrxName());
        return m_parent;
    }

    /// <summary>Sets the parent.</summary>
    /// <param name="parent">The parent to set.</param>
    public void SetParent(MPaymentTerm parent)
    {
        m_parent = parent;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Is_ValueChanged("Percentage") || Is_ValueChanged("IsActive"))
        {
            s_log.Fine("beforeSave");
            IsValid = "N"; //	setIsValid (false)
        }
        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord || Is_ValueChanged("Percentage") || Is_ValueChanged("IsActive"))
        {
            s_log.Fine("afterSave");
            GetParent();
            m_parent!.Validate(); //	Java: m_parent.validate () - the ported Validate returns the message
            m_parent.SaveEx();
        }
        return success;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return false;
        }
        GetParent();
        m_parent!.Validate();
        m_parent.SaveEx();
        return true;
    }
}
