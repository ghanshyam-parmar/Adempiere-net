using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Fill the Landed Cost based on Material Receipts Smart Browser Filter.
/// Port of <c>org.eevolution.process.GenerateLandedCost</c> (120 Java lines); Java package
/// <c>org.eevolution.process</c> → C# namespace <c>Adempiere.Eevolution.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Stage6</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Stage6\**\*.cs</c> from compilation.</para>
/// <para>Line-for-line port: the same cached <c>records</c> field, the same <c>prepare()</c> (delegating to the generated
/// abstract), the same <c>doIt()</c> with the by-product and by-receipt branches and the same accumulated receipt
/// text, the same <c>createLandedCost()</c> with the same nine column assignments, and the same selection query with the
/// same where-clause text and the same two parameters.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>LinkedHashMap&lt;Integer, MInOut&gt;</c> → <see cref="Dictionary{TKey,TValue}"/>; the Java
/// <c>containsKey</c>/<c>put</c> and <c>Entry</c> loop keep the same order of operations.
/// <c>String.concat</c> → <c>string.Concat</c>.</item>
/// <item><c>new Query(ctx, I_M_InOutLine.Table_Name, whereClause, trxName).setClient_ID().setParameters(...).list()</c>
/// → the ported <see cref="Query"/> with <see cref="Query.SetClient_ID"/>,
/// <see cref="Query.SetParameters"/> and <c>List&lt;MInOutLine&gt;()</c>; the table-name constant is
/// <see cref="I_M_InOutLine.Table_Name"/>.</item>
/// <item><c>inOutLine.getParent()</c> → <see cref="MInOutLine.GetParent"/>;
/// <c>getM_Product().getValue()</c> → the ported <see cref="MInOutLine.GetProduct"/> followed by the generated
/// <c>Value</c> column. <c>inOut.getDocumentNo()/getM_InOut_ID()/getAD_Org_ID()/getPOReference()</c> →
/// the generated <c>DocumentNo</c>/<c>M_InOut_ID</c>/<c>AD_Org_ID</c>/<c>POReference</c> properties.</item>
/// <item><c>new MLandedCost(ctx, 0, trxName)</c> → the ported three-argument constructor. The Java setters
/// <c>setM_InOut_ID</c>, <c>setDescription</c>, <c>setLandedCostDistribution</c>, <c>setM_CostElement_ID</c>,
/// <c>setC_LandedCostType_ID</c>, <c>setM_InOutLine_ID</c> and <c>setM_Product_ID</c> → the settable generated
/// properties. <c>setAD_Org_ID</c> and <c>setC_InvoiceLine_ID</c> have no generated setters in the port (their
/// columns are getter-only on <c>X_C_LandedCost</c>), so they become
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> with the generated column-name constants - the same
/// columns and values.</item>
/// <item><c>getCtx/getRecord_ID/get_TrxName/getAD_PInstance_ID/addLog/saveEx/doIt</c> → the matching
/// <c>SvrProcess</c>/<c>PO</c> members. Java's <c>throws Exception</c> has no C# counterpart.</item>
/// </list>
/// </remarks>
public class GenerateLandedCost : GenerateLandedCostAbstract
{
    /// <summary>Record ID.</summary>
    protected List<MInOutLine>? records;

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var receipts = "";
        if (IsCreateByProduct())
        {
            foreach (var inOutLine in GetRecords())
            {
                CreateLandedCost(null, inOutLine);
                receipts = string.Concat(receipts,
                    inOutLine.GetParent().DocumentNo + " "
                                                   + inOutLine.GetProduct()!.Value, " ");
            }
        }
        else
        {
            var inOutList = new Dictionary<int, MInOut>();
            foreach (var inOutLine in GetRecords())
            {
                var inOut = inOutLine.GetParent();
                if (inOutList.ContainsKey(inOut.M_InOut_ID))
                {
                    continue;
                }

                inOutList.Add(inOut.M_InOut_ID, inOut);
            }

            foreach (var entry in inOutList)
            {
                var inOut = entry.Value;
                CreateLandedCost(inOut, null);
                receipts = string.Concat(receipts, inOut.DocumentNo, " ");
            }
        }

        return receipts;
    }

    /// <summary>
    /// Create one <c>C_LandedCost</c> row for a receipt or a receipt line.
    /// </summary>
    /// <param name="inOut">Receipt, or <see langword="null"/> when created per line.</param>
    /// <param name="inOutLine">Receipt line, or <see langword="null"/> when created per receipt.</param>
    public void CreateLandedCost(MInOut? inOut, MInOutLine? inOutLine)
    {
        var document = inOut;
        if (document is null)
        {
            document = inOutLine!.GetParent();
        }

        var landedCost = new MLandedCost(GetCtx(), 0, Get_TrxName()!);
        landedCost.Set_ValueOfColumn(MLandedCost.COLUMNNAME_AD_Org_ID, document.AD_Org_ID);
        landedCost.Set_ValueOfColumn(MLandedCost.COLUMNNAME_C_InvoiceLine_ID, GetRecord_ID());
        landedCost.M_InOut_ID = document.M_InOut_ID;
        landedCost.Description = document.POReference;
        landedCost.LandedCostDistribution = GetLandedCostDistribution();
        landedCost.M_CostElement_ID = GetCostElementId();
        landedCost.C_LandedCostType_ID = GetLandedCostTypeId();
        if (inOut is null)
        {
            landedCost.M_InOutLine_ID = inOutLine!.M_InOutLine_ID;
            landedCost.M_Product_ID = inOutLine!.M_Product_ID;
        }

        landedCost.SaveEx();
    }

    private List<MInOutLine> GetRecords()
    {
        if (records is not null)
        {
            return records;
        }

        var whereClause = new StringBuilder("EXISTS (SELECT T_Selection_ID FROM T_Selection ");
        whereClause.Append("WHERE T_Selection.AD_PInstance_ID=? AND T_Selection.T_Selection_ID=M_InOutLine.M_InOutLine_ID ");
        if (IsCreateByProduct())
        {
            whereClause.Append(
                "AND NOT EXISTS (SELECT 1 FROM C_LandedCost lc WHERE lc.C_InvoiceLine_ID=? AND lc.M_InOutLine_ID=M_InOutLine.M_InOutLine_ID))");
        }
        else
        {
            whereClause.Append(
                "AND NOT EXISTS (SELECT 1 FROM C_LandedCost lc WHERE lc.C_InvoiceLine_ID=? AND lc.M_InOut_ID=M_InOutLine.M_InOut_ID)) ");
        }

        records = new Query(GetCtx(), I_M_InOutLine.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetClient_ID()
            .SetParameters(GetAD_PInstance_ID(), GetRecord_ID())
            .List<MInOutLine>();
        return records;
    }
}
