using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Advertisement Model.
/// Line-for-line port of <c>org.compiere.model.MAdvertisement</c> (164 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.logging.Level</c> is not used here; the
/// generated <c>X_W_Advertisement</c> getters <c>getW_ClickCount_ID</c>/<c>getW_CounterCount_ID</c>/<c>getAD_User_ID</c>/
/// <c>getC_BPartner_ID</c> are the generated properties of the same names.</para>
/// <para><b>Absent dependency — <c>MClickCount(MAdvertisement)</c>:</b> the compiled <see cref="MClickCount"/> does not
/// declare Java's parent constructor <c>MClickCount(MAdvertisement ad)</c> (its own type remarks document that gap and
/// sanction writing the advertisement's values through the generated <see cref="X_W_ClickCount"/> properties).
/// <see cref="CreateClickCount"/> reproduces the three assignments of that Java constructor
/// (<c>Name = ad.Name</c>, <c>TargetURL = "#"</c>, <c>C_BPartner_ID = ad.C_BPartner_ID</c>).
/// Java's <c>MClickCount(MAdvertisement)</c> never links the new row back into
/// <c>W_Advertisement.W_ClickCount_ID</c>, so the quirk is preserved: <see cref="SetClickTargetURL"/> saves a click
/// count row that the column of this advertisement does not reference, and later <see cref="GetMClickCount"/> calls
/// still return <see langword="null"/> while <c>W_ClickCount_ID</c> is 0.</para>
/// <para><b>Compiled dependencies</b>: <see cref="MClickCount"/>, <see cref="MCounterCount"/>, <see cref="DB"/> and
/// <see cref="ValueNamePair"/> are all ported; <c>DB.getSQLValue</c> is <see cref="DB.GetSQLValue"/> (the
/// <see langword="null"/> transaction is passed exactly as in Java).</para>
/// <para><b>Omitted Java members</b>: <c>serialVersionUID</c> (no Java serialization). Java's commented-out default
/// block of the standard constructor is kept as a comment. No other member is omitted.</para>
/// <para><b>Rebase note:</b> this real class removes the <c>MAdvertisement</c> gaps documented in
/// <see cref="MClickCount"/> and <c>Compiere.Util.WebInfo</c>; those files were not edited by this port and can be
/// rebased onto it without changing persisted columns.</para>
/// </remarks>
public class MAdvertisement : X_W_Advertisement
{
    /// <summary>Click Count.</summary>
    private MClickCount? m_clickCount;

    /// <summary>Counter Count.</summary>
    private MCounterCount? m_counterCount;

    /// <summary>Sales Rep.</summary>
    private int m_SalesRep_ID;

    /// <summary>Default Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="W_Advertisement_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MAdvertisement(IDictionary<string, object?> ctx, int W_Advertisement_ID, string? trxName)
        : base(ctx, W_Advertisement_ID, trxName)
    {
        //	if (W_Advertisement_ID == 0)
        //	{
        //		setC_BPartner_ID (0);
        //		setIsSelfService (false);
        //		setName (null);
        //		setW_Advertisement_ID (0);
        //	}
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MAdvertisement(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get ClickCount.</summary>
    /// <returns>Click Count.</returns>
    public MClickCount? GetMClickCount()
    {
        if (W_ClickCount_ID == 0)
        {
            return null;
        }
        if (m_clickCount is null)
        {
            m_clickCount = new MClickCount(GetCtx(), W_ClickCount_ID, Get_TrxName());
        }
        return m_clickCount;
    }

    /// <summary>Get Click Target URL (from ClickCount).</summary>
    /// <returns>URL.</returns>
    public string? GetClickTargetURL()
    {
        GetMClickCount();
        if (m_clickCount is null)
        {
            return "-";
        }
        return m_clickCount.TargetURL;
    }

    /// <summary>Set Click Target URL (in ClickCount).</summary>
    /// <param name="TargetURL">url.</param>
    public void SetClickTargetURL(string? TargetURL)
    {
        GetMClickCount();
        if (m_clickCount is null)
        {
            m_clickCount = CreateClickCount();
        }
        if (m_clickCount is not null)
        {
            m_clickCount.TargetURL = TargetURL;
            m_clickCount.Save(Get_TrxName());
        }
    }

    /// <summary>Get Weekly Count.</summary>
    /// <returns>weekly count.</returns>
    public ValueNamePair[] GetClickCountWeek()
    {
        GetMClickCount();
        if (m_clickCount is null)
        {
            return [];
        }
        return m_clickCount.GetCountWeek();
    }

    /// <summary>Get CounterCount.</summary>
    /// <returns>Counter Count.</returns>
    public MCounterCount? GetMCounterCount()
    {
        if (W_CounterCount_ID == 0)
        {
            return null;
        }
        if (m_counterCount is null)
        {
            m_counterCount = new MCounterCount(GetCtx(), W_CounterCount_ID, Get_TrxName());
        }
        return m_counterCount;
    }

    /// <summary>Get Sales Rep ID. (AD_User_ID of oldest BP user).</summary>
    /// <returns>Sales Rep ID.</returns>
    public int GetSalesRep_ID()
    {
        if (m_SalesRep_ID == 0)
        {
            m_SalesRep_ID = AD_User_ID;
            if (m_SalesRep_ID == 0)
            {
                m_SalesRep_ID = DB.GetSQLValue(null,
                    "SELECT AD_User_ID FROM AD_User "
                    + "WHERE C_BPartner_ID=? AND IsActive='Y' ORDER BY AD_User_ID", C_BPartner_ID);
            }
        }
        return m_SalesRep_ID;
    }

    /// <summary>
    /// Reproduces Java's absent <c>MClickCount(MAdvertisement ad)</c> parent constructor: a new click count with this
    /// advertisement's name, the <c>"#"</c> target URL and its business partner.
    /// </summary>
    /// <returns>New, unsaved click count.</returns>
    private MClickCount CreateClickCount()
    {
        var clickCount = new MClickCount(GetCtx(), 0, Get_TrxName());
        clickCount.Name = Name;
        clickCount.TargetURL = "#";
        clickCount.C_BPartner_ID = C_BPartner_ID;
        return clickCount;
    }
}
