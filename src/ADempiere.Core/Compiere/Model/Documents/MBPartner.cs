using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Business partner model: template handling, contacts, locations, bank accounts, credit status and the accounting
/// records lifecycle.
/// Port of <c>org.compiere.model.MBPartner</c> (1,070 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>PreparedStatement</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c>.</description></item>
/// <item><description><c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>System.currentTimeMillis()</c> → <see cref="DateTime.Now"/>; <c>Env.ZERO</c> →
/// <c>0m</c> (the port's <c>Env</c> declares no <c>ZERO</c>).</description></item>
/// <item><description><c>MPOS</c> is not on disk: <see cref="GetTemplate(IDictionary{string, object}, int, int)"/>
/// reads the <c>C_POS</c> row generically with <c>MTable.GetPO</c> and the column names
/// <c>C_POS_ID</c>/<c>C_BPartnerCashTrx_ID</c>, exactly as Java would through <c>MPOS.get</c>.</description></item>
/// <item><description><c>MBPBankAccount</c> is not on disk: <see cref="GetBankAccounts(bool)"/> reads the
/// <c>C_BP_BankAccount</c> rows generically and returns them as <see cref="PO"/> instances instead of
/// <c>MBPBankAccount[]</c>.</description></item>
/// <item><description><c>MClientInfo.getC_BPartnerCashTrx()</c> is not emitted by the C# generator:
/// <see cref="GetBPartnerCashTrx"/> reads <c>AD_ClientInfo.C_BPartnerCashTrx_ID</c> and loads the partner by id (for id 0
/// that is an unsaved, empty partner, which is what Java's <c>MTable.getPO(0)</c> returns).</description></item>
/// <item><description><c>Query.firstOnly()</c> → <c>First&lt;T&gt;()</c>: the port does not enforce uniqueness.</description></item>
/// <item><description>The generated getters overridden by Java (<c>getM_PriceList_ID</c>, <c>getPO_PriceList_ID</c>,
/// <c>getM_DiscountSchema_ID</c>, <c>getPO_DiscountSchema_ID</c>) cannot be overridden in C#, so they become
/// <see cref="GetM_PriceList_ID"/>, <see cref="GetPO_PriceList_ID"/>, <see cref="GetM_DiscountSchema_ID"/> and
/// <see cref="GetPO_DiscountSchema_ID"/> (same convention as the MUser/MMailText ports). The generated properties keep
/// returning the raw column value, and <c>setBPGroup</c> is <see cref="SetBPGroup"/>.</description></item>
/// <item><description>The <c>SOCREDITSTATUS_*</c> reference-list constants live in Java's <c>X_C_BPartner</c>; the C#
/// generator does not emit reference-list constants, so they are declared here with the Java values.</description></item>
/// <item><description><c>m_TotalOpenBalanceSet</c> is assigned but never read in Java, so it is omitted (unused field).
/// Java's <c>setClientOrg(int, int)</c> only forwards to <c>super</c>, so the inherited
/// <c>PO.SetClientOrg(int, int)</c> is used instead of a hiding method.</description></item>
/// <item><description><c>Integer</c> fields → <see cref="int"/>?; nullable reads use pattern matching instead of
/// <c>.Value</c>. <c>serialVersionUID</c> is omitted (no Java serialization in .NET).</description></item>
/// </list>
/// </remarks>
public class MBPartner : X_C_BPartner
{
    /// <summary>Credit status: stop.</summary>
    public const string SOCREDITSTATUS_CreditStop = "S";

    /// <summary>Credit status: hold.</summary>
    public const string SOCREDITSTATUS_CreditHold = "H";

    /// <summary>Credit status: watch.</summary>
    public const string SOCREDITSTATUS_CreditWatch = "W";

    /// <summary>Credit status: no credit check.</summary>
    public const string SOCREDITSTATUS_NoCreditCheck = "X";

    /// <summary>Credit status: OK.</summary>
    public const string SOCREDITSTATUS_CreditOK = "O";

    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MBPartner));

    /// <summary>Users.</summary>
    private MUser[]? m_contacts;

    /// <summary>Addresses.</summary>
    private MBPartnerLocation[]? m_locations;

    /// <summary>BP bank accounts.</summary>
    private PO[]? m_accounts;

    /// <summary>Primary address.</summary>
    private int? m_primaryC_BPartner_Location_ID;

    /// <summary>Primary user.</summary>
    private int? m_primaryAD_User_ID;

    /// <summary>BP group.</summary>
    private MBPGroup? m_group;

    /// <summary>
    /// Gets the template from the POS, falling back to the client template when the POS has none.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="clientId">Client.</param>
    /// <param name="posId">POS terminal.</param>
    /// <returns>The cleaned template business partner (never <see langword="null"/>).</returns>
    public static MBPartner GetTemplate(IDictionary<string, object?> ctx, int clientId, int posId)
    {
        //	MPOS is not on disk: read the C_POS row generically (see the type remarks).
        var pos = MTable.Get(ctx, I_C_POS.Table_Name)?.GetPO(posId, null);
        //	Validate
        if (pos is not null
            && pos.Get_ValueAsInt(pos.GetColumnIndex(I_C_POS.COLUMNNAME_C_POS_ID)) != 0)
        {
            var cashTrxId = pos.Get_ValueAsInt(pos.GetColumnIndex(I_C_POS.COLUMNNAME_C_BPartnerCashTrx_ID));
            if (cashTrxId != 0)
            {
                var template = Get(ctx, cashTrxId);
                return CleanBPartner(ctx, template);
            }
        }

        //	Return from Client
        return GetTemplate(ctx, clientId);
    }

    /// <summary>
    /// Gets an empty template business partner.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adClientId">Client.</param>
    /// <returns>Template business partner.</returns>
    public static MBPartner GetTemplate(IDictionary<string, object?> ctx, int adClientId)
    {
        var template = GetBPartnerCashTrx(ctx, adClientId);
        return CleanBPartner(ctx, template);
    }

    /// <summary>
    /// Gets a clean business partner.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="source">Source partner, or <see langword="null"/>.</param>
    /// <returns>The cleaned partner (never <see langword="null"/>).</returns>
    private static MBPartner CleanBPartner(IDictionary<string, object?> ctx, MBPartner? source)
    {
        if (source is null)
        {
            source = new MBPartner(ctx, 0, null);
        }

        //	Reset (Java uses set_ValueNoCheck on another instance; the public equivalent is used here).
        source.Set_ValueOfColumn("C_BPartner_ID", 0);
        source.TaxID = "";
        source.Value = "";
        source.Name = "";
        source.Name2 = null;
        source.DUNS = "";
        source.FirstSale = null;
        //
        source.SO_CreditLimit = 0m;
        source.Set_ValueOfColumn("SO_CreditUsed", 0m);
        source.TotalOpenBalance = 0m;
        //	s_template.setRating(null);
        //
        source.ActualLifeTimeValue = 0m;
        source.PotentialLifeTimeValue = 0m;
        source.AcqusitionCost = 0m;
        source.ShareOfCustomer = 0;
        source.SalesVolume = 0;
        // Reset Created, Updated to current system time ( teo_sarca )
        var ts = DateTime.Now;
        source.Set_ValueOfColumn("Created", ts);
        source.Set_ValueOfColumn("Updated", ts);
        //	Return
        return source;
    }

    /// <summary>
    /// Gets the cash transaction business partner of a client.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adClientId">Client.</param>
    /// <returns>Cash transaction business partner, or <see langword="null"/>.</returns>
    public static MBPartner? GetBPartnerCashTrx(IDictionary<string, object?> ctx, int adClientId)
    {
        //	MClientInfo.getC_BPartnerCashTrx() is not emitted by the generator: load by the id column.
        var retValue = new MBPartner(ctx, MClientInfo.Get(ctx, adClientId).C_BPartnerCashTrx_ID, null);
        if (retValue is null)
        {
            s_log.Severe("Not found for AD_Client_ID=" + adClientId);
        }

        return retValue;
    }

    /// <summary>
    /// Gets the business partner with a value.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="value">Value.</param>
    /// <returns>Business partner, or <see langword="null"/>.</returns>
    public static MBPartner? Get(IDictionary<string, object?> ctx, string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        const string whereClause = "Value=? AND AD_Client_ID=?";
        return new Query(ctx, I_C_BPartner.Table_Name, whereClause, null)
            .SetParameters(value, Env.GetAD_Client_ID(ctx))
            .First<MBPartner>();
    }

    /// <summary>
    /// Convenience alias of the string overload <see cref="Get(IDictionary{string, object}, string)"/>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="value">Value.</param>
    /// <returns>Business partner, or <see langword="null"/>.</returns>
    public static MBPartner? GetByValue(IDictionary<string, object?> ctx, string? value) => Get(ctx, value);

    /// <summary>
    /// Gets the business partner with the id.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBPartnerId">Business partner.</param>
    /// <returns>Business partner, or <see langword="null"/>.</returns>
    public static MBPartner? Get(IDictionary<string, object?> ctx, int cBPartnerId)
    {
        const string whereClause = "C_BPartner_ID=? AND AD_Client_ID=?";
        return new Query(ctx, I_C_BPartner.Table_Name, whereClause, null)
            .SetParameters(cBPartnerId, Env.GetAD_Client_ID(ctx))
            .First<MBPartner>();
    }

    /// <summary>
    /// Gets the not invoiced shipment value.
    /// </summary>
    /// <param name="cBPartnerId">Business partner.</param>
    /// <returns>Value in accounting currency, or <see langword="null"/>.</returns>
    public static decimal? GetNotInvoicedAmt(int cBPartnerId)
    {
        decimal? retValue = null;
        var sql = "SELECT COALESCE(SUM(COALESCE("
                  + "currencyBase((ol.QtyDelivered-ol.QtyInvoiced)*ol.PriceActual,o.C_Currency_ID,o.DateOrdered, o.AD_Client_ID,o.AD_Org_ID) ,0)),0) "
                  + "FROM C_OrderLine ol"
                  + " INNER JOIN C_Order o ON (ol.C_Order_ID=o.C_Order_ID) "
                  + "WHERE o.IsSOTrx='Y' AND Bill_BPartner_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [cBPartnerId]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                retValue = reader.IsDBNull(0) ? null : reader.GetDecimal(0);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        return retValue;
    }

    /// <summary>
    /// Creates a new business partner from the template.
    /// </summary>
    /// <param name="ctx">Context.</param>
    public MBPartner(IDictionary<string, object?> ctx)
        : this(ctx, -1, null)
    {
    }

    /// <summary>
    /// Loads the business partner from the current reader row.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MBPartner(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Default constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBPartnerId">Business partner, or 0, or -1 (load from template).</param>
    /// <param name="trxName">Transaction.</param>
    public MBPartner(IDictionary<string, object?> ctx, int cBPartnerId, string? trxName)
        : base(ctx, cBPartnerId, trxName)
    {
        //
        if (cBPartnerId == -1)
        {
            InitTemplate(Env.GetContextAsInt(ctx, "AD_Client_ID"));
            cBPartnerId = 0;
        }

        if (cBPartnerId == 0)
        {
            //	setValue ("");
            //	setName ("");
            //	setName2 (null);
            //	setDUNS("");
            //
            IsCustomer = "Y";
            IsProspect = "Y";
            //
            SendEMail = "N";
            IsOneTime = "N";
            IsVendor = "N";
            IsSummary = "N";
            IsEmployee = "N";
            IsSalesRep = "N";
            IsTaxExempt = "N";
            IsPOTaxExempt = "N";
            IsDiscountPrinted = "N";
            //
            SO_CreditLimit = 0m;
            Set_ValueNoCheck("SO_CreditUsed", 0m);
            TotalOpenBalance = 0m;
            SOCreditStatus = SOCREDITSTATUS_NoCreditCheck;
            //
            FirstSale = null;
            ActualLifeTimeValue = 0m;
            PotentialLifeTimeValue = 0m;
            AcqusitionCost = 0m;
            ShareOfCustomer = 0;
            SalesVolume = 0;
        }

        s_log.Fine(ToString());
    }

    /// <summary>
    /// Import constructor.
    /// </summary>
    /// <param name="impBP">Import record.</param>
    public MBPartner(X_I_BPartner impBP)
        : this(impBP.GetCtx(), 0, impBP.Get_TrxName())
    {
        SetClientOrg(impBP);
        Set_ValueNoCheck("UpdatedBy", impBP.UpdatedBy);
        //
        var value = impBP.Value;
        if (string.IsNullOrEmpty(value))
        {
            value = impBP.EMail;
        }

        if (string.IsNullOrEmpty(value))
        {
            value = impBP.ContactName;
        }

        Value = value;
        var name = impBP.Name;
        if (string.IsNullOrEmpty(name))
        {
            name = impBP.ContactName;
        }

        if (string.IsNullOrEmpty(name))
        {
            name = impBP.EMail;
        }

        Name = name;
        Name2 = impBP.Name2;
        Description = impBP.Description;
        //	setHelp(impBP.getHelp());
        DUNS = impBP.DUNS;
        TaxID = impBP.TaxID;
        NAICS = impBP.NAICS;
        C_BP_Group_ID = impBP.C_BP_Group_ID;
        //	Employee values
        Birthday = impBP.Birthday;
        FathersName = impBP.FathersName;
        BloodGroup = impBP.BloodGroup;
        //	setPlaceOfBirth(impBP.getPlaceOfBirth()); //todo : Need be impleented setPlaceOfBirth_ID(impBP.getPlaceOfBirth_ID());

        Gender = impBP.Gender;
        //	Se
    }

    /// <summary>
    /// Loads the default business partner of the client.
    /// </summary>
    /// <param name="adClientId">Client.</param>
    /// <returns><see langword="true"/> when loaded.</returns>
    private bool InitTemplate(int adClientId)
    {
        if (adClientId == 0)
        {
            throw new ArgumentException("Client_ID=0");
        }

        var success = true;
        const string sql = "SELECT * FROM C_BPartner "
                           + "WHERE C_BPartner_ID IN (SELECT C_BPartnerCashTrx_ID FROM AD_ClientInfo WHERE AD_Client_ID=?)";
        try
        {
            using var statement = DB.PrepareStatement(sql, [adClientId]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                success = Load(reader);
            }
            else
            {
                Load(0, null);
                success = false;
                s_log.Severe("None found");
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        SetStandardDefaults();
        //	Reset
        Set_ValueNoCheck("C_BPartner_ID", 0);
        Value = "";
        Name = "";
        Name2 = null;
        return success;
    }

    /// <summary>
    /// Gets all contacts.
    /// </summary>
    /// <param name="reload">Whether the users are requeried.</param>
    /// <returns>Contacts.</returns>
    public MUser[] GetContacts(bool reload)
    {
        //	Java: if (reload || m_contacts == null || m_contacts.length == 0) requery; else return m_contacts.
        if (!reload && m_contacts is not null && m_contacts.Length != 0)
        {
            return m_contacts;
        }

        var list = new List<MUser>();
        const string sql = "SELECT * FROM AD_User WHERE C_BPartner_ID=? ORDER BY AD_User_ID";
        try
        {
            using var statement = DB.PrepareStatement(sql, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MUser(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        m_contacts = [.. list];
        return m_contacts;
    }

    /// <summary>
    /// Gets the specified or first contact.
    /// </summary>
    /// <param name="adUserId">Optional user.</param>
    /// <returns>Contact, or <see langword="null"/>.</returns>
    public MUser? GetContact(int adUserId)
    {
        var users = GetContacts(false);
        if (users.Length == 0)
        {
            return null;
        }

        for (var i = 0; adUserId != 0 && i < users.Length; i++)
        {
            if (users[i].AD_User_ID == adUserId)
            {
                return users[i];
            }
        }

        return users[0];
    }

    /// <summary>
    /// Gets all locations (only active ones).
    /// </summary>
    /// <param name="reload">Whether the locations are requeried.</param>
    /// <returns>Locations.</returns>
    public MBPartnerLocation[] GetLocations(bool reload)
    {
        //	Java: if (reload || m_locations == null || m_locations.length == 0) requery; else return m_locations.
        if (!reload && m_locations is not null && m_locations.Length != 0)
        {
            return m_locations;
        }

        var list = new List<MBPartnerLocation>();
        const string sql = "SELECT * FROM C_BPartner_Location WHERE C_BPartner_ID=? AND IsActive='Y'"
                           + " ORDER BY C_BPartner_Location_ID";
        try
        {
            using var statement = DB.PrepareStatement(sql, [C_BPartner_ID]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MBPartnerLocation(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        m_locations = [.. list];
        return m_locations;
    }

    /// <summary>
    /// Gets the explicit or first billing location.
    /// </summary>
    /// <param name="cBPartnerLocationId">Optional explicit location.</param>
    /// <returns>Location, or <see langword="null"/>.</returns>
    public MBPartnerLocation? GetLocation(int cBPartnerLocationId)
    {
        var locations = GetLocations(false);
        if (locations.Length == 0)
        {
            return null;
        }

        MBPartnerLocation? retValue = null;
        for (var i = 0; i < locations.Length; i++)
        {
            if (locations[i].C_BPartner_Location_ID == cBPartnerLocationId)
            {
                return locations[i];
            }

            if (retValue is null && locations[i].IsBillTo == "Y")
            {
                retValue = locations[i];
            }
        }

        if (retValue is null)
        {
            return locations[0];
        }

        return retValue;
    }

    /// <summary>
    /// Gets the bank accounts.
    /// </summary>
    /// <param name="requery">Whether the bank accounts are requeried.</param>
    /// <returns>Bank accounts (read generically, see the type remarks).</returns>
    public PO[] GetBankAccounts(bool requery)
    {
        //	Java: m_accounts != null && m_accounts.length >= 0 && !requery -- the length test is always true.
        if (m_accounts is not null && !requery)
        {
            return m_accounts;
        }

        var list = new List<PO>();
        const string sql = "SELECT * FROM C_BP_BankAccount WHERE C_BPartner_ID=? AND IsActive='Y'";
        try
        {
            var table = MTable.Get(GetCtx(), I_C_BP_BankAccount.Table_Name);
            using var statement = DB.PrepareStatement(sql, [C_BPartner_ID], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var account = table?.GetPO(reader, Get_TrxName());
                if (account is not null)
                {
                    list.Add(account);
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        m_accounts = [.. list];
        return m_accounts;
    }

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MBPartner[ID=")
            .Append(GetID())
            .Append(",Value=").Append(Value)
            .Append(",Name=").Append(Name)
            .Append(",Open=").Append(TotalOpenBalance)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Sets the linked organization (button column).
    /// </summary>
    /// <param name="adOrgBpId">Linked organization.</param>
    public void SetAD_OrgBP_ID(int adOrgBpId)
    {
        if (adOrgBpId == 0)
        {
            AD_OrgBP_ID = null;
        }
        else
        {
            AD_OrgBP_ID = adOrgBpId.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// Gets the linked organization.
    /// </summary>
    /// <returns><c>AD_Org_ID</c> when the business partner is another organization, otherwise 0.</returns>
    public int GetAD_OrgBP_ID_Int()
    {
        var org = AD_OrgBP_ID;
        if (org is null)
        {
            return 0;
        }

        var adOrgBpId = 0;
        try
        {
            adOrgBpId = int.Parse(org, CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, org, ex);
        }

        return adOrgBpId;
    }

    /// <summary>
    /// Gets the primary <c>C_BPartner_Location_ID</c>.
    /// </summary>
    /// <returns>The id, or 0.</returns>
    public int GetPrimaryC_BPartner_Location_ID()
    {
        if (m_primaryC_BPartner_Location_ID is null)
        {
            var locations = GetLocations(false);
            for (var i = 0; m_primaryC_BPartner_Location_ID is null && i < locations.Length; i++)
            {
                if (locations[i].IsBillTo == "Y")
                {
                    SetPrimaryC_BPartner_Location_ID(locations[i].C_BPartner_Location_ID);
                    break;
                }
            }

            //	get first
            if (m_primaryC_BPartner_Location_ID is null && locations.Length > 0)
            {
                SetPrimaryC_BPartner_Location_ID(locations[0].C_BPartner_Location_ID);
            }
        }

        return m_primaryC_BPartner_Location_ID ?? 0;
    }

    /// <summary>
    /// Gets the primary <c>C_BPartner_Location</c>.
    /// </summary>
    /// <returns>The location, or <see langword="null"/>.</returns>
    public MBPartnerLocation? GetPrimaryC_BPartner_Location()
    {
        if (m_primaryC_BPartner_Location_ID is null)
        {
            m_primaryC_BPartner_Location_ID = GetPrimaryC_BPartner_Location_ID();
        }

        if (m_primaryC_BPartner_Location_ID is not int primaryC_BPartnerLocationId)
        {
            return null;
        }

        return new MBPartnerLocation(GetCtx(), primaryC_BPartnerLocationId, null);
    }

    /// <summary>
    /// Gets the primary <c>AD_User_ID</c>.
    /// </summary>
    /// <returns>The id, or 0.</returns>
    public int GetPrimaryAD_User_ID()
    {
        if (m_primaryAD_User_ID is null)
        {
            var users = GetContacts(false);
            if (m_primaryAD_User_ID is null && users.Length > 0)
            {
                SetPrimaryAD_User_ID(users[0].AD_User_ID);
            }
        }

        return m_primaryAD_User_ID ?? 0;
    }

    /// <summary>
    /// Sets the primary <c>C_BPartner_Location_ID</c>.
    /// </summary>
    /// <param name="cBPartnerLocationId">Id.</param>
    public void SetPrimaryC_BPartner_Location_ID(int cBPartnerLocationId)
    {
        m_primaryC_BPartner_Location_ID = cBPartnerLocationId;
    }

    /// <summary>
    /// Sets the primary <c>AD_User_ID</c>.
    /// </summary>
    /// <param name="adUserId">Id.</param>
    public void SetPrimaryAD_User_ID(int adUserId)
    {
        m_primaryAD_User_ID = adUserId;
    }

    /// <summary>
    /// Calculates the total open balance and <c>SO_CreditUsed</c> (includes drafted invoices).
    /// </summary>
    public void SetTotalOpenBalance()
    {
        decimal? soCreditUsed = null;
        decimal? totalOpenBalance = null;
        //AZ Goodwill -> BF2041226 : only count completed/closed docs.
        var sql = "SELECT "
                  //	SO Credit Used
                  + "COALESCE((SELECT SUM(currencyBase(invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID),i.C_Currency_ID,i.DateInvoiced, i.AD_Client_ID,i.AD_Org_ID)) FROM C_Invoice_v i "
                  + "WHERE i.C_BPartner_ID=bp.C_BPartner_ID AND i.IsSOTrx='Y' AND i.IsPaid='N' AND i.DocStatus IN ('CO','CL')),0), "
                  //	Balance (incl. unallocated payments)
                  + "COALESCE((SELECT SUM(currencyBase(invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID),i.C_Currency_ID,i.DateInvoiced, i.AD_Client_ID,i.AD_Org_ID)*i.MultiplierAP) FROM C_Invoice_v i "
                  + "WHERE i.C_BPartner_ID=bp.C_BPartner_ID AND i.IsPaid='N' AND i.DocStatus IN ('CO','CL')),0) - "
                  + "COALESCE((SELECT SUM(currencyBase(Paymentavailable(p.C_Payment_ID),p.C_Currency_ID,p.DateTrx,p.AD_Client_ID,p.AD_Org_ID)) FROM C_Payment_v p "
                  + "WHERE p.C_BPartner_ID=bp.C_BPartner_ID AND p.IsAllocated='N'"
                  + " AND p.C_Charge_ID IS NULL AND p.DocStatus IN ('CO','CL')),0) "
                  + "FROM C_BPartner bp "
                  + "WHERE C_BPartner_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [C_BPartner_ID]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                soCreditUsed = reader.IsDBNull(0) ? null : reader.GetDecimal(0);
                totalOpenBalance = reader.IsDBNull(1) ? null : reader.GetDecimal(1);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        //
        if (soCreditUsed is decimal creditUsed)
        {
            Set_ValueNoCheck("SO_CreditUsed", creditUsed);
        }

        if (totalOpenBalance is decimal openBalance)
        {
            TotalOpenBalance = openBalance;
        }

        SetSOCreditStatus();
    }

    /// <summary>
    /// Sets the actual life time value from the database.
    /// </summary>
    public void SetActualLifeTimeValue()
    {
        decimal? actualLifeTimeValue = null;
        //AZ Goodwill -> BF2041226 : only count completed/closed docs.
        const string sql = "SELECT "
                           + "COALESCE ((SELECT SUM(currencyBase(i.GrandTotal,i.C_Currency_ID,i.DateInvoiced, i.AD_Client_ID,i.AD_Org_ID)) FROM C_Invoice_v i "
                           + "WHERE i.C_BPartner_ID=bp.C_BPartner_ID AND i.IsSOTrx='Y' AND i.DocStatus IN ('CO','CL')),0) "
                           + "FROM C_BPartner bp "
                           + "WHERE C_BPartner_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [C_BPartner_ID]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                actualLifeTimeValue = reader.IsDBNull(0) ? null : reader.GetDecimal(0);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (actualLifeTimeValue is decimal value)
        {
            ActualLifeTimeValue = value;
        }
    }

    /// <summary>
    /// Gets the total open balance.
    /// </summary>
    /// <param name="calculate">Whether a zero balance is calculated first.</param>
    /// <returns>Open balance.</returns>
    public decimal? GetTotalOpenBalance(bool calculate)
    {
        if ((TotalOpenBalance ?? 0m) == 0m && calculate)
        {
            SetTotalOpenBalance();
        }

        return TotalOpenBalance;
    }

    /// <summary>
    /// Sets the credit status.
    /// </summary>
    public void SetSOCreditStatus()
    {
        //	Java reads a nullable BigDecimal here (NPE on null); the port treats a null limit as zero.
        var creditLimit = SO_CreditLimit ?? 0m;
        //	Nothing to do
        if (SOCREDITSTATUS_NoCreditCheck == SOCreditStatus
            || SOCREDITSTATUS_CreditStop == SOCreditStatus
            || creditLimit == 0m)
        {
            return;
        }

        //	Above Credit Limit
        var totalOpenBalance = TotalOpenBalance ?? 0m;
        if (creditLimit < totalOpenBalance)
        {
            SOCreditStatus = SOCREDITSTATUS_CreditHold;
        }
        else
        {
            //	Above Watch Limit
            var watchAmt = creditLimit * GetCreditWatchRatio();
            SOCreditStatus = watchAmt < totalOpenBalance
                ? SOCREDITSTATUS_CreditWatch
                : SOCREDITSTATUS_CreditOK;
        }
    }

    /// <summary>
    /// Gets the credit status with an additional amount.
    /// </summary>
    /// <param name="additionalAmt">Additional amount in accounting currency.</param>
    /// <returns>Simulated credit status.</returns>
    public string? GetSOCreditStatus(decimal? additionalAmt)
    {
        if (additionalAmt is not decimal addAmt || addAmt == 0m)
        {
            return SOCreditStatus;
        }

        //
        var creditLimit = SO_CreditLimit ?? 0m;
        //	Nothing to do
        if (SOCREDITSTATUS_NoCreditCheck == SOCreditStatus
            || SOCREDITSTATUS_CreditStop == SOCreditStatus
            || creditLimit == 0m)
        {
            return SOCreditStatus;
        }

        //	Above (reduced) Credit Limit
        creditLimit -= addAmt;
        var totalOpenBalance = TotalOpenBalance ?? 0m;
        if (creditLimit < totalOpenBalance)
        {
            return SOCREDITSTATUS_CreditHold;
        }

        //	Above Watch Limit
        var watchAmt = creditLimit * GetCreditWatchRatio();
        if (watchAmt < totalOpenBalance)
        {
            return SOCREDITSTATUS_CreditWatch;
        }

        //	is OK
        return SOCREDITSTATUS_CreditOK;
    }

    /// <summary>
    /// Gets the credit watch ratio.
    /// </summary>
    /// <returns>BP group ratio, or 0.9 when unset.</returns>
    public decimal GetCreditWatchRatio()
    {
        //	Java dereferences the group (NPE when missing); the port keeps that contract.
        return GetBPGroup()!.GetCreditWatchRatio();
    }

    /// <summary>
    /// Whether the credit status is stop or hold.
    /// </summary>
    /// <returns><see langword="true"/> when stop or hold.</returns>
    public bool IsCreditStopHold()
    {
        var status = SOCreditStatus;
        return SOCREDITSTATUS_CreditStop == status
               || SOCREDITSTATUS_CreditHold == status;
    }

    /// <summary>
    /// Sets the total open balance.
    /// </summary>
    /// <param name="totalOpenBalance">Total open balance.</param>
    public void SetTotalOpenBalance(decimal? totalOpenBalance)
    {
        //	Java also clears m_TotalOpenBalanceSet here; that field is never read and is omitted in the port.
        TotalOpenBalance = totalOpenBalance;
    }

    /// <summary>
    /// Gets the BP group.
    /// </summary>
    /// <returns>Group, or <see langword="null"/>.</returns>
    public MBPGroup? GetBPGroup()
    {
        if (m_group is null)
        {
            if (C_BP_Group_ID == 0)
            {
                m_group = MBPGroup.GetDefault(GetCtx());
            }
            else
            {
                m_group = MBPGroup.Get(GetCtx(), C_BP_Group_ID, Get_TrxName());
            }
        }

        return m_group;
    }

    /// <summary>
    /// Sets the BP group.
    /// </summary>
    /// <param name="group">Group.</param>
    public void SetBPGroup(MBPGroup? group)
    {
        m_group = group;
        if (group is null)
        {
            return;
        }

        C_BP_Group_ID = group.C_BP_Group_ID;
        if (group.C_Dunning_ID != 0)
        {
            C_Dunning_ID = group.C_Dunning_ID;
        }

        if (group.M_PriceList_ID != 0)
        {
            M_PriceList_ID = group.M_PriceList_ID;
        }

        if (group.PO_PriceList_ID != 0)
        {
            PO_PriceList_ID = group.PO_PriceList_ID;
        }

        if (group.M_DiscountSchema_ID != 0)
        {
            M_DiscountSchema_ID = group.M_DiscountSchema_ID;
        }

        if (group.PO_DiscountSchema_ID != 0)
        {
            PO_DiscountSchema_ID = group.PO_DiscountSchema_ID;
        }
    }

    /// <summary>
    /// Gets the price list, falling back to the BP group.
    /// </summary>
    /// <returns>Price list id.</returns>
    public int GetM_PriceList_ID()
    {
        var ii = M_PriceList_ID;
        if (ii == 0)
        {
            ii = GetBPGroup()!.M_PriceList_ID;
        }

        return ii;
    }

    /// <summary>
    /// Gets the purchase price list, falling back to the BP group.
    /// </summary>
    /// <returns>Price list id.</returns>
    public int GetPO_PriceList_ID()
    {
        var ii = PO_PriceList_ID;
        if (ii == 0)
        {
            ii = GetBPGroup()!.PO_PriceList_ID;
        }

        return ii;
    }

    /// <summary>
    /// Gets the discount schema, falling back to the BP group.
    /// </summary>
    /// <returns>Discount schema id.</returns>
    public int GetM_DiscountSchema_ID()
    {
        var ii = M_DiscountSchema_ID;
        if (ii == 0)
        {
            ii = GetBPGroup()!.M_DiscountSchema_ID;
        }

        return ii;
    }

    /// <summary>
    /// Gets the purchase discount schema, falling back to the BP group.
    /// </summary>
    /// <returns>Discount schema id.</returns>
    public int GetPO_DiscountSchema_ID()
    {
        var ii = PO_DiscountSchema_ID;
        if (ii == 0)
        {
            ii = GetBPGroup()!.PO_DiscountSchema_ID;
        }

        return ii;
    }

    /// <summary>
    /// Before save.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>Whether the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord || Is_ValueChanged("C_BP_Group_ID"))
        {
            var grp = GetBPGroup();
            if (grp is null)
            {
                s_log.SaveWarning("Error", Msg.ParseTranslation(GetCtx(), "@NotFound@:  @C_BP_Group_ID@"));
                return false;
            }

            SetBPGroup(grp); //	setDefaults
        }

        return true;
    }

    /// <summary>
    /// After save.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            //	Yamel Senih [ 9223372036854775807 ]
            //	Change to PO
            //	Trees
            //	insert_Tree(MTree.TREETYPE_BPartner);
            //	End Yamel Senih
            //	Accounting
            Insert_Accounting("C_BP_Customer_Acct", "C_BP_Group_Acct",
                "p.C_BP_Group_ID=" + C_BP_Group_ID);
            Insert_Accounting("C_BP_Vendor_Acct", "C_BP_Group_Acct",
                "p.C_BP_Group_ID=" + C_BP_Group_ID);
            Insert_Accounting("C_BP_Employee_Acct", "C_AcctSchema_Default", null);
        }

        //	Value/Name change
        if (success && !newRecord
            && (Is_ValueChanged("Value") || Is_ValueChanged("Name")))
        {
            MAccount.UpdateValueDescription(GetCtx(), "C_BPartner_ID=" + C_BPartner_ID, Get_TrxName());
        }

        return success;
    }

    /// <summary>
    /// Before delete.
    /// </summary>
    /// <returns>Whether the record can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        return Delete_Accounting("C_BP_Customer_Acct")
               && Delete_Accounting("C_BP_Vendor_Acct")
               && Delete_Accounting("C_BP_Employee_Acct");
    }
}
