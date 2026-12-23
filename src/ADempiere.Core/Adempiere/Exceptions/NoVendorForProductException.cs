namespace Adempiere.Exceptions;

/// <summary>Thrown when no vendor exists for a product.</summary>
public class NoVendorForProductException : AdempiereException
{
    /// <summary>Creates the exception.</summary>
    public NoVendorForProductException(string? productName)
        : base("@NoVendorForProduct@ " + productName)
    {
    }
}