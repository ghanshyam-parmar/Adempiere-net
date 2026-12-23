using System.Text;

namespace Compiere.Util;

/// <summary>
/// Converts documentation to Markdown (mkdocs layout).
/// Port of <c>org.adam.utils.MarkdownConverter</c>.
/// </summary>
public class MarkdownConverter : AbstractTextConverter, IIndex
{
    private readonly CLogger log = CLogger.GetCLogger(typeof(MarkdownConverter));

    private StringBuilder formattedText;
    private readonly StringBuilder translatedText;
    private int previouslevel = -1;
    private MarkdownConverter? mainIndex;

    /// <summary>Creates a Markdown converter.</summary>
    public MarkdownConverter()
    {
        formattedText = new StringBuilder();
        translatedText = new StringBuilder();
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddText(string? text)
    {
        formattedText.Append(FormatText(text ?? ""));
        log.Fine("addText=" + text);
        return this;
    }

    private static string FormatText(string text)
        => System.Text.RegularExpressions.Regex.Replace(
                System.Text.RegularExpressions.Regex.Replace(
                    System.Text.RegularExpressions.Regex.Replace(
                        System.Text.RegularExpressions.Regex.Replace(
                            System.Text.RegularExpressions.Regex.Replace(text, "(?i)<p */?>", ""),
                            "(?i)<br */?>\\n", "\n"),
                        "(?i)<br */?>", "* "),
                    "(?i)<b */?>", "\\\\ **"),
                "(?i)</b */?>", "**\\\\ ");

    /// <inheritdoc />
    public override AbstractTextConverter AddBold(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addBold=" + text);
        AddText(FormatBold(text!));
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddItalic(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addItalic=" + text);
        AddText(FormatItalic(text!));
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddStrikethrough(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("Strikethrough=" + text);
        AddText(FormatStrikethrough(text!));
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddCode(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addCode=" + text);
        NewLine();
        AddText(FormatCode(text!));
        NewLine();
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddQuote(string? text, int level)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addQuote=" + text);
        NewLine();
        AddText(FormatQuote(text!, false, level));
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddQuote(string? text) => AddQuote(text, 0);

    /// <inheritdoc />
    public override AbstractTextConverter AddQuoteNumeric(string? text, int level)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addQuoteNumeric=" + text);
        NewLine();
        AddText(FormatQuote(text!, true, level));
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddQuoteNumeric(string? text) => AddQuoteNumeric(text, 0);

    /// <inheritdoc />
    public override AbstractTextConverter AddSection(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addSection=" + text);
        NewLine();
        AddText(FormatSection(text!));
        NewLine();
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddSubSection(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addSubSection=" + text);
        NewLine();
        AddText(FormatSubSection(text!));
        NewLine();
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddSubSubSection(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addSubSubSection=" + text);
        NewLine();
        AddText(FormatSubSubSection(text!));
        NewLine();
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddParagraph(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addParagraph=" + text);
        NewLine();
        AddText(FormatParagraphs(text!));
        NewLine();
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddPart(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addPart=" + text);
        NewLine();
        AddText(FormatPart(text!));
        NewLine();
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddChapter(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        log.Fine("addChapter=" + text);
        NewLine();
        AddText(FormatChapter(text!));
        NewLine();
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddExternalLink(string? text, string? link)
    {
        if (Compiere.Util.Util.IsEmpty(text) || Compiere.Util.Util.IsEmpty(link))
        {
            return this;
        }

        log.Fine("addExternalLink=" + text);
        AddText(FormatExternalLink(text!, link!));
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddSeeAlso(string? internalLink) => AddSeeAlso(null, internalLink);

    /// <inheritdoc />
    public override AbstractTextConverter AddSeeAlso(string? name, string? internalLink)
    {
        if (Compiere.Util.Util.IsEmpty(internalLink))
        {
            return this;
        }

        log.Fine("addSeeAlso=" + internalLink);
        formattedText.Append(FormatSeeAlso(name, internalLink!));
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddHeaderIndexName(string? indexName) => this;

    /// <inheritdoc />
    public override AbstractTextConverter AddComment(string? comment)
    {
        if (Compiere.Util.Util.IsEmpty(comment))
        {
            return this;
        }

        log.Fine("addComment=" + comment);
        AddText(FormatComment(comment!));
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddNote(string? text)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        AddText(FormatNote(text!));
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddTable(TableTextConverter table)
    {
        log.Fine("addTable=" + table);

        if (table.GetRows().Count == 0)
        {
            return this;
        }

        var firstRow = table.GetRow(0);
        if (firstRow is null || firstRow.Count == 0)
        {
            return this;
        }

        const string ColumnSeparator = " | ";
        var maxSizes = new int[firstRow.Count];
        NewLine();
        var isFirst = true;
        var headerLine = new StringBuilder();

        foreach (var row in table.GetRows())
        {
            NewLine();
            var text = new StringBuilder();
            for (var columnIndex = 0; columnIndex < maxSizes.Length; columnIndex++)
            {
                var columnText = "";
                if (columnIndex < row.Count)
                {
                    maxSizes[columnIndex] = table.GetMaxColumnSize(columnIndex);
                    columnText = row[columnIndex] ?? "";
                }

                // Align by size.
                var size = maxSizes[columnIndex];
                if (size > 0)
                {
                    columnText = IsNumeric(columnText)
                        ? columnText.PadLeft(size)
                        : columnText.PadRight(size);
                }

                if (text.Length > 0)
                {
                    text.Append(ColumnSeparator);
                }

                text.Append(columnText);

                if (isFirst)
                {
                    // Separator for the new column.
                    if (headerLine.Length > 0)
                    {
                        headerLine.Append(ColumnSeparator);
                    }

                    headerLine.Append(GetParalelChar(columnText, "-"));
                }
            }

            // For the first row, emit header and separator.
            if (isFirst)
            {
                NewLine();
                AddText(text.ToString());
                NewLine();
                AddText(headerLine.ToString());
                isFirst = false;
            }
            else
            {
                AddText(text.ToString());
            }
        }

        // Last for table.
        NewLine();
        return this;
    }

    private static string FormatBold(string text) => "**" + text.Trim() + "**";

    private static string FormatItalic(string text) => "*" + text.Trim() + "*";

    private static string FormatStrikethrough(string text) => "~~" + text.Trim() + "~~";

    private static string FormatCode(string text)
        => "```" + Env.NL + text.Trim() + Env.NL + "```";

    private string FormatQuote(string text, bool isNumeric, int level)
    {
        // Add space.
        if (previouslevel != level)
        {
            NewLine();
        }

        previouslevel = level;

        var leftSpace = level > 0 ? new string(' ', level) : "";
        var type = isNumeric ? "1." : "-";
        return leftSpace + type + " " + text;
    }

    private string FormatIndex(string text, int level)
    {
        // Add space.
        if (previouslevel != level)
        {
            NewLine();
        }

        previouslevel = level;

        var leftSpace = level > 0 ? new string(' ', level) : "";
        return leftSpace + "- " + text;
    }

    private static string FormatHeader(string text, string charValue)
        => text.Trim() + Env.NL + charValue + " " + text.Trim() + Env.NL;

    private static string FormatExternalLink(string text, string link)
        => "[" + text.Trim() + "]" + "(" + link + ")";

    private static string FormatSection(string text) => FormatHeader(text, "#");

    private static string FormatSubSection(string text) => FormatHeader(text, "##");

    private static string FormatSubSubSection(string text) => FormatHeader(text, "###");

    private static string FormatParagraphs(string text) => FormatHeader(text, "");

    private static string FormatPart(string text) => FormatHeader(text, "#");

    private static string FormatChapter(string text) => FormatHeader(text, "*");

    private static string GetParalelChar(string text, string underValue)
        => new string(' ', text.Length).Replace(" ", underValue);

    private static string FormatNote(string text)
        => Env.NL + "```" + Env.NL + text.Trim() + Env.NL + "```";

    private string FormatSeeAlso(string? name, string internalLink)
    {
        var displayName = Compiere.Util.Util.IsEmpty(name) ? internalLink : name;
        return Env.NL + FormatExternalLink(displayName!, internalLink.Trim() + "." + GetExtension());
    }

    private static string FormatComment(string comment)
        => Env.NL + ".. " + System.Text.RegularExpressions.Regex.Replace(comment, "\\n", "\n..") + Env.NL;

    /// <inheritdoc />
    public override AbstractTextConverter NewLine()
    {
        AddText(Env.NL);
        return this;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        log.Fine("toString=" + formattedText);
        return formattedText.ToString();
    }

    /// <inheritdoc />
    public override void Clear()
    {
        formattedText = new StringBuilder();
        previouslevel = -1;
    }

    /// <inheritdoc />
    public override string GetExtension() => "md";

    /// <inheritdoc />
    public override string? GetIndexFileName() => "index.md";

    /// <inheritdoc />
    public override string? GetMainIndexFileName() => "mkdocs.yml";

    /// <inheritdoc />
    public override AbstractTextConverter AddText(string? text, int margin)
    {
        if (Compiere.Util.Util.IsEmpty(text))
        {
            return this;
        }

        // Add margin.
        var leftSpace = margin > 0 ? new string(' ', margin) : "";
        AddText(leftSpace + text);
        return this;
    }

    /// <inheritdoc />
    public override AbstractTextConverter GetMainIndex() => mainIndex ?? (AbstractTextConverter)this;

    private void AddToMainIndex(string? title, string? name, string? folder, int margin)
    {
        if (mainIndex is null)
        {
            mainIndex = new MarkdownConverter();
            mainIndex.AddText("site_name: ERPCyA - Documentation");
            mainIndex.NewLine();
            mainIndex.NewLine();
            mainIndex.AddText("nav:");
            mainIndex.NewLine();
            mainIndex.NewLine();
        }

        var fileName = "";
        if (margin == -1)
        {
            margin = 1;
        }

        if (!Compiere.Util.Util.IsEmpty(folder))
        {
            fileName = folder + Path.DirectorySeparatorChar + name!.Trim() + "." + GetExtension();
        }

        foreach (var value in fileName)
        {
            if (value == Path.DirectorySeparatorChar)
            {
                margin++;
            }
        }

        mainIndex.NewLine();
        mainIndex.AddText(FormatIndex(
            title + ": " + (Compiere.Util.Util.IsEmpty(fileName) ? "" : "'" + fileName + "'"), margin * 4));
    }

    /// <inheritdoc />
    public override AbstractTextConverter AddTranslationText(string? text)
    {
        translatedText.Append(text);
        return this;
    }

    /// <inheritdoc />
    public void AddIndex(string? title, string? name, string? folder, int margin)
    {
        AddToMainIndex(title, name, folder, -1);
        AddText(FormatIndex(FormatExternalLink(title!, name!.Trim() + "." + GetExtension()), margin));
    }

    /// <inheritdoc />
    public void AddGroup(string? title, string? name, int margin)
        => AddToMainIndex(title, null, null, margin);

    /// <inheritdoc />
    public void AddTreeDefinition(int maxdepth, bool isnumbered) => NewLine();
}
