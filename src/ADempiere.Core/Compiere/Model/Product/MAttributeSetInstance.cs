using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Product attribute set instance — the lot/serial/guarantee data plus the attribute values of one product unit.
/// Port of <c>org.compiere.model.MAttributeSetInstance</c>.
/// </summary>
/// <remarks>
/// <para>
/// <c>MLot</c> and <c>MLotCtl</c> are not ported, so the members that create or resolve lots —
/// <c>getLot(boolean,int)</c>, <c>createLot(int)</c> and <c>setLot(String,int)</c> — are omitted. As a consequence
/// <see cref="Create"/> does not create a lot, although the Java method does.
/// </para>
/// <para>
/// Other substitutions: Java's inherited PO <c>log</c> becomes the private <c>s_log</c>; JDBC
/// <c>PreparedStatement</c> setter calls are folded into the parameter array of
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c>; <c>java.sql.Timestamp</c> maps to <see cref="DateTime"/> and
/// Java's <c>DateFormat</c> to <see cref="SimpleDateFormat"/>. Nullable annotations are adapted where Java relied on
/// runtime (N)PEs, e.g. <c>GetMAttributeSet()!</c>. C# field initializers run before the base constructor instead of
/// after it as in Java; that is harmless here because <c>DisplayType.GetDateFormat</c> only reads the ambient
/// <c>Env</c> context, not this instance.
/// </para>
/// <para>
/// Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's warnings-as-errors rule). <see cref="Create"/> needs <c>MProduct</c>, which is part of the same staged
/// closure and is not in the tree yet; it is kept as written and is the one known compile dependency that has to land
/// with it (<c>MProduct.AD_Client_ID</c>, <c>MProduct.M_AttributeSet_ID</c>).
/// </para>
/// </remarks>
public class MAttributeSetInstance : X_M_AttributeSetInstance
{
    /// <summary>Gets an attribute-set instance from its ID, or creates a new one from the product.</summary>
    /// <remarks>
    /// Java binds the product ID with <c>PreparedStatement.setInt</c> after preparing the statement; here the value is
    /// passed to <c>DB.PrepareStatement</c> directly.
    /// </remarks>
    public static MAttributeSetInstance? Get(IDictionary<string, object?> ctx, int mAttributeSetInstanceId,
        int mProductId)
    {
        MAttributeSetInstance? retValue = null;
        // Load instance if not 0.
        if (mAttributeSetInstanceId != 0)
        {
            s_log.Fine("From M_AttributeSetInstance_ID=" + mAttributeSetInstanceId);
            return new MAttributeSetInstance(ctx, mAttributeSetInstanceId, null);
        }

        // Get new from product.
        s_log.Fine("From M_Product_ID=" + mProductId);
        if (mProductId == 0)
        {
            return null;
        }

        const string Sql = "SELECT M_AttributeSet_ID, M_AttributeSetInstance_ID "
                           + "FROM M_Product "
                           + "WHERE M_Product_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [mProductId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                var mAttributeSetId = rs.GetInt32(0);
                // M_AttributeSetInstance_ID = rs.getInt(2); // needed?
                retValue = new MAttributeSetInstance(ctx, 0, mAttributeSetId, null);
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, Sql, ex);
            retValue = null;
        }

        return retValue;
    }

    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MAttributeSetInstance));

    /// <summary>Standard constructor.</summary>
    public MAttributeSetInstance(IDictionary<string, object?> ctx, int mAttributeSetInstanceId, string? trxName = null)
        : base(ctx, mAttributeSetInstanceId, trxName)
    {
        if (mAttributeSetInstanceId == 0)
        {
            // Java leaves this branch empty.
        }
    }

    /// <summary>Creates an attribute-set instance from the current reader row.</summary>
    public MAttributeSetInstance(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs,
        string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Standard constructor with an explicit attribute set.</summary>
    public MAttributeSetInstance(IDictionary<string, object?> ctx, int mAttributeSetInstanceId,
        int mAttributeSetId, string? trxName = null)
        : this(ctx, mAttributeSetInstanceId, trxName)
    {
        M_AttributeSet_ID = mAttributeSetId;
    }

    private MAttributeSet? m_mas;
    private readonly SimpleDateFormat m_dateFormat = DisplayType.GetDateFormat(DisplayType.Date);

    /// <summary>Sets the attribute set and its ID.</summary>
    public void SetMAttributeSet(MAttributeSet mas)
    {
        m_mas = mas;
        M_AttributeSet_ID = mas.M_AttributeSet_ID;
    }

    /// <summary>The attribute set, loaded on first use, or <see langword="null"/>.</summary>
    public MAttributeSet? GetMAttributeSet()
    {
        if (m_mas is null && M_AttributeSet_ID != 0)
        {
            m_mas = new MAttributeSet(GetCtx(), M_AttributeSet_ID, Get_TrxName());
        }

        return m_mas;
    }

    /// <summary>
    /// Sets the description from the instance attribute values, the serial number, the lot and the guarantee date.
    /// </summary>
    public void SetDescription()
    {
        // Make sure we have an attribute set.
        GetMAttributeSet();
        if (m_mas is null)
        {
            Description = "";
            return;
        }

        var sb = new System.Text.StringBuilder();

        // Instance attribute values.
        var attributes = m_mas.GetMAttributes(true);
        for (var i = 0; i < attributes.Length; i++)
        {
            var mai = attributes[i].GetMAttributeInstance(M_AttributeSetInstance_ID);
            if (mai is not null && mai.Value is not null)
            {
                if (sb.Length > 0)
                {
                    sb.Append("_");
                }

                sb.Append(mai.Value);
            }
        }

        // SerNo
        if (m_mas.IsSerNo == "Y" && SerNo is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append("_");
            }

            sb.Append(m_mas.GetSerNoCharStart()).Append(SerNo).Append(m_mas.GetSerNoCharEnd());
        }

        // Lot
        if (m_mas.IsLot == "Y" && Lot is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append("_");
            }

            sb.Append(m_mas.GetLotCharStart()).Append(Lot).Append(m_mas.GetLotCharEnd());
        }

        // GuaranteeDate
        var guaranteeDate = GuaranteeDate;
        if (m_mas.IsGuaranteeDate == "Y" && guaranteeDate is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append("_");
            }

            sb.Append(m_dateFormat.Format(guaranteeDate.Value));
        }

        // Product attribute values.
        attributes = m_mas.GetMAttributes(false);
        for (var i = 0; i < attributes.Length; i++)
        {
            var mai = attributes[i].GetMAttributeInstance(M_AttributeSetInstance_ID);
            if (mai is not null && mai.Value is not null)
            {
                if (sb.Length > 0)
                {
                    sb.Append("_");
                }

                sb.Append(mai.Value);
            }
        }

        Description = sb.ToString();
    }

    /// <summary>Gets the guarantee date, optionally calculating and setting it from the attribute set's days.</summary>
    public DateTime? GetGuaranteeDate(bool getNew)
    {
        if (getNew)
        {
            var days = GetMAttributeSet()!.GuaranteeDays;
            if (days > 0)
            {
                var ts = TimeUtil.AddDays(DateTime.Now, days);
                GuaranteeDate = ts;
            }
        }

        return GuaranteeDate;
    }

    /// <summary>Whether lots are excluded for the column's table.</summary>
    public bool IsExcludeLot(int adColumnId, bool isSoTrx)
    {
        GetMAttributeSet();
        if (m_mas is not null)
        {
            return m_mas.IsExcludeLot(adColumnId, isSoTrx);
        }

        return false;
    }

    /// <summary>Gets the serial number, optionally creating and setting a new one.</summary>
    public string? GetSerNo(bool getNew)
    {
        if (getNew)
        {
            var mSerNoCtlId = GetMAttributeSet()!.M_SerNoCtl_ID;
            if (mSerNoCtlId != 0)
            {
                var ctl = new MSerNoCtl(GetCtx(), mSerNoCtlId, Get_TrxName());
                SerNo = ctl.CreateSerNo();
            }
        }

        return SerNo;
    }

    /// <summary>Whether serial numbers are excluded for the column's table.</summary>
    public bool IsExcludeSerNo(int adColumnId, bool isSoTrx)
    {
        GetMAttributeSet();
        if (m_mas is not null)
        {
            return m_mas.IsExcludeSerNo(adColumnId, isSoTrx);
        }

        return false;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (base.AfterSave(newRecord, success))
        {
            if (newRecord && success)
            {
                // Use the ID as description when the description is empty.
                var desc = Description;
                if (desc is null || desc.Trim().Length == 0)
                {
                    Set_ValueNoCheck("Description", M_AttributeSetInstance_ID.ToString());
                    const string Sql = "UPDATE M_AttributeSetInstance SET Description = ? WHERE M_AttributeSetInstance_ID = ?";
                    var no = DB.ExecuteUpdateEx(Sql,
                        [M_AttributeSetInstance_ID.ToString(), M_AttributeSetInstance_ID],
                        Get_TrxName());
                    if (no <= 0)
                    {
                        s_log.Log(LogLevel.Severe, "Failed to update description.");
                        return false;
                    }
                }
            }

            return true;
        }

        return false;
    }

    /// <summary>Creates and saves a new attribute-set instance for a product.</summary>
    /// <remarks>
    /// The Java method also creates a lot (<c>asi.getLot(true, product.get_ID())</c>); that call is omitted because
    /// <c>MLot</c>/<c>MLotCtl</c> are not ported.
    /// </remarks>
    public static MAttributeSetInstance Create(IDictionary<string, object?> ctx, MProduct product, string? trxName)
    {
        var asi = new MAttributeSetInstance(ctx, 0, trxName);
        asi.SetClientOrg(product.AD_Client_ID, 0);
        asi.M_AttributeSet_ID = product.M_AttributeSet_ID;
        // Create new Lot, Serial# and Guarantee Date.
        if (asi.M_AttributeSet_ID > 0)
        {
            // asi.GetLot(true, product.GetID()); // omitted: MLot/MLotCtl not ported
            asi.GetSerNo(true);
            asi.GetGuaranteeDate(true);
        }

        //
        asi.SaveEx();
        return asi;
    }
}
