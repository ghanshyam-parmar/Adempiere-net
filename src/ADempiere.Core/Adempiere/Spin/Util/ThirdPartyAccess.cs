using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// A simple token generator for third party access. Note: you should generate your own token generator.
/// Port of <c>org.spin.util.ThirdPartyAccess</c> (159 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item>Java's <c>IThirdPartyAccessGenerator</c> (<c>org.spin.util</c>) is already ported as
/// <see cref="Compiere.Util.IThirdPartyAccessGenerator"/>; this class implements that contract.</item>
/// <item><c>UUID.randomUUID().toString()</c> → <see cref="Guid.NewGuid"/><c>().ToString()</c> (same lowercase
/// hyphenated form).</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>; <c>System.currentTimeMillis() + ms</c> →
/// <see cref="DateTime.Now"/><c>.AddMilliseconds(double)</c>. <c>BigDecimal</c> → <see cref="decimal"/>.</item>
/// <item><b>Exception mapping</b>: Java catches the checked <c>NoSuchAlgorithmException</c> and
/// <c>UnsupportedEncodingException</c> around <c>SecureEngine.encrypt</c>/<c>getSHA512Hash</c>. The ported
/// <see cref="SecureEngine"/> reports both algorithm/engine failures as <see cref="InvalidOperationException"/>, and
/// the digest API takes a string (no encoding step), so Java's encoding exception has no counterpart. As in Java, the
/// handler only constructs (and never throws) an <see cref="AdempiereException"/>, which leaves the token value empty
/// and therefore fails the <c>@TokenValue@ @NotFound@</c> check below — the construction is kept for line-for-line
/// parity.</item>
/// <item><b>Null definition</b>: Java dereferences <c>MADTokenDefinition</c> without a null test (a
/// <c>NullPointerException</c> would escape); the port guards with <c>is not null &amp;&amp;</c>, which is
/// behaviourally identical for every reachable state because the definition id was validated just above.</item>
/// <item><b>Local shadowing</b>: Java's <c>generateToken(int, int)</c> declares a local <c>MADToken token</c> that
/// shadows the instance field, so the field keeps its previous value. The port keeps the local for the same reason.</item>
/// <item><c>X_AD_TokenDefinition.TOKENTYPE_ThirdPartyAccess</c> is not emitted by the ported generated model, so the
/// constant is declared here with the same value (<c>"TPA"</c>).</item>
/// </list>
/// </remarks>
public class ThirdPartyAccess : IThirdPartyAccessGenerator
{
    /// <summary>Default Token.</summary>
    private MADToken? token;

    /// <summary>User Token value.</summary>
    private string? userTokenValue;

    /// <summary>Third party access token type (Java: <c>X_AD_TokenDefinition.TOKENTYPE_ThirdPartyAccess</c>, value <c>"TPA"</c>).</summary>
    private const string TOKENTYPE_ThirdPartyAccess = "TPA";

    /// <summary>Creates the generator.</summary>
    public ThirdPartyAccess()
    {
        //	
    }

    /// <inheritdoc />
    public string? GenerateToken(string? tokenType, int userId)
        => GenerateToken(userId, 0);

    /// <inheritdoc />
    public bool ValidateToken(string? token, int userId)
        => false;

    /// <inheritdoc />
    public MADToken? GetToken()
        => token;

    /// <inheritdoc />
    public string? GetTokenValue()
        => userTokenValue;

    /// <summary>
    /// Generate Token.
    /// </summary>
    /// <param name="userId">User.</param>
    /// <param name="roleId">Role.</param>
    /// <returns>The user token value.</returns>
    public string? GenerateToken(int userId, int roleId)
    {
        //	Validate user
        if (userId < 0)
        {
            throw new AdempiereException("@AD_User_ID@ @NotFound@");
        }

        //	Validate Role
        if (roleId < 0)
        {
            throw new AdempiereException("@AD_Role_ID@ @NotFound@");
        }

        //	Java declares this as a local that shadows the instance field (see the type remarks).
        var tokenRecord = new MADToken(Env.GetCtx(), 0, null);
        tokenRecord.SetTokenType(TOKENTYPE_ThirdPartyAccess);
        if (tokenRecord.AD_TokenDefinition_ID <= 0)
        {
            throw new AdempiereException("@AD_TokenDefinition_ID@ @NotFound@");
        }

        var definition = MADTokenDefinition.GetById(Env.GetCtx(), tokenRecord.AD_TokenDefinition_ID, null);
        string? tokenValue = null;
        userTokenValue = null;
        try
        {
            var value = Guid.NewGuid().ToString();
            // 
            var saltValue = new byte[8];
            // Digest computation
            userTokenValue = SecureEngine.Encrypt(value);
            tokenValue = SecureEngine.GetSHA512Hash(1000, userTokenValue, saltValue);
        }
        catch (InvalidOperationException e)
        {
            _ = new AdempiereException(e);
        }

        if (global::Compiere.Util.Util.IsEmpty(tokenValue))
        {
            throw new AdempiereException("@TokenValue@ @NotFound@");
        }

        //	Validate
        if (definition is not null && definition.IsHasExpireDate == "Y")
        {
            var expirationTime = definition.ExpirationTime ?? 5 * 60 * 1000;
            tokenRecord.ExpireDate = DateTime.Now.AddMilliseconds((double)expirationTime);
        }

        tokenRecord.TokenValue = tokenValue;
        tokenRecord.AD_User_ID = userId;
        tokenRecord.AD_Role_ID = roleId;
        tokenRecord.SaveEx();
        return userTokenValue;
    }

    /// <inheritdoc />
    public bool ValidateToken(string? tokenValue)
    {
        string? encryptedValue = null;
        try
        {
            var saltValue = new byte[8];
            encryptedValue = SecureEngine.GetSHA512Hash(1000, tokenValue, saltValue);
        }
        catch (InvalidOperationException e)
        {
            _ = new AdempiereException(e);
        }

        token = GetToken(encryptedValue);
        var currentToken = token;
        if (currentToken is null
            || currentToken.AD_Token_ID <= 0)
        {
            return false;
        }

        var definition = MADTokenDefinition.GetById(Env.GetCtx(), currentToken.AD_TokenDefinition_ID, null);
        if (definition is not null && definition.IsHasExpireDate == "Y")
        {
            var current = DateTime.Now;
            //	Java: token.getExpireDate().compareTo(current) > 0; the lifted comparison is false for a null date.
            return currentToken.ExpireDate > current;
        }

        //	Is Ok
        return true;
    }

    /// <summary>
    /// Get system token based on encrypted user token.
    /// </summary>
    /// <param name="encryptedValue">Encrypted value.</param>
    /// <returns>The token record, or <see langword="null"/> when none matches.</returns>
    private MADToken? GetToken(string? encryptedValue)
    {
        return new Query(Env.GetCtx(), MADToken.Table_Name, "TokenValue = ? "
                + "AND EXISTS(SELECT 1 FROM AD_User_Roles ur WHERE ur.AD_User_ID = AD_Token.AD_User_ID AND ur.AD_Role_ID = AD_Token.AD_Role_ID AND ur.IsActive = 'Y') "
                + "AND EXISTS(SELECT 1 FROM AD_User u WHERE u.AD_User_ID = AD_Token.AD_User_ID AND u.IsActive = 'Y' AND u.IsLoginUser = 'Y') "
                + "AND EXISTS(SELECT 1 FROM AD_Role r WHERE r.AD_Role_ID = AD_Token.AD_Role_ID AND r.IsActive = 'Y')", null)
            .SetParameters(encryptedValue)
            .SetOnlyActiveRecords(true)
            .First<MADToken>();
    }
}
