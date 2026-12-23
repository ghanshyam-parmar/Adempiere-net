using Adempiere.Apps;
using Compiere.Model.Core;

namespace Adempiere.Spin.Authentication.Services;

/// <summary>
/// Interface for authentication with Open ID Connect.
/// Port of <c>org.spin.authentication.services.IOpenIDConnect</c> (45 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>extends IAppSupport</c> → <see cref="IAppSupport"/>;
/// <c>java.util.Map&lt;String, String&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="string"/>; <c>MUser</c> → <see cref="MUser"/>; the Java getters become
/// <see cref="GetServiceURL"/>/<see cref="GetUserInfo"/>/<see cref="GetUser"/> and <c>clearValues</c> →
/// <see cref="ClearValues"/>.</para>
/// </remarks>
public interface IOpenIDConnect : IAppSupport
{
    /// <summary>Get Service URL.</summary>
    /// <returns>Service URL.</returns>
    string GetServiceURL();

    /// <summary>Get User Info.</summary>
    /// <returns>User information map.</returns>
    Dictionary<string, string> GetUserInfo();

    /// <summary>Get User.</summary>
    /// <returns>User.</returns>
    MUser GetUser();

    /// <summary>Validate Authentication.</summary>
    /// <param name="codeParameter">Code parameter.</param>
    /// <param name="user">User.</param>
    void ValidateAuthentication(string codeParameter, MUser user);

    /// <summary>Clear Cache Values.</summary>
    void ClearValues();
}
