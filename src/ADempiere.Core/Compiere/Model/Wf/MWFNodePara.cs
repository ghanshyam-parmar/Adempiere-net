using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Process;

namespace Compiere.Model.Wf;

/// <summary>
/// Workflow Node Process Parameter Model.
/// Port of <c>org.compiere.wf.MWFNodePara</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>Properties ctx</c> becomes <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>ResultSet</c> becomes <see cref="DbDataReader"/>; <c>List</c> stays <see cref="List{T}"/>.</item>
/// <item><c>getAttributeName()</c> overrides the generated getter in Java. C# properties are not virtual, so
/// <see cref="AttributeName"/> hides the generated property and <see cref="GetAttributeName"/> is the Java-named direct
/// call. Calls through an <c>X_AD_WF_Node_Para</c> reference still bypass the override.</item>
/// <item><c>setAD_Process_Para_ID(int)</c> overrides the generated setter in Java. C# cannot override a non-virtual
/// property, so <see cref="AD_Process_Para_ID"/> is hidden (routing every set through
/// <see cref="SetAD_Process_Para_ID"/>) and <see cref="SetAD_Process_Para_ID"/> is exposed as the direct Java-named
/// call. Calls through an <c>X_AD_WF_Node_Para</c> reference still bypass the reset.</item>
/// <item><c>getProcessPara()</c> creates <see cref="MProcessPara"/> directly (as Java does), not through the port's
/// <c>MProcessPara.Get</c> cache. The generated <c>X_AD_Process_Para</c> properties replace Java's
/// <c>getColumnName()</c>, <c>getAD_Reference_ID()</c> and <c>isMandatory()</c> getters.</item>
/// <item><c>serialVersionUID</c> is omitted (no Java serialization in .NET).</item>
/// </list>
/// </remarks>
public class MWFNodePara : X_AD_WF_Node_Para
{
    /// <summary>Linked process parameter.</summary>
    private MProcessPara? m_processPara = null;

    /// <summary>Returns the parameters of a node.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adWfNodeId">AD_WF_Node_ID.</param>
    /// <returns>Array of parameters.</returns>
    public static MWFNodePara[] GetParameters(IDictionary<string, object?> ctx, int adWfNodeId)
    {
        var list = new Query(ctx, Table_Name, "AD_WF_Node_ID=?", null)
            .SetParameters(adWfNodeId)
            .List<MWFNodePara>();
        return list.ToArray();
    }

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="id">AD_WF_Node_Para_ID.</param>
    /// <param name="trxName">Transaction name.</param>
    public MWFNodePara(IDictionary<string, object?> ctx, int id, string? trxName)
        : base(ctx, id, trxName)
    {
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row to load.</param>
    /// <param name="trxName">Transaction name.</param>
    public MWFNodePara(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the process parameter.</summary>
    /// <returns>Process parameter.</returns>
    public MProcessPara GetProcessPara()
    {
        m_processPara ??= new MProcessPara(GetCtx(), AD_Process_Para_ID, Get_TrxName());
        return m_processPara;
    }

    /// <summary>Attribute name, retrieved from the process parameter when not set.</summary>
    /// <remarks>
    /// If the attribute name is not set, it is retrieved from the process parameter and saved. Overrides the generated
    /// getter as in Java; C# properties are not virtual, so the generated property is hidden. See the type remarks.
    /// </remarks>
    public new string? AttributeName
    {
        get
        {
            var an = base.AttributeName;
            if (an is null || (an.Length == 0 && AD_Process_Para_ID != 0))
            {
                an = GetProcessPara().ColumnName;
                base.AttributeName = an;
                Save();
            }

            return an;
        }

        set => base.AttributeName = value;
    }

    /// <summary>Java-named direct call for the overridden attribute name (see the type remarks).</summary>
    /// <returns>Attribute name.</returns>
    public string? GetAttributeName() => AttributeName;

    /// <summary>Returns the display type.</summary>
    /// <returns>Display type (<c>AD_Reference_ID</c>).</returns>
    public int GetDisplayType() => GetProcessPara().AD_Reference_ID;

    /// <summary>Whether the parameter is mandatory.</summary>
    /// <returns><see langword="true"/> if mandatory.</returns>
    public bool IsMandatory() => GetProcessPara().IsMandatory == "Y";

    /// <summary>Sets AD_Process_Para_ID and clears the attribute name.</summary>
    /// <param name="adProcessParaId">AD_Process_Para_ID.</param>
    public void SetAD_Process_Para_ID(int adProcessParaId)
    {
        base.AD_Process_Para_ID = adProcessParaId;
        AttributeName = null;
    }

    /// <summary>
    /// AD_Process_Para_ID, routed through <see cref="SetAD_Process_Para_ID"/> when set.
    /// </summary>
    /// <remarks>
    /// Hides the generated property because C# properties are not virtual; see the type remarks.
    /// </remarks>
    public new int AD_Process_Para_ID
    {
        get => base.AD_Process_Para_ID;
        set => SetAD_Process_Para_ID(value);
    }
}
