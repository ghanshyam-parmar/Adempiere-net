using System.Text.RegularExpressions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util.Docs;

/// <summary>
/// Abstract contract of the FunctionalDocs family: converts a model record into a functional-guide document through an
/// <see cref="AbstractTextConverter"/>.
/// Line-for-line port of <c>org.spin.util.docs.AbstractDocumentationSource</c> (92 Java lines); Java package
/// <c>org.spin.util.docs</c> → C# namespace <see cref="Adempiere.Spin.Util.Docs"/>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>org.compiere.model.M_Element</c> → the ported <see cref="M_Element"/> model;
/// <c>M_Element.get(ctx, columnName)</c> → <see cref="M_Element.Get(IDictionary{string,object?},string?)"/>.</description></item>
/// <item><description><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Env.getCtx()</c> → <see cref="Env.GetCtx"/>; <c>Util.isEmpty</c> →
/// <c>global::Compiere.Util.Util.IsEmpty</c>.</description></item>
/// <item><description><c>String.replaceAll(regex, "")</c> → <see cref="Regex.Replace(string,string,string)"/> with the
/// same character class; <c>String.replace(" ", "-")</c> → <see cref="string.Replace(string,string)"/>;
/// <c>String.trim()</c> → <see cref="string.Trim()"/>.</description></item>
/// <item><description>Java's nullable returns are declared <c>string?</c> here (<c>getFeature</c>,
/// <c>getDocumentName</c>); no Java member is omitted and none is invented.</description></item>
/// </list>
/// <para><b>Rebase note for the already ported family members</b>: <c>FunctionalDocsForWindow</c> (namespace
/// <c>Adempiere.Spin.Util</c>) and <c>FunctionalDocsForSmartBrowse</c> (this namespace) were written before this base
/// class landed and therefore repeat the contract as plain public members plus private <c>GetFeature</c>/
/// <c>GetValidValue</c> copies (their remarks say so). They can now derive from this class and delete the duplicated
/// contract and helpers; their <c>GetDocumentName</c> overrides must be marked <c>override</c> (the browse one is
/// <c>string?</c>, the window one <c>string</c>, which is an allowed nullability-only narrowing). The staging class
/// <c>FunctionalDocsForProcess</c>/<c>FunctionalDocsForMenu</c>/<c>FunctionalDocsForForm</c> are already written against
/// this contract.</para>
/// </remarks>
public abstract class AbstractDocumentationSource
{
    /// <summary>
    /// Convert a simple PO in a textConverter (Java <c>createDocumentation(AbstractTextConverter, PO)</c>).
    /// </summary>
    /// <param name="textConverter">Text converter.</param>
    /// <param name="source">Source record.</param>
    /// <returns><see langword="true"/> when the document was written.</returns>
    public abstract bool CreateDocumentation(AbstractTextConverter textConverter, PO source);

    /// <summary>
    /// Create a Documentation (Java <c>createDocumentation(AbstractTextConverter)</c>).
    /// </summary>
    /// <param name="textConverter">Text converter.</param>
    /// <returns><see langword="true"/> when the document was written.</returns>
    public abstract bool CreateDocumentation(AbstractTextConverter textConverter);

    /// <summary>
    /// Create index (Java <c>addIndex(AbstractTextConverter, PO)</c>).
    /// </summary>
    /// <param name="textConverter">Index converter, which also implements <see cref="IIndex"/>.</param>
    /// <param name="source">Source record.</param>
    /// <returns><see langword="true"/> when the index entry was added; <see langword="false"/> by default.</returns>
    public virtual bool AddIndex(AbstractTextConverter textConverter, PO source)
    {
        return false;
    }

    /// <summary>
    /// Get Folder Name for entity (Java <c>getFolderName</c>).
    /// </summary>
    /// <returns>The folder name.</returns>
    public abstract string GetFolderName();

    /// <summary>
    /// Get Document Name (Java <c>getDocumentName</c>).
    /// </summary>
    /// <returns>The document name, or <see langword="null"/> when no document is set.</returns>
    public abstract string? GetDocumentName();

    /// <summary>
    /// Add feature (Java <c>getFeature(String columnName)</c>).
    /// </summary>
    /// <param name="columnName">Element column name.</param>
    /// <returns>The element help, trimmed, or <see langword="null"/> (Java default).</returns>
    public string? GetFeature(string columnName)
    {
        var element = M_Element.Get(Env.GetCtx(), columnName);
        if (element is not null
            && !global::Compiere.Util.Util.IsEmpty(element.Help))
        {
            return element.Help!.Trim();
        }

        //	default
        return null;
    }

    /// <summary>
    /// Get Valid Name (Java <c>getValidValue(String value)</c>).
    /// </summary>
    /// <param name="value">Value.</param>
    /// <returns>The value with the special characters removed and spaces turned into dashes.</returns>
    protected string GetValidValue(string value)
    {
        var fileName = value;
        fileName = Regex.Replace(fileName, "[+^:&áàäéèëíìïóòöúùñÁÀÄÉÈËÍÌÏÓÒÖÚÙÜÑçÇ$,;*/()]", "");
        fileName = fileName.Replace(" ", "-").Trim();
        return fileName;
    }
}
