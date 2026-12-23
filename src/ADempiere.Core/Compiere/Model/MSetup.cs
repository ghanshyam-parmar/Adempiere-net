using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Process;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Initial setup model.
/// Port of <c>org.compiere.model.MSetup</c>.
/// </summary>
/// <remarks>
/// <para><b>Absent classes and documented substitutions</b> (the Java members that need them are kept in place so the
/// control flow stays line-for-line; each gap is marked with a comment at the site):</para>
/// <list type="bullet">
/// <item><c>MClient.setupClientInfo(lang)</c>, <c>MClient.getSetup_AD_Tree_Account_ID()</c> and <c>MClient.getInfo()</c>
/// are not ported (the C# <c>MClient</c> is a documented first slice). <see cref="SetupClientInfo"/> reproduces the
/// Java <c>MClient.setupClientInfo</c> body — it creates the AD_Tree rows through the ported <c>MTree(MClient,…)</c>
/// and the AD_ClientInfo row through the ported <c>MClientInfo(MClient,…)</c> constructor — and returns the account
/// tree id that Java cached on the client. <c>getInfo()</c> is replaced by <see cref="MClientInfo.Get"/>.</item>
/// <item><c>MSequence</c> is ported as a static-only class (no AD_Sequence instance), so <c>checkClientSequences</c>
/// and the two AD_Sequence constructors are reproduced by <see cref="CheckClientSequences"/> and
/// <see cref="CreateDocumentSequence"/> with the same SQL and the same field values.</item>
/// <item><c>MBankAccount</c> is not ported: <see cref="CreateBank"/> writes the generated <c>X_C_BankAccount</c> row
/// instead (Java's <c>BANKACCOUNTTYPE_Checking</c> is the literal <c>"C"</c>).</item>
/// <item><c>ImpFormat</c> (chart-of-accounts file import) is not ported: <see cref="ImportChart"/> skips
/// <c>ImpFormat.load/loadFile</c> and still runs the ported Import_Account process, so only rows already staged in
/// <c>I_ElementValue</c> are imported.</item>
/// <item><c>DocumentTypeVerify.createDocumentTypes/createPeriodControls</c> are not ported: the completeness validation
/// at the end of <see cref="CreateAccounting"/> is logged and skipped.</item>
/// <item><c>AdempiereUserError</c> → <see cref="AdempiereException"/> (project convention).</item>
/// <item><c>Env.setContext(...)</c> is not declared by the ported <c>Env</c>: <see cref="SetContext"/>,
/// <see cref="SetContextGlobal"/> write the same context keys directly
/// (<c>"#Key"</c> stays global, a window key is stored as <c>"WindowNo|Key"</c>, an empty value removes the key).
/// <c>Env.ONE</c>/<c>Env.ZERO</c> → <c>1m</c>/<c>0m</c>.</item>
/// <item><c>java.io.File</c>/<c>FileInputStream</c> → <see cref="FileInfo"/>/<see cref="File.ReadAllBytes"/>.
/// <c>java.util.Calendar</c> year arithmetic → <see cref="DateTime"/> arithmetic (Gregorian only; the locale calendar
/// system is not modelled).</item>
/// <item>Reference-list constants that the C# generator omits are used as documented literals:
/// <c>MClient.AUTOARCHIVE_ExternalDocuments</c> = <c>"3"</c>, <c>MRole.PREFERENCETYPE_Client</c> = <c>"C"</c>,
/// <c>MGLCategory.CATEGORYTYPE_Document</c> = <c>"D"</c>, and the <c>MDocType.DOCBASETYPE_*</c>/<c>DOCSUBTYPESO_*</c>
/// values missing from the C# <c>MDocType</c> (<c>GLJ</c>, <c>CMB</c>, <c>CMC</c>, <c>CMA</c>, <c>MMM</c>, <c>MMI</c>,
/// <c>MMP</c>, <c>MXI</c>, <c>MXP</c>, <c>POR</c>, <c>PJI</c>, <c>MOP</c>, <c>MCC</c>, <c>MOF</c>, <c>MQO</c>,
/// <c>DOO</c>, <c>HRP</c>, <c>WI</c>, <c>WR</c>, <c>WP</c>, <c>SO</c>, <c>RM</c>, <c>PR</c>).</item>
/// <item><c>PO.set_Value(...)</c> on <b>another</b> instance (accounting records, user/org rows) has no public C#
/// counterpart because the port declares <c>Set_Value</c> protected; the public <see cref="PO.Set_ValueOfColumn"/> is
/// used, which is the port's documented accessor for the same operation (it skips the updateable check that Java only
/// logged about). The same applies to generated read-only columns such as <c>AD_Client_ID</c>/<c>AD_Org_ID</c>.</item>
/// <item><c>DB.executeUpdate(sql, trxName)</c> → <c>DB.ExecuteUpdate(sql, null, trxName)</c> (the port's parameter list
/// comes second); <c>DB.prepareStatement(sql, trxName)</c> → <c>DB.PrepareStatement(sql, trxName)</c> +
/// <see cref="DbDataReader"/> and <see cref="JdbcRead"/> (Java's 1-based column indexes are shifted to 0-based).</item>
/// </list>
/// </remarks>
public class MSetup
{
    /// <summary>No-arg constructor call initialize.</summary>
    public MSetup()
    {
    }

    /// <summary>Constructor.</summary>
    /// <param name="ctx">context</param>
    /// <param name="windowNo">window</param>
    public MSetup(IDictionary<string, object?> ctx, int windowNo) => Initialize(ctx, windowNo);

    /// <summary>Initializes the context copy, language and window number.</summary>
    public void Initialize(IDictionary<string, object?> ctx, int windowNo)
    {
        m_ctx = new Dictionary<string, object?>(ctx); // copy
        m_lang = Env.GetAD_Language(m_ctx);
        m_WindowNo = windowNo;
    }

    /// <summary>Logger.</summary>
    protected static readonly CLogger log = CLogger.GetCLogger(typeof(MSetup));

    /// <summary>Internal transaction.</summary>
    protected Trx m_trx = Trx.Get(Trx.CreateTrxName("Setup"), true)!;
    /// <summary>Context.</summary>
    protected IDictionary<string, object?> m_ctx = new Dictionary<string, object?>();
    /// <summary>Language.</summary>
    protected string m_lang = "";
    /// <summary>Window number.</summary>
    protected int m_WindowNo;
    /// <summary>Info.</summary>
    protected StringBuilder m_info = null!;
    //
    /// <summary>Client name.</summary>
    protected string? m_clientName;
    //
    /// <summary>Standard columns.</summary>
    protected const string m_stdColumns = "AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy";
    /// <summary>Standard values.</summary>
    protected string? m_stdValues;
    /// <summary>Standard org values.</summary>
    protected string? m_stdValuesOrg;
    //
    /// <summary>Natural account map.</summary>
    /// <remarks>Java leaves it null until <c>createAccounting</c>; declared non-null so the compile-time flow matches
    /// the Java assumption that every use is after assignment.</remarks>
    protected NaturalAccountMap<string, MElementValue> m_nap = null!;
    //
    /// <summary>Client.</summary>
    protected MClient m_client = null!;
    /// <summary>Organization.</summary>
    protected MOrg m_org = null!;
    /// <summary>Accounting schema.</summary>
    protected MAcctSchema m_as = null!;
    //
    /// <summary>User id.</summary>
    protected int AD_User_ID;
    /// <summary>User name.</summary>
    protected string? AD_User_Name;
    /// <summary>Org user id.</summary>
    protected int AD_User_U_ID;
    /// <summary>Org user name.</summary>
    protected string? AD_User_U_Name;
    /// <summary>Calendar (assigned by <c>createCalendar</c>).</summary>
    protected MCalendar m_calendar = null!;
    /// <summary>Account tree id.</summary>
    protected int m_AD_Tree_Account_ID;
    /// <summary>Project cycle id.</summary>
    protected int C_Cycle_ID;
    private int C_Element_ID;
    //
    /// <summary>Has project segment.</summary>
    protected bool m_hasProject;
    /// <summary>Has campaign segment.</summary>
    protected bool m_hasMCampaign;
    /// <summary>Has sales-region segment.</summary>
    protected bool m_hasSRegion;

    /// <summary>The current transaction name (Java <c>m_trx.getTrxName()</c>).</summary>
    private string? TrxName => m_trx.TrxName;

    // ------------------------------------------------------------------ createClient

    /// <summary>
    /// Create Client Info.
    /// - Client, Trees, Org, Role, User, User_Role.
    /// </summary>
    /// <returns>true if created</returns>
    public bool CreateClient(string? clientName, string? orgValue, string? orgName,
        string? userClient, string? userOrg, string? phone, string? phone2, string? fax, string? eMail, string? taxID,
        string? DUNS, string? logoFile, int Country_ID)
    {
        log.Info(clientName ?? "");
        m_trx!.Start();

        //  info header
        m_info = new StringBuilder();
        //  Standard columns
        string? name;
        string? sql;

        /*
         *  Create Client
         */
        name = clientName;
        if (string.IsNullOrEmpty(name))
        {
            name = "newClient";
        }

        m_clientName = name;
        m_client = new MClient(m_ctx, 0, TrxName);
        m_client.Value = m_clientName;
        m_client.Name = m_clientName;
        m_client.IsUseBetaFunctions = "N";
        m_client.IsCostImmediate = "Y";
        m_client.AutoArchive = "3"; // Java: MClient.AUTOARCHIVE_ExternalDocuments (ref-list constant not ported)

        var country = MCountry.Get(m_ctx, Country_ID);
        if (country is not null && country.AD_Language is not null)
        {
            m_client.AD_Language = country.AD_Language;
        }

        if (!m_client.Save())
        {
            const string err = "Client NOT created";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        var adClientId = m_client.GetAD_Client_ID();
        SetContext(m_ctx, m_WindowNo, "AD_Client_ID", adClientId.ToString(CultureInfo.InvariantCulture));
        SetContextGlobal(m_ctx, "#AD_Client_ID", adClientId.ToString(CultureInfo.InvariantCulture));

        // Standard Values
        m_stdValues = adClientId + ",0,'Y',SysDate,0,SysDate,0";
        //  Info - Client
        m_info!.Append(Msg.Translate(m_lang, "AD_Client_ID")).Append('=').Append(name).Append('\n');

        // Setup Sequences
        if (!CheckClientSequences(m_ctx, adClientId, TrxName))
        {
            const string err = "Sequences NOT created";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        //  Trees and Client Info
        if (!SetupClientInfo(m_client, m_lang, out m_AD_Tree_Account_ID))
        {
            const string err = "Client Info NOT created";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        /*
         *  Create Org
         */
        name = orgName;
        if (string.IsNullOrEmpty(name))
        {
            name = "newOrg";
        }

        if (string.IsNullOrEmpty(orgValue))
        {
            orgValue = name;
        }

        // Java: new MOrg(m_client, orgValue, name). The C# MOrg has no (MClient,…) constructor; the Java body is
        // the context constructor plus setAD_Client_ID/setValue/setName, reproduced here.
        m_org = new MOrg(m_ctx, 0, TrxName);
        m_org.SetClientOrg(m_client);
        m_org.Value = orgValue;
        m_org.Name = name;
        if (!m_org.Save())
        {
            const string err = "Organization NOT created";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        SetContext(m_ctx, m_WindowNo, "AD_Org_ID", GetAD_Org_ID().ToString(CultureInfo.InvariantCulture));
        SetContextGlobal(m_ctx, "#AD_Org_ID", GetAD_Org_ID().ToString(CultureInfo.InvariantCulture));
        m_stdValuesOrg = adClientId + "," + GetAD_Org_ID() + ",'Y',SysDate,0,SysDate,0";
        //  Info
        m_info.Append(Msg.Translate(m_lang, "AD_Org_ID")).Append('=').Append(name).Append('\n');

        // Set Organization Phone, Phone2, Fax, EMail
        var orgInfo = MOrgInfo.Get(m_ctx, GetAD_Org_ID(), TrxName)!;
        orgInfo.Phone = phone;
        orgInfo.Phone2 = phone2;
        orgInfo.Fax = fax;
        orgInfo.EMail = eMail;

        if (!string.IsNullOrEmpty(taxID))
        {
            orgInfo.TaxID = taxID;
        }

        if (!global::Compiere.Util.Util.IsEmpty(DUNS))
        {
            orgInfo.DUNS = DUNS;
        }

        if (!global::Compiere.Util.Util.IsEmpty(logoFile))
        {
            var file = new FileInfo(logoFile!);

            //  See if we can load & display it
            try
            {
                var data = File.ReadAllBytes(file.FullName);

                var logo = new MImage(m_ctx, 0, TrxName);

                //  Save info
                logo.Name = file.Name;
                logo.SetImageURL(file.FullName);
                logo.SetBinaryData(data);
                logo.SaveEx();

                var clientInfo = MClientInfo.Get(m_ctx, m_client.GetAD_Client_ID());
                if (clientInfo is not null)
                {
                    // The generated Logo_ID column is typed byte[]; the dictionary column references AD_Image_ID, so
                    // the image id is written through the column accessor (Java: clientInfo.setLogo_ID(...)).
                    clientInfo.Set_ValueOfColumn("Logo_ID", logo.GetID());
                    clientInfo.SaveEx(TrxName);
                }
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Warning, "Failed to load logo image", e);
            }
        }

        if (!orgInfo.Save())
        {
            const string err = "Organization Info NOT Updated";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        /*
         *  Create Roles
         *  - Admin
         *  - User
         */
        name = m_clientName + " Admin";
        var admin = new MRole(m_ctx, 0, TrxName);
        admin.SetClientOrg(m_client);
        admin.Name = name;
        admin.UserLevel = MRole.USERLEVEL_ClientPlusOrganization;
        admin.PreferenceType = "C"; // Java: MRole.PREFERENCETYPE_Client (ref-list constant not ported)
        admin.IsShowAcct = "Y";
        if (!admin.Save())
        {
            const string err = "Admin Role A NOT inserted";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        // OrgAccess x, 0
        var adminClientAccess = new MRoleOrgAccess(admin, 0);
        if (!adminClientAccess.Save())
        {
            log.Log(LogLevel.Severe, "Admin Role_OrgAccess 0 NOT created");
        }

        //  OrgAccess x,y
        var adminOrgAccess = new MRoleOrgAccess(admin, m_org.GetAD_Org_ID());
        if (!adminOrgAccess.Save())
        {
            log.Log(LogLevel.Severe, "Admin Role_OrgAccess NOT created");
        }

        //  Info - Admin Role
        m_info.Append(Msg.Translate(m_lang, "AD_Role_ID")).Append('=').Append(name).Append('\n');

        //
        name = m_clientName + " User";
        var userRole = new MRole(m_ctx, 0, TrxName);
        userRole.SetClientOrg(m_client);
        userRole.Name = name;
        if (!userRole.Save())
        {
            const string err = "User Role A NOT inserted";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        //  OrgAccess x,y
        var userOrgAccess = new MRoleOrgAccess(userRole, m_org.GetAD_Org_ID());
        if (!userOrgAccess.Save())
        {
            log.Log(LogLevel.Severe, "User Role_OrgAccess NOT created");
        }

        //  Info - Client Role
        m_info.Append(Msg.Translate(m_lang, "AD_Role_ID")).Append('=').Append(name).Append('\n');

        /*
         *  Create Users
         *  - Client
         *  - Org
         */
        name = userClient;
        if (string.IsNullOrEmpty(name))
        {
            name = m_clientName + "Client";
        }

        AD_User_ID = GetNextID(adClientId, "AD_User");
        AD_User_Name = name;
        name = DB.To_String(name);
        sql = "INSERT INTO AD_User(" + m_stdColumns + ",AD_User_ID,"
              + "Name, Value, Description, IsLoginUser, Password)"
              + " VALUES (" + m_stdValues + "," + AD_User_ID + ","
              + name + "," + name + "," + name + ", 'Y', " + name + ")";
        var no = DB.ExecuteUpdate(sql, null, TrxName);
        if (no != 1)
        {
            var err = "Admin User NOT inserted - " + AD_User_Name;
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        //  Info
        m_info.Append(Msg.Translate(m_lang, "AD_User_ID")).Append('=').Append(AD_User_Name).Append('/')
            .Append(AD_User_Name).Append('\n');

        name = userOrg;
        if (string.IsNullOrEmpty(name))
        {
            name = m_clientName + "Org";
        }

        AD_User_U_ID = GetNextID(adClientId, "AD_User");
        AD_User_U_Name = name;
        name = DB.To_String(name);
        sql = "INSERT INTO AD_User(" + m_stdColumns + ",AD_User_ID,"
              + "Name, Value, Description, IsLoginUser, Password)"
              + " VALUES (" + m_stdValues + "," + AD_User_U_ID + ","
              + name + "," + name + "," + name + ", 'Y', " + name + ")";
        no = DB.ExecuteUpdate(sql, null, TrxName);
        if (no != 1)
        {
            var err = "Org User NOT inserted - " + AD_User_U_Name;
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        //  Info
        m_info.Append(Msg.Translate(m_lang, "AD_User_ID")).Append('=').Append(AD_User_U_Name).Append('/')
            .Append(AD_User_U_Name).Append('\n');

        /*
         *  Create User-Role
         */
        //  ClientUser          - Admin & User
        sql = "INSERT INTO AD_User_Roles(" + m_stdColumns + ",AD_User_ID,AD_Role_ID)"
              + " VALUES (" + m_stdValues + "," + AD_User_ID + "," + admin.GetID() + ")";
        no = DB.ExecuteUpdate(sql, null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "UserRole ClientUser+Admin NOT inserted");
        }

        sql = "INSERT INTO AD_User_Roles(" + m_stdColumns + ",AD_User_ID,AD_Role_ID)"
              + " VALUES (" + m_stdValues + "," + AD_User_ID + "," + userRole.GetID() + ")";
        no = DB.ExecuteUpdate(sql, null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "UserRole ClientUser+User NOT inserted");
        }

        //  OrgUser             - User
        sql = "INSERT INTO AD_User_Roles(" + m_stdColumns + ",AD_User_ID,AD_Role_ID)"
              + " VALUES (" + m_stdValues + "," + AD_User_U_ID + "," + userRole.GetID() + ")";
        no = DB.ExecuteUpdate(sql, null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "UserRole OrgUser+Org NOT inserted");
        }

        // Processors
        var ap = new MAcctProcessor(m_client, AD_User_ID);
        ap.SaveEx();

        var rp = new MRequestProcessor(m_client, AD_User_ID);
        rp.SaveEx();

        log.Info("fini");
        return true;
    } // createClient

    // ------------------------------------------------------------------ createAccounting

    /// <summary>
    /// Create Accounting elements.
    /// - Calendar, Account Trees, Account Values, Accounting Schema, Default Accounts.
    /// </summary>
    /// <returns>true if created</returns>
    public bool CreateAccounting(KeyNamePair? currency,
        bool hasProduct, bool hasBPartner, bool hasProject,
        bool hasMCampaign, bool hasSRegion,
        DateTime? startDate, int historyYears, FileInfo? accountingFile)
    {
        log.Info(m_client!.ToString());
        //
        m_hasProject = hasProject;
        m_hasMCampaign = hasMCampaign;
        m_hasSRegion = hasSRegion;

        //  Standard variables
        m_info = new StringBuilder();
        string? name;
        StringBuilder? sqlCmd;
        var no = 0;

        if (!CreateCalendar(startDate, historyYears))
        {
            return false;
        }

        // Create Account Elements
        name = m_clientName + " " + Msg.Translate(m_lang, "Account_ID");
        var element = new MElement(m_client!, name, MElement.ELEMENTTYPE_Account, m_AD_Tree_Account_ID);
        if (!element.Save())
        {
            const string err = "Acct Element NOT inserted";
            log.Log(LogLevel.Severe, err);
            m_info!.Append(err);
            m_trx!.Rollback();
            m_trx.Close();
            return false;
        }

        C_Element_ID = element.C_Element_ID;
        m_info!.Append(Msg.Translate(m_lang, "C_Element_ID")).Append('=').Append(name).Append('\n');

        // Create Account Values
        m_nap = new NaturalAccountMap<string, MElementValue>(m_ctx, TrxName);
        var errMsg = m_nap.ParseFile(accountingFile!);
        if (errMsg.Length != 0)
        {
            log.Log(LogLevel.Severe, errMsg);
            m_info.Append(errMsg);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        if (m_nap.SaveAccounts(GetAD_Client_ID(), GetAD_Org_ID(), C_Element_ID))
        {
            m_info.Append(Msg.Translate(m_lang, "C_ElementValue_ID")).Append(" # ").Append(m_nap.Size())
                .Append('\n');
        }
        else
        {
            const string err = "Acct Element Values NOT inserted";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        var cElementValueId = m_nap.GetC_ElementValue_ID("DEFAULT_ACCT");
        log.Fine("C_ElementValue_ID=" + cElementValueId);

        /*
         *  Create AccountingSchema
         */
        m_as = new MAcctSchema(m_client!, currency!);
        if (!m_as.Save())
        {
            const string err = "AcctSchema NOT inserted";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        //  Info
        m_info.Append(Msg.Translate(m_lang, "C_AcctSchema_ID")).Append('=').Append(m_as.Name).Append('\n');

        /*
         *  Create AccountingSchema Elements (Structure)
         */
        string sql2;
        if (Env.IsBaseLanguage(m_lang, "AD_Reference")) // Get ElementTypes & Name
        {
            sql2 = "SELECT Value, Name FROM AD_Ref_List WHERE AD_Reference_ID=181";
        }
        else
        {
            sql2 = "SELECT l.Value, t.Name FROM AD_Ref_List l, AD_Ref_List_Trl t "
                   + "WHERE l.AD_Reference_ID=181 AND l.AD_Ref_List_ID=t.AD_Ref_List_ID"
                   + " AND t.AD_Language=" + DB.To_String(m_lang); // bug [ 1638421 ]
        }

        try
        {
            var adClientId = m_client.GetAD_Client_ID();
            using var stmt = DB.PrepareStatement(sql2, TrxName);
            using var rs = stmt.ExecuteReader();
            while (rs.Read())
            {
                var elementType = JdbcRead.GetString(rs, 0);
                name = JdbcRead.GetString(rs, 1);
                //
                string? isMandatory = null;
                var isBalanced = "N";
                var seqNo = 0;
                var cAcctSchemaElementId = 0;

                if ("OO".Equals(elementType))
                {
                    cAcctSchemaElementId = GetNextID(adClientId, "C_AcctSchema_Element");
                    isMandatory = "Y";
                    isBalanced = "Y";
                    seqNo = 10;
                }
                else if ("AC".Equals(elementType))
                {
                    cAcctSchemaElementId = GetNextID(adClientId, "C_AcctSchema_Element");
                    isMandatory = "Y";
                    seqNo = 20;
                }
                else if ("PR".Equals(elementType) && hasProduct)
                {
                    cAcctSchemaElementId = GetNextID(adClientId, "C_AcctSchema_Element");
                    isMandatory = "N";
                    seqNo = 30;
                }
                else if ("BP".Equals(elementType) && hasBPartner)
                {
                    cAcctSchemaElementId = GetNextID(adClientId, "C_AcctSchema_Element");
                    isMandatory = "N";
                    seqNo = 40;
                }
                else if ("PJ".Equals(elementType) && hasProject)
                {
                    cAcctSchemaElementId = GetNextID(adClientId, "C_AcctSchema_Element");
                    isMandatory = "N";
                    seqNo = 50;
                }
                else if ("MC".Equals(elementType) && hasMCampaign)
                {
                    cAcctSchemaElementId = GetNextID(adClientId, "C_AcctSchema_Element");
                    isMandatory = "N";
                    seqNo = 60;
                }
                else if ("SR".Equals(elementType) && hasSRegion)
                {
                    cAcctSchemaElementId = GetNextID(adClientId, "C_AcctSchema_Element");
                    isMandatory = "N";
                    seqNo = 70;
                }
                // Not OT, LF, LT, U1, U2, AY

                if (isMandatory is not null)
                {
                    sqlCmd = new StringBuilder("INSERT INTO C_AcctSchema_Element(");
                    sqlCmd.Append(m_stdColumns).Append(",C_AcctSchema_Element_ID,C_AcctSchema_ID,")
                        .Append("ElementType,Name,SeqNo,IsMandatory,IsBalanced) VALUES (");
                    sqlCmd.Append(m_stdValues).Append(',').Append(cAcctSchemaElementId).Append(',')
                        .Append(m_as.C_AcctSchema_ID).Append(',')
                        .Append('\'').Append(elementType).Append("','").Append(name).Append("',").Append(seqNo)
                        .Append(",'")
                        .Append(isMandatory).Append("','").Append(isBalanced).Append("')");
                    no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
                    if (no == 1)
                    {
                        m_info.Append(Msg.Translate(m_lang, "C_AcctSchema_Element_ID")).Append('=').Append(name)
                            .Append('\n');
                    }

                    // Default value for mandatory elements: OO and AC
                    if ("OO".Equals(elementType))
                    {
                        sqlCmd = new StringBuilder("UPDATE C_AcctSchema_Element SET Org_ID=");
                        sqlCmd.Append(GetAD_Org_ID()).Append(" WHERE C_AcctSchema_Element_ID=")
                            .Append(cAcctSchemaElementId);
                        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
                        if (no != 1)
                        {
                            log.Log(LogLevel.Severe, "Default Org in AcctSchamaElement NOT updated");
                        }
                    }

                    if ("AC".Equals(elementType))
                    {
                        sqlCmd = new StringBuilder("UPDATE C_AcctSchema_Element SET C_ElementValue_ID=");
                        sqlCmd.Append(cElementValueId).Append(", C_Element_ID=").Append(C_Element_ID);
                        sqlCmd.Append(" WHERE C_AcctSchema_Element_ID=").Append(cAcctSchemaElementId);
                        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
                        if (no != 1)
                        {
                            log.Log(LogLevel.Severe, "Default Account in AcctSchamaElement NOT updated");
                        }
                    }
                }
            }
        }
        catch (DbException e1)
        {
            log.Log(LogLevel.Severe, "Elements", e1);
            m_info.Append(e1.Message);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        //  Create Defaults Accounts
        try
        {
            CreateAccountingRecord(X_C_AcctSchema_GL.Table_Name);
            CreateAccountingRecord(X_C_AcctSchema_Default.Table_Name);
        }
        catch (Exception e)
        {
            var err = e.Message;
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        //  GL Categories
        CreateGLCategory("Standard", MGLCategory.CATEGORYTYPE_Manual, true);
        var glNone = CreateGLCategory("None", "D", false); // MGLCategory.CATEGORYTYPE_Document
        var glGl = CreateGLCategory("Manual", MGLCategory.CATEGORYTYPE_Manual, false);
        var glAri = CreateGLCategory("AR Invoice", "D", false);
        var glArr = CreateGLCategory("AR Receipt", "D", false);
        var glMm = CreateGLCategory("Material Management", "D", false);
        var glApi = CreateGLCategory("AP Invoice", "D", false);
        var glApp = CreateGLCategory("AP Payment", "D", false);
        var glCash = CreateGLCategory("Cash/Payments", "D", false);
        var glManufacturing = CreateGLCategory("Manufacturing", "D", false);
        var glDistribution = CreateGLCategory("Distribution", "D", false);
        var glPayroll = CreateGLCategory("Payroll", "D", false);

        // Base DocumentTypes
        var ii = CreateDocType("GL Journal", Msg.GetElement(m_ctx, "GL_Journal_ID"),
            "GLJ", null, 0, 0, 1000, glGl, false); // MDocType.DOCBASETYPE_GLJournal
        if (ii == 0)
        {
            const string err = "Document Type not created";
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }

        CreateDocType("GL Journal Batch", Msg.GetElement(m_ctx, "GL_JournalBatch_ID"),
            "GLJ", null, 0, 0, 100, glGl, false);
        // MDocType.DOCBASETYPE_GLDocument
        //
        var dtI = CreateDocType("AR Invoice", Msg.GetElement(m_ctx, "C_Invoice_ID", true),
            MDocType.DOCBASETYPE_ARInvoice, null, 0, 0, 100000, glAri, false);
        _ = CreateDocType("AR Invoice Indirect", Msg.GetElement(m_ctx, "C_Invoice_ID", true),
            MDocType.DOCBASETYPE_ARInvoice, null, 0, 0, 150000, glAri, false);
        // Java assigns the result to an unused DT_II local; the value is discarded here (no unused variable).
        var dtIc = CreateDocType("AR Credit Memo", Msg.GetMsg(m_ctx, "CreditMemo"),
            MDocType.DOCBASETYPE_ARCreditMemo, null, 0, 0, 170000, glAri, false);
        // MDocType.DOCBASETYPE_ARProFormaInvoice

        CreateDocType("AP Invoice", Msg.GetElement(m_ctx, "C_Invoice_ID", false),
            MDocType.DOCBASETYPE_APInvoice, null, 0, 0, 0, glApi, false);
        var dtIpc = CreateDocType("AP CreditMemo", Msg.GetMsg(m_ctx, "CreditMemo"),
            MDocType.DOCBASETYPE_APCreditMemo, null, 0, 0, 0, glApi, false);
        CreateDocType("Match Invoice", Msg.GetElement(m_ctx, "M_MatchInv_ID", false),
            "MXI", null, 0, 0, 390000, glApi, false); // MDocType.DOCBASETYPE_MatchInvoice

        CreateDocType("AR Receipt", Msg.GetElement(m_ctx, "C_Payment_ID", true),
            MDocType.DOCBASETYPE_ARReceipt, null, 0, 0, 0, glArr, false);
        CreateDocType("AP Payment", Msg.GetElement(m_ctx, "C_Payment_ID", false),
            MDocType.DOCBASETYPE_APPayment, null, 0, 0, 0, glApp, false);
        CreateDocType("Allocation", "Allocation",
            "CMA", null, 0, 0, 490000, glCash, false); // MDocType.DOCBASETYPE_PaymentAllocation

        var dtS = CreateDocType("MM Shipment", "Delivery Note",
            MDocType.DOCBASETYPE_MaterialDelivery, null, 0, 0, 500000, glMm, false);
        _ = CreateDocType("MM Shipment Indirect", "Delivery Note",
            MDocType.DOCBASETYPE_MaterialDelivery, null, 0, 0, 550000, glMm, false);
        // Java assigns the result to an unused DT_SI local; the value is discarded here (no unused variable).
        var dtVrm = CreateDocType("MM Vendor Return", "Vendor Return",
            MDocType.DOCBASETYPE_MaterialDelivery, null, 0, 0, 590000, glMm, true);

        CreateDocType("MM Receipt", "Vendor Delivery",
            MDocType.DOCBASETYPE_MaterialReceipt, null, 0, 0, 0, glMm, false);
        var dtRm = CreateDocType("MM Customer Return", "Customer Return",
            MDocType.DOCBASETYPE_MaterialReceipt, null, 0, 0, 570000, glMm, true);

        CreateDocType("Purchase Order", Msg.GetElement(m_ctx, "C_Order_ID", false),
            MDocType.DOCBASETYPE_PurchaseOrder, null, 0, 0, 800000, glNone, false);
        CreateDocType("Match PO", Msg.GetElement(m_ctx, "M_MatchPO_ID", false),
            "MXP", null, 0, 0, 890000, glNone, false); // MDocType.DOCBASETYPE_MatchPO
        CreateDocType("Purchase Requisition", Msg.GetElement(m_ctx, "M_Requisition_ID", false),
            "POR", null, 0, 0, 900000, glNone, false); // MDocType.DOCBASETYPE_PurchaseRequisition
        CreateDocType("Vendor Return Material", "Vendor Return Material Authorization",
            MDocType.DOCBASETYPE_PurchaseOrder, "RM", dtVrm,
            dtIpc, 990000, glMm, false); // MDocType.DOCSUBTYPESO_ReturnMaterial

        CreateDocType("Bank Statement", Msg.GetElement(m_ctx, "C_BankStatemet_ID", true),
            "CMB", null, 0, 0, 700000, glCash, false); // MDocType.DOCBASETYPE_BankStatement
        CreateDocType("Cash Journal", Msg.GetElement(m_ctx, "C_Cash_ID", true),
            "CMC", null, 0, 0, 750000, glCash, false); // MDocType.DOCBASETYPE_CashJournal

        CreateDocType("Material Movement", Msg.GetElement(m_ctx, "M_Movement_ID", false),
            "MMM", null, 0, 0, 610000, glMm, false); // MDocType.DOCBASETYPE_MaterialMovement
        CreateDocType("Physical Inventory", Msg.GetElement(m_ctx, "M_Inventory_ID", false),
            "MMI", null, 0, 0, 620000, glMm, false); // MDocType.DOCBASETYPE_MaterialPhysicalInventory
        CreateDocType("Material Production", Msg.GetElement(m_ctx, "M_Production_ID", false),
            "MMP", null, 0, 0, 630000, glMm, false); // MDocType.DOCBASETYPE_MaterialProduction
        CreateDocType("Project Issue", Msg.GetElement(m_ctx, "C_ProjectIssue_ID", false),
            "PJI", null, 0, 0, 640000, glMm, false); // MDocType.DOCBASETYPE_ProjectIssue

        //  Order Entry
        CreateDocType("Binding offer", "Quotation",
            MDocType.DOCBASETYPE_SalesOrder, MDocType.DOCSUBTYPESO_Quotation,
            0, 0, 10000, glNone, false);
        CreateDocType("Non binding offer", "Proposal",
            MDocType.DOCBASETYPE_SalesOrder, MDocType.DOCSUBTYPESO_Proposal,
            0, 0, 20000, glNone, false);
        CreateDocType("Prepay Order", "Prepay Order",
            MDocType.DOCBASETYPE_SalesOrder, "PR",
            dtS, dtI, 30000, glNone, false); // MDocType.DOCSUBTYPESO_PrepayOrder
        CreateDocType("Customer Return Material", "Customer Return Material Authorization",
            MDocType.DOCBASETYPE_SalesOrder, "RM",
            dtRm, dtIc, 30000, glNone, false); // MDocType.DOCSUBTYPESO_ReturnMaterial
        CreateDocType("Standard Order", "Order Confirmation",
            MDocType.DOCBASETYPE_SalesOrder, "SO",
            dtS, dtI, 50000, glNone, false); // MDocType.DOCSUBTYPESO_StandardOrder
        CreateDocType("Credit Order", "Order Confirmation",
            MDocType.DOCBASETYPE_SalesOrder, "WI",
            dtS, dtI, 60000, glNone, false); // MDocType.DOCSUBTYPESO_OnCreditOrder RE
        CreateDocType("Warehouse Order", "Order Confirmation",
            MDocType.DOCBASETYPE_SalesOrder, "WP",
            dtS, dtI, 70000, glNone, false); // MDocType.DOCSUBTYPESO_WarehouseOrder LS

        // Manufacturing Document
        CreateDocType("Manufacturing Order", "Manufacturing Order",
            "MOP", null,
            0, 0, 80000, glManufacturing, false); // MDocType.DOCBASETYPE_ManufacturingOrder
        CreateDocType("Manufacturing Cost Collector", "Cost Collector",
            "MCC", null,
            0, 0, 81000, glManufacturing, false); // MDocType.DOCBASETYPE_ManufacturingCostCollector
        CreateDocType("Maintenance Order", "Maintenance Order",
            "MOF", null,
            0, 0, 86000, glManufacturing, false); // MDocType.DOCBASETYPE_MaintenanceOrder
        CreateDocType("Quality Order", "Quality Order",
            "MQO", null,
            0, 0, 87000, glManufacturing, false); // MDocType.DOCBASETYPE_QualityOrder
        CreateDocType("Distribution Order", "Distribution Order",
            "DOO", null,
            0, 0, 88000, glDistribution, false); // MDocType.DOCBASETYPE_DistributionOrder
        // Payroll
        CreateDocType("Payroll", "Payroll",
            "HRP", null,
            0, 0, 90000, glPayroll, false); // MDocType.DOCBASETYPE_Payroll

        var dt = CreateDocType("POS Order", "Order Confirmation",
            MDocType.DOCBASETYPE_SalesOrder, "WR",
            dtS, dtI, 80000, glNone, false); // MDocType.DOCSUBTYPESO_POSOrder Bar
        // POS As Default for window SO
        CreatePreference("C_DocTypeTarget_ID", dt.ToString(CultureInfo.InvariantCulture), 143);

        //  Update ClientInfo
        sqlCmd = new StringBuilder("UPDATE AD_ClientInfo SET ");
        sqlCmd.Append("C_AcctSchema1_ID=").Append(m_as.C_AcctSchema_ID)
            .Append(", C_Calendar_ID=").Append(m_calendar!.C_Calendar_ID)
            .Append(" WHERE AD_Client_ID=").Append(m_client.GetAD_Client_ID());
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            const string err = "ClientInfo not updated";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            m_trx.Rollback();
            m_trx.Close();
            return false;
        }
        // Validate Completeness
        // Java: DocumentTypeVerify.createDocumentTypes(...) and createPeriodControls(...). DocumentTypeVerify is not
        // ported (see remarks) - the completeness validation is skipped.
        log.Log(LogLevel.Warning,
            "DocumentTypeVerify is not ported - document type/period control validation skipped");
        //
        log.Info("fini");

        return true;
    } // createAccounting

    /// <summary>Creates the calendar and its years.</summary>
    private bool CreateCalendar(DateTime? startDate, int historyYears)
    {
        /*
         *  Create Calendar
         */
        m_calendar = new MCalendar(m_client!);
        if (!m_calendar.Save())
        {
            const string err = "Calendar NOT inserted";
            log.Log(LogLevel.Severe, err);
            m_info!.Append(err);
            m_trx!.Rollback();
            m_trx.Close();
            return false;
        }

        //  Info
        m_info!.Append(Msg.Translate(m_lang, "C_Calendar_ID")).Append('=').Append(m_calendar.Name).Append('\n');

        // Java uses Calendar.getInstance(m_client.getLocale()) and then resets it to the first day of the current year
        // when no start date is supplied; DateTime arithmetic is equivalent for the Gregorian calendar.
        DateTime cal;
        if (startDate is { } start)
        {
            cal = start;
        }
        else
        {
            cal = new DateTime(DateTime.Now.Year, 1, 1);
        }

        if (historyYears < 0)
        {
            historyYears = 0;
        }

        cal = cal.AddYears(-historyYears);

        // get last day of financial year
        var lastday = cal.AddYears(1).AddDays(-1);

        for (var i = 0; i < historyYears + 5; i++) // create next 5 years
        {
            var year = new MYear(m_calendar);
            var yearText = lastday.Year.ToString(CultureInfo.InvariantCulture);
            year.FiscalYear = yearText;
            if (year.Save())
            {
                year.CreateStdPeriods(m_client!.GetLocale(), cal, "yyyy-MM");
            }

            cal = cal.AddYears(1);
            lastday = lastday.AddYears(1);
        }

        return true;
    }

    /// <summary>Imports a chart of accounts file and runs the Import_Account process.</summary>
    public bool ImportChart(FileInfo chart)
    {
        // import chart of accounts automatically
        // Java: ImpFormat importer = ImpFormat.load("Accounting - Accounts");
        //       importer.loadFile(m_ctx, chart, m_trx.getTrxName(), m_client.getAD_Client_ID(), 0, true);
        // ImpFormat is not ported (see remarks): the staging import is skipped, so the process below only sees rows
        // that are already present in the I_ElementValue staging table.
        log.Warning("ImpFormat is not ported - chart file " + chart.FullName + " was not loaded");

        // Process
        var process = MProcess.Get(m_ctx, 197); // Import_Account
        var pInstance = new MPInstance(process, 0);
        pInstance.Set_ValueOfColumn("AD_Client_ID", m_client!.GetAD_Client_ID());
        pInstance.Set_ValueOfColumn("AD_Org_ID", 0);
        foreach (var para in pInstance.GetParameters())
        {
            var name = para.ParameterName;
            if ("AD_Client_ID".Equals(name, StringComparison.Ordinal))
            {
                para.SetP_Number(m_client.GetAD_Client_ID());
            }
            else if ("C_Element_ID".Equals(name, StringComparison.Ordinal))
            {
                para.SetP_Number(C_Element_ID);
            }

            para.SaveEx();
        }

        //
        var pi = new ProcessInfo(process.Name, process.AD_Process_ID, 0, 0);
        pi.SetAD_User_ID(GetAD_User_ID());
        pi.SetAD_Client_ID(m_client.GetAD_Client_ID());
        pi.SetAD_PInstance_ID(pInstance.GetID());
        if (!process.ProcessItWithoutTrxClose(pi, m_trx))
        {
            return false;
        }

        var success = m_trx!.Commit();
        m_trx.Close();
        return success;
    }

    /// <summary>Creates the default accounting record of a table.</summary>
    private void CreateAccountingRecord(string tableName)
    {
        var table = MTable.Get(m_ctx, tableName)!;
        var acct = table.GetPO(0, TrxName)!;

        var cols = table.GetColumns(false);
        foreach (var c in cols)
        {
            var columnName = c.GetColumnName();
            if (c.IsStandardColumn())
            {
            }
            else if (DisplayType.Account == c.GetAD_Reference_ID())
            {
                acct.Set_ValueOfColumn(columnName, GetAcct(columnName!));
                log.Info("Account: " + columnName);
            }
            else if (DisplayType.YesNo == c.GetAD_Reference_ID())
            {
                acct.Set_ValueOfColumn(columnName, true);
                log.Info("YesNo: " + c.GetColumnName());
            }
        }

        acct.Set_ValueOfColumn("AD_Client_ID", m_client!.GetAD_Client_ID());
        acct.Set_ValueOfColumn(MAcctSchema.COLUMNNAME_C_AcctSchema_ID, m_as!.C_AcctSchema_ID);
        //
        if (!acct.Save())
        {
            throw new AdempiereException(CLogger.RetrieveErrorString(tableName + " not created"));
        }
    }

    /// <summary>Get account id for key.</summary>
    /// <param name="key">key</param>
    /// <returns>C_ValidCombination_ID</returns>
    private int GetAcct(string key)
    {
        log.Fine(key);
        //  Element
        var cElementValueId = m_nap!.GetC_ElementValue_ID(key.ToUpperInvariant());
        if (cElementValueId == 0)
        {
            throw new AdempiereException("Account not defined: " + key);
        }

        var vc = MAccount.GetDefault(m_as!, true); // optional null
        vc.Set_ValueOfColumn("AD_Org_ID", 0); // will be overwritten
        vc.SetAccount_ID(cElementValueId);
        if (!vc.Save())
        {
            throw new AdempiereException("Not Saved - Key=" + key + ", C_ElementValue_ID=" + cElementValueId);
        }

        var cValidCombinationId = vc.C_ValidCombination_ID;
        if (cValidCombinationId == 0)
        {
            throw new AdempiereException("No account - Key=" + key + ", C_ElementValue_ID=" + cElementValueId);
        }

        return cValidCombinationId;
    } // getAcct

    /// <summary>Create GL Category.</summary>
    /// <param name="name">name</param>
    /// <param name="categoryType">category type MGLCategory.CATEGORYTYPE_*</param>
    /// <param name="isDefault">is default value</param>
    /// <returns>GL_Category_ID</returns>
    private int CreateGLCategory(string name, string categoryType, bool isDefault)
    {
        var cat = new MGLCategory(m_ctx, 0, TrxName);
        cat.Name = name;
        cat.CategoryType = categoryType;
        cat.IsDefault = isDefault ? "Y" : "N";
        if (!cat.Save())
        {
            log.Log(LogLevel.Severe, "GL Category NOT created - " + name);
            return 0;
        }

        //
        return cat.GL_Category_ID;
    } // createGLCategory

    /// <summary>
    /// Create Document Type with Sequence.
    /// </summary>
    /// <returns>C_DocType_ID doc type or 0 for error</returns>
    private int CreateDocType(string name, string? printName,
        string docBaseType, string? docSubTypeSO,
        int cDocTypeShipmentId, int cDocTypeInvoiceId,
        int startNo, int glCategoryId, bool isReturnTrx)
    {
        X_AD_Sequence? sequence = null;
        if (startNo != 0)
        {
            // Java: sequence = new MSequence(m_ctx, getAD_Client_ID(), name, StartNo, m_trx.getTrxName()).
            // The ported MSequence has no AD_Sequence instance; CreateDocumentSequence reproduces that constructor.
            sequence = CreateDocumentSequence(name, startNo, TrxName);
            if (!sequence.Save())
            {
                log.Log(LogLevel.Severe, "Sequence NOT created - " + name);
                return 0;
            }
        }

        var dt = new MDocType(m_ctx, docBaseType, name, TrxName);
        if (!string.IsNullOrEmpty(printName))
        {
            dt.PrintName = printName; // Defaults to Name
        }

        if (docSubTypeSO is not null)
        {
            dt.DocSubTypeSO = docSubTypeSO;
        }

        if (cDocTypeShipmentId != 0)
        {
            dt.C_DocTypeShipment_ID = cDocTypeShipmentId;
        }

        if (cDocTypeInvoiceId != 0)
        {
            dt.C_DocTypeInvoice_ID = cDocTypeInvoiceId;
        }

        if (glCategoryId != 0)
        {
            dt.GL_Category_ID = glCategoryId;
        }

        if (sequence is null)
        {
            dt.IsDocNoControlled = "N";
        }
        else
        {
            dt.IsDocNoControlled = "Y";
            dt.DocNoSequence_ID = sequence.AD_Sequence_ID;
        }

        dt.SetIsSOTrx();
        if (isReturnTrx)
        {
            dt.IsSOTrx = "Y".Equals(dt.IsSOTrx) ? "N" : "Y";
        }

        if (!dt.Save())
        {
            log.Log(LogLevel.Severe, "DocType NOT created - " + name);
            return 0;
        }

        //
        return dt.C_DocType_ID;
    } // createDocType

    // ------------------------------------------------------------------ createEntities

    /// <summary>
    /// Create Default main entities.
    /// - Dimensions &amp; BPGroup, Prod Category, Location, Locator, Warehouse, PriceList, Cashbook, PaymentTerm.
    /// </summary>
    /// <returns>true if created</returns>
    public bool CreateEntities(int C_Country_ID, string? City, int C_Region_ID, int C_Currency_ID, string? postal,
        string? address1)
    {
        if (m_as is null)
        {
            log.Severe("No AcctountingSChema");
            m_trx!.Rollback();
            m_trx.Close();
            return false;
        }

        log.Info("C_Country_ID=" + C_Country_ID
                 + ", City=" + City + ", C_Region_ID=" + C_Region_ID);
        m_info!.Append("\n----\n");
        //
        var defaultName = Msg.Translate(m_lang, "Standard");
        var defaultEntry = "'" + defaultName + "',";
        StringBuilder? sqlCmd;

        // Create Marketing Channel/Campaign
        var cChannelId = GetNextID(GetAD_Client_ID(), "C_Channel");
        sqlCmd = new StringBuilder("INSERT INTO C_Channel ");
        sqlCmd.Append("(C_Channel_ID,Name,");
        sqlCmd.Append(m_stdColumns).Append(") VALUES (");
        sqlCmd.Append(cChannelId).Append(',').Append(defaultEntry);
        sqlCmd.Append(m_stdValues).Append(')');
        var no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "Channel NOT inserted");
        }

        var cCampaignId = GetNextID(GetAD_Client_ID(), "C_Campaign");
        sqlCmd = new StringBuilder("INSERT INTO C_Campaign ");
        sqlCmd.Append("(C_Campaign_ID,C_Channel_ID,").Append(m_stdColumns).Append(',');
        sqlCmd.Append(" Value,Name,Costs) VALUES (");
        sqlCmd.Append(cCampaignId).Append(',').Append(cChannelId).Append(',').Append(m_stdValues).Append(',');
        sqlCmd.Append(defaultEntry).Append(defaultEntry).Append("0)");
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no == 1)
        {
            m_info.Append(Msg.Translate(m_lang, "C_Campaign_ID")).Append('=').Append(defaultName).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "Campaign NOT inserted");
        }

        if (m_hasMCampaign)
        {
            //  Default
            sqlCmd = new StringBuilder("UPDATE C_AcctSchema_Element SET ");
            sqlCmd.Append("C_Campaign_ID=").Append(cCampaignId);
            sqlCmd.Append(" WHERE C_AcctSchema_ID=").Append(m_as.C_AcctSchema_ID);
            sqlCmd.Append(" AND ElementType='MC'");
            no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
            if (no != 1)
            {
                log.Log(LogLevel.Severe, "AcctSchema ELement Campaign NOT updated");
            }
        }

        // Create Sales Region
        var cSalesRegionId = GetNextID(GetAD_Client_ID(), "C_SalesRegion");
        sqlCmd = new StringBuilder("INSERT INTO C_SalesRegion ");
        sqlCmd.Append("(C_SalesRegion_ID,").Append(m_stdColumns).Append(',');
        sqlCmd.Append(" Value,Name,IsSummary) VALUES (");
        sqlCmd.Append(cSalesRegionId).Append(',').Append(m_stdValues).Append(", ");
        sqlCmd.Append(defaultEntry).Append(defaultEntry).Append("'N')");
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no == 1)
        {
            m_info.Append(Msg.Translate(m_lang, "C_SalesRegion_ID")).Append('=').Append(defaultName).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "SalesRegion NOT inserted");
        }

        if (m_hasSRegion)
        {
            //  Default
            sqlCmd = new StringBuilder("UPDATE C_AcctSchema_Element SET ");
            sqlCmd.Append("C_SalesRegion_ID=").Append(cSalesRegionId);
            sqlCmd.Append(" WHERE C_AcctSchema_ID=").Append(m_as.C_AcctSchema_ID);
            sqlCmd.Append(" AND ElementType='SR'");
            no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
            if (no != 1)
            {
                log.Log(LogLevel.Severe, "AcctSchema ELement SalesRegion NOT updated");
            }
        }

        /*
         *  Business Partner
         */
        var bpg = CreateBPGroups(defaultName);

        // Create BPartner
        var bp = new MBPartner(m_ctx, 0, TrxName);
        bp.Value = defaultName;
        bp.Name = defaultName;
        bp.SetBPGroup(bpg);
        if (bp.Save())
        {
            m_info.Append(Msg.Translate(m_lang, "C_BPartner_ID")).Append('=').Append(defaultName).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "BPartner NOT inserted");
        }

        //  Location for Standard BP
        var bpLoc = new MLocation(m_ctx, C_Country_ID, C_Region_ID, City, TrxName);
        bpLoc.SaveEx();
        var bpl = new MBPartnerLocation(bp);
        bpl.C_Location_ID = bpLoc.C_Location_ID;
        if (!bpl.Save())
        {
            log.Log(LogLevel.Severe, "BP_Location (Standard) NOT inserted");
        }

        //  Default
        sqlCmd = new StringBuilder("UPDATE C_AcctSchema_Element SET ");
        sqlCmd.Append("C_BPartner_ID=").Append(bp.C_BPartner_ID);
        sqlCmd.Append(" WHERE C_AcctSchema_ID=").Append(m_as.C_AcctSchema_ID);
        sqlCmd.Append(" AND ElementType='BP'");
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "AcctSchema Element BPartner NOT updated");
        }
        // createPreference("C_BPartner_ID", String.valueOf(bp.getC_BPartner_ID()), 143);

        /*
         *  Product
         */
        //  Create Product Category
        var pc = new MProductCategory(m_ctx, 0, TrxName);
        pc.Value = defaultName;
        pc.Name = defaultName;
        pc.IsDefault = "Y";
        if (pc.Save())
        {
            m_info.Append(Msg.Translate(m_lang, "M_Product_Category_ID")).Append('=').Append(defaultName)
                .Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "Product Category NOT inserted");
        }

        //  UOM (EA)
        const int cUomId = 100;

        var cTaxCategoryId = CreateTax(C_Country_ID, defaultEntry);

        // Create Product
        var product = new MProduct(m_ctx, 0, TrxName);
        product.Value = defaultName;
        product.Name = defaultName;
        product.C_UOM_ID = cUomId;
        product.M_Product_Category_ID = pc.M_Product_Category_ID;
        product.C_TaxCategory_ID = cTaxCategoryId;
        if (product.Save())
        {
            m_info.Append(Msg.Translate(m_lang, "M_Product_ID")).Append('=').Append(defaultName).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "Product NOT inserted");
        }

        //  Default
        sqlCmd = new StringBuilder("UPDATE C_AcctSchema_Element SET ");
        sqlCmd.Append("M_Product_ID=").Append(product.M_Product_ID);
        sqlCmd.Append(" WHERE C_AcctSchema_ID=").Append(m_as.C_AcctSchema_ID);
        sqlCmd.Append(" AND ElementType='PR'");
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "AcctSchema Element Product NOT updated");
        }

        /*
         *  Location, Warehouse, Locator
         */
        //  Location (Company)
        var loc = new MLocation(m_ctx, C_Country_ID, C_Region_ID, City, TrxName);
        loc.Address1 = address1;
        loc.Postal = postal;
        loc.SaveEx();
        sqlCmd = new StringBuilder("UPDATE AD_OrgInfo SET C_Location_ID=");
        sqlCmd.Append(loc.C_Location_ID).Append(" WHERE AD_Org_ID=").Append(GetAD_Org_ID());
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "Location NOT inserted");
        }

        CreatePreference("C_Country_ID", C_Country_ID.ToString(CultureInfo.InvariantCulture), 0);

        //  Location (Warehouse)
        loc = new MLocation(m_ctx, C_Country_ID, C_Region_ID, City, TrxName);
        loc.Address1 = address1;
        loc.Postal = postal;
        loc.SaveEx();

        //  Default Warehouse
        var wh = new MWarehouse(m_ctx, 0, TrxName);
        wh.Value = defaultName;
        wh.Name = defaultName;
        wh.C_Location_ID = loc.C_Location_ID;
        if (!wh.Save())
        {
            log.Log(LogLevel.Severe, "Warehouse NOT inserted");
        }

        //   Locator
        var locator = new MLocator(wh, defaultName);
        locator.IsDefault = "Y";
        if (!locator.Save())
        {
            log.Log(LogLevel.Severe, "Locator NOT inserted");
        }

        //  Update ClientInfo
        sqlCmd = new StringBuilder("UPDATE AD_ClientInfo SET ");
        sqlCmd.Append("C_BPartnerCashTrx_ID=").Append(bp.C_BPartner_ID);
        sqlCmd.Append(",M_ProductFreight_ID=").Append(product.M_Product_ID);
        // sqlCmd.append("C_UOM_Volume_ID=");
        // sqlCmd.append(",C_UOM_Weight_ID=");
        // sqlCmd.append(",C_UOM_Length_ID=");
        // sqlCmd.append(",C_UOM_Time_ID=");
        sqlCmd.Append(" WHERE AD_Client_ID=").Append(GetAD_Client_ID());
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            const string err = "ClientInfo not updated";
            log.Log(LogLevel.Severe, err);
            m_info.Append(err);
            return false;
        }

        /*
         *  Other
         */
        //  PriceList
        var pl = new MPriceList(m_ctx, 0, TrxName);
        pl.Name = defaultName;
        pl.C_Currency_ID = C_Currency_ID;
        pl.IsDefault = "Y";
        if (!pl.Save())
        {
            log.Log(LogLevel.Severe, "PriceList NOT inserted");
        }

        //  Price List
        var ds = new MDiscountSchema(m_ctx, 0, TrxName);
        ds.Name = defaultName;
        ds.DiscountType = MDiscountSchema.DISCOUNTTYPE_Pricelist;
        if (!ds.Save())
        {
            log.Log(LogLevel.Severe, "DiscountSchema NOT inserted");
        }

        //  PriceList Version
        var plv = new MPriceListVersion(pl);
        plv.SetName();
        plv.M_DiscountSchema_ID = ds.M_DiscountSchema_ID;
        if (!plv.Save())
        {
            log.Log(LogLevel.Severe, "PriceList_Version NOT inserted");
        }

        //  ProductPrice
        var pp = new MProductPrice(plv, product.M_Product_ID, 1m, 1m, 1m); // Env.ONE
        if (!pp.Save())
        {
            log.Log(LogLevel.Severe, "ProductPrice NOT inserted");
        }

        // Create Sales Rep for Client-User
        var bpCU = new MBPartner(m_ctx, 0, TrxName);
        bpCU.Value = AD_User_U_Name;
        bpCU.Name = AD_User_U_Name;
        bpCU.SetBPGroup(bpg);
        bpCU.IsEmployee = "Y";
        bpCU.IsSalesRep = "Y";
        if (bpCU.Save())
        {
            m_info.Append(Msg.Translate(m_lang, "SalesRep_ID")).Append('=').Append(AD_User_U_Name).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "SalesRep (User) NOT inserted");
        }

        //  Location for Client-User
        var bpLocCU = new MLocation(m_ctx, C_Country_ID, C_Region_ID, City, TrxName);
        bpLocCU.SaveEx();
        var bplCU = new MBPartnerLocation(bpCU);
        bplCU.C_Location_ID = bpLocCU.C_Location_ID;
        if (!bplCU.Save())
        {
            log.Log(LogLevel.Severe, "BP_Location (User) NOT inserted");
        }

        //  Update User
        sqlCmd = new StringBuilder("UPDATE AD_User SET C_BPartner_ID=");
        sqlCmd.Append(bpCU.C_BPartner_ID).Append(" WHERE AD_User_ID=").Append(AD_User_U_ID);
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "User of SalesRep (User) NOT updated");
        }

        // Create Sales Rep for Client-Admin
        var bpCA = new MBPartner(m_ctx, 0, TrxName);
        bpCA.Value = AD_User_Name;
        bpCA.Name = AD_User_Name;
        bpCA.SetBPGroup(bpg);
        bpCA.IsEmployee = "Y";
        bpCA.IsSalesRep = "Y";
        if (bpCA.Save())
        {
            m_info.Append(Msg.Translate(m_lang, "SalesRep_ID")).Append('=').Append(AD_User_Name).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "SalesRep (Admin) NOT inserted");
        }

        //  Location for Client-Admin
        var bpLocCA = new MLocation(m_ctx, C_Country_ID, C_Region_ID, City, TrxName);
        bpLocCA.SaveEx();
        var bplCA = new MBPartnerLocation(bpCA);
        bplCA.C_Location_ID = bpLocCA.C_Location_ID;
        if (!bplCA.Save())
        {
            log.Log(LogLevel.Severe, "BP_Location (Admin) NOT inserted");
        }

        //  Update User
        sqlCmd = new StringBuilder("UPDATE AD_User SET C_BPartner_ID=");
        sqlCmd.Append(bpCA.C_BPartner_ID).Append(" WHERE AD_User_ID=").Append(AD_User_ID);
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "User of SalesRep (Admin) NOT updated");
        }

        CreatePaymentTerms();

        //  Project Cycle
        C_Cycle_ID = GetNextID(GetAD_Client_ID(), "C_Cycle");
        sqlCmd = new StringBuilder("INSERT INTO C_Cycle ");
        sqlCmd.Append("(C_Cycle_ID,").Append(m_stdColumns).Append(',');
        sqlCmd.Append(" Name,C_Currency_ID) VALUES (");
        sqlCmd.Append(C_Cycle_ID).Append(',').Append(m_stdValues).Append(", ");
        sqlCmd.Append(defaultEntry).Append(C_Currency_ID).Append(')');
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "Cycle NOT inserted");
        }

        /*
         *  Organization level data    ===========================================
         */

        // Create Default Project
        var cProjectId = GetNextID(GetAD_Client_ID(), "C_Project");
        sqlCmd = new StringBuilder("INSERT INTO C_Project ");
        sqlCmd.Append("(C_Project_ID,").Append(m_stdColumns).Append(',');
        sqlCmd.Append(" Value,Name,C_Currency_ID,IsSummary) VALUES (");
        sqlCmd.Append(cProjectId).Append(',').Append(m_stdValuesOrg).Append(", ");
        sqlCmd.Append(defaultEntry).Append(defaultEntry).Append(C_Currency_ID).Append(",'N')");
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no == 1)
        {
            m_info.Append(Msg.Translate(m_lang, "C_Project_ID")).Append('=').Append(defaultName).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "Project NOT inserted");
        }

        //  Default Project
        if (m_hasProject)
        {
            sqlCmd = new StringBuilder("UPDATE C_AcctSchema_Element SET ");
            sqlCmd.Append("C_Project_ID=").Append(cProjectId);
            sqlCmd.Append(" WHERE C_AcctSchema_ID=").Append(m_as.C_AcctSchema_ID);
            sqlCmd.Append(" AND ElementType='PJ'");
            no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
            if (no != 1)
            {
                log.Log(LogLevel.Severe, "AcctSchema ELement Project NOT updated");
            }
        }

        //  CashBook
        var cb = new MCashBook(m_ctx, 0, TrxName);
        cb.Name = defaultName;
        cb.C_Currency_ID = C_Currency_ID;
        if (cb.Save())
        {
            m_info.Append(Msg.Translate(m_lang, "C_CashBook_ID")).Append('=').Append(defaultName).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "CashBook NOT inserted");
        }

        //
        log.Info("finish");
        return true;
    } // createEntities

    /// <summary>Create standard payment terms.</summary>
    protected void CreatePaymentTerms()
    {
        StringBuilder sqlCmd;
        //  Payment Term
        var cPaymentTermId = GetNextID(GetAD_Client_ID(), "C_PaymentTerm");
        sqlCmd = new StringBuilder("INSERT INTO C_PaymentTerm ");
        sqlCmd.Append("(C_PaymentTerm_ID,").Append(m_stdColumns).Append(',');
        sqlCmd.Append("Value,Name,NetDays,GraceDays,DiscountDays,Discount,DiscountDays2,Discount2,IsDefault) VALUES (");
        sqlCmd.Append(cPaymentTermId).Append(',').Append(m_stdValues).Append(',');
        sqlCmd.Append("'Immediate','Immediate',0,0,0,0,0,0,'Y')");
        var no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "PaymentTerm NOT inserted");
        }
    }

    /// <summary>Create standard BP groups and return the default one.</summary>
    protected MBPGroup CreateBPGroups(string defaultName)
    {
        //  Create BP Group
        var bpg = new MBPGroup(m_ctx, 0, TrxName);
        bpg.Value = defaultName;
        bpg.Name = defaultName;
        bpg.IsDefault = "Y";
        if (bpg.Save())
        {
            m_info!.Append(Msg.Translate(m_lang, "C_BP_Group_ID")).Append('=').Append(defaultName).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "BP Group NOT inserted");
        }

        return bpg;
    }

    /// <summary>Creates the standard tax category and tax.</summary>
    protected int CreateTax(int C_Country_ID, string defaultEntry)
    {
        StringBuilder sqlCmd;
        //  TaxCategory
        var cTaxCategoryId = GetNextID(GetAD_Client_ID(), "C_TaxCategory");
        sqlCmd = new StringBuilder("INSERT INTO C_TaxCategory ");
        sqlCmd.Append("(C_TaxCategory_ID,").Append(m_stdColumns).Append(',');
        sqlCmd.Append(" Name,IsDefault) VALUES (");
        sqlCmd.Append(cTaxCategoryId).Append(',').Append(m_stdValues).Append(", ");
        if (C_Country_ID == 100) // US
        {
            sqlCmd.Append("'Sales Tax','Y')");
        }
        else
        {
            sqlCmd.Append(defaultEntry).Append("'Y')");
        }

        var no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "TaxCategory NOT inserted");
        }

        sqlCmd = new StringBuilder(
            "INSERT INTO C_TaxCategory_Trl (AD_Language,C_TaxCategory_ID, Description,Name, IsTranslated,AD_Client_ID,AD_Org_ID,Created,Createdby,Updated,UpdatedBy)");
        sqlCmd.Append(
            " SELECT l.AD_Language,t.C_TaxCategory_ID, t.Description,t.Name, 'N',t.AD_Client_ID,t.AD_Org_ID,t.Created,t.Createdby,t.Updated,t.UpdatedBy FROM AD_Language l, C_TaxCategory t");
        sqlCmd.Append(" WHERE l.IsActive='Y' AND l.IsSystemLanguage='Y' AND l.IsBaseLanguage='N' AND t.C_TaxCategory_ID=")
            .Append(cTaxCategoryId);
        sqlCmd.Append(
            " AND NOT EXISTS (SELECT * FROM C_TaxCategory_Trl tt WHERE tt.AD_Language=l.AD_Language AND tt.C_TaxCategory_ID=t.C_TaxCategory_ID)");
        no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no < 0)
        {
            log.Log(LogLevel.Severe, "TaxCategory Translation NOT inserted");
        }

        //  Tax - Zero Rate
        var tax = new MTax(m_ctx, "Standard", 0m, cTaxCategoryId, TrxName); // Env.ZERO
        tax.IsDefault = "Y";
        if (tax.Save())
        {
            m_info!.Append(Msg.Translate(m_lang, "C_Tax_ID"))
                .Append('=').Append(tax.Name).Append('\n');
        }
        else
        {
            log.Log(LogLevel.Severe, "Tax NOT inserted");
        }

        return cTaxCategoryId;
    }

    /// <summary>Create Preference.</summary>
    /// <param name="attribute">attribute</param>
    /// <param name="value">value</param>
    /// <param name="adWindowId">window</param>
    private void CreatePreference(string attribute, string value, int adWindowId)
    {
        var adPreferenceId = GetNextID(GetAD_Client_ID(), "AD_Preference");
        var sqlCmd = new StringBuilder("INSERT INTO AD_Preference ");
        sqlCmd.Append("(AD_Preference_ID,").Append(m_stdColumns).Append(',');
        sqlCmd.Append("Attribute,Value,AD_Window_ID) VALUES (");
        sqlCmd.Append(adPreferenceId).Append(',').Append(m_stdValues).Append(',');
        sqlCmd.Append('\'').Append(attribute).Append("','").Append(value).Append("',");
        if (adWindowId == 0)
        {
            sqlCmd.Append("NULL)");
        }
        else
        {
            sqlCmd.Append(adWindowId).Append(')');
        }

        var no = DB.ExecuteUpdate(sqlCmd.ToString(), null, TrxName);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "Preference NOT inserted - " + attribute);
        }
    } // createPreference

    /// <summary>Get next id.</summary>
    /// <param name="adClientId">client</param>
    /// <param name="tableName">table name</param>
    /// <returns>id</returns>
    protected int GetNextID(int adClientId, string tableName)
        => DB.GetNextID(adClientId, tableName, TrxName); // TODO: Exception

    /// <summary>Get client.</summary>
    /// <returns>AD_Client_ID</returns>
    public int GetAD_Client_ID() => m_client!.GetAD_Client_ID();

    /// <summary>Get AD_Org_ID.</summary>
    /// <returns>AD_Org_ID</returns>
    public int GetAD_Org_ID() => m_org!.GetAD_Org_ID();

    /// <summary>Get AD_User_ID.</summary>
    /// <returns>AD_User_ID</returns>
    public int GetAD_User_ID() => AD_User_ID;

    /// <summary>Get info.</summary>
    /// <returns>Info</returns>
    public string GetInfo() => m_info!.ToString();

    /// <summary>Rollback internal transaction.</summary>
    public void Rollback()
    {
        try
        {
            m_trx!.Rollback();
            m_trx.Close();
        }
        catch (Exception)
        {
            // Java swallows the exception as well.
        }
    }

    /// <summary>Creates a bank and its (checking) bank account.</summary>
    public void CreateBank(string bankName, string? routingNo,
        string? accountNo, int currencyId)
    {
        var bank = new MBank(m_ctx, 0, TrxName);
        bank.Set_ValueOfColumn("AD_Org_ID", 0);
        bank.Name = bankName;
        bank.RoutingNo = routingNo;
        bank.SaveEx();

        // Java: MBankAccount is not ported; the generated C_BankAccount row is used instead (see remarks).
        var account = new X_C_BankAccount(m_ctx, 0, TrxName);
        account.Set_ValueOfColumn("C_Bank_ID", bank.C_Bank_ID);
        account.AccountNo = accountNo;
        account.C_Currency_ID = currencyId;
        account.BankAccountType = "C"; // Java: MBankAccount.BANKACCOUNTTYPE_Checking
        account.SaveEx();
    }

    // ------------------------------------------------------------------ absent-dependency recreations

    /// <summary>
    /// Reproduces <c>MClient.setupClientInfo(language)</c> (the C# <c>MClient</c> does not port it): creates the AD_Tree
    /// rows for the reference list 120 and the AD_ClientInfo row, and returns the account-element tree id that Java
    /// cached on the client and read through <c>getSetup_AD_Tree_Account_ID()</c>.
    /// </summary>
    private bool SetupClientInfo(MClient client, string? language, out int adTreeAccountId)
    {
        adTreeAccountId = 0;

        // Create Trees
        string sql;
        if (Env.IsBaseLanguage(language, "AD_Ref_List")) // Get TreeTypes & Name
        {
            sql = "SELECT Value, Name FROM AD_Ref_List WHERE AD_Reference_ID=120 AND IsActive='Y'";
        }
        else
        {
            sql = "SELECT l.Value, t.Name FROM AD_Ref_List l, AD_Ref_List_Trl t "
                  + "WHERE l.AD_Reference_ID=120 AND l.AD_Ref_List_ID=t.AD_Ref_List_ID AND l.IsActive='Y'"
                  + " AND t.AD_Language=" + DB.To_String(language);
        }

        //  Tree IDs
        var adTreeOrgId = 0;
        var adTreeBPartnerId = 0;
        var adTreeProjectId = 0;
        var adTreeSalesRegionId = 0;
        var adTreeProductId = 0;
        var adTreeCampaignId = 0;
        var adTreeActivityId = 0;

        var success = false;
        try
        {
            using var stmt = DB.PrepareStatement(sql, client.Get_TrxName());
            using var rs = stmt.ExecuteReader();
            while (rs.Read())
            {
                var value = JdbcRead.GetString(rs, 0);
                var name = client.Name + " " + JdbcRead.GetString(rs, 1);
                //
                if (MTree.TREETYPE_Organization.Equals(value))
                {
                    var tree = new MTree(client, name, value);
                    success = tree.Save();
                    adTreeOrgId = tree.AD_Tree_ID;
                }
                else if (MTree.TREETYPE_BPartner.Equals(value))
                {
                    var tree = new MTree(client, name, value);
                    success = tree.Save();
                    adTreeBPartnerId = tree.AD_Tree_ID;
                }
                else if (MTree.TREETYPE_Project.Equals(value))
                {
                    var tree = new MTree(client, name, value);
                    success = tree.Save();
                    adTreeProjectId = tree.AD_Tree_ID;
                }
                else if (MTree.TREETYPE_SalesRegion.Equals(value))
                {
                    var tree = new MTree(client, name, value);
                    success = tree.Save();
                    adTreeSalesRegionId = tree.AD_Tree_ID;
                }
                else if (MTree.TREETYPE_Product.Equals(value))
                {
                    var tree = new MTree(client, name, value);
                    success = tree.Save();
                    adTreeProductId = tree.AD_Tree_ID;
                }
                else if (MTree.TREETYPE_ElementValue.Equals(value))
                {
                    var tree = new MTree(client, name, value);
                    success = tree.Save();
                    adTreeAccountId = tree.AD_Tree_ID;
                }
                else if (MTree.TREETYPE_Campaign.Equals(value))
                {
                    var tree = new MTree(client, name, value);
                    success = tree.Save();
                    adTreeCampaignId = tree.AD_Tree_ID;
                }
                else if (MTree.TREETYPE_Activity.Equals(value))
                {
                    var tree = new MTree(client, name, value);
                    success = tree.Save();
                    adTreeActivityId = tree.AD_Tree_ID;
                }
                else if (MTree.TREETYPE_Menu.Equals(value)) // No Menu
                {
                    success = true;
                }
                else // PC (Product Category), BB (BOM)
                {
                    var tree = new MTree(client, name, value);
                    success = tree.Save();
                }

                if (!success)
                {
                    log.Log(LogLevel.Severe, "Tree NOT created: " + name);
                    break;
                }
            }
        }
        catch (DbException e1)
        {
            log.Log(LogLevel.Severe, "Trees", e1);
            success = false;
        }

        if (!success)
        {
            return false;
        }

        // Create ClientInfo
        var clientInfo = new MClientInfo(client,
            adTreeOrgId, adTreeBPartnerId, adTreeProjectId,
            adTreeSalesRegionId, adTreeProductId,
            adTreeCampaignId, adTreeActivityId, client.Get_TrxName());
        success = clientInfo.Save();
        return success;
    } // setupClientInfo

    /// <summary>
    /// Reproduces <c>MSequence.checkClientSequences(ctx, AD_Client_ID, trxName)</c>: creates the missing
    /// <c>DocumentNo_&lt;Table&gt;</c> AD_Sequence rows for all active non-view tables that carry a DocumentNo/Value
    /// column.
    /// </summary>
    private bool CheckClientSequences(IDictionary<string, object?> ctx, int adClientId, string? trxName)
    {
        var sql = "SELECT TableName "
                  + "FROM AD_Table t "
                  + "WHERE IsActive='Y' AND IsView='N'"
                  // Get all Tables with DocumentNo or Value
                  + " AND AD_Table_ID IN "
                  + "(SELECT AD_Table_ID FROM AD_Column "
                  + "WHERE ColumnName = 'DocumentNo' OR ColumnName = 'Value')"
                  // Ability to run multiple times
                  + " AND 'DocumentNo_' || TableName NOT IN "
                  + "(SELECT Name FROM AD_Sequence s "
                  + "WHERE s.AD_Client_ID=?)";
        var counter = 0;
        var success = true;
        //
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [adClientId], trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var tableName = JdbcRead.GetString(rs, 0)!;
                log.Fine("Add: " + tableName);
                var seq = CreateDocumentSequence(tableName, 0, trxName);
                seq.Set_ValueOfColumn("AD_Client_ID", adClientId);
                seq.Set_ValueOfColumn("AD_Org_ID", 0);
                if (seq.Save())
                {
                    counter++;
                }
                else
                {
                    log.Severe("Not created - AD_Client_ID=" + adClientId
                                                      + " - " + tableName);
                    success = false;
                }
            }
        }
        catch (DbException e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        log.Info("AD_Client_ID=" + adClientId
                              + " - created #" + counter
                              + " - success=" + success);
        return success;
    } // checkClientSequences

    /// <summary>
    /// Reproduces the <c>MSequence</c> AD_Sequence constructors that create a <c>DocumentNo_</c> sequence
    /// (<c>new MSequence(ctx, AD_Client_ID, tableName, trxName)</c> and
    /// <c>new MSequence(ctx, AD_Client_ID, sequenceName, StartNo, trxName)</c>).
    /// </summary>
    private X_AD_Sequence CreateDocumentSequence(string sequenceName, int startNo, string? trxName)
    {
        var seq = new X_AD_Sequence(m_ctx, 0, trxName);
        seq.SetClientOrg(GetAD_Client_IDOrZero(), 0); // Client Ownership
        seq.Name = startNo == 0 ? "DocumentNo_" + sequenceName : sequenceName;
        seq.Description = startNo == 0
            ? "DocumentNo/Value for Table " + sequenceName
            : sequenceName;
        if (startNo != 0)
        {
            seq.StartNo = startNo;
            seq.CurrentNext = startNo;
            seq.CurrentNextSys = startNo / 10;
        }
        else
        {
            seq.StartNo = 1000000; // MSequence.INIT_NO
            seq.CurrentNext = 1000000;
            seq.CurrentNextSys = 50000; // MSequence.INIT_SYS_NO
        }

        seq.IsAutoSequence = "Y";
        seq.IsTableID = "N";

        return seq;
    }

    /// <summary>Client id when a client row has already been created, otherwise 0.</summary>
    private int GetAD_Client_IDOrZero() => m_client?.GetAD_Client_ID() ?? 0;

    // ------------------------------------------------------------------ context helpers (Env.setContext gaps)

    /// <summary>Java <c>Env.setContext(ctx, WindowNo, context, String)</c>.</summary>
    private static void SetContext(IDictionary<string, object?> ctx, int windowNo, string context, string? value)
    {
        if (value is null || value.Length == 0)
        {
            ctx.Remove(windowNo + "|" + context);
        }
        else
        {
            ctx[windowNo + "|" + context] = value;
        }
    }

    /// <summary>Java <c>Env.setContext(ctx, context, String)</c>.</summary>
    private static void SetContextGlobal(IDictionary<string, object?> ctx, string context, string? value)
    {
        if (value is null || value.Length == 0)
        {
            ctx.Remove(context);
        }
        else
        {
            ctx[context] = value;
        }
    }
}
