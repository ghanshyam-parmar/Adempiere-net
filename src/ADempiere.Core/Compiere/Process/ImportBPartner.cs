using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import BPartners from I_BPartner.
/// Port of <c>org.compiere.process.ImportBPartner</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>MBPartner</c>, <c>MBPartnerLocation</c>, <c>MBPBankAccount</c> and <c>MProject</c> are not on disk. The
/// same <c>C_BPartner</c>, <c>C_BPartner_Location</c>, <c>C_BP_BankAccount</c> and <c>C_Project</c> rows are created,
/// updated and read through the generated <see cref="X_C_BPartner"/>, <see cref="X_C_BPartner_Location"/>,
/// <see cref="X_C_BP_BankAccount"/> and <see cref="X_C_Project"/> classes. The former hand-written model classes'
/// behaviour that is reproduced here: the <c>MBPartner(X_I_BPartner)</c> field mapping plus the defaults of
/// <c>MBPartner(ctx, 0, trxName)</c> (in <see cref="NewBPartner"/>), <c>MBPartnerLocation(MBPartner)</c>
/// (in <see cref="NewBPartnerLocation"/>) and the <c>MBPBankAccount(ctx, 0, trxName)</c> defaults
/// (in <see cref="NewBPBankAccount"/>); <c>MBPBankAccount.getByPartner</c> and <c>MBPartnerLocation.getForBPartner</c>
/// are the same queries as in Java.</item>
/// <item><c>ModelValidationEngine.get().fireImportValidate(...)</c> is omitted everywhere: the engine is not ported
/// (see <c>ModelValidator</c>).</item>
/// <item>Business validation that lived in <c>MBPartner.save()</c> (mandatory/unique <c>Value</c>, tax-id checks,
/// group caching) is not reproduced: only <see cref="PO.Save"/> runs, so the port writes the row without those
/// checks. The gap is a property of the missing model class, not of this process.</item>
/// <item><c>impBP.getC_Project()</c>/<c>getC_ProjectMemberType()</c> (the <c>get_ValueAsPO</c> accessors of the generated
/// import class) become explicit loads by id; the Java <c>Optional.ofNullable(...).ifPresent(...)</c> blocks become
/// <c>if (x is not null)</c>.</item>
/// <item>The generated C# classes emit some columns as read-only that Java's generated classes expose with a setter
/// (<c>Processed</c> of <c>I_BPartner</c>, <c>C_BPartner_ID</c> of <c>C_BPartner_Location</c>/<c>C_BP_BankAccount</c>,
/// <c>AD_Org_ID</c>/<c>C_AcctSchema_ID</c>-style keys, <c>R_AvsAddr</c>/<c>R_AvsZip</c>, <c>C_Project_ID</c> of
/// <c>C_ProjectMember</c>); the equivalent write is <see cref="PO.Set_ValueOfColumn"/> (the public
/// equivalent of the generated <c>set_ValueNoCheck</c> those Java setters use).</item>
/// <item>The <c>SOCREDITSTATUS_NoCreditCheck</c> and <c>BPBANKACCTUSE_Both</c> reference-list constants are declared
/// here with the Java values because the generator does not emit them.</item>
/// <item>Java keeps the <c>ResultSet</c> open while saving records; ADO.NET allows a single active reader per
/// connection, so the <c>I_BPartner</c> rows are materialized first and then processed in the same order.</item>
/// <item>Java's <c>Optional</c>/lambda usage and its <c>ResultSet</c>/<c>PreparedStatement</c> closing become
/// <c>using</c> declarations; <c>boolean</c> flag setters (<c>setIsVendor(true)</c>, <c>setIsACH(true)</c>, …) become
/// the <c>"Y"</c>/<c>"N"</c> property values, which is what the generated flag setters store.</item>
/// <item>Java's <c>catch (SQLException)</c> has no checked counterpart; the block catches <see cref="Exception"/>.</item>
/// </list>
/// </remarks>
public class ImportBPartner : SvrProcess, ImportProcess
{
    /// <summary>Client to be imported to.</summary>
    private int m_AD_Client_ID;

    /// <summary>Delete old Imported.</summary>
    private bool m_deleteOldImported;

    /// <summary>Only validate, don't import.</summary>
    private bool p_IsValidateOnly;

    /// <summary>Effective.</summary>
    private DateTime? m_DateValue;

    private const string SOCREDITSTATUS_NoCreditCheck = "X";
    private const string BPBANKACCTUSE_Both = "B";

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        for (var i = 0; i < parameters.Length; i++)
        {
            var name = parameters[i].GetParameterName();
            if (name == "AD_Client_ID")
            {
                m_AD_Client_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "DeleteOldImported")
            {
                m_deleteOldImported = parameters[i].GetParameterAsString() == "Y";
            }
            else if (name == "IsValidateOnly")
            {
                p_IsValidateOnly = parameters[i].GetParameterAsBoolean();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        m_DateValue ??= DateTime.Now;
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        StringBuilder? sql = null;
        var no = 0;
        var clientCheck = GetWhereClause() ?? "";

        //	****	Prepare	****

        //	Delete Old Imported
        if (m_deleteOldImported)
        {
            sql = new StringBuilder("DELETE I_BPartner "
                                    + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
            log.Fine("Delete Old Impored =" + no);
        }

        //	Set Client, Org, IsActive, Created/Updated
        sql = new StringBuilder("UPDATE I_BPartner ")
            .Append("SET AD_Client_ID = COALESCE (AD_Client_ID, ").Append(m_AD_Client_ID).Append("),")
            .Append(" AD_Org_ID = COALESCE (AD_Org_ID, 0),")
            .Append(" IsActive = COALESCE (IsActive, 'Y'),")
            .Append(" Created = COALESCE (Created, SysDate),")
            .Append(" CreatedBy = COALESCE (CreatedBy, 0),")
            .Append(" Updated = COALESCE (Updated, SysDate),")
            .Append(" UpdatedBy = COALESCE (UpdatedBy, 0),")
            .Append(" I_ErrorMsg = ' ', ")
            .Append(" I_IsImported = 'N' ")
            .Append("WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Reset=" + no);

        // ModelValidationEngine.get().fireImportValidate(this, null, null, ImportValidator.TIMING_BEFORE_VALIDATE);
        //	omitted: the validation engine is not ported.

        //	Set BP_Group
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET GroupValue=(SELECT MAX(Value) FROM C_BP_Group g WHERE g.IsDefault='Y'")
            .Append(" AND g.AD_Client_ID=i.AD_Client_ID) ");
        sql.Append("WHERE GroupValue IS NULL AND C_BP_Group_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Group Default=" + no);
        //
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET C_BP_Group_ID=(SELECT C_BP_Group_ID FROM C_BP_Group g")
            .Append(" WHERE i.GroupValue=g.Value AND g.AD_Client_ID=i.AD_Client_ID) ")
            .Append("WHERE C_BP_Group_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Group=" + no);
        //
        sql = new StringBuilder("UPDATE I_BPartner ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=").Append(Msg.ParseTranslation(GetCtx(), "@Invalid@ @C_BP_Group_ID@")).Append(", ' ")
            .Append("WHERE C_BP_Group_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Config("Invalid Group=" + no);

        //	Set Country
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET C_Country_ID=(SELECT C_Country_ID FROM C_Country c")
            .Append(" WHERE UPPER(i.CountryCode)=UPPER(c.CountryCode) AND c.AD_Client_ID IN (0, i.AD_Client_ID)) ")
            .Append("WHERE C_Country_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Country=" + no);
        //
        sql = new StringBuilder("UPDATE I_BPartner ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=").Append(Msg.ParseTranslation(GetCtx(), "@Invalid@ @C_Country_ID@")).Append(", ' ")
            .Append("WHERE C_Country_ID IS NULL AND (City IS NOT NULL OR Address1 IS NOT NULL)")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Config("Invalid Country=" + no);

        //	Set Region
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("Set RegionName=(SELECT MAX(Name) FROM C_Region r")
            .Append(" WHERE r.IsDefault='Y' AND r.C_Country_ID=i.C_Country_ID")
            .Append(" AND r.AD_Client_ID IN (0, i.AD_Client_ID)) ");
        sql.Append("WHERE RegionName IS NULL AND C_Region_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Region Default=" + no);
        //
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("Set C_Region_ID=(SELECT C_Region_ID FROM C_Region r")
            .Append(" WHERE UPPER(r.Name)=UPPER(i.RegionName) AND r.C_Country_ID=i.C_Country_ID")
            .Append(" AND r.AD_Client_ID IN (0, i.AD_Client_ID)) ")
            .Append("WHERE C_Region_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Region=" + no);
        //	For Place of birth
        //	Set Country
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET BirthCountry_ID=(SELECT C_Country_ID FROM C_Country c")
            .Append(" WHERE i.BirthCountryCode=c.CountryCode AND c.AD_Client_ID IN (0, i.AD_Client_ID)) ")
            .Append("WHERE BirthCountry_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Country=" + no);
        //
        sql = new StringBuilder("UPDATE I_BPartner ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=").Append(Msg.ParseTranslation(GetCtx(), "@Invalid@ @BirthCountry_ID@")).Append(", ' ")
            .Append("WHERE BirthCountry_ID IS NULL AND BirthCity IS NOT NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Config("Invalid Country=" + no);

        //	Set Region
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("Set BirthRegionName=(SELECT MAX(Name) FROM C_Region r")
            .Append(" WHERE r.IsDefault='Y' AND r.C_Country_ID=i.BirthCountry_ID")
            .Append(" AND r.AD_Client_ID IN (0, i.AD_Client_ID)) ");
        sql.Append("WHERE BirthRegionName IS NULL AND BirthRegion_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Region Default=" + no);
        //
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("Set BirthRegion_ID=(SELECT C_Region_ID FROM C_Region r")
            .Append(" WHERE UPPER(r.Name)=UPPER(i.BirthRegionName) AND r.C_Country_ID=i.BirthCountry_ID")
            .Append(" AND r.AD_Client_ID IN (0, i.AD_Client_ID)) ")
            .Append("WHERE BirthRegion_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Region=" + no);

        //
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=").Append(Msg.ParseTranslation(GetCtx(), "@Invalid@ @C_Country_ID@")).Append(", ' ")
            .Append("WHERE C_Region_ID IS NULL ")
            .Append(" AND EXISTS (SELECT * FROM C_Country c")
            .Append(" WHERE c.C_Country_ID=i.C_Country_ID AND c.HasRegion='Y')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Config("Invalid Region=" + no);

        //	Set Greeting
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET C_Greeting_ID=(SELECT C_Greeting_ID FROM C_Greeting g")
            .Append(" WHERE UPPER(i.BPContactGreeting)=UPPER(g.Name) AND g.AD_Client_ID IN (0, i.AD_Client_ID)) ")
            .Append("WHERE C_Greeting_ID IS NULL AND BPContactGreeting IS NOT NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Greeting=" + no);
        //
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=").Append(Msg.ParseTranslation(GetCtx(), "@Invalid@ @C_Greeting_ID@")).Append(", ' ")
            .Append("WHERE C_Greeting_ID IS NULL AND BPContactGreeting IS NOT NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Config("Invalid Greeting=" + no);

        // Existing User. Lookup by AD_User.Email + AD_User.Name - BPartner
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET C_BPartner_ID=")
            .Append("(SELECT MAX(C_BPartner_ID) FROM AD_User u ")
            .Append("WHERE UPPER(i.EMail)=UPPER(u.EMail) AND UPPER(i.ContactName)=UPPER(u.Name) AND u.AD_Client_ID=i.AD_Client_ID ")
            .Append("AND EXISTS (SELECT 1 FROM C_BPartner bp WHERE bp.C_BPartner_ID = u.C_BPartner_ID AND bp.Value = i.Value)) ")
            .Append("WHERE i.EMail IS NOT NULL AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Found EMail User=" + no);
        // Existing User. Lookup by AD_User.Email - BPartner
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET C_BPartner_ID=")
            .Append("(SELECT MAX(C_BPartner_ID) FROM AD_User u ")
            .Append("WHERE UPPER(i.EMail)=UPPER(u.EMail) AND u.AD_Client_ID=i.AD_Client_ID ")
            .Append("AND EXISTS (SELECT 1 FROM C_BPartner bp WHERE bp.C_BPartner_ID = u.C_BPartner_ID AND bp.Value = i.Value)) ")
            .Append("WHERE i.C_BPartner_ID IS NULL AND i.EMail IS NOT NULL AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Found EMail User=" + no);
        // Existing User. Lookup by AD_User.Email - AD_User
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET AD_User_ID=")
            .Append("(SELECT MAX(AD_User_ID) FROM AD_User u ")
            .Append("WHERE UPPER(i.EMail)=UPPER(u.EMail) AND UPPER(i.ContactName)=UPPER(u.Name) AND u.AD_Client_ID=i.AD_Client_ID ")
            .Append("AND EXISTS (SELECT 1 FROM C_BPartner bp WHERE bp.C_BPartner_ID = u.C_BPartner_ID AND bp.Value = i.Value)) ")
            .Append("WHERE i.EMail IS NOT NULL AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Found EMail User=" + no);
        // Existing User. Lookup by AD_User.Email - AD_User
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET AD_User_ID=")
            .Append("(SELECT MAX(AD_User_ID) FROM AD_User u ")
            .Append("WHERE UPPER(i.EMail)=UPPER(u.EMail) AND u.AD_Client_ID=i.AD_Client_ID ")
            .Append("AND EXISTS (SELECT 1 FROM C_BPartner bp WHERE bp.C_BPartner_ID = u.C_BPartner_ID AND bp.Value = i.Value)) ")
            .Append("WHERE i.AD_User_ID IS NULL AND i.EMail IS NOT NULL AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Found EMail User=" + no);
        //	Existing BPartner ? Match Value
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET C_BPartner_ID=(SELECT C_BPartner_ID FROM C_BPartner p")
            .Append(" WHERE UPPER(i.Value)=UPPER(p.Value) AND p.AD_Client_ID=i.AD_Client_ID) ")
            .Append("WHERE C_BPartner_ID IS NULL AND Value IS NOT NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Found BPartner=" + no);

        //	Existing Contact ? Match Name
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET AD_User_ID=(SELECT MAX(AD_User_ID) FROM AD_User c")
            .Append(" WHERE UPPER(i.ContactName)=UPPER(c.Name) AND i.C_BPartner_ID=c.C_BPartner_ID AND c.AD_Client_ID=i.AD_Client_ID) ")
            .Append("WHERE C_BPartner_ID IS NOT NULL AND AD_User_ID IS NULL AND ContactName IS NOT NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Found Contact=" + no);

        //  Existing Project ? Project Value
        sql = new StringBuilder("UPDATE  I_BPartner i SET C_Project_ID = (SELECT C_Project_ID FROM C_Project p ")
            .Append("WHERE UPPER(p.Value) = UPPER(i.ProjectValue)) WHERE i.ProjectValue IS NOT NULL AND I_IsImported='N'");
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Project =" + no);

        //  Existing Project Member Type? Project Member Type Value
        sql = new StringBuilder("UPDATE  I_BPartner i SET C_ProjectMemberType_ID = (SELECT C_ProjectMemberType_ID FROM C_ProjectMemberType pmt ")
            .Append("WHERE UPPER(pmt.Value) = UPPER(i.ProjectMemberTypeValue)) WHERE i.IsProjectMember='Y' AND I_IsImported='N'");
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Project Member Type =" + no);

        //		Existing Location ? Exact Match
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET C_BPartner_Location_ID=(SELECT C_BPartner_Location_ID")
            .Append(" FROM C_BPartner_Location bpl INNER JOIN C_Location l ON (bpl.C_Location_ID=l.C_Location_ID)")
            .Append(" WHERE i.C_BPartner_ID=bpl.C_BPartner_ID AND bpl.AD_Client_ID=i.AD_Client_ID")
            .Append(" AND (i.Address1=l.Address1 OR (i.Address1 IS NULL AND l.Address1 IS NULL))")
            .Append(" AND (i.Address2=l.Address2 OR (i.Address2 IS NULL AND l.Address2 IS NULL))")
            .Append(" AND (i.Address3=l.Address3 OR (i.Address3 IS NULL AND l.Address3 IS NULL))")
            .Append(" AND (i.Address4=l.Address4 OR (i.Address4 IS NULL AND l.Address4 IS NULL))")
            .Append(" AND (i.City=l.City OR (i.City IS NULL AND l.City IS NULL))")
            .Append(" AND (i.Postal=l.Postal OR (i.Postal IS NULL AND l.Postal IS NULL))")
            .Append(" AND (i.Postal_Add=l.Postal_Add OR (l.Postal_Add IS NULL AND l.Postal_Add IS NULL))")
            .Append(" AND i.C_Region_ID=l.C_Region_ID AND i.C_Country_ID=l.C_Country_ID) ")
            .Append("WHERE C_BPartner_ID IS NOT NULL AND C_BPartner_Location_ID IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Found Location=" + no);

        //	Interest Area
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET R_InterestArea_ID=(SELECT R_InterestArea_ID FROM R_InterestArea ia ")
            .Append("WHERE UPPER(i.InterestAreaName)=UPPER(ia.Name) AND ia.AD_Client_ID=i.AD_Client_ID) ")
            .Append("WHERE R_InterestArea_ID IS NULL AND InterestAreaName IS NOT NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Interest Area=" + no);

        // Value is mandatory error
        sql = new StringBuilder("UPDATE I_BPartner ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=").Append(Msg.ParseTranslation(GetCtx(), "@FillMandatory@ @Value@")).Append(", ' ")
            .Append("WHERE Value IS NULL ")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Config("Value is mandatory=" + no);

        // Set Bank
        sql = new StringBuilder("UPDATE I_BPartner i ")
            .Append("SET C_Bank_ID=(SELECT MAX(C_Bank_ID) FROM C_Bank b ")
            .Append("WHERE UPPER(i.BankName)=UPPER(b.Name) AND b.AD_Client_ID=i.AD_Client_ID) ")
            .Append("WHERE C_Bank_ID IS NULL AND BankName IS NOT NULL AND IsACH='Y'")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Fine("Set Bank=" + no);

        // Invalid Bank
        sql = new StringBuilder("UPDATE I_BPartner ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=").Append(Msg.ParseTranslation(GetCtx(), "@Invalid@ @C_Bank_ID@")).Append(", ' ")
            .Append("WHERE C_Bank_ID IS NULL AND BankName IS NOT NULL AND IsACH='Y'")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
        log.Config("Invalid Country=" + no);

        // ModelValidationEngine.get().fireImportValidate(this, null, null, ImportValidator.TIMING_AFTER_VALIDATE);
        //	omitted: the validation engine is not ported.

        CommitEx();
        if (p_IsValidateOnly)
        {
            return "Validated";
        }
        //	-------------------------------------------------------------------
        var noInsert = 0;
        var noUpdate = 0;

        //	Go through Records
        sql = new StringBuilder("SELECT * FROM I_BPartner ")
            .Append("WHERE I_IsImported='N'").Append(clientCheck);
        // gody: 20070113 - Order so the same values are consecutive.
        sql.Append(" ORDER BY Value, I_BPartner_ID");
        var whereClause = "";
        // Remember Previous BP Value BP is only first one, others are contacts.
        // All contacts share BP location.
        // bp and bpl declarations before loop, we need them for data.
        var oldBPValue = "";
        X_C_BPartner? bp = null;
        X_C_BPartner_Location? bpl = null;
        try
        {
            // Java iterates the open ResultSet while saving; the rows are materialized first (see the type remarks).
            var imports = new List<X_I_BPartner>();
            using (var pstmt = DB.PrepareStatement(sql.ToString(), trxName: Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    imports.Add(new X_I_BPartner(GetCtx(), rs, Get_TrxName()));
                }
            }

            foreach (var importPartner in imports)
            {
                // Remember Value - only first occurance of the value is BP
                var newBPValue = importPartner.Value;

                log.Fine("I_BPartner_ID=" + importPartner.I_BPartner_ID
                         + ", C_BPartner_ID=" + importPartner.C_BPartner_ID
                         + ", C_BPartner_Location_ID=" + importPartner.C_BPartner_Location_ID
                         + ", AD_User_ID=" + importPartner.AD_User_ID);

                if (!string.Equals(newBPValue, oldBPValue, StringComparison.Ordinal))
                {
                    //	****	Create/Update BPartner	****
                    bp = null;

                    if (importPartner.C_BPartner_ID == 0)	//	Insert new BPartner
                    {
                        bp = NewBPartner(importPartner);
                        // fireImportValidate omitted.
                        if (importPartner.BirthCountry_ID > 0)
                        {
                            SetPlaceOfBirthId(importPartner, bp);
                        }

                        SetTypeOfBPartner(importPartner, bp);

                        if (bp.Save())
                        {
                            importPartner.C_BPartner_ID = bp.C_BPartner_ID;
                            log.Finest("Insert BPartner - " + bp.C_BPartner_ID);
                            noInsert++;
                        }
                        else
                        {
                            sql = new StringBuilder("UPDATE I_BPartner i ")
                                .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                                .Append("'Cannot Insert BPartner, ' ")
                                .Append("WHERE I_BPartner_ID=").Append(importPartner.I_BPartner_ID);
                            DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
                            continue;
                        }
                    }
                    else				//	Update existing BPartner
                    {
                        bp = new X_C_BPartner(GetCtx(), importPartner.C_BPartner_ID, Get_TrxName());
                        //	if (impBP.getValue() != null)			//	not to overwite
                        //		bp.setValue(impBP.getValue());
                        if (importPartner.Name is not null)
                        {
                            bp.Name = importPartner.Name;
                            bp.Name2 = importPartner.Name2;
                        }

                        if (importPartner.DUNS is not null)
                        {
                            bp.DUNS = importPartner.DUNS;
                        }

                        if (importPartner.TaxID is not null)
                        {
                            bp.TaxID = importPartner.TaxID;
                        }

                        if (importPartner.NAICS is not null)
                        {
                            bp.NAICS = importPartner.NAICS;
                        }

                        if (importPartner.Description is not null)
                        {
                            bp.Description = importPartner.Description;
                        }

                        if (importPartner.C_BP_Group_ID != 0)
                        {
                            bp.C_BP_Group_ID = importPartner.C_BP_Group_ID;
                        }

                        //	Employee values
                        if (importPartner.Birthday is not null)
                        {
                            bp.Birthday = importPartner.Birthday;
                        }

                        if (importPartner.FathersName is not null)
                        {
                            bp.FathersName = importPartner.FathersName;
                        }

                        if (importPartner.BloodGroup is not null)
                        {
                            bp.BloodGroup = importPartner.BloodGroup;
                        }

                        if (importPartner.Gender is not null)
                        {
                            bp.Gender = importPartner.Gender;
                        }

                        //
                        // fireImportValidate omitted.
                        if (importPartner.BirthCountry_ID > 0)
                        {
                            SetPlaceOfBirthId(importPartner, bp);
                        }

                        SetTypeOfBPartner(importPartner, bp);

                        //
                        if (bp.Save())
                        {
                            log.Finest("Update BPartner - " + bp.C_BPartner_ID);
                            noUpdate++;
                        }
                        else
                        {
                            sql = new StringBuilder("UPDATE I_BPartner i ")
                                .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                                .Append("'Cannot Update BPartner, ' ")
                                .Append("WHERE I_BPartner_ID=").Append(importPartner.I_BPartner_ID);
                            DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
                            continue;
                        }
                    }
                }
                else
                {
                    importPartner.C_BPartner_ID = bp!.C_BPartner_ID;
                    importPartner.SaveEx();
                }

                oldBPValue = newBPValue;

                whereClause = " EXISTS(SELECT 1 FROM C_Location l, I_BPartner i "
                              + "WHERE "
                              + "l.C_Location_ID = C_BPartner_Location.C_Location_ID AND i.I_BPartner_ID = " + importPartner.I_BPartner_ID;

                if (!string.IsNullOrEmpty(importPartner.Address1))
                {
                    whereClause += " AND l.Address1 = i.Address1";
                }

                if (!string.IsNullOrEmpty(importPartner.Address2))
                {
                    whereClause += " AND l.Address2 = i.Address2";
                }

                if (!string.IsNullOrEmpty(importPartner.Address3))
                {
                    whereClause += " AND l.Address3 = i.Address3";
                }

                if (!string.IsNullOrEmpty(importPartner.Address4))
                {
                    whereClause += " AND l.Address4 = i.Address4";
                }

                if (!string.IsNullOrEmpty(importPartner.City))
                {
                    whereClause += " AND l.City = i.City";
                }

                if (importPartner.C_Region_ID != 0)
                {
                    whereClause += " AND l.C_Region_ID = i.C_Region_ID";
                }

                if (importPartner.C_Country_ID != 0)
                {
                    whereClause += " AND l.C_Country_ID = i.C_Country_ID";
                }

                if (!string.IsNullOrEmpty(importPartner.Postal))
                {
                    whereClause += " AND l.Postal = i.Postal";
                }

                if (!string.IsNullOrEmpty(importPartner.Postal_Add))
                {
                    whereClause += " AND l.Postal_Add = i.Postal_Add";
                }

                whereClause += ")";
                bpl = GetBPartnerLocation(importPartner.C_BPartner_ID, whereClause);
                if (bpl is not null)		//	Update Location
                {
                    //bpl = new MBPartnerLocation(getCtx(), importPartner.getC_BPartner_Location_ID(), get_TrxName());
                    var location = new MLocation(GetCtx(), bpl.C_Location_ID, Get_TrxName());
                    location.SetC_Country_ID(importPartner.C_Country_ID);
                    location.SetC_Region_ID(importPartner.C_Region_ID);
                    location.City = importPartner.City;
                    location.Address1 = importPartner.Address1;
                    location.Address2 = importPartner.Address2;
                    location.Address3 = importPartner.Address3;
                    location.Address4 = importPartner.Address4;
                    location.Postal = importPartner.Postal;
                    location.Postal_Add = importPartner.Postal_Add;
                    if (!location.Save())
                    {
                        log.Warning("Location not updated");
                    }
                    else
                    {
                        bpl.C_Location_ID = location.C_Location_ID;
                    }

                    if (importPartner.Phone is not null)
                    {
                        bpl.Phone = importPartner.Phone;
                    }

                    if (importPartner.Phone2 is not null)
                    {
                        bpl.Phone2 = importPartner.Phone2;
                    }

                    if (importPartner.Fax is not null)
                    {
                        bpl.Fax = importPartner.Fax;
                    }

                    // fireImportValidate omitted.
                    bpl.SaveEx();
                }
                else 	//	New Location
                {
                    if (importPartner.C_Country_ID != 0
                        && importPartner.Address1 is not null
                        && importPartner.City is not null)
                    {
                        var location = new MLocation(GetCtx(), importPartner.C_Country_ID,
                            importPartner.C_Region_ID, importPartner.City, Get_TrxName());
                        location.Address1 = importPartner.Address1;
                        location.Address2 = importPartner.Address2;
                        location.Address3 = importPartner.Address3;
                        location.Address4 = importPartner.Address4;
                        location.Postal = importPartner.Postal;
                        location.Postal_Add = importPartner.Postal_Add;
                        if (location.Save())
                        {
                            log.Finest("Insert Location - " + location.C_Location_ID);
                        }
                        else
                        {
                            Rollback();
                            noInsert--;
                            sql = new StringBuilder("UPDATE I_BPartner i ")
                                .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                                .Append("'Cannot Insert Location, ' ")
                                .Append("WHERE I_BPartner_ID=").Append(importPartner.I_BPartner_ID);
                            DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
                            continue;
                        }

                        //
                        bpl = NewBPartnerLocation(bp!);
                        bpl.C_Location_ID = location.C_Location_ID;
                        bpl.Phone = importPartner.Phone;
                        bpl.Phone2 = importPartner.Phone2;
                        bpl.Fax = importPartner.Fax;
                        // fireImportValidate omitted.
                        if (bpl.Save())
                        {
                            log.Finest("Insert BP Location - " + bpl.C_BPartner_Location_ID);
                            importPartner.C_BPartner_Location_ID = bpl.C_BPartner_Location_ID;
                        }
                        else
                        {
                            Rollback();
                            noInsert--;
                            sql = new StringBuilder("UPDATE I_BPartner i ")
                                .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                                .Append("'Cannot Insert BPLocation, ' ")
                                .Append("WHERE I_BPartner_ID=").Append(importPartner.I_BPartner_ID);
                            DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
                            continue;
                        }
                    }
                }

                //	****	Create/Update Contact	****
                MUser? user = null;
                if (importPartner.AD_User_ID != 0)
                {
                    user = new MUser(GetCtx(), importPartner.AD_User_ID, Get_TrxName());
                    if (user.C_BPartner_ID == 0)
                    {
                        user.C_BPartner_ID = bp!.C_BPartner_ID;
                    }
                    else if (user.C_BPartner_ID != bp!.C_BPartner_ID)
                    {
                        Rollback();
                        noInsert--;
                        sql = new StringBuilder("UPDATE I_BPartner i ")
                            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                            .Append("'BP of User <> BP, ' ")
                            .Append("WHERE I_BPartner_ID=").Append(importPartner.I_BPartner_ID);
                        DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
                        continue;
                    }

                    if (importPartner.C_Greeting_ID != 0)
                    {
                        user.C_Greeting_ID = importPartner.C_Greeting_ID;
                    }

                    var name = importPartner.ContactName;
                    if (name is null || name.Length == 0)
                    {
                        name = importPartner.EMail;
                    }

                    user.Name = name;
                    if (importPartner.Title is not null)
                    {
                        user.Title = importPartner.Title;
                    }

                    if (importPartner.ContactDescription is not null)
                    {
                        user.Description = importPartner.ContactDescription;
                    }

                    if (importPartner.Comments is not null)
                    {
                        user.Comments = importPartner.Comments;
                    }

                    if (importPartner.Phone is not null)
                    {
                        user.Phone = importPartner.Phone;
                    }

                    if (importPartner.Phone2 is not null)
                    {
                        user.Phone2 = importPartner.Phone2;
                    }

                    if (importPartner.Fax is not null)
                    {
                        user.Fax = importPartner.Fax;
                    }

                    if (importPartner.EMail is not null)
                    {
                        user.SetEMail(importPartner.EMail);
                    }

                    if (importPartner.Birthday is not null)
                    {
                        user.Birthday = importPartner.Birthday;
                    }

                    if (bpl is not null)
                    {
                        user.C_BPartner_Location_ID = bpl.C_BPartner_Location_ID;
                    }

                    // fireImportValidate omitted.
                    if (user.Save())
                    {
                        log.Finest("Update BP Contact - " + user.AD_User_ID);
                    }
                    else
                    {
                        Rollback();
                        noInsert--;
                        sql = new StringBuilder("UPDATE I_BPartner i ")
                            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                            .Append("'Cannot Update BP Contact, ' ")
                            .Append("WHERE I_BPartner_ID=").Append(importPartner.I_BPartner_ID);
                        DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
                        continue;
                    }

                    // Set Project data
                    SetProjectInfo(importPartner, user);
                }
                else 	//	New Contact
                {
                    if (importPartner.ContactName is not null || importPartner.EMail is not null)
                    {
                        user = new MUser(bp!);
                        if (importPartner.C_Greeting_ID != 0)
                        {
                            user.C_Greeting_ID = importPartner.C_Greeting_ID;
                        }

                        var name = importPartner.ContactName;
                        if (name is null || name.Length == 0)
                        {
                            name = importPartner.EMail;
                        }

                        user.Name = name;
                        user.Title = importPartner.Title;
                        user.Description = importPartner.ContactDescription;
                        user.Comments = importPartner.Comments;
                        user.Phone = importPartner.Phone;
                        user.Phone2 = importPartner.Phone2;
                        user.Fax = importPartner.Fax;
                        user.SetEMail(importPartner.EMail);
                        user.Birthday = importPartner.Birthday;
                        // Contact Project Data Imformation
                        if (bpl is not null)
                        {
                            user.C_BPartner_Location_ID = bpl.C_BPartner_Location_ID;
                        }

                        // fireImportValidate omitted.
                        if (user.Save())
                        {
                            log.Finest("Insert BP Contact - " + user.AD_User_ID);
                            importPartner.AD_User_ID = user.AD_User_ID;
                        }
                        else
                        {
                            Rollback();
                            noInsert--;
                            sql = new StringBuilder("UPDATE I_BPartner i ")
                                .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                                .Append("'Cannot Insert BPContact, ' ")
                                .Append("WHERE I_BPartner_ID=").Append(importPartner.I_BPartner_ID);
                            DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
                            continue;
                        }

                        // Set Project information
                        SetProjectInfo(importPartner, user);
                    }
                }

                //	Interest Area
                if (importPartner.R_InterestArea_ID != 0 && user is not null)
                {
                    var ci = MContactInterest.Get(GetCtx(),
                        importPartner.R_InterestArea_ID, user.GetID(),
                        true, Get_TrxName());
                    ci.SaveEx();		//	don't subscribe or re-activate
                }

                //
                whereClause = "IsACH = 'Y' AND EXISTS (SELECT 1 FROM I_BPartner i WHERE i.I_BPartner_ID = "
                              + importPartner.I_BPartner_ID + " AND i.A_Name = C_BP_BankAccount.A_Name";
                if (importPartner.IsACH == "Y")
                {
                    whereClause += " AND C_Bank_ID = i.C_Bank_ID";
                }

                whereClause += ")";

                var bpBankAccount = GetBPBankAccount(importPartner.C_BPartner_ID, whereClause)
                                    ?? NewBPBankAccount();

                var isACH = importPartner.IsACH == "Y";
                if ((isACH
                     && importPartner.C_Bank_ID != 0
                     && importPartner.A_Name is not null)
                    || (!isACH
                        && importPartner.A_Name is not null))
                {
                    bpBankAccount.Set_ValueOfColumn(X_C_BP_BankAccount.COLUMNNAME_C_BPartner_ID, importPartner.C_BPartner_ID);
                    bpBankAccount.IsACH = isACH ? "Y" : "N";

                    bpBankAccount.IsACH = isACH ? "Y" : "N";
                    bpBankAccount.CreditCardType = importPartner.CreditCardType;
                    bpBankAccount.CreditCardNumber = importPartner.CreditCardNumber;
                    bpBankAccount.CreditCardVV = importPartner.CreditCardVV;
                    bpBankAccount.CreditCardExpMM = importPartner.CreditCardExpMM;
                    bpBankAccount.CreditCardExpYY = importPartner.CreditCardExpYY;

                    bpBankAccount.BPBankAcctUse = importPartner.BPBankAcctUse;
                    bpBankAccount.IBAN = importPartner.IBAN;
                    bpBankAccount.C_Bank_ID = importPartner.C_Bank_ID;
                    bpBankAccount.BankAccountType = importPartner.BankAccountType;
                    bpBankAccount.RoutingNo = importPartner.RoutingNo;
                    bpBankAccount.AccountNo = importPartner.AccountNo;

                    bpBankAccount.A_Name = importPartner.A_Name;
                    bpBankAccount.A_Street = importPartner.A_Street;
                    bpBankAccount.A_City = importPartner.A_City;
                    bpBankAccount.A_Zip = importPartner.A_Zip;
                    bpBankAccount.A_State = importPartner.A_State;
                    bpBankAccount.A_Country = importPartner.A_Country;
                    bpBankAccount.A_Ident_DL = importPartner.A_Ident_DL;
                    bpBankAccount.A_Ident_SSN = importPartner.A_Ident_SSN;
                    bpBankAccount.A_EMail = importPartner.A_EMail;
                    bpBankAccount.Set_ValueOfColumn(X_C_BP_BankAccount.COLUMNNAME_R_AvsAddr, importPartner.R_AvsAddr);
                    bpBankAccount.Set_ValueOfColumn(X_C_BP_BankAccount.COLUMNNAME_R_AvsZip, importPartner.R_AvsZip);
                    bpBankAccount.Save();

                    importPartner.C_BP_BankAccount_ID = bpBankAccount.C_BP_BankAccount_ID;
                }

                //
                importPartner.I_IsImported = "Y";
                importPartner.Set_ValueOfColumn(X_I_BPartner.COLUMNNAME_Processed, "Y");
                importPartner.Processing = "N";
                importPartner.SaveEx();
                CommitEx();
            }	//	for all I_Product
        }
        catch (Exception e)
        {
            Rollback();
            throw new DBException(e, sql?.ToString() ?? "");
        }
        finally
        {
            //	Set Error to indicator to not imported
            sql = new StringBuilder("UPDATE I_BPartner ")
                .Append("SET I_IsImported='N', Updated=SysDate ")
                .Append("WHERE I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdateEx(sql.ToString(), Get_TrxName());
            AddLog(0, null, no, "@Errors@");
            AddLog(0, null, noInsert, "@C_BPartner_ID@: @Inserted@");
            AddLog(0, null, noUpdate, "@C_BPartner_ID@: @Updated@");
        }

        return "";
    }	//	doIt

    /// <summary>
    /// Creates a new business partner from an import record.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>new MBPartner(importPartner)</c>: <c>MBPartner</c> is not on disk, so the <c>C_BPartner</c>
    /// row is built with the generated <see cref="X_C_BPartner"/>. The field mapping is the one of the
    /// <c>MBPartner(X_I_BPartner)</c> constructor, and the defaults are the ones <c>MBPartner(ctx, 0, trxName)</c> sets
    /// (customer/prospect, no vendor/employee/sales-rep, zero credit limits, no credit check).
    /// </remarks>
    /// <param name="impBP">Import record.</param>
    /// <returns>The new business partner, unsaved.</returns>
    private X_C_BPartner NewBPartner(X_I_BPartner impBP)
    {
        var bp = new X_C_BPartner(GetCtx(), 0, Get_TrxName());
        bp.SetClientOrg(impBP);
        bp.Set_ValueOfColumn("UpdatedBy", impBP.UpdatedBy);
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

        bp.Value = value;
        var name = impBP.Name;
        if (string.IsNullOrEmpty(name))
        {
            name = impBP.ContactName;
        }

        if (string.IsNullOrEmpty(name))
        {
            name = impBP.EMail;
        }

        bp.Name = name;
        bp.Name2 = impBP.Name2;
        bp.Description = impBP.Description;
        //	setHelp(impBP.getHelp());
        bp.DUNS = impBP.DUNS;
        bp.TaxID = impBP.TaxID;
        bp.NAICS = impBP.NAICS;
        bp.C_BP_Group_ID = impBP.C_BP_Group_ID;
        //	Employee values
        bp.Birthday = impBP.Birthday;
        bp.FathersName = impBP.FathersName;
        bp.BloodGroup = impBP.BloodGroup;
        //	setPlaceOfBirth(impBP.getPlaceOfBirth()); //todo : Need be impleented setPlaceOfBirth_ID(...)
        bp.Gender = impBP.Gender;

        //	Defaults of MBPartner(ctx, 0, trxName)
        bp.IsCustomer = "Y";
        bp.IsProspect = "Y";
        bp.SendEMail = "N";
        bp.IsOneTime = "N";
        bp.IsVendor = "N";
        bp.IsSummary = "N";
        bp.IsEmployee = "N";
        bp.IsSalesRep = "N";
        bp.IsTaxExempt = "N";
        bp.IsPOTaxExempt = "N";
        bp.IsDiscountPrinted = "N";
        //
        bp.SO_CreditLimit = 0m;
        bp.Set_ValueOfColumn(X_C_BPartner.COLUMNNAME_SO_CreditUsed, 0m);
        bp.TotalOpenBalance = 0m;
        bp.SOCreditStatus = SOCREDITSTATUS_NoCreditCheck;
        //
        bp.FirstSale = null;
        bp.ActualLifeTimeValue = 0m;
        bp.PotentialLifeTimeValue = 0m;
        bp.AcqusitionCost = 0m;
        bp.ShareOfCustomer = 0;
        bp.SalesVolume = 0;
        return bp;
    }

    /// <summary>
    /// Creates a new business-partner location for a partner.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>new MBPartnerLocation(bp)</c> built on <see cref="X_C_BPartner_Location"/>; the
    /// <c>C_BPartner_ID</c> column is emitted read-only, so it is written through
    /// <see cref="PO.Set_ValueOfColumn"/>.
    /// </remarks>
    /// <param name="bp">Business partner.</param>
    /// <returns>The new location, unsaved.</returns>
    private X_C_BPartner_Location NewBPartnerLocation(X_C_BPartner bp)
    {
        var bpl = new X_C_BPartner_Location(GetCtx(), 0, Get_TrxName());
        bpl.SetClientOrg(bp);
        bpl.Name = ".";
        bpl.IsShipTo = "Y";
        bpl.IsRemitTo = "Y";
        bpl.IsPayFrom = "Y";
        bpl.IsBillTo = "Y";
        bpl.Set_ValueOfColumn(X_C_BPartner_Location.COLUMNNAME_C_BPartner_ID, bp.C_BPartner_ID);
        return bpl;
    }

    /// <summary>
    /// Reads the locations of a partner with the same where clause as <c>MBPartnerLocation.getForBPartner</c>.
    /// </summary>
    /// <param name="c_BPartner_ID">Business partner.</param>
    /// <param name="whereClause">Additional where clause.</param>
    /// <returns>The first matching location, or <see langword="null"/>.</returns>
    private X_C_BPartner_Location? GetBPartnerLocation(int c_BPartner_ID, string? whereClause)
    {
        var finalWhereClause = "C_BPartner_ID=?";
        if (!string.IsNullOrEmpty(whereClause))
        {
            finalWhereClause += " AND " + whereClause;
        }

        return new Query(GetCtx(), I_C_BPartner_Location.Table_Name, finalWhereClause, Get_TrxName())
            .SetParameters(c_BPartner_ID)
            .First<X_C_BPartner_Location>();
    }

    /// <summary>
    /// Creates a new bank account with the defaults of <c>MBPBankAccount(ctx, 0, trxName)</c>.
    /// </summary>
    /// <returns>The new bank account, unsaved.</returns>
    private X_C_BP_BankAccount NewBPBankAccount()
    {
        var account = new X_C_BP_BankAccount(GetCtx(), 0, Get_TrxName());
        account.IsACH = "N";
        account.BPBankAcctUse = BPBANKACCTUSE_Both;
        return account;
    }

    /// <summary>
    /// Reads the bank accounts of a partner with the same where clause as <c>MBPBankAccount.getByPartner</c>.
    /// </summary>
    /// <param name="c_BPartner_ID">Business partner.</param>
    /// <param name="whereClause">Additional where clause.</param>
    /// <returns>The first matching bank account, or <see langword="null"/>.</returns>
    private X_C_BP_BankAccount? GetBPBankAccount(int c_BPartner_ID, string? whereClause)
    {
        var finalWhereClause = X_C_BP_BankAccount.COLUMNNAME_C_BPartner_ID + "=?";
        if (!string.IsNullOrEmpty(whereClause))
        {
            finalWhereClause += " AND " + whereClause;
        }

        return new Query(GetCtx(), I_C_BP_BankAccount.Table_Name, finalWhereClause, Get_TrxName())
            .SetParameters(c_BPartner_ID)
            .SetOnlyActiveRecords(true)
            .First<X_C_BP_BankAccount>();
    }

    /// <summary>
    /// Set Project data of a user (project manager / project member).
    /// </summary>
    /// <remarks>
    /// Substitution for the Java <c>Optional.ofNullable(...).ifPresent(...)</c> blocks and for the
    /// <c>get_ValueAsPO</c> accessors <c>getC_Project()</c>/<c>getC_ProjectMemberType()</c>: the records are loaded by id
    /// and the blocks become <c>if (x is not null)</c>.
    /// </remarks>
    /// <param name="importPartner">Import record.</param>
    /// <param name="user">Contact.</param>
    private void SetProjectInfo(X_I_BPartner importPartner, MUser user)
    {
        // Contact Project Data Imformation
        if (importPartner.IsProjectManager == "Y")
        {
            user.IsProjectManager = "Y";
            var project = GetProject(importPartner);
            if (project is not null)
            {
                if (project.ProjectManager_ID <= 0)
                {
                    project.ProjectManager_ID = user.GetID();
                    project.SaveEx();
                }
            }
        }

        if (importPartner.IsProjectMember == "Y")
        {
            user.IsProjectMember = "Y";
            var project = GetProject(importPartner);
            if (project is not null)
            {
                var projectMemberType = GetProjectMemberType(importPartner);
                var projectMember = new X_C_ProjectMember(GetCtx(), 0, Get_TrxName());
                projectMember.Set_ValueOfColumn(X_C_ProjectMember.COLUMNNAME_C_Project_ID, project.C_Project_ID);
                projectMember.AD_User_ID = user.GetID();
                projectMember.NotificationType = user.NotificationType;
                if (projectMemberType is not null)
                {
                    projectMember.C_ProjectMemberType_ID = projectMemberType.C_ProjectMemberType_ID;
                }

                projectMember.SaveEx();
            }
        }
    }

    /// <summary>
    /// The project of an import record, or <see langword="null"/>.
    /// </summary>
    /// <param name="importPartner">Import record.</param>
    /// <returns>The project, or <see langword="null"/>.</returns>
    private X_C_Project? GetProject(X_I_BPartner importPartner)
        => importPartner.C_Project_ID == 0
            ? null
            : new X_C_Project(GetCtx(), importPartner.C_Project_ID, Get_TrxName());

    /// <summary>
    /// The project member type of an import record, or <see langword="null"/>.
    /// </summary>
    /// <param name="importPartner">Import record.</param>
    /// <returns>The project member type, or <see langword="null"/>.</returns>
    private X_C_ProjectMemberType? GetProjectMemberType(X_I_BPartner importPartner)
        => importPartner.C_ProjectMemberType_ID == 0
            ? null
            : new X_C_ProjectMemberType(GetCtx(), importPartner.C_ProjectMemberType_ID, Get_TrxName());

    /// <summary>The where clause of the import.</summary>
    public string? GetWhereClause() => " AND AD_Client_ID=" + m_AD_Client_ID;

    /// <summary>The table being imported into.</summary>
    public string? GetImportTableName() => X_I_BPartner.Table_Name;

    /// <summary>
    /// Get Birth of place.
    /// </summary>
    /// <remarks>
    /// Substitution for the <c>MBPartner</c> parameter: the partner is the generated <see cref="X_C_BPartner"/>, whose
    /// <c>PlaceOfBirth_ID</c> has a setter.
    /// </remarks>
    /// <param name="impBP">Import record.</param>
    /// <param name="partner">Business partner.</param>
    private void SetPlaceOfBirthId(X_I_BPartner impBP, X_C_BPartner partner)
    {
        //	****	Create/Update BPartner Location	****
        var placeOfBirthId = impBP.PlaceOfBirth_ID;
        if (placeOfBirthId == 0
            && impBP.C_BPartner_ID > 0)
        {
            placeOfBirthId = partner.PlaceOfBirth_ID;
        }

        var location = new MLocation(GetCtx(), placeOfBirthId, Get_TrxName());
        location.SetC_Country_ID(impBP.BirthCountry_ID);
        location.SetC_Region_ID(impBP.BirthRegion_ID);
        location.City = impBP.BirthCity;
        location.Postal = impBP.BirthPostal;
        if (!location.Save())
        {
            log.Warning("Location not updated");
        }

        //	return location
        impBP.PlaceOfBirth_ID = location.C_Location_ID;
        partner.PlaceOfBirth_ID = location.C_Location_ID;
    }

    /// <summary>
    /// Set type of Business Partner.
    /// </summary>
    /// <param name="impBP">Import record.</param>
    /// <param name="bp">Business partner.</param>
    private void SetTypeOfBPartner(X_I_BPartner impBP, X_C_BPartner bp)
    {
        if (impBP.IsVendor == "Y")
        {
            bp.IsVendor = "Y";
            bp.IsCustomer = "N"; // It is put to false since by default in C_BPartner is true
        }

        if (impBP.IsEmployee == "Y")
        {
            bp.IsEmployee = "Y";
            bp.IsCustomer = "N"; // It is put to false since by default in C_BPartner is true
        }

        // it has to be the last if, to subscribe the bp.setIsCustomer (false) of the other two
        if (impBP.IsCustomer == "Y")
        {
            bp.IsCustomer = "Y";
        }
    }	//	setTypeOfBPartner
}	//	ImportBPartner
