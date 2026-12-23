using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// System registration model.
/// Line-for-line port of <c>org.compiere.model.M_Registration</c> (83 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage17</c>; <c>ADempiere.Core.csproj</c> excludes the
/// <c>Stage*</c> folders from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c>
/// -&gt; <see cref="DbDataReader"/>; <c>beforeSave</c> -&gt; <see cref="PO.BeforeSave"/>; <c>MSystem.get</c> -&gt;
/// <see cref="MSystem.Get"/> (declared nullable in the port); <c>system.getName()</c>/<c>getUserName()</c> -&gt;
/// the generated <c>Name</c>/<c>UserName</c> properties; <c>log.saveError</c> -&gt; a class logger
/// <see cref="CLogger"/> (as in the ported <c>MBOM</c>); <c>serialVersionUID</c> is omitted (no Java serialization).
/// The null check on <see cref="MSystem.Get"/> covers the C# nullable return (Java would throw an NPE there).</para>
/// <para><b>Generated getter-only columns</b>: <c>AD_Client_ID</c>, <c>AD_Org_ID</c> and <c>AD_System_ID</c> are
/// read-only in <see cref="X_AD_Registration"/>, so Java's <c>setAD_Client_ID(0)</c>/<c>setAD_Org_ID(0)</c>/
/// <c>setAD_System_ID(0)</c> are written through the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/>
/// (house rule).</para>
/// </remarks>
public class M_Registration : X_AD_Registration
{
    /// <summary>Logger - Java <c>protected CLogger log = CLogger.getCLogger(getClass())</c>.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(M_Registration));

    /// <summary>Default constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Registration_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public M_Registration(IDictionary<string, object?> ctx, int AD_Registration_ID, string? trxName)
        : base(ctx, AD_Registration_ID, trxName)
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Client_ID, 0); //	setAD_Client_ID(0)
        Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, 0); //	setAD_Org_ID(0)
        Set_ValueOfColumn(COLUMNNAME_AD_System_ID, 0); //	setAD_System_ID(0)
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public M_Registration(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Before save.</summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true/false.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        MSystem? system = MSystem.Get(GetCtx());
        if (system is null
            || "?".Equals(system.Name)
            || "?".Equals(system.UserName))
        {
            Log.SaveError("Error", "Define System first");
            return false;
        }
        return true;
    }
}
