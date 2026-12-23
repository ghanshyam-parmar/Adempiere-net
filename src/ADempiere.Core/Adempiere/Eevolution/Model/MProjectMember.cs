using System.Data.Common;
using System.Linq;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;

namespace Adempiere.Eevolution.Model;

/// <summary>
/// Domain model for Project Members.
/// Line-for-line port of <c>org.eevolution.model.MProjectMember</c> (83 Java lines), Java package
/// <c>org.eevolution.model</c> -> C# namespace <see cref="Adempiere.Eevolution.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere/Model/Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical
/// folder is shared by the <c>Compiere.Model</c>, <c>Adempiere.Model</c> and <c>Adempiere.Eevolution.Model</c> files of
/// this batch; the namespace (not the folder) follows the Java package.</para>
/// <para><b>Base class</b>: Java <c>extends X_C_ProjectMember</c> (the generated row from
/// <c>org.adempiere.core.domains.models</c>); the ported generated <see cref="X_C_ProjectMember"/> is the base, so
/// <c>Table_Name</c> and the column-name constants are inherited unchanged.</para>
/// <para><b>Ported members</b> (Java line ranges): the standard constructor, the load constructor,
/// <c>getMembers</c>, <c>memberExists</c> and <c>addMember</c>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> ->
/// <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> is not used by this class.</description></item>
/// <item><description><b>Getter-only generated column</b>: the ported <c>X_C_ProjectMember.C_Project_ID</c> is
/// read-only (the primary/foreign key columns the generator emits without a setter are read-only in this port), so
/// Java's <c>projectMember.setC_Project_ID(...)</c> is written through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> &#8212; the house rule for getter-only columns. No
/// cross-instance write is performed: the value is written on the new instance itself.</description></item>
/// <item><description><c>MProject</c>/<c>MUser</c>: <c>project.getCtx()</c>/<c>project.get_TrxName()</c> are the
/// ported <see cref="PO.GetCtx()"/>/<see cref="PO.Get_TrxName()"/>; <c>project.getC_Project_ID()</c> is the generated
/// <c>C_Project_ID</c> property; <c>MUser.get(ctx, id)</c> is
/// <see cref="MUser.Get(IDictionary{string,object?},int)"/>; <c>user.get_ID()</c> is
/// <see cref="PO.GetID()"/>, which is the port's equivalent of Java's <c>PO.get_ID()</c>.</description></item>
/// <item><description><c>Query(...).setClient_ID().setParameters(...).list()</c> -> the ported
/// <see cref="Query"/> fluent API (<see cref="Query.SetClient_ID"/>,
/// <see cref="Query.SetParameters(object?[])"/>, <see cref="Query.List{T}()"/>).</description></item>
/// <item><description><b>Boxed <c>Boolean</c></b>: Java's <c>memberExists</c> returns <c>Boolean</c> but never returns
/// <c>null</c>; the port keeps the same value as <see cref="bool"/> (the port's rule for Java's wrapper booleans that
/// are always assigned). Java's <c>Integer userId</c> parameter is the port's non-nullable <see cref="int"/>; the Java
/// <c>getAD_User_ID() == userId</c> unboxing comparison is the same <c>int == int</c> comparison here.</description></item>
/// <item><description><c>saveEx()</c> -> <see cref="PO.SaveEx()"/> (the ported method name).</description></item>
/// </list>
/// </remarks>
public class MProjectMember : X_C_ProjectMember
{
    /// <summary>
    /// Get Project members (Java <c>getMembers</c>).
    /// </summary>
    /// <param name="project">project.</param>
    /// <returns>the project's members.</returns>
    public static List<MProjectMember> GetMembers(MProject project)
    {
        return new Query(project.GetCtx(), MProjectMember.Table_Name, COLUMNNAME_C_Project_ID + "=?",
                project.Get_TrxName())
            .SetClient_ID()
            .SetParameters(project.C_Project_ID)
            .List<MProjectMember>();

    }

    /// <summary>
    /// Validate if a member exists into project (Java <c>memberExists</c>).
    /// </summary>
    /// <param name="project">project.</param>
    /// <param name="userId">user id.</param>
    /// <returns><see langword="true"/> if exists.</returns>
    public static bool MemberExists(MProject project, int userId)
    {
        return MProjectMember.GetMembers(project).Any(projectMember => projectMember.AD_User_ID == userId);
    }


    /// <summary>
    /// Add Member (Java <c>addMember</c>).
    /// </summary>
    /// <param name="project">project.</param>
    /// <param name="userId">user id.</param>
    /// <returns>the new (saved) project member.</returns>
    public static MProjectMember AddMember(MProject project, int userId)
    {
        var user = MUser.Get(project.GetCtx(), userId);
        var projectMember = new MProjectMember(project.GetCtx(), 0, project.Get_TrxName());
        projectMember.Set_ValueOfColumn(COLUMNNAME_C_Project_ID, project.C_Project_ID);
        projectMember.AD_User_ID = user.GetID();
        projectMember.NotificationType = user.NotificationType;
        projectMember.SaveEx();
        return projectMember;
    }

    /// <summary>
    /// Standard Constructor (Java <c>MProjectMember(Properties, int, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectMembers_ID">C_ProjectMember_ID (the Java parameter name preserves the upstream typo).</param>
    /// <param name="trxName">transaction name.</param>
    public MProjectMember(IDictionary<string, object?> ctx, int C_ProjectMembers_ID, string? trxName)
        : base(ctx, C_ProjectMembers_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor (Java <c>MProjectMember(Properties, ResultSet, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction name.</param>
    public MProjectMember(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }
}
