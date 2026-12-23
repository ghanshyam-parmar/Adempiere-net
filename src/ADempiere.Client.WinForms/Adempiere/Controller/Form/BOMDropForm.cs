using Compiere.Model.Lookup;
using Compiere.Swing;

namespace Adempiere.Controller.Form;

/// <summary>
/// Contract of the BOM Drop custom form. The form has three parts: a selection panel where the BOM is selected, another
/// selection panel where the BOM lines are selected, and a confirmation panel with OK and Cancel buttons. Port of
/// the <c>org.adempiere.controller.form.BOMDropForm</c> interface.
/// </summary>
/// <remarks>
/// <para>The BOM selection needs a look&nbsp;up field for the product, a quantity field and a check box that says whether
/// the BOM should be exploded; the controller asks for those editors through <see cref="CreateSelectionEditor"/>, which
/// carries the row and column where the editor belongs. The BOM-line list is built one editor at a time, and the controller
/// may group the lines into the collapsible feature groups it creates with <see cref="CreateFeature"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/> (<see cref="AddQty"/>).</item>
/// <item><c>org.compiere.model.MLookup</c> → the ported <see cref="Compiere.Model.Lookup.MLookup"/>; both look&nbsp;up
/// parameters are nullable because the new editor may not need one, exactly as Java passes <see langword="null"/>.</item>
/// <item><c>org.compiere.swing.CEditor</c> → the ported <see cref="CEditor"/> interface.</item>
/// <item><c>void dispose()</c> is Java's spelling of the .NET disposal pattern, so the interface extends
/// <see cref="IDisposable"/> (as the related <c>CEditorController</c> contract does).</item>
/// <item><c>java.lang.Object</c> for the feature handle → <see cref="object"/>; the <c>feature</c> parameters are nullable
/// because Java explicitly allows <see langword="null"/> for lines outside a feature group.</item>
/// <item>The <c>ITEMTYPE_*</c>/<c>MSG_*</c> constants keep their Java names and values: they are message keys and item-type
/// discriminators, not localised text.</item>
/// </list>
/// </remarks>
public interface BOMDropForm : IDisposable
{
    /// <summary>
    /// Item type for check-box buttons (Java <c>ITEMTYPE_CHECK</c>): multiple selection within the feature group is
    /// possible.
    /// </summary>
    public const string ITEMTYPE_CHECK = "CHECK";

    /// <summary>
    /// Item type for radio buttons (Java <c>ITEMTYPE_RADIO</c>): only one editor can be selected within a feature group.
    /// </summary>
    public const string ITEMTYPE_RADIO = "RADIO";

    /// <summary>Message key of the selection-panel label (Java <c>MSG_SELECTIONPANEL</c>).</summary>
    public const string MSG_SELECTIONPANEL = "BOMDropForm_SelectBOM";

    /// <summary>Message key of the BOM-line selection label (Java <c>MSG_SELECTBOMLINES</c>).</summary>
    public const string MSG_SELECTBOMLINES = "BOMDropForm_SelectProducts";

    /// <summary>Message key of the collapsible feature tooltip (Java <c>MSG_ClickToOpen</c>).</summary>
    public const string MSG_ClickToOpen = "BOMDropForm_ClickToOpen";

    /// <summary>
    /// Clears the BOM list: removes the editors and groups from the BOM-line selection panel and hides the panel until
    /// <see cref="EnableBOMList"/> is called (Java <c>clearBOMList</c>).
    /// </summary>
    void ClearBOMList();

    /// <summary>Creates an editor in the BOM selection panel (Java <c>createSelectionEditor</c>).</summary>
    /// <param name="displayType">the display type, from <c>Compiere.Util.DisplayType</c>.</param>
    /// <param name="lookup">the look&nbsp;up for the editor, when it needs one.</param>
    /// <param name="columnName">the column the editor represents.</param>
    /// <param name="name">the translated label.</param>
    /// <param name="description">the translated description/tooltip.</param>
    /// <param name="row">the grid row of the editor.</param>
    /// <param name="col">the grid column of the editor.</param>
    /// <returns>the editor created.</returns>
    CEditor CreateSelectionEditor(int displayType, MLookup? lookup, string columnName, string? name,
        string? description, int row, int col);

    /// <summary>Enables or disables the confirm panel's OK button (Java <c>enableConfirmOK</c>).</summary>
    /// <param name="enable">whether the button is enabled.</param>
    void EnableConfirmOK(bool enable);

    /// <summary>Displays a dialog with a message and a result (Java <c>showDialog</c>).</summary>
    /// <param name="message">the translated message.</param>
    /// <param name="result">the translated result.</param>
    void ShowDialog(string? message, string? result);

    /// <summary>Adjusts the size of the form after all editors were created (Java <c>sizeIt</c>).</summary>
    void SizeIt();

    /// <summary>Updates the caption of a feature/collapsible group (Java <c>updateFeatureCaption</c>).</summary>
    /// <param name="feature">the group handle returned by <see cref="CreateFeature"/>.</param>
    /// <param name="caption">the new translated caption.</param>
    void UpdateFeatureCaption(object? feature, string? caption);

    /// <summary>Creates a collapsible group in the BOM-line list (Java <c>createFeature</c>).</summary>
    /// <param name="featureKey">the unique key of the feature.</param>
    /// <param name="caption">the initial caption.</param>
    /// <returns>the group handle.</returns>
    object CreateFeature(string featureKey, string? caption);

    /// <summary>
    /// Adds a check/radio button as the first item of a new line (Java <c>addCheck</c>).
    /// </summary>
    /// <param name="feature">the group handle, or <see langword="null"/> for an ungrouped line.</param>
    /// <param name="itemType">either <see cref="ITEMTYPE_CHECK"/> or <see cref="ITEMTYPE_RADIO"/>.</param>
    /// <param name="name">the translated label.</param>
    /// <returns>the editor created.</returns>
    CEditor AddCheck(object? feature, string itemType, string name);

    /// <summary>Adds a quantity editor to the current line (Java <c>addQty</c>).</summary>
    /// <param name="feature">the group handle, or <see langword="null"/>.</param>
    /// <param name="qty">the initial quantity.</param>
    /// <returns>the editor created.</returns>
    CEditor AddQty(object? feature, decimal qty);

    /// <summary>Adds a UOM/look&nbsp;up editor to the current line (Java <c>addUOM</c>).</summary>
    /// <param name="feature">the group handle, or <see langword="null"/>.</param>
    /// <param name="uomLookup">the look&nbsp;up for the editor.</param>
    /// <param name="c_uom_id">the initial UOM id.</param>
    /// <returns>the editor created.</returns>
    CEditor AddUOM(object? feature, MLookup? uomLookup, int c_uom_id);

    /// <summary>Enables the BOM-line selection list once all items were added (Java <c>enableBOMList</c>).</summary>
    void EnableBOMList();

    /// <summary>Sets the column headers of the BOM list (Java <c>setBOMListHeaders</c>).</summary>
    /// <param name="check">the check-column header.</param>
    /// <param name="productName">the product-column header.</param>
    /// <param name="qtyName">the quantity-column header.</param>
    /// <param name="uomName">the UOM-column header.</param>
    void SetBOMListHeaders(string? check, string? productName, string? qtyName, string? uomName);
}
