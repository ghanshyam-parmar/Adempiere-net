using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Lot Control Model.
/// Line-for-line port of <c>org.compiere.model.MLotCtl</c> (85 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage16</c>.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>save()</c> → <see cref="PO.Save()"/>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>getCtx()</c> →
/// <see cref="PO.GetCtx"/>, <c>get_TrxName()</c> → <see cref="PO.Get_TrxName"/>; <c>serialVersionUID</c> is omitted
/// (no Java serialization in the port).</para>
/// <para><b>Generated columns</b>: <c>getPrefix()</c>/<c>getCurrentNext()</c>/<c>getSuffix()</c>/<c>getIncrementNo()</c>
/// are the generated <see cref="X_M_LotCtl"/> properties (all of them have setters in C#), so Java's
/// <c>setStartNo/setCurrentNext/setIncrementNo</c> map to those same property setters.</para>
/// <para><b>Absent parent constructor</b>: the ported <c>MLot</c> (Stage12) does not carry the Java parent constructor
/// <c>MLot(MLotCtl ctl, int M_Product_ID, String Name)</c> (it documents that gap because <c>MLotCtl</c> was missing).
/// <see cref="CreateLot"/> reproduces that constructor with <c>new MLot(ctx, 0, trxName)</c> plus exactly the values the
/// parent constructor assigns: <c>setClientOrg(ctl)</c> → <see cref="PO.SetClientOrg(PO)"/>,
/// <c>setM_LotCtl_ID</c>/<c>setM_Product_ID</c> (getter-only properties in the generated <see cref="X_M_Lot"/>) →
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>, and <c>setName</c> → <see cref="X_M_Lot.Name"/>. The persisted
/// columns are identical; nothing is invented.</para>
/// </remarks>
public class MLotCtl : X_M_LotCtl
{
    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_LotCtl_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MLotCtl(IDictionary<string, object?> ctx, int M_LotCtl_ID, string? trxName)
        : base(ctx, M_LotCtl_ID, trxName)
    {
        if (M_LotCtl_ID == 0)
        {
            //	setM_LotCtl_ID (0);
            StartNo = 1;
            CurrentNext = 1;
            IncrementNo = 1;
            //	setName (null);
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MLotCtl(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Create new Lot. Increments Current Next and Commits.</summary>
    /// <param name="M_Product_ID">product.</param>
    /// <returns>saved Lot.</returns>
    public MLot CreateLot(int M_Product_ID)
    {
        var name = new StringBuilder();
        if (Prefix != null)
            name.Append(Prefix);
        int no = CurrentNext;
        name.Append(no);
        if (Suffix != null)
            name.Append(Suffix);
        //
        no += IncrementNo;
        CurrentNext = no;
        Save();
        //
        var retValue = new MLot(GetCtx(), 0, Get_TrxName());
        retValue.SetClientOrg(this);
        retValue.Set_ValueOfColumn(X_M_Lot.COLUMNNAME_M_LotCtl_ID, M_LotCtl_ID);
        retValue.Set_ValueOfColumn(X_M_Lot.COLUMNNAME_M_Product_ID, M_Product_ID);
        retValue.Name = name.ToString();
        retValue.SaveEx();
        return retValue;
    }
}
