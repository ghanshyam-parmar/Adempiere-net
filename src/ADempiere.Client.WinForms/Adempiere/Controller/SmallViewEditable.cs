using Compiere.Model;
using Compiere.Swing;

namespace Adempiere.Controller;

/// <summary>
/// Contract of the "small view" (a simple field/editor panel) that a <see cref="SmallViewController"/> drives: build the
/// components, load the fields, create one editor per field, format it and show/hide it. Port of
/// <c>org.adempiere.controller.SmallViewEditable</c>.
/// </summary>
/// <remarks>
/// <para>The interface is ported member for member: <see cref="InitComponents"/>, <see cref="LoadData"/>,
/// <see cref="CreateEditor"/> and <see cref="SetComponentVisibility"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>formatEditor(CEditor, CEditor)</c> is not declared here because the Java interface does not declare it either
/// (it is declared by the views — <c>ProcessPanel</c>, the smart-browser panels — and called by the controller), so it is
/// listed in <see cref="SmallViewController"/>'s remarks instead.</item>
/// <item><c>org.compiere.model.GridField</c> → the ported <see cref="GridField"/>; <c>org.compiere.swing.CEditor</c> →
/// the ported <see cref="CEditor"/>.</item>
/// <item><c>boolean visible</c> → <see cref="bool"/>; the Java boxed <c>Boolean</c> parameters of
/// <c>setComponentVisibility</c> are unboxed because the only caller passes primitives.</item>
/// </list>
/// </remarks>
public interface SmallViewEditable
{
    /// <summary>Builds the static display structure (Java <c>initComponents</c>).</summary>
    void InitComponents();

    /// <summary>Loads the fields of the view into the controller (Java <c>loadData</c>).</summary>
    /// <returns>whether the view has fields.</returns>
    bool LoadData();

    /// <summary>Creates the editor of a field (Java <c>createEditor</c>).</summary>
    /// <param name="field">the field that needs an editor.</param>
    /// <returns>the editor.</returns>
    CEditor CreateEditor(GridField field);

    /// <summary>Shows or hides the components of the indexed editor (Java <c>setComponentVisibility</c>).</summary>
    /// <param name="index">the editor index.</param>
    /// <param name="visible">whether the editor is visible.</param>
    /// <param name="isRange">whether the editor is the first half of a range.</param>
    void SetComponentVisibility(int index, bool visible, bool isRange);
}
