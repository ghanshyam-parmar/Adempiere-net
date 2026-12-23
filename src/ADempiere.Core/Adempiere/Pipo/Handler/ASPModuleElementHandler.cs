using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>ASP_Module</c> with its levels and every ASP customisation (window, tab, field, process,
/// process parameter, task, browse, form, workflow) plus the window/process/browse customizations of each level.
/// Port of <c>org.adempiere.pipo.handler.ASPModuleElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>ArrayList</c> →
/// <see cref="List{T}"/>; <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item>The typed <c>Query.list()</c> calls use the generated <c>X_ASP_*</c> rows, which are the same records the
/// Java <c>X_ASP_*</c> models expose.</item>
/// <item><c>MWindowCustom</c>/<c>MProcessCustom</c>/<c>MBrowseCustom</c> are not ported; the level queries return the
/// generated <see cref="X_AD_WindowCustom"/>/<see cref="X_AD_ProcessCustom"/>/<see cref="X_AD_BrowseCustom"/> rows and
/// only their ids are used, exactly like Java.</item>
/// <item>Java wraps the whole body in <c>catch (Exception e) { throw new AdempiereException(e); }</c>; the port throws
/// the same <see cref="Adempiere.Exceptions.AdempiereException"/>.</item>
/// </list>
/// </remarks>
public class ASPModuleElementHandler : GenericPOHandler
{
    /// <summary>Create the ASP module element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var aspModuleId = Env.GetContextAsInt(ctx, I_ASP_Module.COLUMNNAME_ASP_Module_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	ASP
        try
        {
            packOut.CreateGenericPO(document, I_ASP_Module.Table_ID, aspModuleId, true, null);
            var excludedTables = new List<string>
            {
                I_AD_User.Table_Name, I_AD_Role.Table_Name, I_AD_Window.Table_Name, I_AD_Tab.Table_Name,
                I_AD_Field.Table_Name,
            };
            //	Level
            var levelList = new Query(ctx, I_ASP_Level.Table_Name,
                    I_ASP_Level.COLUMNNAME_ASP_Module_ID + " = ?", null)
                .SetParameters(aspModuleId)
                .List<X_ASP_Level>();
            //	For tabs
            foreach (var level in levelList)
            {
                packOut.CreateGenericPO(document, level, true, excludedTables);
                //	For window
                var windowList = new Query(ctx, I_ASP_Window.Table_Name,
                        I_ASP_Window.COLUMNNAME_ASP_Level_ID + " = ?", null)
                    .SetParameters(level.ASP_Level_ID)
                    .List<X_ASP_Window>();
                //	For tabs
                foreach (var window in windowList)
                {
                    packOut.CreateGenericPO(document, window, true, excludedTables);
                    //	For Tabs
                    var tabList = new Query(ctx, I_ASP_Tab.Table_Name,
                            I_ASP_Tab.COLUMNNAME_ASP_Window_ID + " = ?", null)
                        .SetParameters(window.ASP_Window_ID)
                        .List<X_ASP_Tab>();
                    //
                    foreach (var tab in tabList)
                    {
                        packOut.CreateGenericPO(document, tab, true, excludedTables);
                        //	For Fields
                        var fieldList = new Query(ctx, I_ASP_Field.Table_Name,
                                I_ASP_Field.COLUMNNAME_ASP_Tab_ID + " = ?", null)
                            .SetParameters(tab.ASP_Tab_ID)
                            .List<X_ASP_Field>();
                        //
                        foreach (var field in fieldList)
                        {
                            packOut.CreateGenericPO(document, field, true, excludedTables);
                        }
                    }
                }

                //	for Process
                var processList = new Query(ctx, I_ASP_Process.Table_Name,
                        I_ASP_Process.COLUMNNAME_ASP_Level_ID + " = ?", null)
                    .SetParameters(level.ASP_Level_ID)
                    .List<X_ASP_Process>();
                foreach (var process in processList)
                {
                    packOut.CreateGenericPO(document, process, true, excludedTables);
                    //	For process parameters
                    var processParameterList = new Query(ctx, I_ASP_Process_Para.Table_Name,
                            I_ASP_Process_Para.COLUMNNAME_ASP_Process_ID + " = ?", null)
                        .SetParameters(process.ASP_Process_ID)
                        .List<X_ASP_Process_Para>();
                    foreach (var processParameter in processParameterList)
                    {
                        packOut.CreateGenericPO(document, processParameter, true, excludedTables);
                    }
                }

                //	For Task
                var taskList = new Query(ctx, I_ASP_Task.Table_Name,
                        I_ASP_Task.COLUMNNAME_ASP_Level_ID + " = ?", null)
                    .SetParameters(level.ASP_Level_ID)
                    .List<X_ASP_Task>();
                foreach (var task in taskList)
                {
                    packOut.CreateGenericPO(document, task, true, excludedTables);
                }

                //	For Browse
                var browseList = new Query(ctx, I_ASP_Browse.Table_Name,
                        I_ASP_Browse.COLUMNNAME_ASP_Level_ID + " = ?", null)
                    .SetParameters(level.ASP_Level_ID)
                    .SetOnlyActiveRecords(true)
                    .List<X_ASP_Browse>();
                foreach (var browse in browseList)
                {
                    packOut.CreateGenericPO(document, browse, true, excludedTables);
                }

                //	For Form
                var formList = new Query(ctx, I_ASP_Form.Table_Name,
                        I_ASP_Form.COLUMNNAME_ASP_Level_ID + " = ?", null)
                    .SetParameters(level.ASP_Level_ID)
                    .List<X_ASP_Form>();
                foreach (var form in formList)
                {
                    packOut.CreateGenericPO(document, form, true, excludedTables);
                }

                //	For Workflow
                var workflowList = new Query(ctx, I_ASP_Workflow.Table_Name,
                        I_ASP_Workflow.COLUMNNAME_ASP_Level_ID + " = ?", null)
                    .SetParameters(level.ASP_Level_ID)
                    .List<X_ASP_Workflow>();
                foreach (var workflow in workflowList)
                {
                    packOut.CreateGenericPO(document, workflow, true, excludedTables);
                }

                //	For window Customization
                var windowCustomizationList = new Query(ctx, I_AD_WindowCustom.Table_Name,
                        I_AD_WindowCustom.COLUMNNAME_ASP_Level_ID + " = ?", null)
                    .SetParameters(level.ASP_Level_ID)
                    .List<X_AD_WindowCustom>();
                foreach (var window in windowCustomizationList)
                {
                    packOut.CreateWindowCustomization(window.AD_WindowCustom_ID, document);
                }

                //	For process Customization
                var processCustomizationList = new Query(ctx, I_AD_ProcessCustom.Table_Name,
                        I_AD_ProcessCustom.COLUMNNAME_ASP_Level_ID + " = ?", null)
                    .SetParameters(level.ASP_Level_ID)
                    .List<X_AD_ProcessCustom>();
                foreach (var process in processCustomizationList)
                {
                    packOut.CreateProcessCustomization(process.AD_ProcessCustom_ID, document);
                }

                //	For browse Customization
                var browseCustomizationList = new Query(ctx, I_AD_BrowseCustom.Table_Name,
                        I_AD_BrowseCustom.COLUMNNAME_ASP_Level_ID + " = ?", null)
                    .SetParameters(level.ASP_Level_ID)
                    .List<X_AD_BrowseCustom>();
                foreach (var browse in browseCustomizationList)
                {
                    packOut.CreateBrowseCustomization(browse.AD_BrowseCustom_ID, document);
                }
            }
        }
        catch (Exception e)
        {
            throw new Adempiere.Exceptions.AdempiereException(e);
        }
    }
}
