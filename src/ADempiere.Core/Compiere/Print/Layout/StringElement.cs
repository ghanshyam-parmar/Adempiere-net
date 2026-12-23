using System.Text;
using Compiere.Model;
using Compiere.Print;
using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// String form print element.
/// The input can be multiple lines. The first tab is expanded.
/// Port of <c>org.compiere.print.layout.StringElement</c>.
/// </summary>
/// <remarks>
/// AWT / text substitutions (the port has no AWT and no font rasteriser; every layout calculation below is the exact
/// Java calculation, only the metric source differs):
/// <list type="bullet">
/// <item><c>java.awt.Font</c> → <see cref="FontSpec"/>, <c>java.awt.Paint</c>/<c>java.awt.Color</c> →
/// <see cref="Rgb"/>, <c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/> (see those types).</item>
/// <item><c>java.awt.geom.Point2D.Double</c> → <see cref="PointSpec"/>; <c>java.awt.Point</c> drill-down
/// parameters → <see cref="PointSpec"/> (as in <see cref="PrintElement"/>).</item>
/// <item><c>java.text.AttributedString</c>/<c>AttributedCharacterIterator</c>/<c>CharacterIterator</c> → the plain line
/// <c>string</c> (<see cref="m_string_paper"/>/<see cref="m_string_view"/>): the attributed run only carried the font,
/// foreground and link-underline attributes, which this port carries as separate members and applies on the surface at
/// the draw site. <c>iter.getBeginIndex() == iter.getEndIndex()</c> becomes <c>line.Length == 0</c>.</item>
/// <item><c>java.awt.font.FontRenderContext</c>/<c>TextLayout</c>/<c>LineBreakMeasurer</c> → the metric model
/// <see cref="PrintTextMetrics"/> plus the private <see cref="NextLayout(string, ref int, float, FontSpec)"/> /
/// <see cref="NextLayoutTo(string, ref int, int, FontSpec)"/> word-wrap helpers (nested in this class, so no shared AWT
/// type is invented). <c>nextLayout(maxWidth)</c> maps to the next word-wrapped line that fits
/// <c>maxWidth</c>; <c>nextLayout(9999, offsetLimit, false)</c> maps to the run before the tab;
/// <c>nextLayout(9999)</c> maps to the rest of the line. <c>layout.getAdvance()/getAscent()/getDescent()/getLeading()</c>
/// map to the <see cref="TextMetrics"/> members; <c>layout.draw(g2D, x, y)</c> maps to
/// <see cref="PrintSurface.DrawString(string, float, float)"/> with the font/paint set beforehand.</item>
/// <item><c>TextLayout.getJustifiedLayout(maxWidth)</c> has no metric counterpart: the line is rendered un-justified
/// (the call is kept and returns the same measured line). <c>TextLayout.isLeftToRight()</c> is always
/// <see langword="true"/> (the metric model lays out left-to-right text only).</item>
/// <item>Java's <c>StringElement(AttributedString)</c> constructor is omitted: <c>AttributedString</c> is a
/// <c>java.text</c> class of the AWT attribute system and has no port, and the Java tree has no caller of it.</item>
/// <item><c>waitForLoad(LayoutEngine.IMAGE_TRUE/IMAGE_FALSE)</c> is dropped from the constructor:
/// <see cref="LayoutEngine.IMAGE_TRUE"/>/<see cref="LayoutEngine.IMAGE_FALSE"/> are always <see langword="null"/> in
/// this port (no <c>true10.gif</c>/<c>false10.gif</c> resources and no image pipeline), which would make the Java calls
/// log a warning and return <see langword="false"/> for nothing. The checkbox is drawn as a 10x10 box with an
/// <c>X</c> when checked (see <see cref="DrawCheckBox"/>).</item>
/// <item>Java's link presentation is a character attribute (<c>TextAttribute.FOREGROUND</c> = LINK_COLOR plus
/// <c>TextAttribute.UNDERLINE</c>): the metric surface has no character attributes, so the viewer variant differs from the
/// paper variant only in not being the identical array as in Java; the link colour/underline are a documented visual gap
/// (the viewer/text selection itself is preserved).</item>
/// </list>
/// </remarks>
public class StringElement : PrintElement
{
    /// <summary>Constructor for a standard field (created in <c>LayoutEngine</c>).</summary>
    /// <param name="inText">The text.</param>
    /// <param name="font">The font.</param>
    /// <param name="paint">The paint/colour.</param>
    /// <param name="id">Optional id (<see langword="null"/> if a document).</param>
    /// <param name="translateText">Whether to check for optional text translation.</param>
    public StringElement(string inText, FontSpec font, Rgb paint, NamePair? id, bool translateText)
    {
        log.Finest("Text=" + inText + ", ID=" + id + ", Translate=" + translateText);
        m_font = font;
        m_paint = paint;
        if (translateText)
        {
            int count = global::Compiere.Util.Util.GetCount(inText, '@');
            if (count > 0 && count % 2 == 0)
            {
                m_originalString = inText;
                //	Translate it to get rough space (not correct context) = may be too small
                inText = Msg.ParseTranslation(Env.GetCtx(), m_originalString);
            }
        }

        m_ID = id;
        string[] lines = SplitLines(inText);
        m_string_paper = new string?[lines.Length];
        m_string_view = new string?[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            string line = global::Compiere.Util.Util.RemoveCRLF(lines[i]);
            m_string_paper[i] = line;
            if (line.Length == 0)
            {
                continue;
            }

            log.Finest(" - line=" + i + " - " + line);
            if (m_ID is not null && i == 0) //	first line only - create special view line
            {
                m_string_view[i] = line;
            }
            else
            {
                m_string_view[i] = m_string_paper[i];
            }
        }
        //	Load Image - the two Java waitForLoad(IMAGE_TRUE/IMAGE_FALSE) calls are omitted (see the class remarks).
    }

    /// <summary>Constructor for a field with label/label suffix.</summary>
    /// <param name="content">The text or boolean.</param>
    /// <param name="font">The font.</param>
    /// <param name="paint">The paint/colour.</param>
    /// <param name="id">Optional id (<see langword="null"/> if a document).</param>
    /// <param name="label">Optional label.</param>
    /// <param name="labelSuffix">Optional label suffix.</param>
    public StringElement(object? content, FontSpec font, Rgb paint, NamePair? id, string? label, string? labelSuffix)
    {
        log.Finest("Label=" + label + "|" + labelSuffix + ", Content=" + content + ", ID=" + id);
        m_font = font;
        m_paint = paint;
        //	Java also tracked startIndex/endOffset here; they only fed the link attributes, which the metric surface
        //	cannot carry (see the class remarks), so the two locals are dropped.

        var text = new StringBuilder();
        if (label is not null && label.Length > 0)
        {
            text.Append(label).Append(' ');
        }

        if (content is bool checkValue)
        {
            m_check = checkValue;
        }
        else
        {
            // Java StringBuffer.append(Object) appends "null" for a null value.
            text.Append(content?.ToString() ?? "null");
        }

        if (labelSuffix is not null && labelSuffix.Length > 0)
        {
            text.Append(labelSuffix);
        }

        m_ID = id;
        string[] lines = SplitLines(text.ToString());
        m_string_paper = new string?[lines.Length];
        m_string_view = new string?[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            string line = global::Compiere.Util.Util.RemoveCRLF(lines[i]);
            m_string_paper[i] = line;
            if (line.Length == 0)
            {
                continue;
            }

            log.Finest(" - line=" + i + " - " + line);
            if (m_ID is not null && i == 0) //	first line only - create special view line
            {
                m_string_view[i] = line;
            }
            else
            {
                m_string_view[i] = m_string_paper[i];
            }
        }
    }

    /// <summary>Actual elements - viewer (Java <c>m_string_view</c>).</summary>
    private string?[] m_string_paper;

    /// <summary>Actual elements - viewer (Java <c>m_string_view</c>).</summary>
    private string?[] m_string_view;

    /// <summary>To-be-translated string (Java <c>m_originalString</c>).</summary>
    private string? m_originalString;

    /// <summary>Font used (Java <c>m_font</c>).</summary>
    private FontSpec m_font;

    /// <summary>Paint used (Java <c>m_paint</c>).</summary>
    private Rgb m_paint;

    /// <summary>Optional id of the string (Java <c>m_ID</c>).</summary>
    private NamePair? m_ID;

    /// <summary>Optional checkbox (Java <c>m_check</c>).</summary>
    private bool? m_check;

    /// <summary>Gets the optional id.</summary>
    /// <returns>The id, or <see langword="null"/>.</returns>
    public NamePair? GetID()
    {
        return m_ID;
    }

    /// <summary>Gets the original (untranslated) string.</summary>
    /// <returns>The original string, or <see langword="null"/>.</returns>
    public string? GetOriginalString()
    {
        return m_originalString;
    }

    /// <summary>
    /// Translates the context if required.
    /// If the content is translated, the element stays in the bounds of the originally calculated size and aligns the
    /// field.
    /// </summary>
    /// <param name="ctx">The context.</param>
    public override void Translate(IDictionary<string, object?> ctx)
    {
        if (m_originalString is null)
        {
            return;
        }

        string inText = Msg.ParseTranslation(ctx, m_originalString);
        //	log.fine( "StringElement.translate", inText);
        string[] lines = SplitLines(inText);
        m_string_paper = new string?[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            string line = global::Compiere.Util.Util.RemoveCRLF(lines[i]);
            m_string_paper[i] = line;
        }

        m_string_view = m_string_paper;
        //	Java reuses the same attributed instances, i.e. the translated viewer text carries no link attributes.
    }

    /// <summary>
    /// Lays out and calculates the size, setting <see cref="PrintElement.p_width"/> and
    /// <see cref="PrintElement.p_height"/>.
    /// </summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool CalculateSize()
    {
        if (p_sizeCalculated)
        {
            return true;
        }

        //
        p_height = 0f;
        p_width = 0f;

        //	No Limit
        if (p_maxWidth == 0f && p_maxHeight == 0f)
        {
            for (int i = 0; i < m_string_paper.Length; i++)
            {
                string? line = m_string_paper[i];
                if (line is null || line.Length == 0)
                {
                    continue;
                }

                //	Check for Tab (just first)
                int tabPos = -1;
                for (int ci = 0; ci < line.Length && tabPos == -1; ci++)
                {
                    if (line[ci] == '\t')
                    {
                        tabPos = ci;
                    }
                }

                if (tabPos == -1)
                {
                    TextMetrics layout = PrintTextMetrics.Measure(line, m_font);
                    p_height += layout.Ascent + layout.Descent + layout.Leading;
                    if (p_width < layout.Advance)
                    {
                        p_width = layout.Advance;
                    }
                }
                else //	with tab
                {
                    int position = 0;
                    LineLayout layout = NextLayoutTo(line, ref position, tabPos, m_font);
                    p_height += layout.GetAscent() + layout.GetDescent() + layout.GetLeading();
                    float width = GetTabPos(0, layout.GetAdvance());
                    layout = NextLayout(line, ref position, 9999f, m_font);
                    width += layout.GetAdvance();
                    if (p_width < width)
                    {
                        p_width = width;
                    }
                }
            } //	 for all strings

            //	Add CheckBox Size
            if (m_check is not null)
            {
                p_width += LayoutEngine.IMAGE_SIZE.Width;
                if (p_height < LayoutEngine.IMAGE_SIZE.Height)
                {
                    p_height = LayoutEngine.IMAGE_SIZE.Height;
                }
            }
        }
        //	Size Limits
        else
        {
            p_width = p_maxWidth;
            for (int i = 0; i < m_string_paper.Length; i++)
            {
                string? line = m_string_paper[i];
                if (line is null || line.Length == 0)
                {
                    continue;
                }

                int position = 0;
                while (position < line.Length)
                {
                    //	no need to expand tab space for limited space
                    LineLayout layout = NextLayout(line, ref position, p_maxWidth, m_font);
                    float lineHeight = layout.GetAscent() + layout.GetDescent() + layout.GetLeading();
                    if (p_maxHeight == -1f && i == 0) //	one line only
                    {
                        p_maxHeight = lineHeight;
                    }

                    if (p_maxHeight == 0f || (p_height + lineHeight) <= p_maxHeight)
                    {
                        p_height += lineHeight;
                    }
                }
            } //	 for all strings

            //	Add CheckBox Size
            if (m_check is not null)
            {
                //	p_width += LayoutEngine.IMAGE_SIZE.width;
                if (p_height < LayoutEngine.IMAGE_SIZE.Height)
                {
                    p_height = LayoutEngine.IMAGE_SIZE.Height;
                }
            }

            //	System.out.println("  Width=" + p_width + "  Height=" + p_height);
        }

        //	System.out.println("StringElement.calculate size - Width="
        //		+ p_width + "(" + p_maxWidth + ") - Height=" + p_height + "(" + p_maxHeight + ")");

        //	Enlarge Size when aligned and max size is given
        if (p_FieldAlignmentType is not null)
        {
            if (p_height < p_maxHeight)
            {
                p_height = p_maxHeight;
            }

            if (p_width < p_maxWidth)
            {
                p_width = p_maxWidth;
            }
        }

        return true;
    }

    /// <summary>Gets the drill-down value.</summary>
    /// <param name="relativePoint">The relative point.</param>
    /// <param name="pageNo">The page number (ignored).</param>
    /// <returns>The query when found, otherwise <see langword="null"/>.</returns>
    public override MQuery? GetDrillDown(PointSpec relativePoint, int pageNo)
    {
        if (m_ID is not null && GetBounds().Contains(relativePoint))
        {
            log.Fine(ToString()!);
            string? columnName = MQuery.GetZoomColumnName(m_ID.Name);
            string? tableName = MQuery.GetZoomTableName(columnName);
            object? code = m_ID.GetID();
            if (m_ID is KeyNamePair keyNamePair)
            {
                code = keyNamePair.Key;
            }

            //
            var query = new MQuery(tableName);
            query.AddRestriction(columnName!, MQuery.EQUAL, code);
            return query;
        }

        return null;
    }

    /// <summary>Gets the drill-across value.</summary>
    /// <param name="relativePoint">The relative point.</param>
    /// <param name="pageNo">The page number (ignored).</param>
    /// <returns><see langword="null"/> - not implemented.</returns>
    public override MQuery? GetDrillAcross(PointSpec relativePoint, int pageNo)
    {
        //	log.fine( "StringElement.getDrillAcross");
        //	if (getBounds().contains(relativePoint));
        return null;
    }

    /// <summary>
    /// Paints/prints the element and calculates the actual size.
    /// The text is printed in the topmost left position - i.e. the leading is below the line.
    /// </summary>
    /// <param name="surface">The device surface (Java <c>Graphics2D</c>).</param>
    /// <param name="pageNo">The page number for multi-page support (<c>0</c> = header/footer) - ignored.</param>
    /// <param name="pageStart">The top-left location of the page.</param>
    /// <param name="ctx">The print context.</param>
    /// <param name="isView">Whether this is the online view (ids are links).</param>
    public override void Paint(PrintSurface surface, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView)
    {
        //	log.finest( "StringElement.paint", "<" + m_originalString + "> " + p_pageLocation.x + "/" + p_pageLocation.y
        //		+ ", Clip=" + g2D.getClip()
        //		+ ", Translate=" + g2D.getTransform().getTranslateX() + "/" + g2D.getTransform().getTranslateY()
        //		+ ", Scale=" + g2D.getTransform().getScaleX() + "/" + g2D.getTransform().getScaleY()
        //		+ ", Shear=" + g2D.getTransform().getShearX() + "/" + g2D.getTransform().getShearY());
        PointSpec location = GetAbsoluteLocation(pageStart);
        //
        if (m_originalString is not null)
        {
            Translate(ctx);
        }

        float xPos = (float)location.X;
        float yPos = (float)location.Y;
        float yPen = 0f;
        float height = 0f;
        float width = 0f;
        //	for all lines
        for (int i = 0; i < m_string_paper.Length; i++)
        {
            //	Get Text
            string line;
            if (isView)
            {
                if (m_string_view[i] is null)
                {
                    continue;
                }

                line = m_string_view[i]!;
            }
            else
            {
                if (m_string_paper[i] is null)
                {
                    continue;
                }

                line = m_string_paper[i]!;
            }

            //	Zero Length
            if (line.Length == 0)
            {
                continue;
            }

            //	Check for Tab (just first) and 16 bit characters
            int tabPos = -1;
            bool is8Bit = true;
            for (int ci = 0; ci < line.Length; ci++)
            {
                char c = line[ci];
                if (c == '\t' && tabPos == -1)
                {
                    tabPos = ci;
                }

                if (c > 255)
                {
                    is8Bit = false;
                }
            }

            LineLayout layout;
            float xPen = xPos;

            //	No Limit
            if (p_maxWidth == 0f)
            {
                if (tabPos == -1)
                {
                    layout = new LineLayout(line, m_font);
                    yPen = yPos + layout.GetAscent();
                    //	layout.draw(g2D, xPen, yPen);
                    surface.SetFont(m_font);
                    surface.SetPaint(m_paint);
                    surface.DrawString(line, xPen, yPen);
                    //
                    yPos += layout.GetAscent() + layout.GetDescent() + layout.GetLeading();
                    if (width < layout.GetAdvance())
                    {
                        width = layout.GetAdvance();
                    }
                }
                else //	we have a tab
                {
                    int position = 0;
                    layout = NextLayoutTo(line, ref position, tabPos, m_font);
                    float lineHeight_1 = layout.GetAscent() + layout.GetDescent() + layout.GetLeading();
                    yPen = yPos + layout.GetAscent();
                    surface.SetFont(m_font);
                    surface.SetPaint(m_paint);
                    layout.Draw(surface, xPen, yPen); //	first part before tab
                    xPen = GetTabPos(xPos, layout.GetAdvance());
                    float lineWidth = xPen - xPos;
                    layout = NextLayout(line, ref position, 9999f, m_font); //	, iter.getEndIndex(), true);
                    float lineHeight_2 = layout.GetAscent() + layout.GetDescent() + layout.GetLeading();
                    layout.Draw(surface, xPen, yPen); //	second part after tab
                    //
                    yPos += Math.Max(lineHeight_1, lineHeight_2);
                    lineWidth += layout.GetAdvance();
                    if (width < lineWidth)
                    {
                        width = lineWidth;
                    }
                }

                //	log.finest( "StringElement.paint - No Limit - " + location.x + "/" + yPos
                //		+ " w=" + layout.getAdvance() + ",h=" + lineHeight + ", Bounds=" + layout.getBounds());
            }
            //	Size Limits
            else
            {
                bool fastDraw = LayoutEngine.s_FASTDRAW;
                if (fastDraw && !isView && !is8Bit)
                {
                    fastDraw = false;
                }

                int position = 0;
                while (position < line.Length)
                {
                    if (tabPos == -1)
                    {
                        layout = NextLayout(line, ref position, p_maxWidth, m_font);
                        if (position < line.Length)
                        {
                            fastDraw = false;
                        }
                    }
                    else //	tab
                    {
                        fastDraw = false;
                        layout = NextLayoutTo(line, ref position, tabPos, m_font);
                    }

                    //	Line Height
                    float lineHeight = layout.GetAscent() + layout.GetDescent() + layout.GetLeading();
                    if (p_maxHeight == -1f && i == 0) //	one line only
                    {
                        p_maxHeight = lineHeight;
                    }

                    //	If we have hight left over
                    if (p_maxHeight == 0f || (height + lineHeight) <= p_maxHeight)
                    {
                        yPen = (float)location.Y + height + layout.GetAscent();
                        //	Tab in Text
                        if (tabPos != -1)
                        {
                            surface.SetFont(m_font);
                            surface.SetPaint(m_paint);
                            layout.Draw(surface, xPen, yPen); //	first part before tab
                            xPen = GetTabPos(xPos, layout.GetAdvance());
                            layout = NextLayout(line, ref position, p_width, m_font);
                            tabPos = -1; //	reset (just one tab)
                        }
                        else if ((MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight.Equals(p_FieldAlignmentType)
                                  && layout.IsLeftToRight())
                                 || (MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft.Equals(p_FieldAlignmentType)
                                     && !layout.IsLeftToRight()))
                        {
                            xPen += p_maxWidth - layout.GetAdvance();
                        }
                        else if (MPrintFormatItem.FIELDALIGNMENTTYPE_Center.Equals(p_FieldAlignmentType))
                        {
                            xPen += (p_maxWidth - layout.GetAdvance()) / 2;
                        }
                        else if (MPrintFormatItem.FIELDALIGNMENTTYPE_Block.Equals(p_FieldAlignmentType)
                                 && position < line.Length)
                        {
                            layout = layout.GetJustifiedLayout(p_maxWidth);
                            fastDraw = false;
                        }

                        if (fastDraw)
                        {
                            surface.SetFont(m_font);
                            surface.SetPaint(m_paint);
                            surface.DrawString(line, xPen, yPen);
                            height += lineHeight;
                            break;
                        }
                        else
                        {
                            surface.SetFont(m_font);
                            surface.SetPaint(m_paint);
                            layout.Draw(surface, xPen, yPen);
                        }

                        height += lineHeight;
                        //	log.finest( "StringElement.paint - Limit - " + xPen + "/" + yPen
                        //		+ " w=" + layout.getAdvance() + ",h=" + lineHeight + ", Align=" + p_FieldAlignmentType + ", Max w=" + p_maxWidth + ",h=" + p_maxHeight + ", Bounds=" + layout.getBounds());
                    }
                }

                width = p_maxWidth;
            } //	size limits
        } //	for all strings

        if (m_check is bool checkValue)
        {
            int x = (int)(location.X + width + 1);
            int y = (int)location.Y;
            DrawCheckBox(surface, x, y, checkValue);
        }
    }

    /// <summary>
    /// Gets the tab position.
    /// The tab position is relative to the string itself, not the absolute position; i.e. to have the same tab position
    /// on a page, strings need to start at the same position.
    /// The tab is rounded up to the next 30-dividable position.
    /// </summary>
    /// <param name="xPos">The starting x position.</param>
    /// <param name="length">The length of the segment.</param>
    /// <returns>The new x position (<c>xPos + length + tabSpace</c>).</returns>
    private static float GetTabPos(float xPos, float length)
    {
        float retValue = xPos + length;
        int iLength = (int)Math.Ceiling(length);
        int tabSpace = iLength % 30;
        retValue += 30 - tabSpace;
        return retValue;
    }

    /// <summary>String representation.</summary>
    /// <returns>The info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("StringElement[");
        sb.Append("Bounds=").Append(GetBounds())
            .Append(",Height=").Append(p_height).Append('(').Append(p_maxHeight)
            .Append("),Width=").Append(p_width).Append('(').Append(p_maxHeight)
            .Append("),PageLocation=").Append(p_pageLocation).Append(" - ");
        for (int i = 0; i < m_string_paper.Length; i++)
        {
            if (m_string_paper.Length > 1)
            {
                sb.Append(Env.NL).Append(i).Append(':');
            }

            sb.Append(m_string_paper[i]);
        }

        if (m_ID is not null)
        {
            sb.Append(",ID=(").Append(m_ID.ToStringX()).Append(')');
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Splits text at every end-of-line, exactly as <c>Pattern.compile("$", Pattern.MULTILINE).split(text)</c> does:
    /// the line terminator stays at the start of the following element, a leading zero-width match at index 0 is
    /// skipped, and trailing empty strings are removed.
    /// </summary>
    /// <param name="text">The text to split.</param>
    /// <returns>The split elements.</returns>
    private static string[] SplitLines(string text)
    {
        var parts = new List<string>();
        int index = 0;
        for (int match = 0; match <= text.Length; match++)
        {
            if (match != text.Length && text[match] != '\n')
            {
                continue;
            }

            if (index == 0 && match == 0)
            {
                //	Java does not include an empty leading substring for a zero-width match at the beginning.
                continue;
            }

            parts.Add(text[index..match]);
            index = match;
        }

        if (index == 0)
        {
            return [text];
        }

        parts.Add(text[index..]);
        int length = parts.Count;
        while (length > 0 && parts[length - 1].Length == 0)
        {
            length--;
        }

        return parts.GetRange(0, length).ToArray();
    }

    /// <summary>
    /// The next word-wrapped line. Metric substitute for <c>LineBreakMeasurer.nextLayout(maxWidth)</c>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The current position; advanced past the returned line.</param>
    /// <param name="maxWidth">The maximum advance width of the line.</param>
    /// <param name="font">The font.</param>
    /// <returns>The measured line.</returns>
    private static LineLayout NextLayout(string text, ref int position, float maxWidth, FontSpec font)
    {
        int start = position;
        int breakAt = -1;
        int i = start;
        while (i < text.Length)
        {
            char c = text[i];
            if (c == '\n')
            {
                i++;
                break;
            }

            if (char.IsWhiteSpace(c))
            {
                breakAt = i + 1;
            }

            i++;
            if (i - start > 1 && PrintTextMetrics.Measure(text[start..i], font).Advance > maxWidth)
            {
                if (breakAt > start)
                {
                    i = breakAt;
                }

                break;
            }
        }

        if (i <= start)
        {
            i = Math.Min(start + 1, text.Length);
        }

        position = i;
        return new LineLayout(text[start..i], font);
    }

    /// <summary>
    /// The run from the current position up to <paramref name="offsetLimit"/>. Metric substitute for
    /// <c>LineBreakMeasurer.nextLayout(maxWidth, offsetLimit, requireNextWord)</c>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The current position; advanced to <paramref name="offsetLimit"/>.</param>
    /// <param name="offsetLimit">The offset limit (exclusive).</param>
    /// <param name="font">The font.</param>
    /// <returns>The measured run.</returns>
    private static LineLayout NextLayoutTo(string text, ref int position, int offsetLimit, FontSpec font)
    {
        int start = position;
        int end = Math.Min(Math.Max(offsetLimit, start), text.Length);
        position = end;
        return new LineLayout(text[start..end], font);
    }

    /// <summary>
    /// Draws the checkbox. Substitute for the Java <c>g2D.drawImage(IMAGE_TRUE/IMAGE_FALSE, x, y, this)</c> call:
    /// the port has no true/false raster glyphs, so a 10x10 box is outlined and an <c>X</c> is drawn when checked.
    /// </summary>
    /// <param name="surface">The device surface.</param>
    /// <param name="x">The x position.</param>
    /// <param name="y">The y position.</param>
    /// <param name="check">The checkbox value.</param>
    private static void DrawCheckBox(PrintSurface surface, int x, int y, bool check)
    {
        surface.DrawRect(x, y, LayoutEngine.IMAGE_SIZE.Width, LayoutEngine.IMAGE_SIZE.Height);
        if (check)
        {
            surface.DrawString("X", x + 1, y + LayoutEngine.IMAGE_SIZE.Height - 2);
        }
    }

    /// <summary>
    /// The measured text run that stands in for <c>java.awt.font.TextLayout</c>: the line text plus its
    /// <see cref="TextMetrics"/>. Nested here so that no shared AWT type is invented.
    /// </summary>
    private sealed class LineLayout
    {
        private readonly string text;
        private readonly TextMetrics metrics;

        /// <summary>Measures a line.</summary>
        /// <param name="text">The line text.</param>
        /// <param name="font">The font.</param>
        public LineLayout(string text, FontSpec font)
        {
            this.text = text;
            metrics = PrintTextMetrics.Measure(text, font);
        }

        /// <summary>The advance width (Java <c>TextLayout.getAdvance()</c>).</summary>
        /// <returns>The advance width.</returns>
        public float GetAdvance() => metrics.Advance;

        /// <summary>The ascent (Java <c>TextLayout.getAscent()</c>).</summary>
        /// <returns>The ascent.</returns>
        public float GetAscent() => metrics.Ascent;

        /// <summary>The descent (Java <c>TextLayout.getDescent()</c>).</summary>
        /// <returns>The descent.</returns>
        public float GetDescent() => metrics.Descent;

        /// <summary>The leading (Java <c>TextLayout.getLeading()</c>).</summary>
        /// <returns>The leading.</returns>
        public float GetLeading() => metrics.Leading;

        /// <summary>Draws the line (Java <c>TextLayout.draw(g2D, x, y)</c>).</summary>
        /// <param name="surface">The device surface.</param>
        /// <param name="x">The x position.</param>
        /// <param name="y">The baseline y.</param>
        public void Draw(PrintSurface surface, float x, float y) => surface.DrawString(text, x, y);

        /// <summary>
        /// The justified layout. The metric substitute cannot justify: the same measured line is returned and the
        /// caller disables fast drawing.
        /// </summary>
        /// <param name="justificationWidth">The justification width (unused).</param>
        /// <returns>This layout.</returns>
        public LineLayout GetJustifiedLayout(float justificationWidth) => this;

        /// <summary>Whether the layout is left-to-right (always <see langword="true"/> in the metric model).</summary>
        /// <returns><see langword="true"/>.</returns>
        public bool IsLeftToRight() => true;
    }
}
