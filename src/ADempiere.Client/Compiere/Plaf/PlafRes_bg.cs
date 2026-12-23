namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Bulgarian). Port of <c>org.compiere.plaf.PlafRes_bg</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_bg
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Тип на цвета на фона"],
        ["BackColType_Flat", "Равен(Плътен)"],
        ["BackColType_Gradient", "Преливащ"],
        ["BackColType_Lines", "Линии"],
        ["BackColType_Texture", "Консистенция"],
        //
        ["LookAndFeelEditor", "Редактор на вид потреб.интерфейс"],
        ["LookAndFeel", "Вид на потреб.интерфейс"],
        ["Theme", "Тема"],
        ["EditAdempiereTheme", "Редакция на тема"],
        ["SetDefault", "Подразб"],
        ["SetDefaultColor", "Цвят на фона"],
        ["ColorBlind", "Допълващ цвят"],
        ["Example", "Пример"],
        ["Reset", "Начално състояние"],
        ["OK", "Да"],
        ["Cancel", "Отказ"],
        //
        ["AdempiereThemeEditor", "Редактор на теми"],
        ["MetalColors", "Метални цветове"],
        ["AdempiereColors", "Цветове"],
        ["AdempiereFonts", "Шрифтове"],
        ["Primary1Info", "Сянка, разделител"],
        ["Primary1", "Основен 1"],
        ["Primary2Info", "Фокус линия, Селектирано меню"],
        ["Primary2", "Основен 2"],
        ["Primary3Info", "Селектиран ред в таблица, Селектиран текст,Фон на контекстна помощ"],
        ["Primary3", "Основен 3"],
        ["Secondary1Info", "Линия на рамката"],
        ["Secondary1", "Спомагателен 1"],
        ["Secondary2Info", "Неактивни панели, Натиснати полета, Неактивни рамки и текстове"],
        ["Secondary2", "Спомагателен 2"],
        ["Secondary3Info", "Фон"],
        ["Secondary3", "Спомагателен 3"],
        //
        ["ControlFontInfo", "Контрол на шрифтовете"],
        ["ControlFont", "Шрифт на етикетите"],
        ["SystemFontInfo", "Контекстна помощ, дървовидна структура"],
        ["SystemFont", "Системен шрифт"],
        ["UserFontInfo", "Данни въведени от потребителя"],
        ["UserFont", "Шрифт на поле"],
        ["SmallFont", "Малък шрифт"],
        ["WindowTitleFont", "Шрифт на заглавието"],
        ["MenuFont", "Шрифт на менюто"],
        //
        ["MandatoryInfo", "Фон на задължителното поле"],
        ["Mandatory", "Задължителен"],
        ["ErrorInfo", "Фон на поле за грешка"],
        ["Error", "Грешка"],
        ["InfoInfo", "Фон на полето с информация"],
        ["Info", "Информация"],
        ["WhiteInfo", "Линии"],
        ["White", "Бял"],
        ["BlackInfo", "Линии, текст"],
        ["Black", "Черен"],
        ["InactiveInfo", "Фон на неактивно поле"],
        ["Inactive", "Неактивен"],
        ["TextOKInfo", "Цвят на шрифта при ОК"],
        ["TextOK", "Валиден текст"],
        ["TextIssueInfo", "Цвят н ашрифта при грешка"],
        ["TextIssue", "Грешен текст"],
        //
        ["FontChooser", "Избор на шрифт"],
        ["Fonts", "Шрифтове"],
        ["Plain", "Обикновен"],
        ["Italic", "Наклонен"],
        ["Bold", "Удебелен"],
        ["BoldItalic", "Удебелен и наклонен"],
        ["Name", "Име"],
        ["Size", "Размер"],
        ["Style", "Стил"],
        ["TestString", "Това е само тест! Бързата кафява лисица прави нещо. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Шрифт"],
        //
        ["AdempiereColorEditor", "Редактор на цветове"],
        ["AdempiereType", "Тип на цветовете"],
        ["GradientUpperColor", "Преливане горен цвят"],
        ["GradientLowerColor", "Преливане долен цвят"],
        ["GradientStart", "Начало на преливка"],
        ["GradientDistance", "Дължина на преливка"],
        ["TextureURL", "Местонахождение на коснсистенцията"],
        ["TextureAlpha", "Текстура Алфа"],
        ["TextureTaintColor", "Текстура цвят - петно, следа"],
        ["LineColor", "Цвят на линия"],
        ["LineBackColor", "Цвят на фона"],
        ["LineWidth", "Дебелина на линия"],
        ["LineDistance", "Дължина на линия"],
        ["FlatColor", "Равен(Плътен) цвят"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
