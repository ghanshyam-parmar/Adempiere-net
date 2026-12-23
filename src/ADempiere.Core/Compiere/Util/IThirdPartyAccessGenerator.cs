using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Third-party access token generator.
/// Port of <c>org.compiere.util.IThirdPartyAccessGenerator</c>.
/// </summary>
public interface IThirdPartyAccessGenerator : ITokenGenerator
{
    /// <summary>Generates a token for a user and role.</summary>
    string? GenerateToken(int userId, int roleId);

    /// <summary>Validates a token.</summary>
    bool ValidateToken(string? token);
}
