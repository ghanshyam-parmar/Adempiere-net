using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Change Request Model.
/// Port of <c>org.compiere.model.MChangeRequest</c> (114 Java lines); Java package <c>org.compiere.model</c> →
/// C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port. Language mappings (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>serialVersionUID</c> is omitted (no Java serialization); <c>getCtx()</c>/
/// <c>get_TrxName()</c> → <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>; <c>get_ID()</c> →
/// <see cref="PO.GetID"/>.</para>
/// <para><b>Y/N flags</b>: Java's generated <c>setIsApproved(false)</c>/<c>setProcessed(false)</c> are the generated
/// Y/N string columns, so they are written as <c>"N"</c> (house rule).</para>
/// <para><b>Getter-only generated columns</b>: <c>PP_Product_BOM_ID</c> and <c>M_ChangeNotice_ID</c> have no setter in
/// <see cref="X_M_ChangeRequest"/>, so Java's <c>setPP_Product_BOM_ID</c>/<c>setM_ChangeNotice_ID</c> are written through
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> with the generated column-name constants — exactly the
/// substitution the ported <c>MFieldCustom</c> documents.</para>
/// <para><b>Logger</b>: the Java method uses the inherited <c>PO.log</c>; the ported <see cref="PO"/> exposes no instance
/// logger (it has the static <c>Get_Logger()</c>), so the file-scoped <c>log</c> field is declared here with the
/// declaring type, as the ported <c>MBankStatementLine</c>/<c>Callout*</c> classes do.</para>
/// </remarks>
public class MChangeRequest : X_M_ChangeRequest
{
    /// <summary>Logger (Java's inherited <c>PO.log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(MChangeRequest));

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="mChangeRequestId">M_ChangeRequest_ID.</param>
    /// <param name="trxName">transaction.</param>
    public MChangeRequest(IDictionary<string, object?> ctx, int mChangeRequestId, string? trxName)
        : base(ctx, mChangeRequestId, trxName)
    {
        if (mChangeRequestId == 0)
        {
            //	setName (null);
            IsApproved = "N";
            Processed = "N";
        }
    }

    /// <summary>
    /// CRM Request Constructor.
    /// </summary>
    /// <param name="request">request.</param>
    /// <param name="group">request group.</param>
    public MChangeRequest(MRequest request, MGroup group)
        : this(request.GetCtx(), 0, request.Get_TrxName())
    {
        SetClientOrg(request);
        Name = Msg.GetElement(GetCtx(), "R_Request_ID") + ": " + request.DocumentNo;
        Help = request.Summary;
        //
        Set_ValueOfColumn(COLUMNNAME_PP_Product_BOM_ID, group.PP_Product_BOM_ID);
        Set_ValueOfColumn(COLUMNNAME_M_ChangeNotice_ID, group.M_ChangeNotice_ID);
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="reader">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MChangeRequest(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Get CRM Requests of Change Requests.
    /// TODO: implement it or delete.
    /// </summary>
    /// <returns>requests; Java returns <see langword="null"/>.</returns>
    public MRequest[]? GetRequests()
    {
        //		String sql = "SELECT * FROM R_Request WHERE M_ChangeRequest_ID=?";
        return null;
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new record.</param>
    /// <returns>true/false.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Have at least one
        if (PP_Product_BOM_ID == 0 && M_ChangeNotice_ID == 0)
        {
            log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@NotFound@: @M_BOM_ID@ / @M_ChangeNotice_ID@"));
            return false;
        }

        //	Derive ChangeNotice from BOM if defined
        if (newRecord && PP_Product_BOM_ID != 0 && M_ChangeNotice_ID == 0)
        {
            var bom = new X_PP_Product_BOM(GetCtx(), PP_Product_BOM_ID, Get_TrxName());
            if (bom.M_ChangeNotice_ID != 0)
            {
                Set_ValueOfColumn(COLUMNNAME_M_ChangeNotice_ID, bom.M_ChangeNotice_ID);
            }
        }

        return true;
    }
}
