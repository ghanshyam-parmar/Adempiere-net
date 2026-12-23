using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Request history (one row per changed request).
/// Port of <c>org.compiere.model.MRequestAction</c> (185 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.lang.StringBuffer</c> -&gt;
/// <see cref="StringBuilder"/>; <c>MUser.get</c> -&gt; <see cref="MUser.Get(IDictionary{string,object?},int)"/>.</para>
/// <para><c>addNullColumn</c> writes <c>NullColumns</c>, which is read-only on the generated class, so the Java setter
/// becomes <c>PO.set_Value</c> on this instance.</para>
/// <para><see cref="SetChangeValue"/> is not a Java member: Java's <c>MRequest.checkChange</c> calls the package-visible
/// <c>PO.set_ValueNoCheck</c> on this object, which C# cannot do across classes, so the same protected write is
/// exposed here explicitly.</para>
/// <para><c>PO.get_DisplayValue(column, true)</c> (Java) is not part of the ported <see cref="PO"/> slice (documented
/// gap), so <c>getChangesHTML</c> renders the raw column value instead of the resolved display value; the rest of the
/// method is line for line.</para>
/// </remarks>
public class MRequestAction : X_R_RequestAction
{
    /// <summary>Persistency constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rRequestActionId">Request action id.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequestAction(IDictionary<string, object?> ctx, int rRequestActionId, string? trxName = null)
        : base(ctx, rRequestActionId, trxName)
    {
    }	//	MRequestAction

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequestAction(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }	//	MRequestAction

    /// <summary>Parent action constructor.</summary>
    /// <param name="request">Parent request.</param>
    /// <param name="newRecord">New record (copy all) - unused, as in Java.</param>
    public MRequestAction(MRequest request, bool newRecord)
        : this(request.GetCtx(), 0, request.Get_TrxName())
    {
        SetClientOrg(request);
        Set_Value(COLUMNNAME_R_Request_ID, request.R_Request_ID);
    }	//	MRequestAction

    /// <summary>Add a null column.</summary>
    /// <param name="columnName">Column name.</param>
    public void AddNullColumn(string columnName)
    {
        var nc = NullColumns;
        if (nc is null)
        {
            Set_Value(COLUMNNAME_NullColumns, columnName);
        }
        else
        {
            Set_Value(COLUMNNAME_NullColumns, nc + ";" + columnName);
        }
    }	//	addNullColumn

    /// <summary>Write a changed value without the updateable check.</summary>
    /// <param name="columnName">Column name.</param>
    /// <param name="value">Value.</param>
    /// <returns>Whether the value was accepted.</returns>
    /// <remarks>Java calls <c>PO.set_ValueNoCheck</c> on this object from <c>MRequest.checkChange</c> (same package);
    /// see the type remarks.</remarks>
    public bool SetChangeValue(string columnName, object? value) => Set_ValueNoCheck(columnName, value);

    /// <summary>Get the name of the creator.</summary>
    /// <returns>Name.</returns>
    public string? GetCreatedByName()
    {
        var user = MUser.Get(GetCtx(), CreatedBy);
        return user.Name;
    }	//	getCreatedByName

    /// <summary>Get the changes as HTML.</summary>
    /// <returns>Changes.</returns>
    public string GetChangesHTML()
    {
        var sb = new StringBuilder();
        GetChangeHTML(sb, "Priority");
        GetChangeHTML(sb, "PriorityUser");
        GetChangeHTML(sb, "R_Category_ID");
        GetChangeHTML(sb, "R_Group_ID");
        GetChangeHTML(sb, "R_RequestType_ID");
        GetChangeHTML(sb, "R_Resolution_ID");
        GetChangeHTML(sb, "R_Status_ID");
        GetChangeHTML(sb, "SalesRep_ID");
        GetChangeHTML(sb, "Summary");
        //
        //	getChangeHTML(sb, "AD_Org_ID");		//	always stored
        GetChangeHTML(sb, "AD_Role_ID");
        GetChangeHTML(sb, "AD_User_ID");
        GetChangeHTML(sb, "C_Activity_ID");
        GetChangeHTML(sb, "C_BPartner_ID");
        GetChangeHTML(sb, "C_Invoice_ID");
        GetChangeHTML(sb, "C_Order_ID");
        GetChangeHTML(sb, "C_Payment_ID");
        GetChangeHTML(sb, "C_Project_ID");
        GetChangeHTML(sb, "DateNextAction");
        GetChangeHTML(sb, "IsEscalated");
        GetChangeHTML(sb, "IsInvoiced");
        GetChangeHTML(sb, "IsSelfService");
        GetChangeHTML(sb, "M_InOut_ID");
        GetChangeHTML(sb, "M_Product_ID");
        GetChangeHTML(sb, "M_RMA_ID");
        GetChangeHTML(sb, "A_Asset_ID");

        if (sb.Length == 0)
        {
            sb.Append("./.");
        }

        //	Unicode check
        var chars = sb.ToString().ToCharArray();
        sb = new StringBuilder(chars.Length);
        foreach (var c in chars)
        {
            var ii = (int)c;
            if (ii > 255)
            {
                sb.Append("&#").Append(ii).Append(';');
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }	//	getChangesHTML

    /// <summary>Get the display value of a column.</summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>The raw value as text.</returns>
    /// <remarks>Java's <c>PO.get_DisplayValue(columnName, true)</c> is not ported (see the type remarks).</remarks>
    private string? GetDisplayValue(string columnName) => Get_ValueAsString(columnName);

    /// <summary>Get an individual change as HTML.</summary>
    /// <param name="sb">String to append to.</param>
    /// <param name="columnName">Column name.</param>
    private void GetChangeHTML(StringBuilder sb, string columnName)
    {
        if (Get_Value(columnName) is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append("<br>");
            }

            sb.Append(Msg.GetElement(GetCtx(), columnName))
                .Append(": ").Append(GetDisplayValue(columnName));
        }
        else
        {
            var nc = NullColumns;
            if (nc is not null && nc.IndexOf(columnName, StringComparison.Ordinal) != -1)
            {
                if (sb.Length > 0)
                {
                    sb.Append("<br>");
                }

                sb.Append('(')
                    .Append(Msg.GetElement(GetCtx(), columnName))
                    .Append(')');
            }
        }
    }	//	getChangeHTML

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        return true;
    }	//	beforeSave
}	//	MRequestAction
