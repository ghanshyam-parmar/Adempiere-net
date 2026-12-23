using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Functionality Setup Process: runs a custom functionality for a setup definition and records the setup log.
/// Port of <c>org.spin.process.FunctionalitySetupProcess</c> (56 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process</c> -&gt; C# namespace <see cref="Adempiere.Spin.Process"/> (the ported parent
/// <see cref="FunctionalitySetupProcessAbstract"/> lives in the same namespace).</para>
/// <para>Line-for-line port. Language mappings: <c>doIt()</c> -&gt; the <see cref="SvrProcess"/> override
/// <c>DoIt</c>; <c>getCtx()</c>/<c>get_TrxName()</c> keep their Java names as <see cref="SvrProcess.GetCtx"/>/
/// <see cref="SvrProcess.Get_TrxName"/>; <c>getSetupDefinitionId()</c> -&gt;
/// <see cref="FunctionalitySetupProcessAbstract"/>'s <c>GetSetupDefinitionId</c>.</para>
/// <para>Language substitutions inside <c>doIt</c>:</para>
/// <list type="bullet">
/// <item><c>java.util.Optional.ofNullable(...).ifPresent(...)</c> -&gt; a null check on the returned handler (the
/// callback body is the <c>if</c> body; Java's "present" and "absent" paths stay identical).</item>
/// <item><c>java.util.concurrent.atomic.AtomicReference&lt;String&gt;</c> -&gt; a local <see cref="string"/>: the
/// callback runs inside <c>Trx.run</c> before the value is read, so the lifetime is the same - the mapping the ported
/// <c>CloseExpiredSessions</c> documents for its <c>AtomicInteger</c>.</item>
/// <item><c>Trx.run(transactionName -&gt; ...)</c> -&gt; <c>Trx.Run(transactionName =&gt; ...)</c> (the ported
/// <c>Trx.Run(Action&lt;string&gt;)</c> overload, which creates/exits the named transaction exactly as Java does).</item>
/// <item><c>Util.isEmpty</c> -&gt; <c>global::Compiere.Util.Util.IsEmpty</c> (fully qualified to obey the port's
/// naming rule); <c>Msg.parseTranslation</c> -&gt; <see cref="Msg.ParseTranslation"/>;
/// <c>setIsFuncionalityApplied(true)</c> -&gt; the Y/N column set to <c>"Y"</c> (house rule);
/// <c>saveEx()</c> -&gt; <c>SaveEx()</c> on the generated persistent object.</item>
/// </list>
/// <para><b>Missing util (documented gap)</b>: <c>org.spin.util.SetupUtil</c> (90 Java lines) is not ported yet. The
/// call below is Java's static <c>SetupUtil.getSetupHandler(Properties, int, String)</c> mapped to the future port's
/// <c>SetupUtil.GetSetupHandler(IDictionary&lt;string, object?&gt;, int, string?)</c>, which answers the already ported
/// <see cref="ISetupDefinition"/>. Its Java contract is preserved exactly: reject <c>setupDefinitionId &lt;= 0</c>
/// with <c>AdempiereException("@AD_SetupDefinition_ID@ @NotFound@")</c>; load the <see cref="MADSetupDefinition"/> by
/// id; reject an empty <c>Classname</c> with <c>AdempiereException("@Classname@ @NotFound@")</c>; then instantiate the
/// configured class name (it must implement <see cref="ISetupDefinition"/>) through its no-argument constructor,
/// answering <see langword="null"/> when no class name is given. Because that util is a sibling <c>org.spin</c> class
/// still in the port backlog, this staged file forward-references it and compiles unchanged once it lands in
/// <c>Adempiere.Spin.Util</c>; nothing is invented for it here.</para>
/// <para><b>Absent constructor (documented substitution)</b>: Java's <c>MADSetupLog(MADSetupDefinition)</c>
/// convenience constructor is not ported - the ported <see cref="MADSetupLog"/> exposes only
/// <c>(ctx, id, trxName)</c> and <c>(ctx, reader, trxName)</c>. Its Java body
/// (<c>super(definition.getCtx(), 0, definition.get_TrxName())</c> plus
/// <c>setAD_SetupDefinition_ID(definition.getAD_SetupDefinition_ID())</c>) is reproduced with public ported members:
/// the definition is loaded with the ported <see cref="MADSetupDefinition"/> constructor, the log is created with
/// id 0 and the same transaction name, and the generated <c>AD_SetupDefinition_ID</c> column - whose generated
/// property is read-only - is written with <see cref="Compiere.Model.PO.Set_ValueOfColumn"/> (the substitution the
/// ported e-Evolution processes document for absent generated setters).</para>
/// </remarks>
public class FunctionalitySetupProcess : FunctionalitySetupProcessAbstract
{
    /// <inheritdoc />
    protected override string? DoIt()
    {
        string? message = null;
        var setup = SetupUtil.GetSetupHandler(GetCtx(), GetSetupDefinitionId(), Get_TrxName());
        if (setup is not null)
        {
            Trx.Run(transactionName =>
            {
                message = setup.DoIt(GetCtx(), transactionName);
                var definition = new MADSetupDefinition(GetCtx(), GetSetupDefinitionId(), Get_TrxName());
                var recordLog = new MADSetupLog(definition.GetCtx(), 0, definition.Get_TrxName());
                recordLog.Set_ValueOfColumn(MADSetupLog.COLUMNNAME_AD_SetupDefinition_ID,
                    definition.AD_SetupDefinition_ID);
                if (!global::Compiere.Util.Util.IsEmpty(message))
                {
                    recordLog.Description = Msg.ParseTranslation(GetCtx(), message);
                }

                recordLog.IsFuncionalityApplied = "Y";
                recordLog.SaveEx();
            });
        }

        //	Validate message
        if (!global::Compiere.Util.Util.IsEmpty(message))
        {
            return message;
        }

        return "Ok";
    }
}
