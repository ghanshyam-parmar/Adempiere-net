using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model.Process;

/// <summary>
/// Process instance parameter model.
/// Port of <c>org.compiere.model.MPInstancePara</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> →
/// <see cref="DateTime"/>.</item>
/// <item>The generator emits the non-updateable columns <c>AD_PInstance_ID</c> and <c>SeqNo</c> as getter-only
/// properties, so <see cref="SetAD_PInstance_ID"/> and <see cref="SetSeqNo"/> write them with
/// <c>Set_ValueNoCheck</c> on this instance — exactly what the Java generated setters do.</item>
/// <item><c>getDisplayType</c>: <c>getAD_PInstance().getAD_Process()</c> (generated relational getters) is not
/// emitted by the generator; the instance is loaded generically through <c>MTable.getPO</c> and its
/// <c>AD_Process_ID</c> read by column name. A missing instance returns <c>-1</c> instead of throwing.</item>
/// <item><c>getP_Number()</c> returns a nullable <see cref="decimal"/> here (Java's <c>BigDecimal</c> is nullable as
/// well, but the generated getter is typed non-null in Java).</item>
/// <item>Placement: the Java class lives in <c>org.compiere.model</c>; it is placed in
/// <c>Compiere.Model.Process</c> as requested, so the conventional <c>Compiere.Model.M&lt;Table&gt;</c> resolution of
/// <c>MTable.GetClass</c> does not find it; callers use it explicitly.</item>
/// </list>
/// </remarks>
public class MPInstancePara : X_AD_PInstance_Para
{
    /// <summary>Persistence constructor; the multi-key table does not accept an ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="ignored">Must be 0.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <exception cref="ArgumentException">When <paramref name="ignored"/> is not 0.</exception>
    public MPInstancePara(IDictionary<string, object?> ctx, int ignored, string? trxName)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Parent constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adPInstanceId">AD_PInstance_ID.</param>
    /// <param name="seqNo">Sequence number.</param>
    public MPInstancePara(IDictionary<string, object?> ctx, int adPInstanceId, int seqNo)
        : base(ctx, 0, null)
    {
        SetAD_PInstance_ID(adPInstanceId);
        SetSeqNo(seqNo);
    }

    /// <summary>Parent constructor.</summary>
    /// <param name="instance">The process instance.</param>
    /// <param name="seqNo">Sequence number.</param>
    public MPInstancePara(MPInstance instance, int seqNo)
        : base(instance.GetCtx(), 0, instance.Get_TrxName())
    {
        SetAD_PInstance_ID(instance.AD_PInstance_ID);
        SetSeqNo(seqNo);
    }

    /// <summary>Creates a parameter from the current row of <paramref name="reader"/>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row.</param>
    /// <param name="trxName">Transaction name.</param>
    public MPInstancePara(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets <c>AD_PInstance_ID</c> (Java generated setter uses <c>set_ValueNoCheck</c>).</summary>
    /// <param name="adPInstanceId">AD_PInstance_ID, or 0 to store SQL NULL.</param>
    public void SetAD_PInstance_ID(int adPInstanceId)
        => Set_ValueNoCheck(COLUMNNAME_AD_PInstance_ID, adPInstanceId < 1 ? null : adPInstanceId);

    /// <summary>Sets <c>SeqNo</c> (Java generated setter uses <c>set_ValueNoCheck</c>).</summary>
    /// <param name="seqNo">Sequence number.</param>
    public void SetSeqNo(int seqNo) => Set_ValueNoCheck(COLUMNNAME_SeqNo, seqNo);

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MPInstancePara[")
            .Append(GetID()).Append('-').Append(ParameterName);
        if (P_String is not null)
        {
            sb.Append("(s)=").Append(P_String);
            if (P_String_To is not null)
            {
                sb.Append(" - ").Append(P_String_To);
            }
        }

        var bd = Get_ValueAsDecimal(GetColumnIndex(COLUMNNAME_P_Number));
        if (bd is not null)
        {
            sb.Append("(n)=").Append(bd);
            var bd2 = Get_ValueAsDecimal(GetColumnIndex(COLUMNNAME_P_Number_To));
            if (bd2 is not null)
            {
                sb.Append(" - ").Append(bd2);
            }
        }

        if (P_Date is not null)
        {
            sb.Append("(d)=").Append(P_Date);
            if (P_Date_To is not null)
            {
                sb.Append(" - ").Append(P_Date_To);
            }
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Sets <c>P_Number</c> from an integer.</summary>
    /// <param name="pNumber">Number.</param>
    public void SetP_Number(int pNumber) => P_Number = new decimal(pNumber);

    /// <summary>Sets <c>P_Number</c> from a nullable integer (0 when absent).</summary>
    /// <param name="pNumber">Number.</param>
    public void SetP_Number(int? pNumber)
    {
        if (pNumber is null)
        {
            SetP_Number(0);
        }
        else
        {
            SetP_Number(pNumber.Value);
        }
    }

    /// <summary>Sets <c>P_Number_To</c> from an integer.</summary>
    /// <param name="pNumberTo">Number (to).</param>
    public void SetP_Number_To(int pNumberTo) => P_Number_To = new decimal(pNumberTo);

    /// <summary>Sets <c>P_Number_To</c> from a nullable integer (0 when absent).</summary>
    /// <param name="pNumberTo">Number (to).</param>
    public void SetP_Number_To(int? pNumberTo)
    {
        if (pNumberTo is null)
        {
            SetP_Number_To(0);
        }
        else
        {
            SetP_Number_To(pNumberTo.Value);
        }
    }

    /// <summary>Sets a string parameter.</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="stringParameter">Value.</param>
    public void SetParameter(string parameterName, string? stringParameter)
        => SetParameter(parameterName, stringParameter, false);

    /// <summary>Sets a string parameter.</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="stringParameter">Value.</param>
    /// <param name="isTo">When true the value goes to <c>P_String_To</c> instead of <c>P_String</c>.</param>
    public void SetParameter(string parameterName, string? stringParameter, bool isTo)
    {
        ParameterName = parameterName;
        if (!isTo)
        {
            P_String = stringParameter;
        }
        else
        {
            P_String_To = stringParameter;
        }
    }

    /// <summary>Sets a number parameter.</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="bdParameter">Value.</param>
    public void SetParameter(string parameterName, decimal? bdParameter)
        => SetParameter(parameterName, bdParameter, false);

    /// <summary>Sets a number parameter.</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="bdParameter">Value.</param>
    /// <param name="isTo">When true the value goes to <c>P_Number_To</c> instead of <c>P_Number</c>.</param>
    public void SetParameter(string parameterName, decimal? bdParameter, bool isTo)
    {
        ParameterName = parameterName;
        if (!isTo)
        {
            P_Number = bdParameter;
        }
        else
        {
            P_Number_To = bdParameter;
        }
    }

    /// <summary>Sets a number parameter from an integer.</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="iParameter">Value.</param>
    public void SetParameter(string parameterName, int iParameter)
        => SetParameter(parameterName, iParameter, false);

    /// <summary>Sets a number parameter from an integer.</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="iParameter">Value.</param>
    /// <param name="isTo">When true the value goes to <c>P_Number_To</c> instead of <c>P_Number</c>.</param>
    public void SetParameter(string parameterName, int iParameter, bool isTo)
    {
        ParameterName = parameterName;
        if (!isTo)
        {
            P_Number = new decimal(iParameter);
        }
        else
        {
            P_Number_To = new decimal(iParameter);
        }
    }

    /// <summary>Sets a date parameter.</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="tsParameter">Value.</param>
    public void SetParameter(string parameterName, DateTime? tsParameter)
        => SetParameter(parameterName, tsParameter, false);

    /// <summary>Sets a date parameter.</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="tsParameter">Value.</param>
    /// <param name="isTo">When true the value goes to <c>P_Date_To</c> instead of <c>P_Date</c>.</param>
    public void SetParameter(string parameterName, DateTime? tsParameter, bool isTo)
    {
        ParameterName = parameterName;
        if (!isTo)
        {
            P_Date = tsParameter;
        }
        else
        {
            P_Date_To = tsParameter;
        }
    }

    /// <summary>Sets a boolean parameter (stored as <c>"Y"</c>/<c>"N"</c>).</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="boolParameter">Value.</param>
    public void SetParameter(string parameterName, bool boolParameter)
        => SetParameter(parameterName, boolParameter, false);

    /// <summary>Sets a boolean parameter (stored as <c>"Y"</c>/<c>"N"</c>).</summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="boolParameter">Value.</param>
    /// <param name="isTo">When true the value goes to <c>P_String_To</c> instead of <c>P_String</c>.</param>
    public void SetParameter(string parameterName, bool boolParameter, bool isTo)
    {
        ParameterName = parameterName;
        if (!isTo)
        {
            P_String = boolParameter ? "Y" : "N";
        }
        else
        {
            P_String_To = boolParameter ? "Y" : "N";
        }
    }

    /// <summary>Returns the display type (AD_Reference_ID) of the process parameter behind this instance parameter.</summary>
    /// <returns>The display type, or <c>-1</c> when it cannot be determined.</returns>
    /// <remarks>
    /// Substitution for Java's <c>getAD_PInstance().getAD_Process()</c>: the generated relational getters are not
    /// emitted, so the instance and the process are loaded through their PO classes.
    /// </remarks>
    public int GetDisplayType()
    {
        var table = MTable.Get(GetCtx(), X_AD_PInstance.Table_Name);
        var instance = table?.GetPO(AD_PInstance_ID, Get_TrxName());
        if (instance is null)
        {
            return -1;
        }

        var adProcessId = instance.Get_ValueAsInt(instance.GetColumnIndex(X_AD_PInstance.COLUMNNAME_AD_Process_ID));
        var process = MProcess.Get(GetCtx(), adProcessId);
        foreach (var param in process.GetParameters())
        {
            if (string.Equals(param.ColumnName, ParameterName, StringComparison.Ordinal))
            {
                return param.AD_Reference_ID;
            }
        }

        return -1;
    }
}
