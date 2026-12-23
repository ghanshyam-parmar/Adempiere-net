using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy settings and parameters from source "Report and Process" to target (overwrites existing data, including
/// translations).
/// Port of <c>org.compiere.process.CopyReportProcess</c> (137 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Process\Staging</c>; Java package <c>org.compiere.process</c> →
/// C# namespace <c>Compiere.Process</c>, so its eventual home is <c>Compiere\Process\CopyReportProcess.cs</c> (next to
/// the already-ported generated parent <see cref="CopyReportProcessAbstract"/>).</para>
/// <para><b>Substitutions</b> (house rules):</para>
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>List&lt;Integer&gt;</c> → <see cref="List{T}"/> of
/// <see cref="int"/>; <c>for (Integer key : keys)</c> → <c>foreach (var key in GetSelectionKeys() ?? [])</c> (the
/// port's <see cref="SvrProcess.GetSelectionKeys"/> returns <c>List&lt;int&gt;?</c>; Java would throw on null, the port
/// iterates nothing — documented null-handling difference).</item>
/// <item><c>MProcess.get</c>/<c>MProcessPara</c>/<c>MColumn.get</c> → <see cref="MProcess.Get"/>/the ported
/// <see cref="MProcessPara"/> constructors/accessors/<see cref="MColumn.Get"/>; <c>process.getAD_Process_ID()</c> and
/// <c>process.getEntityType()</c> → the generated <c>AD_Process_ID</c>/<c>EntityType</c> properties.</item>
/// <item>The generated <c>MProcessPara</c> setters (<c>setEntityType</c>, <c>setAD_Element_ID</c>,
/// <c>setAD_Reference_ID</c>, <c>setAD_Reference_Value_ID</c>, <c>setAD_Val_Rule_ID</c>, <c>setName</c>,
/// <c>setColumnName</c>, <c>setDescription</c>, <c>setFieldLength</c>, <c>setHelp</c>,
/// <c>setIsCentrallyMaintained</c>, <c>setIsMandatory</c>, <c>setIsRange</c>, <c>setDefaultValue</c>,
/// <c>setDefaultValue2</c>, <c>setSeqNo</c>) → the generated column properties of
/// <see cref="Compiere.Core.Domains.Models.X_AD_Process_Para"/>; the three Y/N flags take the port's <c>"Y"</c>/<c>"N"</c>
/// strings (<see cref="MProcessPara.IsCentrallyMaintained"/>, <see cref="MProcessPara.IsMandatory"/>,
/// <see cref="MProcessPara.IsRange"/>).</item>
/// <item><c>process.setAD_ReportView_ID(...)</c>/<c>saveEx()</c> → the generated <c>AD_ReportView_ID</c> property and
/// <see cref="PO.SaveEx"/>.</item>
/// <item><c>new MProcessPara(getCtx(), processParaId, get_TrxName())</c>, <c>PO.copyValues(fromParameter,
/// newParameter)</c> and <c>newParameter.setAD_Process_ID(...)</c> → the matching ported constructor,
/// <see cref="PO.CopyValues(PO, PO)"/> and <see cref="MProcessPara.SetAD_Process_ID(int)"/>.</item>
/// <item><c>log.fine</c> → <see cref="CLogger.Fine(string)"/>; <c>throws SQLException</c> is dropped from
/// <c>copyFrom</c> (C# has no checked exceptions); <c>AdempiereException</c> is the ported
/// <see cref="AdempiereException"/>.</item>
/// </list>
/// <para><b>Preserved Java behaviour</b>: the field <c>sql</c> is still a <see cref="StringBuilder"/> that the Java
/// code only logs in <c>prepare()</c>; the sequence starts from <c>MAX(SeqNo)</c> (10 when it is -1), each copied
/// parameter increments it by 10, the <c>DisplayType.ID</c> column short-circuits before any write, and the copy from a
/// process-parameter row keeps the same <c>PO.copyValues</c> + process re-parenting order.</para>
/// </remarks>
public class CopyReportProcess : CopyReportProcessAbstract
{
    /// <summary>SQL.</summary>
    private readonly StringBuilder sql = new();

    /// <summary>Sequence.</summary>
    private int seqNo = 0;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Instance current process
        var process = MProcess.Get(GetCtx(), GetRecord_ID());
        //	Get Last Sequence No
        seqNo = DB.GetSQLValueEx(Get_TrxName(), "SELECT MAX(SeqNo) "
                                                + "FROM AD_Process_Para WHERE AD_Process_ID = ?", GetRecord_ID());
        //
        if (seqNo == -1)
        {
            seqNo = 10;
        }
        else
        {
            seqNo += 10;
        }

        //
        foreach (var key in GetSelectionKeys() ?? [])
        {
            copyFrom(process, key);
        }

        //	Default Ok
        return "@OK@";
    }

    /// <summary>
    /// Copy parameters to process.
    /// </summary>
    /// <param name="process">Target process.</param>
    /// <param name="key">Selection key.</param>
    private void copyFrom(MProcess process, int key)
    {
        //	Get Values
        var columnId = GetSelectionAsInt(key, "PARAMETER_AD_Column_ID");
        var reportViewId = GetSelectionAsInt(key, "PARAMETER_AD_ReportView_ID");
        var processParaId = GetSelectionAsInt(key, "PARAMETER_AD_Process_Para_ID");
        var isMandatory = GetSelectionAsBoolean(key, "PARAMETER_IsMandatory");
        var isRange = GetSelectionAsBoolean(key, "PARAMETER_IsRange");
        var defaultValue = GetSelectionAsString(key, "PARAMETER_DefaultValue");
        var defaultValue2 = GetSelectionAsString(key, "PARAMETER_DefaultValue2");
        //	Do it
        var newParameter = new MProcessPara(process);
        if (reportViewId != 0) //	For Create from View
        {
            var column = MColumn.Get(GetCtx(), columnId);
            //
            if (column.GetAD_Reference_ID() == DisplayType.ID)
            {
                return;
            }

            //	For Process
            if (process.AD_ReportView_ID != reportViewId)
            {
                process.AD_ReportView_ID = reportViewId;
                process.SaveEx();
            }

            //	Set Values
            newParameter.EntityType = process.EntityType;
            newParameter.AD_Element_ID = column.Get_ValueAsInt(column.GetColumnIndex("AD_Element_ID"));
            newParameter.AD_Reference_ID = column.GetAD_Reference_ID();
            newParameter.AD_Reference_Value_ID = column.Get_ValueAsInt(column.GetColumnIndex("AD_Reference_Value_ID"));
            newParameter.AD_Val_Rule_ID = column.Get_ValueAsInt(column.GetColumnIndex("AD_Val_Rule_ID"));
            newParameter.Name = column.Get_ValueAsString(column.GetColumnIndex("Name"));
            newParameter.ColumnName = column.GetColumnName();
            newParameter.Description = column.Get_ValueAsString(column.GetColumnIndex("Description"));
            newParameter.FieldLength = column.GetFieldLength();
            newParameter.Help = column.Get_ValueAsString(column.GetColumnIndex("Help"));
            newParameter.IsCentrallyMaintained = "Y";
        }
        else if (processParaId != 0) //	For Copy from Process
        {
            var fromParameter = new MProcessPara(GetCtx(), processParaId, Get_TrxName());
            PO.CopyValues(fromParameter, newParameter);
            newParameter.SetAD_Process_ID(process.AD_Process_ID);
        }
        else
        {
            return;
        }

        //	Fill values
        newParameter.IsMandatory = isMandatory ? "Y" : "N";
        newParameter.IsRange = isRange ? "Y" : "N";
        newParameter.DefaultValue = defaultValue;
        newParameter.DefaultValue2 = defaultValue2;
        newParameter.SeqNo = seqNo;
        //	Save
        newParameter.SaveEx();
        //	Add new Sequence
        seqNo += 10;
        AddLog("@AD_Process_Para_ID@ @" + newParameter.ColumnName + "@ @Added@");
    }

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        //	Valid Record Identifier
        if (GetRecord_ID() <= 0)
        {
            throw new AdempiereException("@AD_Process_ID@ @NotFound@");
        }

        //	Log
        log.Fine(sql.ToString());
    }
}
