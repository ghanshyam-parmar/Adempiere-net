namespace Compiere.Util;

/// <summary>
/// Base for documentation text converters (Markdown, reStructuredText).
/// Port of <c>org.adam.utils.AbstractTextConverter</c>.
/// </summary>
public abstract class AbstractTextConverter
{
    /// <summary>Appends plain text.</summary>
    public abstract AbstractTextConverter AddText(string? text);

    /// <summary>Appends text with a margin.</summary>
    public abstract AbstractTextConverter AddText(string? text, int margin);

    /// <summary>Appends bold text.</summary>
    public abstract AbstractTextConverter AddBold(string? text);

    /// <summary>Appends italic text.</summary>
    public abstract AbstractTextConverter AddItalic(string? text);

    /// <summary>Appends struck-through text.</summary>
    public abstract AbstractTextConverter AddStrikethrough(string? text);

    /// <summary>Appends code text.</summary>
    public abstract AbstractTextConverter AddCode(string? text);

    /// <summary>Appends a quoted block with a level.</summary>
    public abstract AbstractTextConverter AddQuote(string? text, int level);

    /// <summary>Appends a quoted block.</summary>
    public abstract AbstractTextConverter AddQuote(string? text);

    /// <summary>Appends a numbered quote with a level.</summary>
    public abstract AbstractTextConverter AddQuoteNumeric(string? text, int level);

    /// <summary>Appends a numbered quote.</summary>
    public abstract AbstractTextConverter AddQuoteNumeric(string? text);

    /// <summary>Appends a section heading.</summary>
    public abstract AbstractTextConverter AddSection(string? text);

    /// <summary>Appends a subsection heading.</summary>
    public abstract AbstractTextConverter AddSubSection(string? text);

    /// <summary>Appends a sub-subsection heading.</summary>
    public abstract AbstractTextConverter AddSubSubSection(string? text);

    /// <summary>Appends a paragraph.</summary>
    public abstract AbstractTextConverter AddParagraph(string? text);

    /// <summary>Appends a part heading.</summary>
    public abstract AbstractTextConverter AddPart(string? text);

    /// <summary>Appends a chapter heading.</summary>
    public abstract AbstractTextConverter AddChapter(string? text);

    /// <summary>Appends an external link.</summary>
    public abstract AbstractTextConverter AddExternalLink(string? text, string? link);

    /// <summary>Appends a note.</summary>
    public abstract AbstractTextConverter AddNote(string? text);

    /// <summary>Appends a table.</summary>
    public abstract AbstractTextConverter AddTable(TableTextConverter table);

    /// <summary>Clears the produced text.</summary>
    public abstract void Clear();

    /// <summary>The file extension produced by the converter.</summary>
    public abstract string GetExtension();

    /// <summary>Starts a new line.</summary>
    public abstract AbstractTextConverter NewLine();

    /// <summary>Appends a "see also" internal link.</summary>
    public abstract AbstractTextConverter AddSeeAlso(string? internalLink);
    /// <summary>Appends a "see also" link with a name.</summary>
    public abstract AbstractTextConverter AddSeeAlso(string? name, string? internalLink);

    /// <summary>Appends a header index name.</summary>
    public abstract AbstractTextConverter AddHeaderIndexName(string? indexName);

    /// <summary>Appends a comment.</summary>
    public abstract AbstractTextConverter AddComment(string? comment);

    /// <summary>Appends translated text.</summary>
    public abstract AbstractTextConverter AddTranslationText(string? text);

    /// <summary>The index file name, or <see langword="null"/>.</summary>
    public virtual string? GetIndexFileName() => null;

    /// <summary>The main index file name, or <see langword="null"/>.</summary>
    public virtual string? GetMainIndexFileName() => null;

    /// <summary>The converter's main index converter.</summary>
    public virtual AbstractTextConverter GetMainIndex() => this;

    /// <summary>Whether the text is numeric.</summary>
    public bool IsNumeric(string? value)
        => !Compiere.Util.Util.IsEmpty(value)
           && System.Text.RegularExpressions.Regex.IsMatch(value!, @"^[+-]?\d*(\.\d+)?$");
}
