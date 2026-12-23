using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Process to create a new client (tenant).
/// Port of <c>org.adempiere.process.InitialClientSetup</c> (273 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class extends the generated <c>InitialClientSetupAbstract</c>, which is on disk as
/// <see cref="InitialClientSetupAbstract"/> in this namespace, so <see cref="Prepare"/> only delegates to it and the
/// parameter getters (<c>getClientName()</c>, <c>getCoAFile()</c>, <c>isUseBPDimension()</c>, ...) are the base's
/// <c>Get*</c>/<c>Is*</c> members.</para>
/// <para>Language mappings: <c>java.io.File</c> → <see cref="FileInfo"/> (with <see cref="CanRead"/> reproducing Java's
/// <c>File.canRead</c> the same way <c>Compiere.Model.MAttachment</c> does); <c>Properties</c>/<c>FileInputStream</c> only
/// appeared in the Java <c>main</c> harness, which is not ported (see below); <c>DB.executeUpdate(sql, params, false,
/// trxName)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> (the Java <c>logError</c>
/// argument has no ported counterpart); <c>Query.list()</c> → <see cref="Query.List{T}"/>; <c>log.info</c>/<c>log.fine</c> →
/// <see cref="CLogger.Info"/>/<see cref="CLogger.Fine"/>; <c>Util.isEmpty</c> →
/// <see cref="global::Compiere.Util.Util.IsEmpty(string?)"/>; <c>KeyNamePair</c> keeps its ported shape.</para>
/// <para>Substitutions and omissions:</para>
/// <list type="bullet">
/// <item><c>Class.forName("org.compiere.model.MSetup_" + country.getCountryCode())</c>: no country-specific setup class is
/// ported (the reflective lookup swallows its failure in Java as well), so the base <see cref="MSetup"/> is used and the
/// <see cref="MCountry"/> local that only fed the class name is dropped (an unused local is not allowed in this port).</item>
/// <item><c>MCity.get(...)</c> returns <see langword="null"/> in this port when the city does not exist (Java returns a
/// record with id 0); the name comparison uses the null-safe <see cref="string.Equals(string?, string?, StringComparison)"/>
/// overload, which is the same result as Java's <c>String.equals</c> for a resolved city.</item>
/// <item><c>chartofAccountsFile.exists()/canRead()/isFile()/length()</c> →
/// <see cref="FileSystemInfo.Exists"/>/<see cref="CanRead"/>/<see cref="FileSystemInfo.Attributes"/>
/// (<see cref="FileAttributes.Directory"/>) / <see cref="FileInfo.Length"/>.</item>
/// <item>The Java <c>main(String[])</c> developer harness is not ported: it needs <c>Adempiere.startupEnvironment</c> (not on
/// disk), <c>java.util.Properties</c>/<c>FileInputStream</c>, and it drives a process instance outside the transaction
/// managed by <see cref="SvrProcess"/>. Nothing in the process itself depends on it.</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/>; checked exceptions are not declared.</item>
/// </list>
/// </remarks>
public class InitialClientSetup : InitialClientSetupAbstract
{
    /// <summary>WindowNo for this process.</summary>
    public const int WINDOW_THIS_PROCESS = 9999;

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        log.Info("InitialClientSetup"
                + ": ClientName=" + GetClientName()
                + ", OrgValue=" + GetOrgValue()
                + ", OrgName=" + GetOrgName()
                + ", AdminUserName=" + GetAdminUserName()
                + ", NormalUserName=" + GetNormalUserName()
                + ", C_Currency_ID=" + GetCurrencyId()
                + ", C_Country_ID=" + GetCountryId()
                + ", C_Region_ID=" + GetRegionId()
                + ", CityName=" + GetCityName()
                + ", C_City_ID=" + GetCityId()
                + ", IsUseBPDimension=" + IsUseBPDimension()
                + ", IsUseProductDimension=" + IsUseProductDimension()
                + ", IsUseProjectDimension=" + IsUseProjectDimension()
                + ", IsUseCampaignDimension=" + IsUseCampaignDimension()
                + ", IsUseSalesRegionDimension=" + IsUseSalesRegionDimension()
                + ", ChartofAccountsFile=" + GetCoAFile()
            );
        // Validations
        // Validate Mandatory parameters
        if (global::Compiere.Util.Util.IsEmpty(GetClientName())
            || global::Compiere.Util.Util.IsEmpty(GetOrgName())
            || GetCurrencyId() <= 0
            || GetCountryId() <= 0
            || global::Compiere.Util.Util.IsEmpty(GetCoAFile())
            )
        {
            throw new ArgumentException("Missing required parameters");
        }

        // Validate Uniqueness of client and users name
        //	Unique Client Name
        if (DB.ExecuteUpdate("UPDATE AD_Client SET CreatedBy=0 WHERE Name=?", new object?[] { GetClientName() }, null) != 0)
        {
            throw new AdempiereException("@NotUnique@ " + GetClientName());
        }

        //	Unique User Names
        if (DB.ExecuteUpdate("UPDATE AD_User SET CreatedBy=0 WHERE Name=?", new object?[] { GetAdminUserName() }, null) != 0)
        {
            throw new AdempiereException("@NotUnique@ " + GetAdminUserName());
        }
        if (DB.ExecuteUpdate("UPDATE AD_User SET CreatedBy=0 WHERE Name=?", new object?[] { GetNormalUserName() }, null) != 0)
        {
            throw new AdempiereException("@NotUnique@ " + GetNormalUserName());
        }

        // City_ID overrides CityName if both used
        if (GetCityId() > 0)
        {
            var city = MCity.Get(GetCtx(), GetCityId());
            if (city is not null && !string.Equals(city.Name, GetCityName(), StringComparison.Ordinal))
            {
                log.Info("City name changed from " + GetCityName() + " to " + city.Name);
                SetCityName(city.Name);
            }
        }

        // Validate existence and read permissions on CoA file
        var chartofAccountsFile = new FileInfo(GetCoAFile() ?? "");
        if (!chartofAccountsFile.Exists)
        {
            throw new AdempiereException("CoaFile " + GetCoAFile() + " does not exist");
        }
        if (!CanRead(chartofAccountsFile))
        {
            throw new AdempiereException("Cannot read CoaFile " + GetCoAFile());
        }
        if ((chartofAccountsFile.Attributes & FileAttributes.Directory) != 0)
        {
            throw new AdempiereException("CoaFile " + GetCoAFile() + " is not a file");
        }
        if (chartofAccountsFile.Length <= 0L)
        {
            throw new AdempiereException("CoaFile " + GetCoAFile() + " is empty");
        }

        // Process
        //	Java: Class.forName("org.compiere.model.MSetup_" + country.getCountryCode()) - no country-specific setup class
        //	is ported, so the base setup is used (see the type remarks).
        var setup = new MSetup();

        setup.Initialize(Env.GetCtx(), WINDOW_THIS_PROCESS);
        if (!setup.CreateClient(GetClientName(), GetOrgValue(), GetOrgName(), GetAdminUserName(), GetNormalUserName()
                , GetPhone(), GetPhone2(), GetFax(), GetEMail(), GetTaxID(), GetDUNS(), GetLogo(), GetCountryId()))
        {
            setup.Rollback();
            throw new AdempiereException("Create client failed");
        }
        AddLog(setup.GetInfo());
        //  Generate Accounting
        var currency = MCurrency.Get(GetCtx(), GetCurrencyId());
        var currencyKeyNamePair = new KeyNamePair(GetCurrencyId(), currency.Description);
        if (!setup.CreateAccounting(currencyKeyNamePair,
                IsUseProductDimension(), IsUseBPDimension(), IsUseProjectDimension(),
            IsUseCampaignDimension(), IsUseSalesRegionDimension(), GetStartDate(), GetHistoryYears(),
            chartofAccountsFile))
        {
            setup.Rollback();
            throw new AdempiereException("@AccountSetupError@");
        }
        //  Generate Entities
        if (!setup.CreateEntities(GetCountryId(), GetCityName(), GetRegionId(), GetCurrencyId(), GetPostal(), GetAddress1()))
        {
            setup.Rollback();
            throw new AdempiereException("@AccountSetupError@");
        }
        // Create Bank
        if (!global::Compiere.Util.Util.IsEmpty(GetBankName())
            && !global::Compiere.Util.Util.IsEmpty(GetRoutingNo())
            && !global::Compiere.Util.Util.IsEmpty(GetAccountNo()))
        {
            setup.CreateBank(GetBankName() ?? "", GetRoutingNo(), GetAccountNo(), GetCurrencyId());
        }
        // load chart of accounts
        if (!setup.ImportChart(chartofAccountsFile))
        {
            setup.Rollback();
            throw new AdempiereException("@AccountSetupError@");
        }
        AddLog(setup.GetInfo());
        //	Create Print Documents
        PrintUtil.SetupPrintForm(setup.GetAD_Client_ID());
        // Update translation after create a new tenant
        var whereClause = X_AD_Language.COLUMNNAME_IsSystemLanguage + "='Y' AND " + X_AD_Language.COLUMNNAME_IsActive + "='Y'"; //Adempiere-53 Changes
        var list = new Query(Env.GetCtx(), MLanguage.Table_Name, whereClause, Get_TrxName()).List<MLanguage>();
        foreach (var lang in list)
        {
            log.Fine("Updating Translation - " + lang);
            lang.Maintain(true);
        }	//	for

        return "@OK@";
    }

    /// <summary>Whether the file can be opened for reading (Java's <c>File.canRead</c>).</summary>
    /// <param name="file">File.</param>
    /// <returns>Whether the file is readable.</returns>
    private static bool CanRead(FileInfo file)
    {
        try
        {
            using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
