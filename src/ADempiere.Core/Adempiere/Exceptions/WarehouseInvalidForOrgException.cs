namespace Adempiere.Exceptions;

/// <summary>Thrown when a warehouse is not valid for an organization.</summary>
public class WarehouseInvalidForOrgException : AdempiereException
{
    /// <summary>Creates the exception.</summary>
    public WarehouseInvalidForOrgException(string? wname, string? oname)
        : base(wname + " @M_Warehouse_ID@  @NotValid@  @AD_Org_ID@  " + oname)
    {
    }
}