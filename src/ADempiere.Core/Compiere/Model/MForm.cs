using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Form definition; grants the creating role access on first save.
/// Port of <c>org.compiere.model.MForm</c>.
/// </summary>
public class MForm : X_AD_Form
{
    /// <summary>Loads a form by ID.</summary>
    public MForm(IDictionary<string, object?> ctx, int adFormId, string? trxName = null)
        : base(ctx, adFormId, trxName)
    {
    }

    /// <summary>Creates a form from the current reader row.</summary>
    public MForm(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord)
        {
            var adRoleId = Env.GetAD_Role_ID(GetCtx());
            // Java uses MFormAccess(MForm, roleId); the port's access record takes the context/id form.
            var pa = new MFormAccess(GetCtx(), 0, Get_TrxName());
            pa.SetClientOrg(this);
            pa.SetAD_Form_ID(Get_ValueAsInt(GetColumnIndex("AD_Form_ID")));
            pa.SetAD_Role_ID(adRoleId);
            pa.SaveEx();
        }

        return success;
    }
}
