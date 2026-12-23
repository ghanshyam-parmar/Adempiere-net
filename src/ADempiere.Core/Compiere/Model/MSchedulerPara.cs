using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Process;

namespace Compiere.Model;

/// <summary>
/// Scheduler Parameter Model.
/// Line-for-line port of <c>org.compiere.model.MSchedulerPara</c> (98 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage15</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Stage15\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> →
/// <see cref="System.Text.StringBuilder"/>; <c>get_ID()</c> → <see cref="PO.GetID"/>; the inherited Java <c>log</c>
/// field is not used by this class; <c>serialVersionUID</c> is omitted (no Java serialization in the port).</para>
/// <para><b>Generated getters</b>: <c>getAD_Process_Para_ID()</c>/<c>getParameterDefault()</c> are the generated
/// <see cref="X_AD_Scheduler_Para"/> properties <c>AD_Process_Para_ID</c>/<c>ParameterDefault</c>;
/// <c>MProcessPara.getColumnName()</c>/<c>getAD_Reference_ID()</c> are the generated
/// <see cref="Adempiere.Core.Domains.Models.X_AD_Process_Para"/> properties of the referenced model.</para>
/// <para><b>Rebase note</b>: this model is the dependency that <c>MScheduler.getParameters(boolean)</c> of the same batch
/// needs (the Java class was referenced by no other unported file).</para>
/// </remarks>
public class MSchedulerPara : X_AD_Scheduler_Para
{
    /// <summary>Parameter.</summary>
    private MProcessPara? m_parameter;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Scheduler_Para_ID">scheduler parameter id.</param>
    /// <param name="trxName">transaction.</param>
    public MSchedulerPara(IDictionary<string, object?> ctx, int AD_Scheduler_Para_ID,
        string? trxName)
        : base(ctx, AD_Scheduler_Para_ID, trxName)
    {
    }	//	MSchedulerPara

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MSchedulerPara(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MSchedulerPara

    /// <summary>Gets the parameter column name.</summary>
    /// <returns>column name.</returns>
    public string? GetColumnName()
    {
        if (m_parameter is null)
        {
            m_parameter = MProcessPara.Get(GetCtx(), AD_Process_Para_ID);
        }

        return m_parameter.ColumnName;
    }	//	getColumnName

    /// <summary>Gets the display type.</summary>
    /// <returns>display type.</returns>
    public int GetDisplayType()
    {
        if (m_parameter is null)
        {
            m_parameter = MProcessPara.Get(GetCtx(), AD_Process_Para_ID);
        }

        return m_parameter.AD_Reference_ID;
    }	//	getDisplayType

    /// <summary>Returns a string representation of the scheduler parameter.</summary>
    /// <returns>info.</returns>
    public override string ToString()
        => new StringBuilder("MSchedulerPara[")
            .Append(GetID()).Append("-")
            .Append(GetColumnName()).Append("=").Append(ParameterDefault)
            .Append("]").ToString();
}	//	MSchedulerPara
