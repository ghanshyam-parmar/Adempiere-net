using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Token-generator contract (security tokens).
/// Port of <c>org.compiere.util.ITokenGenerator</c>.
/// </summary>
public interface ITokenGenerator
{
    /// <summary>Generates a token of a type for a user.</summary>
    string? GenerateToken(string? tokenType, int userId);

    /// <summary>Validates a token for a user.</summary>
    bool ValidateToken(string? token, int userId);

    /// <summary>The token value.</summary>
    string? GetTokenValue();

    /// <summary>The token record.</summary>
    MADToken? GetToken();
}
