using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>Thrown when a document type cannot be found.</summary>
public class DocTypeNotFoundException : AdempiereException
{
    private readonly string? m_docBaseType;

    /// <summary>Creates the exception.</summary>
    public DocTypeNotFoundException(string? docBaseType, string? additionalInfo)
        : base(additionalInfo)
    {
        m_docBaseType = docBaseType;
    }

    /// <summary>The document base type.</summary>
    public string? GetDocBaseType() => m_docBaseType;

    /// <inheritdoc />
    public override string Message
    {
        get
        {
            var additionalInfo = base.Message;
            var docBaseTypeName = MRefList.GetListName(Env.GetCtx(), MDocType.DOCBASETYPE_AD_Reference_ID,
                GetDocBaseType());
            var sb = new System.Text.StringBuilder("@NotFound@ @C_DocType_ID@");
            sb.Append(" - @DocBaseType@ : " + docBaseTypeName);
            if (!Compiere.Util.Util.IsEmpty(additionalInfo, true))
            {
                sb.Append(" (").Append(additionalInfo).Append(')');
            }

            return sb.ToString();
        }
    }
}