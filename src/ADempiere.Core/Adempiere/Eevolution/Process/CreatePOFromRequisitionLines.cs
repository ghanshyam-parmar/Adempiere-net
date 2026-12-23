using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Services.Dsl;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Generated Process for (Create PO from Requisition Lines).
/// Port of <c>org.eevolution.process.CreatePOFromRequisitionLines</c> (112 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; Java package <c>org.eevolution.process</c> →
/// C# namespace <c>Adempiere.Eevolution.Process</c>, so its eventual home is
/// <c>Adempiere\Eevolution\Process\CreatePOFromRequisitionLines.cs</c> (next to the already-ported generated parent
/// <see cref="CreatePOFromRequisitionLinesAbstract"/>).</para>
/// <para><b>Substitutions</b> (house rules):</para>
/// <list type="bullet">
/// <item><c>getSelectionKeys().stream().forEach(...)</c> → <c>foreach</c> over
/// <see cref="SvrProcess.GetSelectionKeys()"/>; the accessor returns <c>List&lt;int&gt;?</c> in the port (Java's
/// <c>ProcessInfo.getSelectionKeys()</c> can also be null and Java would throw), so the port coalesces to the empty
/// list with <c>?? []</c> (documented null-handling difference: Java throws, the port iterates nothing).</item>
/// <item><c>requisitionLine.setC_BPartner_ID/setM_PriceList_ID/setDateOrdered/setDatePromised/setPriorityRule/
/// setPOReference/setC_DocTypeTarget_ID/setC_PaymentTerm_ID/setSalesRep_ID</c> → the generated column properties of the
/// ported models (<c>C_BPartner_ID</c>, <c>M_PriceList_ID</c>, <c>DateOrdered</c>, <c>DatePromised</c>,
/// <c>PriorityRule</c>, <c>POReference</c>, <c>C_DocTypeTarget_ID</c>, <c>C_PaymentTerm_ID</c>,
/// <c>SalesRep_ID</c>); the ported <see cref="MOrder.setC_BPartner_Location_ID(int)"/> method is called as in Java.</item>
/// <item><c>saveEx()</c>/<c>processIt(String)</c>/<c>getDocAction()</c>/<c>getProcessInfo()</c> →
/// <see cref="Compiere.Model.PO.SaveEx()"/>/<see cref="MOrder.ProcessIt(string)"/>/
/// <see cref="MOrder.GetDocAction()"/>/<see cref="SvrProcess.GetProcessInfo()"/>.</item>
/// <item><c>MOrder.DOCACTION_Prepare</c>/<c>DOCACTION_Complete</c>/<c>DOCACTION_Approve</c>: those constants are
/// <c>private</c> in the ported <see cref="MOrder"/>, so the identical public constants of the ported
/// <see cref="DocAction"/> interface (<see cref="DocAction.ACTION_Prepare"/>, <see cref="DocAction.ACTION_Complete"/>,
/// <see cref="DocAction.ACTION_Approve"/>) are used; the values are unchanged and compare against
/// <see cref="MOrder.GetDocAction()"/> exactly as in Java.</item>
/// <item><c>MRequisitionLine.getC_OrderLine()</c>: Java returns the <c>I_C_OrderLine</c> interface, which is not
/// ported. The ported <see cref="MRequisitionLine"/> therefore exposes no navigation accessor, so the same row is read
/// through the generated <see cref="X_C_OrderLine"/> class by <c>C_OrderLine_ID</c> and <c>C_Order_ID</c> is taken
/// from it (same table, same id, no invented data).</item>
/// <item><c>ProcessBuilder.create(...).process(int).withTitle(...).withSelectedRecordsIds(...).withParameter(...)
/// .withoutTransactionClose().execute(trxName)</c> → the ported fluent
/// <see cref="ProcessBuilder.Create"/>/<see cref="ProcessBuilder.Process(int?)"/>/<see cref="ProcessBuilder.WithTitle"/>/
/// <see cref="ProcessBuilder.WithSelectedRecordsIds(int, List{int})"/>/<see cref="ProcessBuilder.WithParameter(string, object?)"/>/
/// <see cref="ProcessBuilder.WithoutTransactionClose()"/>/<see cref="ProcessBuilder.Execute(string?)"/> chain, in the
/// same order.</item>
/// <item><c>RequisitionPOCreate.getProcessId()</c>/<c>getProcessName()</c> and
/// <c>RequisitionPOCreate.CONSOLIDATEDOCUMENT</c>/<c>C_DOCTYPE_ID</c>: the Java concrete class inherits these from its
/// generated parent, but the ported <see cref="RequisitionPOCreate"/> folds that parent instead of extending it, so the
/// identical public statics/constants of the ported <see cref="RequisitionPOCreateAbstract"/> are used (same process
/// id 337, same name "Create PO from Requisition", same parameter names).</item>
/// <item><c>Optional.ofNullable(getX()).ifPresent(v -&gt; setX(v))</c> → the null pattern <c>if (GetX() is { } v)</c>;
/// <c>java.util.List</c>/<c>Integer</c> → <see cref="List{T}"/>/<see cref="int"/>; <c>getProcessInfo().getLogInfo()</c>
/// → <see cref="SvrProcess.GetProcessInfo"/> + <see cref="ProcessInfo.GetLogInfo()"/>; <c>addLog</c> →
/// <see cref="SvrProcess.AddLog(string?)"/>.</item>
/// </list>
/// <para><b>Preserved Java behaviour</b>: the two selection scans (update requisition lines, then collect order ids)
/// run in the same order, the purchase-order fields are only written when their parameter is non-zero/non-null,
/// <c>DocAction</c> processing happens only for Prepare/Complete/Approve, and the returned string is
/// <c>"@Ok@ " + logInfo</c>.</para>
/// </remarks>
public class CreatePOFromRequisitionLines : CreatePOFromRequisitionLinesAbstract
{
    /// <summary>Purchase order ids collected from the requisition lines (Java field).</summary>
    private readonly List<int> purchaseOrderIds = [];

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        foreach (var requisitionLineId in GetSelectionKeys() ?? [])
        {
            var requisitionLine = new MRequisitionLine(GetCtx(), requisitionLineId, Get_TrxName());
            if (GetPriceListId() > 0)
            {
                var requisition = requisitionLine.GetM_Requisition();
                requisition.M_PriceList_ID = GetPriceListId();
                requisition.SaveEx();
            }

            if (GetBPartnerId() > 0)
            {
                requisitionLine.C_BPartner_ID = GetBPartnerId();
                requisitionLine.SaveEx();
            }
        }

        var createPORequisition = ProcessBuilder.Create(GetCtx())
            .Process(RequisitionPOCreateAbstract.GetProcessId())
            .WithTitle(RequisitionPOCreateAbstract.GetProcessName())
            .WithSelectedRecordsIds(MRequisitionLine.Table_ID, GetSelectionKeys() ?? [])
            .WithParameter(RequisitionPOCreateAbstract.CONSOLIDATEDOCUMENT, IsConsolidateDocument())
            .WithParameter(RequisitionPOCreateAbstract.C_DOCTYPE_ID, GetDocTypeId())
            .WithoutTransactionClose()
            .Execute(Get_TrxName());

        AddLog(createPORequisition.GetLogInfo());
        if (createPORequisition.IsError())
        {
            return "@Error@ " + createPORequisition.GetLogInfo();
        }

        foreach (var requisitionLineId in GetSelectionKeys() ?? [])
        {
            var requisitionLine = new MRequisitionLine(GetCtx(), requisitionLineId, Get_TrxName());
            if (requisitionLine.C_OrderLine_ID > 0)
            {
                var orderLine = new X_C_OrderLine(GetCtx(), requisitionLine.C_OrderLine_ID, Get_TrxName());
                if (!purchaseOrderIds.Contains(orderLine.C_Order_ID))
                {
                    purchaseOrderIds.Add(orderLine.C_Order_ID);
                }
            }
        }

        foreach (var purchaseOrderId in purchaseOrderIds)
        {
            var purchaseOrder = new MOrder(GetCtx(), purchaseOrderId, Get_TrxName());
            if (GetDateOrdered() is { } ordered)
            {
                purchaseOrder.DateOrdered = ordered;
            }

            if (GetDatePromised() is { } promised)
            {
                purchaseOrder.DatePromised = promised;
            }

            if (GetPriorityRule() is { } priority)
            {
                purchaseOrder.PriorityRule = priority;
            }

            if (GetPOReference() is { } poReference)
            {
                purchaseOrder.POReference = poReference;
            }

            //	Add document Type
            if (GetDocTypeId() > 0)
            {
                purchaseOrder.C_DocTypeTarget_ID = GetDocTypeId();
            }

            if (GetBPartnerLocationId() > 0)
            {
                purchaseOrder.setC_BPartner_Location_ID(GetBPartnerLocationId());
            }

            if (GetPaymentTermId() > 0)
            {
                purchaseOrder.C_PaymentTerm_ID = GetPaymentTermId();
            }

            if (GetSalesRepId() > 0)
            {
                purchaseOrder.SalesRep_ID = GetSalesRepId();
            }

            purchaseOrder.SaveEx();
            if (DocAction.ACTION_Prepare == GetDocAction()
                || DocAction.ACTION_Complete == GetDocAction()
                || DocAction.ACTION_Approve == GetDocAction())
            {
                purchaseOrder.ProcessIt(GetDocAction()!);
                purchaseOrder.SaveEx();
            }
        }

        return "@Ok@ " + GetProcessInfo().GetLogInfo();
    }
}
