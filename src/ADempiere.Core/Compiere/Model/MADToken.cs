using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;

namespace Compiere.Model;

/// <summary>
/// Security/access token, tied to a token definition and (optionally) a role.
/// Port of <c>org.compiere.model.MADToken</c>.
/// </summary>
public class MADToken : X_AD_Token
{
    /// <summary>Loads a token by ID.</summary>
    public MADToken(IDictionary<string, object?> ctx, int adTokenId, string? trxName = null)
        : base(ctx, adTokenId, trxName)
    {
    }

    /// <summary>Creates a token from the current reader row.</summary>
    public MADToken(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the token type by resolving its definition.</summary>
    public void SetTokenType(string? tokenType)
    {
        var definition = MADTokenDefinition.GetByTokenType(GetCtx(), tokenType, Get_TrxName());
        if (definition is null)
        {
            throw new AdempiereException("@TokenType@ " + tokenType + " @NotFound@");
        }

        // Set.
        Set_ValueNoCheck("AD_TokenDefinition_ID",
            definition.Get_ValueAsInt(definition.GetColumnIndex("AD_TokenDefinition_ID")));
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord || Is_ValueChanged(COLUMNNAME_AD_Role_ID))
        {
            var adRoleId = Get_ValueAsInt(GetColumnIndex("AD_Role_ID"));
            if (adRoleId > 0)
            {
                var role = MRole.Get(GetCtx(), adRoleId);
                if (role is not null)
                {
                    SetClientOrg(role);
                }
            }
        }

        return true;
    }
}
