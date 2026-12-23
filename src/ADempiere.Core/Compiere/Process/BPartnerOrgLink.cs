using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Link Business Partner to Organization. Either to existing or create new one.
/// Port of <c>org.compiere.process.BPartnerOrgLink</c> (189 lines).
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; Java's generated <c>setValue</c>/<c>setName</c>/... setters become the
/// matching generated properties. <c>AdempiereUserError</c> is not ported as a separate type, so the two failures are
/// thrown as <see cref="AdempiereException"/> with the same messages (the project convention); Java's
/// <c>IllegalArgumentException</c> is the CLR <see cref="ArgumentException"/>.</para>
/// <para>Substitution for the unported <c>MOrg.afterSave</c> hook:</para>
/// <list type="bullet">
/// <item>Java's <c>org.save()</c> creates the <c>AD_OrgInfo</c> row in <c>MOrg.afterSave(newRecord)</c>
/// (<c>MOrgInfo info = new MOrgInfo(this); info.saveEx();</c>) and the following <c>org.getInfo()</c> then finds it.
/// The ported <see cref="MOrg"/> has no <c>afterSave</c> hook (the ported <see cref="PO"/> has no such hook), so for a
/// new organization the same row is created here with the ported <see cref="MOrgInfo(MOrg)"/> constructor before
/// <c>org.getInfo()</c> is called - reproducing the part of the hook this process depends on.</item>
/// <item>The other two actions of that hook - <c>MRoleOrgAccess.createForOrg(org)</c> and the default role reload - are
/// not part of this process's Java body and are not reproduced here; they are omitted. The process's own role block
/// still creates/deletes the accesses of the requested role exactly as in Java.</item>
/// </list>
/// </remarks>
public class BPartnerOrgLink : SvrProcess
{
    /// <summary>Existing Org (Java <c>p_AD_Org_ID</c>).</summary>
    private int p_AD_Org_ID;

    /// <summary>Info for New Org (Java <c>p_AD_OrgType_ID</c>).</summary>
    private int p_AD_OrgType_ID;

    /// <summary>Business Partner (Java <c>p_C_BPartner_ID</c>).</summary>
    private int p_C_BPartner_ID;

    /// <summary>Role (Java <c>p_AD_Role_ID</c>).</summary>
    private int p_AD_Role_ID;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        foreach (var parameter in para)
        {
            var name = parameter.GetParameterName();
            if (parameter.GetParameter() == null)
            {
                continue;
            }

            if (name == "AD_Org_ID")
            {
                p_AD_Org_ID = parameter.GetParameterAsInt();
            }
            else if (name == "AD_OrgType_ID")
            {
                p_AD_OrgType_ID = parameter.GetParameterAsInt();
            }
            else if (name == "AD_Role_ID")
            {
                p_AD_Role_ID = parameter.GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        p_C_BPartner_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (text with variables).</returns>
    protected override string? DoIt()
    {
        log.Info("C_BPartner_ID=" + p_C_BPartner_ID
                                 + ", AD_Org_ID=" + p_AD_Org_ID
                                 + ", AD_OrgType_ID=" + p_AD_OrgType_ID
                                 + ", AD_Role_ID=" + p_AD_Role_ID);
        if (p_C_BPartner_ID == 0)
        {
            throw new AdempiereException("No Business Partner ID");
        }

        var bp = new MBPartner(GetCtx(), p_C_BPartner_ID, Get_TrxName());
        if (bp.GetID() == 0)
        {
            throw new AdempiereException("Business Partner not found - C_BPartner_ID=" + p_C_BPartner_ID);
        }

        //	BP Location
        var locs = bp.GetLocations(false);
        if (locs == null || locs.Length == 0)
        {
            throw new ArgumentException("Business Partner has no Location");
        }

        //	Location
        var cLocationId = locs[0].C_Location_ID;
        if (cLocationId == 0)
        {
            throw new ArgumentException("Business Partner Location has no Address");
        }

        //	Create Org
        var newOrg = p_AD_Org_ID == 0;
        var org = new MOrg(GetCtx(), p_AD_Org_ID, Get_TrxName());
        if (newOrg)
        {
            org.Value = bp.Value;
            org.Name = bp.Name;
            org.Description = bp.Description;
            if (!org.Save())
            {
                throw new Exception("Organization not saved");
            }
        }
        else	//	check if linked to already
        {
            var cBPartnerId = org.GetLinkedC_BPartner_ID(Get_TrxName());
            if (cBPartnerId > 0)
            {
                throw new ArgumentException("Organization '" + org.Name
                                                           + "' already linked (to C_BPartner_ID=" + cBPartnerId + ")");
            }
        }

        p_AD_Org_ID = org.AD_Org_ID;

        //	Update Org Info
        if (newOrg)
        {
            //	Java's MOrg.afterSave(newRecord) creates the AD_OrgInfo row; the ported MOrg has no afterSave hook,
            //	so the same row is created here (see the type remarks).
            var newInfo = new MOrgInfo(org);
            newInfo.SaveEx();
        }

        var oInfo = org.GetInfo()!;	//	Java: MOrgInfo oInfo = org.getInfo();
        oInfo.AD_OrgType_ID = p_AD_OrgType_ID;
        if (newOrg)
        {
            oInfo.C_Location_ID = cLocationId;
        }

        //	Create Warehouse
        MWarehouse? wh = null;
        if (!newOrg)
        {
            var whs = MWarehouse.GetForOrg(GetCtx(), p_AD_Org_ID);
            if (whs != null && whs.Length > 0)
            {
                wh = whs[0];	//	pick first
            }
        }

        //	New Warehouse
        if (wh == null)
        {
            wh = new MWarehouse(org);
            if (!wh.Save(Get_TrxName()))
            {
                throw new Exception("Warehouse not saved");
            }
        }

        //	Create Locator
        MLocator? mLoc = wh.GetDefaultLocator();
        if (mLoc == null)
        {
            mLoc = new MLocator(wh, "Standard");
            mLoc.IsDefault = "Y";	//	Java: setIsDefault(true)
            mLoc.Save(Get_TrxName());
        }

        //	Update/Save Org Info
        oInfo.M_Warehouse_ID = wh.M_Warehouse_ID;
        if (!oInfo.Save(Get_TrxName()))
        {
            throw new Exception("Organization Info not saved");
        }

        //	Update BPartner
        bp.SetAD_OrgBP_ID(p_AD_Org_ID);
        if (bp.AD_Org_ID != 0)
        {
            bp.SetClientOrg(bp.AD_Client_ID, 0);	//	Shared BPartner
        }

        //	Save BP
        if (!bp.Save())
        {
            throw new Exception("Business Partner not updated");
        }

        //	Limit to specific Role
        if (p_AD_Role_ID != 0)
        {
            var found = false;
            var orgAccesses = MRoleOrgAccess.GetOfOrg(GetCtx(), p_AD_Org_ID);
            //	delete all accesses except the specific
            foreach (var orgAccess in orgAccesses)
            {
                if (orgAccess.AD_Role_ID == p_AD_Role_ID)
                {
                    found = true;
                }
                else
                {
                    orgAccess.Delete(true);
                }
            }

            //	create access
            if (!found)
            {
                var orgAccess = new MRoleOrgAccess(org, p_AD_Role_ID);
                orgAccess.Save(Get_TrxName());
            }
        }

        //	Reset Client Role
        var role = MRole.GetDefault(GetCtx(), true);
        role.Set_TrxName(Get_TrxName());
        role.LoadAccess(true);

        return "Business Partner - Organization Link created";
    }	//	doIt
}	//	BPartnerOrgLink
