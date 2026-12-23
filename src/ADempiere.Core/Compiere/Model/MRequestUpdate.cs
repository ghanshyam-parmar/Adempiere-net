using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;

namespace Compiere.Model;

/// <summary>
/// Request update (current info of a request, as a snapshot per change).
/// Port of <c>org.compiere.model.MRequestUpdate</c> (126 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>MTable.get</c> -&gt;
/// <see cref="MTable.Get(IDictionary{string,object?},int)"/>; <c>set_ValueOfColumn</c> -&gt;
/// <see cref="PO.Set_ValueOfColumn"/>; <c>MUser.get</c> -&gt;
/// <see cref="MUser.Get(IDictionary{string,object?},int)"/>.</para>
/// <para>The <c>CONFIDENTIALTYPEENTRY_*</c> reference-list constants are inherited from Java's generated
/// <c>X_R_RequestUpdate</c>, which the C# generator does not emit; the two this class uses are declared here with the
/// Java values (declared <c>private</c> because Java only inherits the rest).</para>
/// </remarks>
public class MRequestUpdate : X_R_RequestUpdate
{
    /// <summary>Reference id of the confidential entry type list.</summary>
    private const int CONFIDENTIALTYPEENTRY_AD_Reference_ID = 340;

    /// <summary>Confidential entry type: public information.</summary>
    private const string CONFIDENTIALTYPEENTRY_PublicInformation = "A";

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rRequestUpdateId">Request update id.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequestUpdate(IDictionary<string, object?> ctx, int rRequestUpdateId, string? trxName = null)
        : base(ctx, rRequestUpdateId, trxName)
    {
    }	//	MRequestUpdate

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequestUpdate(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }	//	MRequestUpdate

    /// <summary>Parent constructor.</summary>
    /// <param name="parent">Request.</param>
    public MRequestUpdate(MRequest parent)
        : base(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_Value(COLUMNNAME_R_Request_ID, parent.R_Request_ID);
        //
        //	Java dereferences MTable.get(...) here, so a missing table is a NullReferenceException.
        foreach (var col in MTable.Get(GetCtx(), Table_ID)!.GetColumns(false))
        {
            if (col.IsStandardColumn() || col.IsKey() || col.IsParent())
            {
                continue;
            }

            var columnName = col.GetColumnName();
            var i = parent.GetColumnIndex(columnName);
            if (i >= 0)
            {
                Set_ValueOfColumn(columnName, parent.Get_Value(i));
            }
        }
    }	//	MRequestUpdate

    /// <summary>Do we have new info?</summary>
    /// <returns>True if new info.</returns>
    public bool IsNewInfo()
    {
        return Result is not null;
    }	//	isNewInfo

    /// <summary>Get the name of the creator.</summary>
    /// <returns>Name.</returns>
    public string? GetCreatedByName()
    {
        var user = MUser.Get(GetCtx(), CreatedBy);
        return user.Name;
    }	//	getCreatedByName

    /// <summary>Get the confidential entry text (for jsp).</summary>
    /// <returns>Text.</returns>
    public string GetConfidentialEntryText()
    {
        return MRefList.GetListName(GetCtx(), CONFIDENTIALTYPEENTRY_AD_Reference_ID, ConfidentialTypeEntry);
    }	//	getConfidentialTextEntry

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (ConfidentialTypeEntry is null)
        {
            ConfidentialTypeEntry = CONFIDENTIALTYPEENTRY_PublicInformation;
        }

        return true;
    }	//	beforeSave
}	//	MRequestUpdate
