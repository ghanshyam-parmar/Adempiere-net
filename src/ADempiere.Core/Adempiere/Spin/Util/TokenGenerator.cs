using System.Security.Cryptography;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Default token generator (third-party access tokens with an optional expiration date).
/// Port of <c>org.spin.util.TokenGenerator</c> (94 Java lines); Java package <c>org.spin.util</c> →
/// C# namespace <see cref="Adempiere.Spin.Util"/>.
/// </summary>
/// <remarks>
/// <para>Line-for-line port; <see cref="ITokenGenerator"/>, <see cref="MADToken"/> and
/// <see cref="MADTokenDefinition"/> are ported.</para>
/// <para><b>Substitutions</b>: <c>java.security.SecureRandom</c> →
/// <see cref="RandomNumberGenerator"/> (the CSPRNG); <c>nextLong()</c> →
/// <see cref="RandomNumberGenerator.GetBytes(int)"/> over eight bytes read with
/// <see cref="BitConverter.ToInt64(byte[],int)"/> (the same 64 coin-flip bits), <c>Math.abs</c> →
/// <see cref="Math.Abs(long)"/>; <c>Long.toString(long, 16)</c> →
/// <see cref="Convert.ToString(long,int)"/> (same lowercase hexadecimal, no leading zeros);
/// <c>BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>;
/// <c>new Timestamp(System.currentTimeMillis() + ms)</c> → <see cref="DateTime.Now"/><c>.AddMilliseconds(double)</c>
/// (the same <c>now + ms</c> instant, as the ported <see cref="ThirdPartyAccess"/> does);
/// <c>new Query(...).first()</c> → <see cref="Query.First{T}"/>; <c>Timestamp.compareTo</c> → the lifted
/// <see cref="DateTime"/> comparison (false for a null expiration date, like the Java null dereference would never
/// reach this branch because of the <c>passReset != null</c> short-circuit).</para>
/// <para><b>Absent constant</b>: <c>MADTokenDefinition.TOKENTYPE_ThirdPartyAccess</c> is not emitted by the ported
/// generated model, so it is declared here with the Java value (<c>"TPA"</c>), exactly as the ported
/// <see cref="ThirdPartyAccess"/> does.</para>
/// <para><b>Null definition guard</b>: Java dereferences the <c>MADTokenDefinition</c> returned by <c>getById</c>
/// without a null test; the port guards with <c>is not null</c> (behaviourally identical for every reachable state,
/// because the token definition id was validated just above).</para>
/// </remarks>
public class TokenGenerator : ITokenGenerator
{
    /// <summary>Random generator.</summary>
    protected static readonly RandomNumberGenerator random = RandomNumberGenerator.Create();

    /// <summary>Third party access token type (Java: <c>MADTokenDefinition.TOKENTYPE_ThirdPartyAccess</c>, value <c>"TPA"</c>).</summary>
    private const string TOKENTYPE_ThirdPartyAccess = "TPA";

    /// <summary>Token value.</summary>
    private string? token;

    /// <summary>Token record.</summary>
    private MADToken? passReset;

    /// <summary>Creates the generator.</summary>
    public TokenGenerator()
    {
        //	
    }

    /// <inheritdoc />
    public string? GenerateToken(string? tokenType, int userId)
    {
        var buffer = new byte[8];
        random.GetBytes(buffer);
        var longToken = Math.Abs(BitConverter.ToInt64(buffer, 0));
        var randomValue = Convert.ToString(longToken, 16);
        token = randomValue + userId;
        passReset = new MADToken(Env.GetCtx(), 0, null);
        passReset.SetTokenType(tokenType);
        passReset.SetTokenType(TOKENTYPE_ThirdPartyAccess);
        if (passReset.AD_TokenDefinition_ID <= 0)
        {
            throw new AdempiereException("@AD_TokenDefinition_ID@ @NotFound@");
        }

        var definition = MADTokenDefinition.GetById(Env.GetCtx(), passReset.AD_TokenDefinition_ID, null);
        if (definition is not null && definition.IsHasExpireDate == "Y")
        {
            decimal expirationTime = definition.ExpirationTime ?? 5 * 60 * 1000;
            passReset.ExpireDate = DateTime.Now.AddMilliseconds((double)expirationTime);
        }

        //	
        passReset.TokenValue = token;
        passReset.AD_User_ID = userId;
        passReset.SaveEx();
        return token;
    }

    /// <inheritdoc />
    public bool ValidateToken(string? token, int userId)
    {
        var passReset = new Query(Env.GetCtx(), MADToken.Table_Name,
                MADToken.COLUMNNAME_TokenValue + " = ? AND " + MADToken.COLUMNNAME_AD_User_ID + " = ?", null)
            .SetParameters(token, userId)
            .First<MADToken>();
        var current = DateTime.Now;
        if (passReset is not null && passReset.ExpireDate > current)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    /// <inheritdoc />
    public MADToken? GetToken()
    {
        return passReset;
    }

    /// <inheritdoc />
    public string? GetTokenValue()
    {
        return token;
    }
}
