namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Russian). Port of <c>org.compiere.plaf.PlafRes_ru</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_ru
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Тип фонового цвета"],
        ["BackColType_Flat", "Заливка"],
        ["BackColType_Gradient", "Градиент"],
        ["BackColType_Lines", "Линии"],
        ["BackColType_Texture", "Текстура"],
        //
        ["LookAndFeelEditor", "Редактор внешнего вида"],
        ["LookAndFeel", "Внешний вид"],
        ["Theme", "Тема"],
        ["EditAdempiereTheme", "Редактирование темы Adempiere"],
        ["SetDefault", "Фон по умолчанию"],
        ["SetDefaultColor", "Цвет фона"],
        ["ColorBlind", "Размытость цвета"],
        ["Example", "Пример"],
        ["Reset", "Сброс"],
        ["OK", "Да"],
        ["Cancel", "Отмена"],
        //
        ["AdempiereThemeEditor", "Редактор тем Adempiere"],
        ["MetalColors", "Металлические цвета"],
        ["AdempiereColors", "Цвета Adempiere"],
        ["AdempiereFonts", "Шрифты Adempiere"],
        ["Primary1Info", "Тень, Разделитель"],
        ["Primary1", "Первоначальный 1"],
        ["Primary2Info", "Фокусировка, Выбранное меню"],
        ["Primary2", "Первоначальный 2"],
        ["Primary3Info", "Выбранная строка в талице, Выбранный цвет, Фон ToolTip"],
        ["Primary3", "Первоначальный 3"],
        ["Secondary1Info", "Линии границы"],
        ["Secondary1", "Вторичный 1"],
        ["Secondary2Info", "Неактивные закладки, Нажатые поля, Неактивные границы + текст"],
        ["Secondary2", "Вторичный 2"],
        ["Secondary3Info", "Фон"],
        ["Secondary3", "Вторичный 3"],
        //
        ["ControlFontInfo", "Шрифт для элементов управления"],
        ["ControlFont", "Шрифт для меток"],
        ["SystemFontInfo", "Tool Tip, Элементы дерева"],
        ["SystemFont", "Системный шрифт"],
        ["UserFontInfo", "Введенные пользователем данные"],
        ["UserFont", "Шрифт для полей ввода"],
        ["SmallFont", "Маленький шрифт"],
        ["WindowTitleFont", "Шрифт для заголовком"],
        ["MenuFont", "Шрифт для меню"],
        //
        ["MandatoryInfo", "Фон обязательных полей ввода"],
        ["Mandatory", "Обязательный"],
        ["ErrorInfo", "Фон ошибочных полей"],
        ["Error", "Ошибка"],
        ["InfoInfo", "Фон информационных полей"],
        ["Info", "Информация"],
        ["WhiteInfo", "Линии"],
        ["White", "Белый"],
        ["BlackInfo", "Линии, Текст"],
        ["Black", "Черный"],
        ["InactiveInfo", "Фон неактивных полей"],
        ["Inactive", "Неактивный"],
        ["TextOKInfo", "Цвет текста 'Да'"],
        ["TextOK", "Текст - 'Да'"],
        ["TextIssueInfo", "Цвет текста 'Ошибка'"],
        ["TextIssue", "Текст - 'Ошибка'"],
        //
        ["FontChooser", "Выбор шрифтов"],
        ["Fonts", "Шрифты"],
        ["Plain", "Обычный"],
        ["Italic", "Наклонный"],
        ["Bold", "Жирный"],
        ["BoldItalic", "Жирный и Наклонный"],
        ["Name", "Имя"],
        ["Size", "Размер"],
        ["Style", "Стить"],
        ["TestString", "Это вего лишь тест! Так будет выглядеть надпись. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Шрифт"],
        //
        ["AdempiereColorEditor", "Редактор цветов Adempiere"],
        ["AdempiereType", "Тип цвета"],
        ["GradientUpperColor", "Верхний градиент"],
        ["GradientLowerColor", "Нижний градиент"],
        ["GradientStart", "Начало градиента"],
        ["GradientDistance", "Промежуток градиента"],
        ["TextureURL", "URL текстуры"],
        ["TextureAlpha", "Alpha текстуры"],
        ["TextureTaintColor", "Цвет текстуры"],
        ["LineColor", "Цвет линии"],
        ["LineBackColor", "Цвет фона"],
        ["LineWidth", "Ширина линий"],
        ["LineDistance", "Промеждуток между линиями"],
        ["FlatColor", "Цвет заливки"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
