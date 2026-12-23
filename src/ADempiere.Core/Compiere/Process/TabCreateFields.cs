using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Field from Table Column (which do not exist in the Tab yet).
/// Port of <c>org.compiere.process.TabCreateFields</c> (113 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>new MTab(ctx, tabId, trxName)</c> → the ported <see cref="MTab"/>; <c>tab.get_ID()</c> →
/// <see cref="PO.GetID"/>; <c>tab.getAD_Table_ID()</c>/<c>tab.getAD_Tab_ID()</c> → the generated <c>AD_Table_ID</c>/
/// <c>AD_Tab_ID</c> properties; <c>tab.getEntityType()</c> → the generated <c>EntityType</c> property;
/// <c>tab.toString()</c> → the <see cref="PO"/>-based <see cref="object.ToString"/>.</item>
/// <item><c>new Query(ctx, I_AD_Column.Table_Name, whereClause, trxName)</c> → the ported <see cref="Query"/>;
/// <c>setParameters</c>/<c>setOnlyActiveRecords</c>/<c>setOrderBy</c>/<c>list</c> →
/// <see cref="Query.SetParameters"/>, <see cref="Query.SetOnlyActiveRecords"/>, <see cref="Query.SetOrderBy"/> and
/// <see cref="Query.List{T}"/>; the Java lambda over the result becomes a <c>foreach</c>.</item>
/// <item><c>column.getEntityType()</c>: the ported <see cref="MColumn"/> extends <see cref="PO"/> directly (it is not the
/// generated <c>X_AD_Column</c>), so the dictionary column is read with
/// <see cref="PO.Get_ValueAsString(string)"/> on <see cref="I_AD_Column.COLUMNNAME_EntityType"/> (the same substitution
/// the sibling ports <c>MViewColumn</c>/<c>MField</c> use). <c>column.getName()</c>/<c>getColumnName()</c>/<c>isKey()</c>
/// → <see cref="MColumn.GetName"/>, <see cref="MColumn.GetColumnName"/> and <see cref="MColumn.IsKey"/>.</item>
/// <item><c>new MField(tab)</c> → <see cref="MField(MTab)"/>; <c>field.setColumn(column)</c> →
/// <see cref="MField.SetColumn"/>; <c>field.setEntityType(...)</c> → the generated <c>EntityType</c> property;
/// <c>field.setIsDisplayed(false)</c> → the generated <c>IsDisplayed</c> <c>"Y"</c>/<c>"N"</c> flag set to <c>"N"</c>
/// (house Y/N rule); <c>field.save()</c> → <see cref="PO.Save()"/>.</item>
/// <item><c>addLog(0, null, null, column.getName())</c> → <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/>;
/// <c>I_AD_Column.COLUMNNAME_UUID</c> keeps the generated constant; the F3P entity-type comment block is preserved
/// verbatim; <c>AdempiereSystemError</c> → the ported <see cref="AdempiereSystemError"/>; the Java
/// <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares the tab id and counter fields, <c>prepare()</c> and
/// <c>doIt()</c>).</para>
/// </remarks>
public class TabCreateFields : SvrProcess
{
    /// <summary>Tab Number.</summary>
    private int tabId = 0;

    /// <summary>Counter.</summary>
    private int count = 0;

    /// <summary>
    /// prepare.
    /// </summary>
    protected override void Prepare()
    {
        tabId = GetRecord_ID();
    } //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        var tab = new MTab(GetCtx(), tabId, Get_TrxName());
        if (tabId == 0 || tab.GetID() == 0)
            throw new AdempiereSystemError("@NotFound@: @AD_Tab_ID@ " + tabId);
        log.Info(tab.ToString());
        //
        var whereClause = "NOT EXISTS(SELECT 1 FROM AD_Field f WHERE AD_Column.AD_Column_ID = f.AD_Column_ID"
                + " 						AND AD_Column.AD_Table_ID = ?"	//	#1
                + " 						AND f.AD_Tab_ID = ?)"		//	#2
                + " AND AD_Table_ID=?"			//	#3
                + " AND NOT (Name LIKE 'Created%' OR Name LIKE 'Updated%')";
        var columns = new Query(GetCtx(), I_AD_Column.Table_Name, whereClause, Get_TrxName())
            .SetParameters(tab.AD_Table_ID, tab.AD_Tab_ID, tab.AD_Table_ID)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(I_AD_Column.COLUMNNAME_Name)
            .List<MColumn>();
        //	Iterate It
        foreach (var column in columns)
        {
            //
            var field = new MField(tab);
            field.SetColumn(column);

            // F3P: assign field entity type -> changed to obey to the following rule:
            //	if column entitytype == D, then get tab's entity type
            //  if not, keep field entity type (ie: entitytype is D if and only if both are D)

            if (string.Equals(column.Get_ValueAsString(I_AD_Column.COLUMNNAME_EntityType), "D", StringComparison.Ordinal))
            {
                field.EntityType = tab.EntityType;
            }
            else
            {
                field.EntityType = column.Get_ValueAsString(I_AD_Column.COLUMNNAME_EntityType);
            }
            // end F3P

            if (column.IsKey()
                    || string.Equals(column.GetColumnName(), I_AD_Column.COLUMNNAME_UUID, StringComparison.Ordinal))
            {
                field.IsDisplayed = "N";
            }
            //	Save
            if (field.Save())
            {
                AddLog(0, null, null, column.GetName());
                count++;
            }
        }
        //
        return "@Created@ #" + count;
    } //	doIt
} //	TabCreateFields
