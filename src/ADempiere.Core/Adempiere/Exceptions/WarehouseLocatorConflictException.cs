using Adempiere.Core.Domains.Models;

namespace Adempiere.Exceptions;

/// <summary>Thrown when a warehouse/locator combination conflicts.</summary>
public class WarehouseLocatorConflictException : AdempiereException
{
    /// <summary>Creates the exception.</summary>
    public WarehouseLocatorConflictException(I_M_Warehouse? wh, I_M_Locator? locator, int lineNo)
        : base("@WarehouseLocatorConflict@"
               + " @M_Warehouse_ID@: " + (wh is not null ? wh.Name : "?")
               + " @M_Locator_ID@: " + (locator is not null ? locator.Value : "?")
               + " @Line@: " + lineNo)
    {
    }
}