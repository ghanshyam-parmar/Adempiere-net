using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>Thrown when no tax is found for a charge.</summary>
public class TaxForChangeNotFoundException : AdempiereException
{
    private const string AD_Message = "TaxForChargeNotFound";

    /// <summary>Creates the exception.</summary>
    public TaxForChangeNotFoundException(int cChargeId, int adOrgId, int mWarehouseId,
        int billCBPartnerLocationId, int shipCBPartnerLocationId, string? additionalMsg)
        : base(BuildMessage(cChargeId, adOrgId, mWarehouseId, billCBPartnerLocationId, shipCBPartnerLocationId,
            additionalMsg))
    {
    }

    private static string BuildMessage(int cChargeId, int adOrgId, int mWarehouseId, int billCBPartnerLocationId,
        int shipCBPartnerLocationId, string? additionalMsg)
    {
        var msg = new System.Text.StringBuilder("@").Append(AD_Message).Append('@');
        if (!Compiere.Util.Util.IsEmpty(additionalMsg, true))
        {
            msg.Append(' ').Append(additionalMsg).Append(" - ");
        }

        msg.Append(" @C_Charge_ID@:").Append(cChargeId);
        msg.Append(", @AD_Org_ID@:").Append(adOrgId);
        msg.Append(", @M_Warehouse_ID@:").Append(mWarehouseId);
        msg.Append(", @C_BPartner_Location_ID@:").Append(billCBPartnerLocationId)
            .Append('/').Append(shipCBPartnerLocationId);
        return msg.ToString();
    }
}