using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generate Token for Third Party Access process.
/// Port of <c>org.spin.process.GenerateTokenForThirdPartyAccess</c> (90 Java lines); Java package
/// <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port. Language mappings (house rules): <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>AtomicInteger</c> → a plain <see cref="int"/> (the Java lambda over the fetched list runs sequentially, same as
/// the sibling <c>ASPCopyProcessFrom</c>); <c>forEach</c> → <c>foreach</c>;
/// <c>token.setIsActive(false)</c> → the Y/N <c>IsActive</c> string property (<c>"N"</c>); <c>saveEx</c> →
/// <see cref="PO.SaveEx()"/>; <c>Query.list()</c> → <see cref="Query.List{T}()"/> and <c>Query.match()</c> →
/// <see cref="Query.Match"/>. The generated parent is the ported
/// <c>Compiere.Process.GenerateTokenForThirdPartyAccessAbstract</c> (the sibling worker staged it in the
/// <c>Compiere.Process</c> namespace).</para>
/// <para><b>Substitution for the generated list constant</b>: Java's <c>MADTokenDefinition.TOKENTYPE_ThirdPartyAccess</c>
/// is inherited from the generated <c>X_AD_TokenDefinition</c>, whose port declares no <c>TOKENTYPE_*</c> constants. The
/// constant is therefore declared privately with the Java value (<c>"TPA"</c>), the same convention the ported
/// <c>MRequestType</c> documents for the missing generated <c>CONFIDENTIALTYPE_PublicInformation</c> constant.</para>
/// <para><b>Type check</b>: <c>IThirdPartyAccessGenerator.class.isAssignableFrom(generator.getClass())</c> →
/// <c>generator is IThirdPartyAccessGenerator</c>; the Java cast is the corresponding C# cast.</para>
/// </remarks>
public class GenerateTokenForThirdPartyAccess : GenerateTokenForThirdPartyAccessAbstract
{
    /// <summary>Token type of the generated <c>X_AD_TokenDefinition</c> row (<c>TOKENTYPE_ThirdPartyAccess</c> = "TPA").</summary>
    private const string TOKENTYPE_ThirdPartyAccess = "TPA";

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (GetRecord_ID() > 0 && I_AD_Role.Table_Name.Equals(GetTableName()))
        {
            SetRoleId(GetRecord_ID());
        }
        else if (GetRecord_ID() > 0 && I_AD_User.Table_Name.Equals(GetTableName()))
        {
            SetUserId(GetRecord_ID());
        }
        //	Validate user and password match
        bool match = new Query(GetCtx(), I_AD_Role.Table_Name,
                "EXISTS(SELECT 1 FROM AD_User_Roles ur "
                + "WHERE ur.AD_Role_ID = AD_Role.AD_Role_ID "
                + "AND ur.AD_User_ID = ?)", Get_TrxName())
            .SetParameters(GetUserId())
            .Match();
        if (!match)
        {
            throw new AdempiereException("@AD_User_ID@ / @AD_Role_ID@ @Mismatched@");
        }
        //	For revoke
        if (IsRevokeAllTokens())
        {
            List<MADToken> tokens = new Query(GetCtx(), I_AD_Token.Table_Name, "AD_User_ID = ? "
                    + "AND AD_Role_ID = ? "
                    + "AND EXISTS(SELECT 1 FROM AD_TokenDefinition td "
                    + "WHERE td.AD_TokenDefinition_ID = AD_Token.AD_TokenDefinition_ID "
                    + "AND td.TokenType = ?)", Get_TrxName())
                .SetParameters(GetUserId(), GetRoleId(), TOKENTYPE_ThirdPartyAccess)
                .SetOnlyActiveRecords(true)
                .SetClient_ID()
                .List<MADToken>();
            var counter = 0;
            if (tokens is not null
                && tokens.Count > 0)
            {
                foreach (var token in tokens)
                {
                    token.IsActive = "N";
                    token.SaveEx();
                    counter++;
                }
            }
            //	Updated by default
            return "@Updated@: " + counter;
        }
        else
        {
            ITokenGenerator? generator = TokenGeneratorHandler.GetInstance()
                .GetTokenGenerator(TOKENTYPE_ThirdPartyAccess);
            if (generator is null)
            {
                throw new AdempiereException("@AD_TokenDefinition_ID@ @NotFound@");
            }
            //	No child of definition
            if (generator is not IThirdPartyAccessGenerator)
            {
                throw new AdempiereException("@AD_TokenDefinition_ID@ @Invalid@");
            }
            //	Generate
            var thirdPartyAccessGenerator = (IThirdPartyAccessGenerator)generator;
            string? token = thirdPartyAccessGenerator.GenerateToken(GetUserId(), GetRoleId());
            return "@TokenValue@: " + token;
        }
    }
}
