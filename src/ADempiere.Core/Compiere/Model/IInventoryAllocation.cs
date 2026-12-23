namespace Compiere.Model;

/// <summary>Inventory allocation quantity and attribute-set instance.</summary>
public interface IInventoryAllocation
{
    /// <summary>Sets the organization.</summary>
    void SetAD_Org_ID(int adOrgId);

    /// <summary>The organization.</summary>
    int GetAD_Org_ID();

    /// <summary>The attribute-set instance.</summary>
    int GetM_AttributeSetInstance_ID();

    /// <summary>Sets the attribute-set instance.</summary>
    void SetM_AttributeSetInstance_ID(int mAttributeSetInstanceId);

    /// <summary>The movement quantity.</summary>
    decimal? GetMovementQty();

    /// <summary>Sets the movement quantity.</summary>
    void SetMovementQty(decimal? movementQty);
}