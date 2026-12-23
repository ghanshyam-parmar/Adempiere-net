using System.Globalization;
using System.Text.RegularExpressions;
using Adempiere.Exceptions;
using Adempiere.Pipo.Exceptions;
using Adempiere.Util;
using Adempiere.Util.Api;
using Adempiere.Util.Api.Impl;
using Adempiere.Util.Exceptions;
using Compiere.Model;
using Compiere.Util;
using Microsoft.Data.Sqlite;

var passed = 0;
var failed = 0;
SqliteConnection? sqliteAnchor = null;
const string DefaultDisplaySequenceForTest = "@C@, @P@";

void Run(string name, Action test)
{
    try
    {
        test();
        passed++;
        Console.WriteLine($"PASS  {name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"FAIL  {name}");
        Console.WriteLine($"      {ex.GetType().Name}: {ex.Message}");
        Console.WriteLine(ex.StackTrace);
    }
}

static void True(bool condition, string? message = null)
{
    if (!condition)
    {
        throw new InvalidOperationException(message ?? "Expected true but got false.");
    }
}

static void Equal<T>(T expected, T actual, string? message = null)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException(
            $"{message ?? "Values differ"}: expected '{expected}', actual '{actual}'.");
    }
}

static TException Throws<TException>(Action action)
    where TException : Exception
{
    try
    {
        action();
    }
    catch (TException ex)
    {
        return ex;
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException(
            $"Expected {typeof(TException).Name} but got {ex.GetType().Name}.", ex);
    }

    throw new InvalidOperationException($"Expected {typeof(TException).Name} but no exception was thrown.");
}

Console.WriteLine("Adempiere.Core port checks");
Console.WriteLine(new string('-', 60));

Services.Clear();
Services.SetAutodetectServices(true);

// ---------------------------------------------------------------- StringUtils
Run("StringUtils.Trunc keeps short strings", () => Equal("ADempiere", StringUtils.Trunc("ADempiere", 20)));
Run("StringUtils.Trunc cuts to the requested length", () => Equal("ADem", StringUtils.Trunc("ADempiere", 4)));
Run("StringUtils.Trunc(null) returns null", () => Equal(null, StringUtils.Trunc(null, 4)));
Run("StringUtils.Repeat repeats a multi-char string", () => Equal("ababab", StringUtils.Repeat("ab", 3)));
Run("StringUtils.Repeat uses the padding shortcut", () => Equal("xxxx", StringUtils.Repeat("x", 4)));
Run("StringUtils.Repeat with count 0 is empty", () => Equal(string.Empty, StringUtils.Repeat("ab", 0)));
Run("StringUtils.Repeat(null) returns null", () => Equal(null, StringUtils.Repeat(null, 2)));
Run("StringUtils.MakePrefix replaces non-alphanumerics",
    () => Equal("C_Order_Line", StringUtils.MakePrefix("C_Order Line")));

// ---------------------------------------------------------------- DateUtil
Run("DateUtil.GetDateString is yyMMdd",
    () =>
    {
        var value = DateUtil.GetDateString();
        True(Regex.IsMatch(value, @"^\d{6}$"), $"Unexpected date string '{value}'.");
        Equal(DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture), value);
    });

// ---------------------------------------------------------------- EmptyIterator
Run("EmptyIterator has no elements",
    () =>
    {
        var iterator = EmptyIterator.GetInstance<string>();
        True(!iterator.MoveNext());

        var items = new List<string>();
        while (iterator.MoveNext())
        {
            items.Add(iterator.Current);
        }

        Equal(0, items.Count);
        Throws<InvalidOperationException>(() => _ = iterator.Current);
    });

// ---------------------------------------------------------------- Services
Run("Services auto-detects PlainMsgBL for IMsgBL",
    () =>
    {
        var msgBL = Services.Get<IMsgBL>();
        True(msgBL is PlainMsgBL, $"Expected PlainMsgBL, got {msgBL?.GetType().Name ?? "null"}.");
        True(Services.IsRegistered<IMsgBL>());
    });

Run("Services.Get returns the same singleton instance",
    () => True(ReferenceEquals(Services.Get<IMsgBL>(), Services.Get<IMsgBL>())));

Run("DefaultServiceNamePolicy maps IMsgBL to Impl.MsgBL",
    () => Equal("Adempiere.Util.Api.Impl.MsgBL",
        new DefaultServiceNamePolicy().GetServiceImplementationClassName(typeof(IMsgBL))));

Run("UnitTestServiceNamePolicy prefers PlainMsgBL",
    () => Equal("Adempiere.Util.Api.Impl.PlainMsgBL",
        new UnitTestServiceNamePolicy().GetServiceImplementationClassName(typeof(IMsgBL))));

Run("Services stops auto-detecting when disabled",
    () =>
    {
        Services.Clear();
        Services.SetAutodetectServices(false);
        try
        {
            Equal(null, Services.Get<IMsgBL>());
            True(!Services.IsRegistered<IMsgBL>());
        }
        finally
        {
            Services.SetAutodetectServices(true);
        }
    });

Run("Services registers an explicit singleton",
    () =>
    {
        Services.Clear();
        var implementation = new MessageService();
        Services.RegisterService<IMessageService>(implementation);
        True(ReferenceEquals(implementation, Services.Get<IMessageService>()));
        Equal("Hello, ADempiere", Services.Get<IMessageService>()!.Greet("ADempiere"));
    });

Run("Services creates a fresh instance for IMultitonService",
    () =>
    {
        Services.Clear();
        Services.RegisterService<ICounter>(new Counter());
        var first = Services.Get<ICounter>();
        var second = Services.Get<ICounter>();
        True(first is not null && second is not null);
        True(first!.Id != second!.Id, "Multiton lookups must not share an instance.");
    });

Run("Services rejects a non-interface API type",
    () => Throws<ArgumentException>(() => Services.RegisterService(typeof(string), new MessageService())));

Run("Services rejects an implementation that does not implement the API",
    () => Throws<ArgumentException>(() => Services.RegisterService(typeof(IUnrelated), new MessageService())));

Run("Services.Clear empties the registry",
    () =>
    {
        Services.Clear();
        True(!Services.IsRegistered<IMessageService>());
    });

// ---------------------------------------------------------------- IMsgBL / MessageFormatCompat
Run("PlainMsgBL.FormatMessage substitutes {0}",
    () => Equal("Unknown x", new PlainMsgBL().FormatMessage("Unknown {0}", "x")));

Run("PlainMsgBL.FormatMessage accepts a MessageFormat type spec",
    () => Equal("12", new PlainMsgBL().FormatMessage("{0,number}", 12)));

Run("PlainMsgBL.FormatMessage leaves text without params untouched",
    () => Equal("no params here", new PlainMsgBL().FormatMessage("no params here")));

Run("PlainMsgBL.ParseTranslation returns the message",
    () => Equal("abc", new PlainMsgBL().ParseTranslation(new Dictionary<string, object?>(), "abc")));

// ---------------------------------------------------------------- Check
Run("Check.Assume passes a true condition", () => Check.Assume(true, "must not throw"));

Run("Check.Assume formats the assumption message",
    () =>
    {
        var ex = Throws<SystemException>(() => Check.Assume(false, "Param ''{0}'' not null", "clazz"));
        Equal("Assumption failure: Param 'clazz' not null", ex.Message);
    });

Run("Check.AssumeNotNull rejects null",
    () => Throws<SystemException>(() => Check.AssumeNotNull(null, "Param ''{0}'' not null", "value")));

Run("Check.AssumeNotNull accepts a value", () => Check.AssumeNotNull(new object(), "not null"));

Run("Check.AssumeNull rejects a value",
    () => Throws<SystemException>(() => Check.AssumeNull("x", "must be null")));

Run("Check.ErrorUnless reports an error",
    () =>
    {
        var ex = Throws<SystemException>(() => Check.ErrorUnless(false, "boom"));
        Equal("Error: boom", ex.Message);
    });

Run("Check.ErrorIf reports an error",
    () => Throws<SystemException>(() => Check.ErrorIf(true, "boom")));

Run("Check.IsEmpty handles strings",
    () =>
    {
        True(Check.IsEmpty((string?)null));
        True(Check.IsEmpty(string.Empty));
        True(Check.IsEmpty("  ", trimWhitespaces: true));
        True(!Check.IsEmpty(" x ", trimWhitespaces: true));
        True(!Check.IsEmpty("x"));
    });

Run("Check.IsEmpty handles decimals",
    () =>
    {
        True(Check.IsEmpty((decimal?)null));
        True(Check.IsEmpty(0m));
        True(!Check.IsEmpty(0.01m));
    });

Run("Check.IsEmpty handles arrays",
    () =>
    {
        True(Check.IsEmpty(Array.Empty<int>()));
        True(Check.IsEmpty<int>(null));
        True(!Check.IsEmpty(new[] { 1 }));
    });

Run("Check.SetDefaultExClass switches the thrown type",
    () =>
    {
        Check.SetDefaultExClass<ServicesException>();
        try
        {
            Throws<ServicesException>(() => Check.Assume(false, "custom"));
        }
        finally
        {
            Check.SetDefaultExClass(typeof(SystemException));
        }
    });

// ---------------------------------------------------------------- Exceptions / events
Run("ValueChangeEvent exposes the change",
    () =>
    {
        var source = new object();
        var evt = new ValueChangeEvent(source, "Name", "old", "new");
        True(ReferenceEquals(source, evt.Source));
        Equal("Name", evt.PropertyName);
        Equal("old", evt.OldValue);
        Equal("new", evt.NewValue);
    });

Run("ValueChangeListener receives the event",
    () =>
    {
        var listener = new RecordingListener();
        var evt = new ValueChangeEvent(null, "Total", 1m, 2m);
        listener.ValueChange(evt);
        True(ReferenceEquals(evt, listener.Last));
    });

Run("ServicesException keeps its cause",
    () =>
    {
        var cause = new InvalidOperationException("inner");
        var ex = new ServicesException("outer", cause);
        Equal("outer", ex.Message);
        True(ReferenceEquals(cause, ex.InnerException));
        Equal("inner", new ServicesException(cause).Message);
    });

Run("Pipo exceptions expose message and cause",
    () =>
    {
        var cause = new InvalidOperationException("inner");
        Equal("db", new DatabaseAccessException("db").Message);
        True(ReferenceEquals(cause, new DatabaseAccessException("db", cause).InnerException));
        Equal("po", new POSaveFailedException("po").Message);
        True(new POSaveFailedException() is not null);
        True(new DatabaseAccessException() is not null);
    });

// ---------------------------------------------------------------- WeakList
Run("WeakList stores strong and weak elements",
    () =>
    {
        var list = new WeakList<object>();
        var strong = new object();
        var weak = new object();
        list.Add(strong, weak: false);
        list.Add(weak, weak: true);

        Equal(2, list.Count);
        Equal(2, list.HardList().Count);
        True(list.Contains(strong));
        Equal(0, list.IndexOf(strong));
        Equal(1, list.IndexOf(weak));

        list.RemoveAt(0);
        Equal(1, list.Count);
        True(!list.Contains(strong));
    });

Run("WeakList enumerates a snapshot",
    () =>
    {
        var list = new WeakList<object>();
        var strong = new object();
        list.Add(strong, weak: false);
        Equal(1, list.Count());
        list.Clear();
        Equal(0, list.Count);
    });

Run("WeakList rejects unsupported structural changes",
    () =>
    {
        var list = new WeakList<object>();
        list.Add(new object(), weak: false);
        Throws<NotSupportedException>(() => list.Insert(0, new object()));
        Throws<NotSupportedException>(() => list[0] = new object());
    });

// ---------------------------------------------------------------- Language / Env
Run("Language has the Java language table", () =>
{
    Equal(42, Language.GetLanguageCount());
    Equal("en_US", Language.GetBaseAD_Language());
    Equal("English", Language.GetBaseLanguage().GetName());
});

Run("Language looks up by name, code and AD_Language", () =>
{
    Equal("de_DE", Language.GetLanguage("Deutsch").GetAD_Language());
    Equal("de_DE", Language.GetLanguage("de").GetAD_Language());
    Equal("de_DE", Language.GetLanguage("de_DE").GetAD_Language());
    Equal("en_US", Language.GetAD_Language("English"));
});

Run("Language reports base language correctly", () =>
{
    True(Language.IsBaseLanguage("en_US"));
    True(Language.IsBaseLanguage("en"));
    True(Language.IsBaseLanguage(null));
    True(!Language.IsBaseLanguage("de_DE"));
    True(Language.GetBaseLanguage().IsBaseLanguage());
    True(!Language.GetLanguage("de_DE").IsBaseLanguage());
});

Run("Language derives Java-compatible date patterns",
    () =>
    {
        Equal("MM/DD/YYYY", Language.GetLanguage("en_US").GetDBdatePattern());
        Equal("DD.MM.YYYY", Language.GetLanguage("de_DE").GetDBdatePattern());
        Equal("YYYY-MM-DD", Language.GetLanguage("sv_SE").GetDBdatePattern());
    });

Run("Language derives decimal point and direction from locale",
    () =>
    {
        // en_US leaves it null, so it is derived from the locale.
        True(Language.GetLanguage("en_US").IsDecimalPoint(), "en_US should use a decimal point");
        // hr_HR leaves it null too; Croatian uses a decimal comma.
        True(!Language.GetLanguage("hr_HR").IsDecimalPoint(), "hr_HR should derive a decimal comma");
        // The Java table sets Deutsch to TRUE explicitly, even though de-DE formats with a comma.
        True(Language.GetLanguage("de_DE").IsDecimalPoint(), "de_DE mirrors the Java table's explicit TRUE");

        True(Language.GetLanguage("en_US").IsLeftToRight(), "en_US should be left-to-right");
        True(!Language.GetLanguage("ar_TN").IsLeftToRight(), "ar_TN should be right-to-left");
        True(!Language.GetLanguage("fa_IR").IsLeftToRight(), "fa_IR should be right-to-left");
    });

Run("Language formats and parses with its date pattern",
    () =>
    {
        var format = Language.GetLanguage("en_US").GetDateFormat();
        Equal("12/31/2026", format.Format(new DateTime(2026, 12, 31)));
        Equal(new DateTime(2026, 12, 31), format.Parse("12/31/2026"));
    });

Run("Language creates unknown xx_YY languages on the fly", () =>
{
    var created = Language.GetLanguage("xx_YY");
    Equal("xx_YY", created.GetAD_Language());
    True(Language.GetLanguageCount() >= 42);
});

Run("Env resolves language and SO context", () =>
{
    Env.ResetCtx();
    var ctx = Env.GetCtx();
    Equal("en_US", Env.GetAD_Language(ctx));
    Equal("en_US", Env.GetLanguage(ctx).GetAD_Language());
    True(Env.IsSOTrx(ctx));

    ctx[Env.LANGUAGE] = "de_DE";
    Equal("de_DE", Env.GetAD_Language(ctx));
    Equal("de_DE", Env.GetLanguage(ctx).GetAD_Language());
    True(!Env.IsBaseLanguage(Env.GetAD_Language(ctx), "AD_Message"));

    ctx["IsSOTrx"] = "N";
    True(!Env.IsSOTrx(ctx));
    Env.ResetCtx();
});

// ---------------------------------------------------------------- Msg / AmtInWords
Run("Msg resolves hardcoded translations without a database", () =>
{
    // "Adempiere" is both the port's root namespace and Compiere's application class; qualify the class globally.
    Equal(global::Compiere.Adempiere.COPYRIGHT, Msg.GetMsg("en_US", "CopyRight"));
    Equal(Path.DirectorySeparatorChar.ToString(), Msg.GetMsg("en_US", "/"));
    Equal(OperatingSystem.IsWindows() ? "bat" : "sh", Msg.GetMsg("en_US", "bat"));
    Equal("@Key@", Msg.WrapMsg("Key"));
    Equal("", Msg.GetMsg("en_US", ""));
});

Run("AmtInWords_EN matches the Java output", () =>
{
    var en = new AmtInWords_EN();
    Equal("Zero 23/100", en.GetAmtInWords("0.23"));
    Equal("One 23/100", en.GetAmtInWords("1.23"));
    Equal("OneHundred-TwentyThree 45/100", en.GetAmtInWords("123.45"));
    Equal("OneThousand-TwoHundred-ThirtyFour 56/100", en.GetAmtInWords("1234.56"));
    Equal("OneMillion-TwoHundred-ThirtyFourThousand-FiveHundred-SixtySeven 89/100",
        en.GetAmtInWords("1234567.89"));
});

Run("Msg loads AD_Message with text, tip and parameters", () =>
{
    ConfigureSqlite();
    Msg.ResetCache();
    DB.ExecuteUpdateEx("CREATE TABLE AD_Message (Value TEXT, MsgText TEXT, MsgTip TEXT)");

    var rows = new List<string>(150);
    for (var i = 0; i < 149; i++)
    {
        rows.Add($"('Fill_{i}','Filler {i}',NULL)");
    }

    rows.Add("('Test.Key','Hello {0}','Tip')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Message (Value, MsgText, MsgTip) VALUES " + string.Join(",", rows));

    // Java stores "<text> <NL><NL><tip>" and splits on the separator without trimming,
    // so the text part keeps the space that precedes the separator.
    var withTip = "Hello {0} " + Env.NL + Env.NL + "Tip";
    Equal("Hello {0} ", Msg.GetMsg("en_US", "Test.Key", getText: true));
    Equal("Tip", Msg.GetMsg("en_US", "Test.Key", getText: false));
    Equal("Hello World " + Env.NL + Env.NL + "Tip", Msg.GetMsg("en_US", "Test.Key", new object?[] { "World" }));
    Equal("Filler 7", Msg.GetMsg("en_US", "Fill_7"));
    True(Msg.GetMsg("en_US", "Test.Key") == withTip, "full message should include text and tip");

    var ctx = new Dictionary<string, object?> { [Env.LANGUAGE] = "en_US" };
    Equal("Hello World " + Env.NL + Env.NL + "Tip", Msg.GetMsg(ctx, "Test.Key", new object?[] { "World" }));
    Equal("Hello Universe " + Env.NL + Env.NL + "Tip", Msg.GetMsg(ctx, "Test.Key", new object?[] { "Universe" }));
});

Run("Msg translates @token@ text through the message table", () =>
{
    ConfigureSqlite();
    Msg.ResetCache();
    DB.ExecuteUpdateEx("CREATE TABLE AD_Message (Value TEXT, MsgText TEXT, MsgTip TEXT)");

    var rows = new List<string>(151);
    for (var i = 0; i < 149; i++)
    {
        rows.Add($"('Fill_{i}','Filler {i}',NULL)");
    }

    rows.Add("('Test.Key','Hello',NULL)");
    rows.Add("('Test.Tip','World',NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Message (Value, MsgText, MsgTip) VALUES " + string.Join(",", rows));

    var ctx = new Dictionary<string, object?> { [Env.LANGUAGE] = "en_US" };
    Equal("Hello, World!", Msg.ParseTranslation(ctx, "Hello, @Test.Tip@!"));
    Equal("no tokens", Msg.ParseTranslation(ctx, "no tokens"));
    Equal("unbalanced @Test.Tip", Msg.ParseTranslation(ctx, "unbalanced @Test.Tip"));

    // AdempiereException translates its message through the same dictionary.
    Env.SetCtx(ctx);
    var exception = new AdempiereException("Value is @Test.Tip@");
    Equal("Value is World", exception.GetLocalizedMessage());
    Env.ResetCtx();
});

Run("Msg honours the fewer-than-100-records guard", () =>
{
    ConfigureSqlite();
    Msg.ResetCache();
    DB.ExecuteUpdateEx("CREATE TABLE AD_Message (Value TEXT, MsgText TEXT, MsgTip TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Message (Value, MsgText, MsgTip) VALUES ('Only.One','Lonely',NULL)");

    // The loader rejects the map, so the key is returned unchanged and a warning is logged.
    Equal("Only.One", Msg.GetMsg("de_DE", "Only.One"));
    Msg.ResetCache();
});

// ---------------------------------------------------------------- Util
Run("Util string helpers follow the Java implementation", () =>
{
    Equal("a+b+c", Util.Replace("a-b-c", "-", "+"));
    Equal("abc", Util.Replace("abc", "", "x"));
    Equal("ab", Util.RemoveCRLF("a\r\nb"));
    Equal("9000", Util.GetDigits("9000 St. Gallen"));
    Equal(null, Util.GetDigits(null));
    Equal(" St. Gallen", Util.StripDigits("9000 St. Gallen"));
    Equal("a b c", Util.CleanWhitespace("a   b\t c"));
    Equal("x", Util.CleanBeginWhitespace("   x"));
    Equal("007", Util.LpadZero("7", 3, "value"));
    Equal("012", Util.LpadZero(" 12 ", 3, "value"));
    Throws<AdempiereException>(() => Util.LpadZero("1234", 3, "value"));
    Equal(2, Util.GetCount("a,b,c", ','));
    Equal(0, Util.GetCount(null, ','));
    Equal("abcdef", Util.TrimLength("abcdef", 8));
    Equal("abc", Util.TrimLength("abcdef", 3));
    Throws<ArgumentException>(() => Util.TrimLength("abcdef", 0));
});

Run("Util masking and case helpers preserve Java quirks", () =>
{
    Equal("&lt;a&gt;&amp;&quot;&#039;", Util.MaskHtml("<a>&\"'"));
    Equal("a\rb", Util.MaskHtml("a\rb"));

    // Java falls through from the '\n' case, so a masked CR emits <br> *and* the newline.
    Equal("a<br>\nb", Util.MaskHtml("a\nb", maskCr: true));

    Equal("Hello World", Util.InitCap("hello WORLD"));
    Equal(null, Util.InitCap(null));
    Equal("File", Util.CleanAmp("&File"));
    Equal("& File", Util.CleanAmp("& File"));
    Equal("no", Util.CleanAmp("no"));
});

Run("Util index search ignores parentheses and quotes", () =>
{
    Equal(2, Util.FindIndexOf("ab,cd", ','));
    Equal(-1, Util.FindIndexOf("ab(c,d)", ','));
    Equal(-1, Util.FindIndexOf("ab'c,d'e", ','));
    Equal(3, Util.FindIndexOf("abc,de", ","));
    Equal(-1, Util.FindIndexOf(null, ','));
});

Run("Util byte helpers use UTF-8 semantics", () =>
{
    Equal("ab", Util.ToHex((byte)0xAB));
    Equal("0041", Util.ToHex('A'));
    Equal(3, Util.Size("abc"));
    Equal(2, Util.Size("é"));
    Equal(0, Util.Size(null));
    Equal("abcde", Util.TrimSize("abcdefghij", 5));
    True(Util.Is8Bit("abc"));
    True(Util.Is8Bit("é"));
    True(!Util.Is8Bit("€"));
    Equal("é", Util.StripDiacritics("é"));
});

Run("Util.Assume keeps the Java typo and exception type", () =>
{
    Util.Assume(true, "no throw");
    var ex = Throws<AdempiereException>(() => Util.Assume(false, "boom"));
    Equal("Assumtion failure: boom", ex.Message);
});

// ---------------------------------------------------------------- Evaluator / MSort
Run("Evaluator compares values numerically and as text", () =>
{
    var source = new MapEvaluatee(new Dictionary<string, string?>
    {
        ["Number"] = "10",
        ["Text"] = "abc",
        ["Empty"] = "",
        ["C_BPartner_ID"] = ""
    });

    True(Evaluator.EvaluateLogic(source, "@Number@=10"));
    True(Evaluator.EvaluateLogic(source, "@Number@>9"));
    True(Evaluator.EvaluateLogic(source, "@Number@<11"));
    True(Evaluator.EvaluateLogic(source, "@Number@!11"));
    True(!Evaluator.EvaluateLogic(source, "@Text@=ABC"));
    True(Evaluator.EvaluateLogic(source, "@Text@=abc"));
    True(Evaluator.EvaluateLogic(source, "@Text@!xyz"));
    True(!Evaluator.EvaluateLogic(source, "@Missing@=1"));
});

Run("Evaluator combines expressions with & and |", () =>
{
    var source = new MapEvaluatee(new Dictionary<string, string?>
    {
        ["A"] = "1",
        ["B"] = "2",
        ["C"] = "3"
    });

    True(Evaluator.EvaluateLogic(source, "@A@=1 & @B@=2"));
    True(!Evaluator.EvaluateLogic(source, "@A@=1 & @B@=9"));
    True(Evaluator.EvaluateLogic(source, "@A@=9 | @B@=2"));
    True(!Evaluator.EvaluateLogic(source, "@A@=9 | @B@=9"));
    True(Evaluator.EvaluateLogic(source, "@A@=1 & @B@=2 & @C@=3"));
});

Run("Evaluator rejects malformed logic", () =>
{
    var source = new MapEvaluatee(new Dictionary<string, string?> { ["A"] = "1" });

    // Even token count violates '<expression> [<logic> <expression>]'.
    True(!Evaluator.EvaluateLogic(source, "@A@=1 &"));
    // A tuple needs exactly three tokens.
    True(!Evaluator.EvaluateLogic(source, "@A@"));
});

Run("Evaluator treats empty _ID values as zero", () =>
{
    var source = new MapEvaluatee(new Dictionary<string, string?>
    {
        ["C_BPartner_ID"] = "",
        ["Other_ID"] = "0"
    });

    True(Evaluator.EvaluateLogic(source, "@C_BPartner_ID@=0"));
    True(Evaluator.EvaluateLogic(source, "@C_BPartner_ID@=@Other_ID@"));
});

Run("Evaluator keeps the Java off-by-one in IsAllVariablesDefined", () =>
{
    var source = new MapEvaluatee(new Dictionary<string, string?>
    {
        ["A"] = "set",
        ["AB"] = null
    });

    // Java extracts substring(first+1, second-1), so "@AB@" is looked up as "A".
    True(Evaluator.IsAllVariablesDefined(source, "@AB@"));
    True(!Evaluator.IsAllVariablesDefined(source, "@X@"));
    True(Evaluator.IsAllVariablesDefined(source, null));
});

Run("Evaluator.ParseDepends extracts variable names", () =>
{
    var list = new List<string>();
    Evaluator.ParseDepends(list, "@SQL=@A@+@B@");
    Equal(2, list.Count);
    Equal("A", list[0]);
    Equal("B", list[1]);

    var empty = new List<string>();
    Evaluator.ParseDepends(empty, "no variables");
    Equal(0, empty.Count);
});

Run("JavaStringTokenizer matches StringTokenizer semantics", () =>
{
    var st = new JavaStringTokenizer("a&b|c", "&|", true);
    Equal(5, st.CountTokens());
    Equal("a", st.NextToken());
    Equal("&", st.NextToken());
    Equal("b", st.NextToken());
    Equal("|", st.NextToken());
    Equal("c", st.NextToken());
    True(!st.HasMoreTokens());

    var skip = new JavaStringTokenizer("&&a&&b", "&");
    Equal(2, skip.CountTokens());
    Equal("a", skip.NextToken());
    Equal("b", skip.NextToken());
});

Run("MSort compares and orders by type", () =>
{
    var asc = new MSort(0, null);
    True(asc.Compare(new MSort(0, "apple"), new MSort(1, "banana")) < 0);
    True(asc.Compare(new MSort(0, 2), new MSort(1, 10)) < 0);
    True(asc.Compare(new MSort(0, 2.5d), new MSort(1, 2.4d)) > 0);
    True(asc.Compare(new MSort(0, new DateTime(2026, 1, 1)), new MSort(1, new DateTime(2026, 2, 1))) < 0);
    Equal(0, asc.Compare(new MSort(0, 5), new MSort(9, 5)));

    // NamePair is unwrapped to its name.
    True(asc.Compare(new MSort(0, new KeyNamePair(1, "Alpha")), new MSort(1, new KeyNamePair(2, "Beta"))) < 0);

    // Nulls sort first ascending and last descending.
    True(asc.Compare(new MSort(0, null), new MSort(1, 1)) < 0);
    asc.SetSortAsc(false);
    True(asc.Compare(new MSort(0, 1), new MSort(1, null)) < 0);
    True(asc.Compare(new MSort(0, "apple"), new MSort(1, "banana")) > 0);
});

Run("MSort equality compares data by reference", () =>
{
    var shared = new object();
    True(new MSort(1, shared).Equals(new MSort(2, shared)));
    True(!new MSort(1, shared).Equals(new MSort(2, new object())));
});

// ---------------------------------------------------------------- Secure / SecureEngine
Run("Secure encryption is byte-compatible with Java", () =>
{
    var secure = new Secure();

    // Value documented in SecureEngine.main() of the Java source.
    Equal("af2309f390afed74", secure.Encrypt("test"));
    Equal("test", secure.Decrypt("af2309f390afed74"));
    Equal("test", secure.Decrypt("~af2309f390afed74~"));

    // Non-hex input is treated as clear text; a wrapped but invalid value fails.
    Equal("not hex value", secure.Decrypt("not hex value"));
    Equal(null, secure.Decrypt("~zzzz~"));
    Equal(null, secure.Decrypt((string?)null));
    Equal("", secure.Decrypt(""));
});

Run("Secure hex conversion matches Java", () =>
{
    Equal("00ff017f", Secure.ConvertToHexString([0x00, 0xFF, 0x01, 0x7F]));
    Equal("4115da655707807f00ff", Secure.ConvertToHexString(Secure.ConvertHexString("4115da655707807F00FF")!));
    Equal(null, Secure.ConvertHexString(""));
    Equal(null, Secure.ConvertHexString("zz"));
    // Java arithmetic: 37*h + (char - 31), modulo 2147483647.
    Equal(0, Secure.Hash(""));
    Equal(34, Secure.Hash("A"));
    Equal(4404528, Secure.Hash("test"));
    Equal(Secure.Hash("test"), Secure.Hash("test"));
});

Run("Secure digests match the Java reference values", () =>
{
    var secure = new Secure();
    Equal("702edca0b2181c15d457eacac39de39b", secure.GetDigest("This is a test!"));
    Equal("d41d8cd98f00b204e9800998ecf8427e", secure.GetDigest(""));
    Equal("934e7c5c6f5508ff50bc425770a10f45", secure.GetDigest("This is a verly long test string 1624$%"));
    Equal("098f6bcd4621d373cade4e832627b4f6", secure.GetDigest("test"));

    True(secure.IsDigest("702edca0b2181c15d457eacac39de39b"));
    True(!secure.IsDigest("702edca0b2181c15d457eacac39DE39J"));
    True(!secure.IsDigest("702e"));
    True(!secure.IsDigest(null));
});

Run("Secure salted SHA-512 is stable and salt-sensitive", () =>
{
    var secure = new Secure();
    var salt = new byte[] { 1, 2, 3, 4 };

    var first = secure.GetSha512Hash(10, "secret", salt);
    var second = secure.GetSha512Hash(10, "secret", salt);
    var otherSalt = secure.GetSha512Hash(10, "secret", [5, 6, 7, 8]);
    var noIterations = secure.GetSha512Hash(0, "secret", salt);

    Equal(128, first.Length);
    Equal(first, second);
    True(first != otherSalt, "salt must change the hash");
    True(first != noIterations, "iteration count must change the hash");
});

Run("SecureEngine round-trips and preserves quotes", () =>
{
    Equal("af2309f390afed74", SecureEngine.Encrypt("test"));
    Equal("'af2309f390afed74'", SecureEngine.Encrypt("'test'"));

    // Java re-adds the quotes on decryption, so the quotes survive the round trip.
    Equal("'test'", SecureEngine.Decrypt("'af2309f390afed74'"));
    Equal("test", SecureEngine.Decrypt("af2309f390afed74"));
    Equal("test", SecureEngine.Decrypt("xyztest"));
    Equal(null, SecureEngine.Decrypt(null));
    Equal("plain", SecureEngine.Decrypt(SecureEngine.Encrypt("plain")!));
    Equal(42, SecureEngine.Encrypt(42));
    Equal("098f6bcd4621d373cade4e832627b4f6", SecureEngine.GetDigest("test"));
    True(SecureEngine.GetClassName()!.Contains("Compiere.Util.Secure", StringComparison.Ordinal));
    True(SecureEngine.IsDigest("702edca0b2181c15d457eacac39de39b"));
});

// ---------------------------------------------------------------- Trace / HashcodeBuilder / ZipUtil
Run("HashcodeBuilder follows the Java prime accumulation", () =>
{
    Equal(0, new HashcodeBuilder().ToHashcode());
    Equal(1, new HashcodeBuilder().Append(1).ToHashcode());
    Equal(33, new HashcodeBuilder().Append(1).Append(2).ToHashcode());
    // Appending null contributes 0, so a hash of nulls stays 0.
    Equal(0, new HashcodeBuilder().Append((object?)null).Append((object?)null).ToHashcode());
    Equal(1, new HashcodeBuilder().Append((object?)null).Append(1).ToHashcode());

    var withMap = new HashcodeBuilder().Append(new Dictionary<string, string>(), handleEmptyAsNull: true).ToHashcode();
    Equal(0, withMap);

    var map = new Dictionary<string, string> { ["a"] = "b" };
    True(new HashcodeBuilder().Append(map, handleEmptyAsNull: true).ToHashcode() != 0);
});

Run("Trace reports callers without its own frames", () =>
{
    var classes = Compiere.Util.Trace.GetCallerClasses(null, 3);
    True(classes.Length > 0, "expected at least one caller frame");
    True(!classes.Any(c => c.StartsWith("Compiere.Util.Trace", StringComparison.Ordinal)),
        "Trace frames must be filtered out");
    True(Compiere.Util.Trace.GetCallerClass(0).Length > 0, "caller class 0 should be this program");
    True(!Compiere.Util.Trace.IsCalledFrom(null));
});

Run("ZipUtil reads entries and metadata", () =>
{
    // The system temp folder is not writable for this account, so use the working directory.
    var path = Path.Combine(
        Directory.GetCurrentDirectory(),
        $"adempiere-zip-{Guid.NewGuid():N}.zip");

    try
    {
        using (var archive = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create))
        {
            using (var writer = new StreamWriter(archive.CreateEntry("b.txt").Open()))
            {
                writer.Write("hello");
            }

            using (var writer = new StreamWriter(archive.CreateEntry("a.txt").Open()))
            {
                writer.Write("hi");
            }
        }

        using var zip = new ZipUtil(path);
        True(zip.IsOpen());
        True(!zip.IsJar());

        var content = zip.GetContent()!;
        Equal(2, content.Length);
        Equal("a.txt", content[0], "content is sorted");
        Equal("b.txt", content[1]);

        Equal(5, zip.GetEntry("b.txt")!.Length);
        True(zip.GetEntry("missing.txt") is null);
        True(zip.GetEntryInfo("b.txt").StartsWith("b.txt: ", StringComparison.Ordinal));
        Equal("missing.txt: -", zip.GetEntryInfo("missing.txt"));

        var info = ZipUtil.GetEntry(path, "b.txt");
        True(info is not null);
        Equal(5L, info!.Length);
        True(ZipUtil.GetEntryTime(path, "b.txt") is not null);
        True(ZipUtil.GetEntry(path, "missing.txt") is null);
        True(ZipUtil.GetEntry(null, "b.txt") is null);
    }
    finally
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
});

// ---------------------------------------------------------------- Generated domain interfaces
Run("Generated interfaces expose table metadata", () =>
{
    Equal("C_Order", Adempiere.Core.Domains.Models.I_C_Order.Table_Name);
    Equal(259, Adempiere.Core.Domains.Models.I_C_Order.Table_ID);
    Equal(1m, Adempiere.Core.Domains.Models.I_C_Order.accessLevel);
    Equal("C_Order_ID", Adempiere.Core.Domains.Models.I_C_Order.COLUMNNAME_C_Order_ID);
    Equal("GrandTotal", Adempiere.Core.Domains.Models.I_C_Order.COLUMNNAME_GrandTotal);
});

Run("Generated interfaces map display types to CLR types", () =>
{
    var order = typeof(Adempiere.Core.Domains.Models.I_C_Order);

    Equal(typeof(int), order.GetProperty("C_Order_ID")!.PropertyType);
    Equal(typeof(decimal?), order.GetProperty("GrandTotal")!.PropertyType);
    Equal(typeof(DateTime?), order.GetProperty("DateOrdered")!.PropertyType);
    // Nullable reference annotations are compile-time only, so typeof() sees plain string.
    Equal(typeof(string), order.GetProperty("DocumentNo")!.PropertyType);
    Equal(typeof(string), order.GetProperty("DocStatus")!.PropertyType);
    Equal(typeof(int), order.GetProperty("C_BPartner_ID")!.PropertyType);
});

Run("Generated interfaces follow the IsUpdateable setter rule", () =>
{
    var order = typeof(Adempiere.Core.Domains.Models.I_C_Order);

    // Java emits a setter only for updateable columns: the client is fixed, the organization is not.
    True(!order.GetProperty("AD_Client_ID")!.CanWrite, "AD_Client_ID must be read-only");
    True(order.GetProperty("AD_Org_ID")!.CanWrite, "AD_Org_ID must be writable");
    True(!order.GetProperty("C_Order_ID")!.CanWrite, "the key must be read-only");
});

Run("Generated interfaces cover the whole dictionary", () =>
{
    var assembly = typeof(Adempiere.Core.Domains.Models.I_C_Order).Assembly;
    var interfaces = assembly.GetTypes()
        .Count(t => t.IsInterface && t.Namespace == "Adempiere.Core.Domains.Models");

    True(interfaces >= 1000, $"expected at least 1000 generated interfaces, found {interfaces}");
    True(interfaces <= 1200, $"unexpected interface count {interfaces}");
});

// ---------------------------------------------------------------- DisplayType
Run("DisplayType predicates match the Java classification", () =>
{
    True(DisplayType.IsID(DisplayType.Table));
    True(DisplayType.IsID(DisplayType.Image));
    True(!DisplayType.IsID(DisplayType.StringType));

    True(DisplayType.IsNumeric(DisplayType.Amount));
    True(DisplayType.IsNumeric(DisplayType.Integer));
    True(!DisplayType.IsNumeric(DisplayType.StringType));

    True(DisplayType.IsText(DisplayType.Memo));
    True(DisplayType.IsText(DisplayType.URL));
    True(!DisplayType.IsText(DisplayType.Amount));

    True(DisplayType.IsDate(DisplayType.Time));
    True(DisplayType.IsLookup(DisplayType.TableDir));
    True(DisplayType.IsLOB(DisplayType.TextLong));
    True(!DisplayType.IsLOB(DisplayType.Text));
});

Run("DisplayType default precision follows the Java values", () =>
{
    Equal(2, DisplayType.GetDefaultPrecision(DisplayType.Amount));
    Equal(6, DisplayType.GetDefaultPrecision(DisplayType.Number));
    Equal(4, DisplayType.GetDefaultPrecision(DisplayType.Quantity));
    Equal(4, DisplayType.GetDefaultPrecision(DisplayType.CostPrice));
    Equal(0, DisplayType.GetDefaultPrecision(DisplayType.StringType));
});

Run("DisplayType maps storage classes", () =>
{
    Equal(typeof(string), DisplayType.GetClass(DisplayType.StringType, false));
    Equal(typeof(int), DisplayType.GetClass(DisplayType.ID, false));
    Equal(typeof(decimal), DisplayType.GetClass(DisplayType.Amount, false));
    Equal(typeof(DateTime), DisplayType.GetClass(DisplayType.Date, false));
    Equal(typeof(bool), DisplayType.GetClass(DisplayType.YesNo, true));
    Equal(typeof(string), DisplayType.GetClass(DisplayType.YesNo, false));
    Equal(typeof(byte[]), DisplayType.GetClass(DisplayType.Binary, false));
    Equal(typeof(string), DisplayType.GetClass(DisplayType.Button, false));
});

Run("DisplayType emits Oracle SQL data types", () =>
{
    Equal("NUMBER(10)", DisplayType.GetSQLDataType(DisplayType.ID, "C_Order_ID", 10, 0));
    Equal("NUMBER(10)", DisplayType.GetSQLDataType(DisplayType.ID, "CreatedBy", 10, 0));
    // Java falls through to the text branch for String, which yields NVARCHAR2.
    Equal("NVARCHAR2(30)", DisplayType.GetSQLDataType(DisplayType.StringType, "DocumentNo", 30, 0));
    Equal("VARCHAR2(10)", DisplayType.GetSQLDataType(DisplayType.StringType, "EntityType", 10, 0));
    Equal("NUMBER", DisplayType.GetSQLDataType(DisplayType.Amount, "GrandTotal", 22, 0));
    Equal("DATE", DisplayType.GetSQLDataType(DisplayType.Date, "DateOrdered", 7, 0));
    Equal("CHAR(1)", DisplayType.GetSQLDataType(DisplayType.YesNo, "IsActive", 1, 0));
    Equal("NVARCHAR2(2)", DisplayType.GetSQLDataType(DisplayType.List, "DocStatus", 2, 0));
    Equal("CHAR(1)", DisplayType.GetSQLDataType(DisplayType.List, "IsSOTrx", 1, 0));
    Equal("BLOB", DisplayType.GetSQLDataType(DisplayType.Binary, "BinaryData", 0, 0));
    Equal("CLOB", DisplayType.GetSQLDataType(DisplayType.TextLong, "Help", 0, 0));
});

Run("DisplayType reports DB lengths", () =>
{
    Equal(10, DisplayType.GetDBDataLength(DisplayType.ID, "C_Order_ID", 10, 0));
    Equal(7, DisplayType.GetDBDataLength(DisplayType.Date, "DateOrdered", 0, 0));
    Equal(22, DisplayType.GetDBDataLength(DisplayType.Amount, "GrandTotal", 0, 0));
    Equal(0, DisplayType.GetDBDataLength(DisplayType.Binary, "BinaryData", 0, 0));
    Equal(1, DisplayType.GetDBDataLength(DisplayType.YesNo, "IsActive", 1, 0));
    Equal(30, DisplayType.GetDBDataLength(DisplayType.StringType, "DocumentNo", 30, 0));
});

Run("DisplayType number and date formats use the language", () =>
{
    var language = Language.GetLanguage("en_US");

    var amount = DisplayType.GetNumberFormat(DisplayType.Amount, language);
    Equal("1,234.50", amount.Format(1234.5m));

    var quantity = DisplayType.GetNumberFormat(DisplayType.Quantity, language);
    Equal("1,234.5", quantity.Format(1234.5m));

    Equal("MM/dd/yyyy", DisplayType.GetDateFormat(DisplayType.Date, language).Pattern);
    Equal("yyyy-MM-dd", DisplayType.GetDateFormat_Jdbc().Pattern);
    Equal("yyyy-MM-dd HH:mm:ss", DisplayType.GetTimestampFormat_Default().Pattern);
});

// ---------------------------------------------------------------- POInfoColumn
Run("POInfoColumn derives the column class from the display type", () =>
{
    var id = new POInfoColumn(1, "C_Order_ID", null, DisplayType.ID, true, false, null, "Order", null,
        true, false, 0, null, 10, null, null, false, false, false, false, null);
    Equal(typeof(int), id.ColumnClass);
    True(id.IsCalculated == false);

    var amount = new POInfoColumn(2, "GrandTotal", null, DisplayType.Amount, false, false, null, "Total", null,
        false, false, 0, null, 22, null, null, false, false, false, false, null);
    Equal(typeof(decimal), amount.ColumnClass);

    var yesNo = new POInfoColumn(3, "IsActive", null, DisplayType.YesNo, true, true, null, "Active", null,
        false, false, 0, null, 1, null, null, false, false, false, false, null);
    Equal(typeof(bool), yesNo.ColumnClass);
});

Run("POInfoColumn applies the Java column-name special cases", () =>
{
    // AD_Language and EntityType are forced to String even if the dictionary says Table.
    var language = new POInfoColumn(4, "AD_Language", null, DisplayType.Table, false, true, null, "Language", null,
        false, false, 1, null, 6, null, null, false, false, false, false, null);
    Equal(DisplayType.StringType, language.DisplayType);
    Equal(typeof(string), language.ColumnClass);

    // Posted/Processed/Processing map to Boolean but keep their display type.
    var posted = new POInfoColumn(5, "Posted", null, DisplayType.YesNo, false, true, null, "Posted", null,
        false, false, 0, null, 1, null, null, false, false, false, false, null);
    Equal(typeof(bool), posted.ColumnClass);
    Equal(DisplayType.YesNo, posted.DisplayType);

    // Record_ID is forced to ID/Integer.
    var recordId = new POInfoColumn(6, "Record_ID", null, DisplayType.TableDir, false, true, null, "Record", null,
        false, false, 0, null, 10, null, null, false, false, false, false, null);
    Equal(DisplayType.ID, recordId.DisplayType);
    Equal(typeof(int), recordId.ColumnClass);
});

Run("POInfoColumn resolves a Table reference to String when its key is String", () =>
{
    // Caller already resolved the referenced key column: AD_Reference_ID 10 (String).
    var asString = new POInfoColumn(7, "Value", null, DisplayType.Table, false, true, null, "Value", null,
        false, false, 100, null, 30, null, null, false, false, false, false, null,
        keyColumnReferenceId: DisplayType.StringType);
    Equal(DisplayType.StringType, asString.DisplayType);
    Equal(typeof(string), asString.ColumnClass);

    // A numeric key leaves the Table display type alone.
    var asTable = new POInfoColumn(8, "C_BPartner_ID", null, DisplayType.Table, false, true, null, "Partner", null,
        false, false, 101, null, 10, null, null, false, false, false, false, null,
        keyColumnReferenceId: DisplayType.ID);
    Equal(DisplayType.Table, asTable.DisplayType);
    Equal(typeof(int), asTable.ColumnClass);
});

Run("POInfoColumn looks up an unknown key reference through AD_Ref_Table", () =>
{
    ConfigureSqlite();
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Reference_ID INTEGER)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Ref_Table (AD_Reference_ID, AD_Key) VALUES (100, 55)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Reference_ID) VALUES (55, 10)");

    var column = new POInfoColumn(9, "Value", null, DisplayType.Table, false, true, null, "Value", null,
        false, false, 100, null, 30, null, null, false, false, false, false, null);

    Equal(DisplayType.StringType, column.DisplayType);
    Equal(typeof(string), column.ColumnClass);
});

Run("POInfoColumn parses value bounds tolerantly", () =>
{
    var column = new POInfoColumn(10, "Qty", null, DisplayType.Quantity, false, true, null, "Qty", null,
        false, false, 0, null, 10, "1.5", "99.25", false, false, false, false, null);

    Equal(1.5m, column.ValueMin_BD);
    Equal(99.25m, column.ValueMax_BD);
    Equal("1.5", column.ValueMin);
    Equal("99.25", column.ValueMax);

    // Invalid bounds are ignored, not fatal.
    var invalid = new POInfoColumn(11, "Qty", null, DisplayType.Quantity, false, true, null, "Qty", null,
        false, false, 0, null, 10, "abc", "xyz", false, false, false, false, null);
    Equal(null, invalid.ValueMin_BD);
    Equal(null, invalid.ValueMax_BD);
    Equal("abc", invalid.ValueMin);
});

// ---------------------------------------------------------------- ResultSetIterable
Run("ResultSetIterable maps rows and advances the reader", () =>
{
    ConfigureSqlite();
    DB.ExecuteUpdateEx("CREATE TABLE iteration (id INTEGER, name TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO iteration (id, name) VALUES (1, 'one')");
    DB.ExecuteUpdateEx("INSERT INTO iteration (id, name) VALUES (2, 'two')");
    DB.ExecuteUpdateEx("INSERT INTO iteration (id, name) VALUES (3, 'three')");

    using (var statement = DB.PrepareStatement("SELECT id, name FROM iteration ORDER BY id"))
    using (var reader = statement.ExecuteReader())
    {
        var rows = new ResultSetIterable<string>(reader, r => r.GetInt32(0) + ":" + r.GetString(1)).ToList();

        Equal(3, rows.Count);
        Equal("1:one", rows[0]);
        Equal("2:two", rows[1]);
        Equal("3:three", rows[2]);
    }

    // An empty result yields no rows rather than throwing.
    using (var statement = DB.PrepareStatement("SELECT id FROM iteration WHERE id > 99"))
    using (var reader = statement.ExecuteReader())
    {
        Equal(0, new ResultSetIterable<int>(reader, r => r.GetInt32(0)).ToList().Count);
    }
});

// ---------------------------------------------------------------- JdbcRead / POInfo
Run("JdbcRead reproduces JDBC NULL coercion", () =>
{
    ConfigureSqlite();
    DB.ExecuteUpdateEx("CREATE TABLE nulls (i INTEGER, s TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO nulls (i, s) VALUES (NULL, NULL)");
    DB.ExecuteUpdateEx("INSERT INTO nulls (i, s) VALUES (7, 'x')");

    using var statement = DB.PrepareStatement("SELECT i, s FROM nulls ORDER BY s NULLS FIRST");
    using var reader = statement.ExecuteReader();

    True(reader.Read());
    Equal(0, JdbcRead.GetInt(reader, 0));      // Java getInt(NULL) == 0
    Equal(null, JdbcRead.GetString(reader, 1)); // Java getString(NULL) == null
    Equal(false, JdbcRead.GetYesNo(reader, 1));

    True(reader.Read());
    Equal(7, JdbcRead.GetInt(reader, 0));
    Equal("x", JdbcRead.GetString(reader, 1));
});

Run("POInfo loads columns from the dictionary", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsChangeLog TEXT, IsIgnoreMigration TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (259, 'C_Order', '1', 'Y', 'N')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (1, 'Order', 'Order document')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (2, 'Grand Total', 'Total amount')");
    // C_Order_ID: key column, read-only.
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (100, 259, 'C_Order_ID', 13, 'Y', 'N', NULL, 1, 'Y', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    // GrandTotal: amount, updateable, allow copy, nullable reference value.
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (101, 259, 'GrandTotal', 12, 'N', 'Y', NULL, 2, 'N', 'N', NULL, 22, NULL, NULL, 'N', NULL, 'N', 'Y', 'Y', 'Y', NULL)");

    // C_Order_ID is generated but AD_Column rows must exist for the amount too.
    DB.ExecuteUpdateEx("UPDATE AD_Column SET AD_Reference_Value_ID = NULL WHERE AD_Column_ID = 101");

    var info = Compiere.Model.POInfo.GetPOInfo(Env.GetCtx(), 259);

    Equal("C_Order", info.GetTableName());
    Equal(2, info.GetColumnCount());
    Equal(259, info.GetAD_Table_ID());
    True(info.HasKeyColumn());
    Equal("C_Order_ID", info.GetKeyColumnName());
    Equal("1", info.GetAccessLevel());
    True(info.IsChangeLog());
    True(!info.IsIgnoreMigration());

    var totalIndex = info.GetColumnIndex("GrandTotal");
    True(totalIndex >= 0);
    Equal(DisplayType.Amount, info.GetColumnDisplayType(totalIndex));
    Equal(typeof(decimal), info.GetColumnClass(totalIndex));
    Equal(22, info.GetFieldLength(totalIndex));
    True(info.IsAllowCopy(totalIndex));
    True(info.IsColumnUpdateable(totalIndex));
    Equal("Grand Total", info.GetColumnLabel(totalIndex));

    var keyIndex = info.GetColumnIndex("C_Order_ID");
    True(info.IsKey(keyIndex));
    True(!info.IsColumnUpdateable(keyIndex));
    Equal(100, info.GetAD_Column_ID("C_Order_ID"));
    Equal(-1, info.GetColumnIndex("Missing"));
    Equal(0, info.GetFieldLength("Missing"));
});

Run("PO loads a record and tracks value changes", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsChangeLog TEXT, IsIgnoreMigration TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (259, 'C_Order', '1', 'N', 'N')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (1, 'Order', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (2, 'Grand Total', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (100, 259, 'C_Order_ID', 13, 'Y', 'N', NULL, 1, 'Y', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (101, 259, 'GrandTotal', 12, 'N', 'Y', NULL, 2, 'N', 'N', NULL, 22, NULL, NULL, 'N', NULL, 'N', 'Y', 'Y', 'Y', NULL)");

    DB.ExecuteUpdateEx("CREATE TABLE C_Order (C_Order_ID INTEGER, GrandTotal NUMERIC)");
    DB.ExecuteUpdateEx("INSERT INTO C_Order (C_Order_ID, GrandTotal) VALUES (1, 123.45)");

    var order = new TestOrder(Env.GetCtx(), 1, null);

    Equal("C_Order", order.Get_TableName());
    Equal(1, order.GetID());
    Equal(259, order.Get_Table_ID());
    True(!order.IsNewRecord(), "a loaded record is not new");
    Equal(123.45m, Convert.ToDecimal(order.Get_Value("GrandTotal"), CultureInfo.InvariantCulture));
    Equal(1, Convert.ToInt32(order.Get_Value("C_Order_ID"), CultureInfo.InvariantCulture));
    Equal("C_Order_ID", string.Join(",", order.GetKeyColumns()));

    // A non-updateable column cannot be changed on a loaded record.
    True(!order.TrySet("C_Order_ID", 2), "key column is not updateable");
    // An updateable one can, and the change is tracked.
    True(order.TrySet("GrandTotal", 200m));
    True(order.Is_ValueChanged("GrandTotal"));
    Equal(123.45m, Convert.ToDecimal(order.Get_ValueOld("GrandTotal"), CultureInfo.InvariantCulture));

    // Values by AD_Column_ID, and the numeric difference (new - old).
    Equal(200m, Convert.ToDecimal(order.Get_ValueOfColumn(101), CultureInfo.InvariantCulture));
    Equal(200m - 123.45m, Convert.ToDecimal(order.Get_ValueDifference("GrandTotal"), CultureInfo.InvariantCulture));
    Equal(76.55m, Convert.ToDecimal(order.Get_ValueDifference(1), CultureInfo.InvariantCulture));
    True(order.Set_ValueOfColumnReturningBoolean("GrandTotal", 300m));
    Equal(300m, Convert.ToDecimal(order.Get_Value("GrandTotal"), CultureInfo.InvariantCulture));

    // PO is an Evaluatee, so it can drive Evaluator logic.
    Equal("1", order.Get_ValueAsString("C_Order_ID"));
    True(Evaluator.EvaluateLogic(order, "@C_Order_ID@=1"));
    True(!Evaluator.EvaluateLogic(order, "@C_Order_ID@=2"));
    // Evaluator.IsAllVariablesDefined drops the last character of the name (Java quirk), so
    // "@GrandTotal@" resolves "GrandTota"; one extra character makes it resolve the real column.
    True(!Evaluator.IsAllVariablesDefined(order, "@GrandTotal@"));
    True(Evaluator.IsAllVariablesDefined(order, "@GrandTotalZ@"));

    // A new record is not new-loaded, so it may take any value.
    var fresh = new TestOrder(Env.GetCtx(), 0, null);
    True(fresh.IsNewRecord());
    True(fresh.TrySet("GrandTotal", 10m));
});

Run("PO applies standard defaults to a new record", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsChangeLog TEXT, IsIgnoreMigration TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (259, 'C_Order', '1', 'N', 'N')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (1, 'Order', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (2, 'Client', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (3, 'Organization', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (4, 'Active', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (5, 'Created By', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (6, 'Created', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (100, 259, 'C_Order_ID', 13, 'Y', 'N', NULL, 1, 'Y', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (102, 259, 'AD_Client_ID', 19, 'Y', 'N', NULL, 2, 'N', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (103, 259, 'AD_Org_ID', 19, 'Y', 'N', NULL, 3, 'N', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (104, 259, 'IsActive', 20, 'Y', 'Y', NULL, 4, 'N', 'N', NULL, 1, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (105, 259, 'CreatedBy', 19, 'Y', 'N', NULL, 5, 'N', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (106, 259, 'Created', 16, 'Y', 'N', NULL, 6, 'N', 'N', NULL, 7, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");

    var ctx = Env.GetCtx();
    ctx[Env.AD_CLIENT_ID] = "11";
    ctx[Env.AD_ORG_ID] = "0";
    ctx[Env.AD_USER_ID] = "100";

    var fresh = new TestOrder(ctx, 0, null);

    True(fresh.IsNewRecord());
    Equal(0, Convert.ToInt32(fresh.Get_Value("C_Order_ID"), CultureInfo.InvariantCulture));
    Equal(11, Convert.ToInt32(fresh.Get_Value("AD_Client_ID"), CultureInfo.InvariantCulture));
    Equal(0, Convert.ToInt32(fresh.Get_Value("AD_Org_ID"), CultureInfo.InvariantCulture));
    Equal(100, Convert.ToInt32(fresh.Get_Value("CreatedBy"), CultureInfo.InvariantCulture));
    Equal(true, fresh.Get_Value("IsActive"));
    True(fresh.Get_Value("Created") is DateTime);

    Env.ResetCtx();
});

// ---------------------------------------------------------------- Ini
Run("Ini loads and saves Java properties", () =>
{
    var path = Path.Combine(
        Directory.GetCurrentDirectory(),
        $"adempiere-{Guid.NewGuid():N}.properties");

    try
    {
        // Server mode stores values with the "xyz" clear-value marker, which SecureEngine removes on read.
        File.WriteAllText(path,
            "#Adempiere\n" +
            "AdempiereSys=xyzY\n" +
            "Language=en_US\n" +
            "CDate=2026-01-01\n" +
            "Escaped=value\\=with\\=equals\n" +
            "Unicode=\\u00e9\\u00e9\n");

        Ini.SetClient(false);
        var firstTime = Ini.LoadProperties(path);

        True(!firstTime, "a complete file is not a first run");
        True(Ini.IsLoaded());
        Equal("Y", Ini.GetProperty(Ini.P_ADEMPIERESYS));
        True(Ini.IsPropertyBool(Ini.P_ADEMPIERESYS));
        Equal("en_US", Ini.GetProperty(Ini.P_LANGUAGE));
        Equal("value=with=equals", Ini.GetProperty("Escaped"));
        Equal("éé", Ini.GetProperty("Unicode"));
        Equal("", Ini.GetProperty("Missing"));

        // Booleans and integers round-trip in server mode as clear values.
        Ini.SetProperty("Flag", true);
        True(Ini.IsPropertyBool("Flag"));
        Ini.SetProperty(Ini.P_ADEMPIERESYS, false);
        True(!Ini.IsPropertyBool(Ini.P_ADEMPIERESYS));
        Ini.SetProperty("Number", 42);
        Equal("42", Ini.GetProperty("Number"));
    }
    finally
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
});

Run("Ini encrypts secrets in client mode and reloads them", () =>
{
    var path = Path.Combine(
        Directory.GetCurrentDirectory(),
        $"adempiere-{Guid.NewGuid():N}.properties");

    try
    {
        // Load first so the file name is associated, then round-trip an encrypted value through it.
        File.WriteAllText(path, "CDate=2026-01-01\n", System.Text.Encoding.Latin1);
        Ini.SetClient(true);
        Ini.LoadProperties(path);
        Ini.SetProperty(Ini.P_PWD, "s3cret");
        Ini.SaveProperties(tryUserHome: false);

        // The stored value must not be the clear text.
        var raw = File.ReadAllText(path, System.Text.Encoding.Latin1);
        True(!raw.Contains("s3cret", StringComparison.Ordinal), "password must not be stored in clear text");

        Ini.SetClient(true);
        Ini.LoadProperties(path);
        Equal("s3cret", Ini.GetProperty(Ini.P_PWD));
    }
    finally
    {
        Ini.SetClient(false);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
});

// ---------------------------------------------------------------- MSysConfig
Run("MSysConfig reads, trims, caches and defaults", () =>
{
    ConfigureSqlite();
    Compiere.Model.MSysConfig.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_SysConfig (Name TEXT, Value TEXT, AD_Client_ID INTEGER, AD_Org_ID INTEGER, IsActive TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_SysConfig VALUES ('SYSTEM_NATIVE_SEQUENCE', '  Y  ', 0, 0, 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_SysConfig VALUES ('Level', '5', 0, 0, 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_SysConfig VALUES ('Ratio', '0.25', 0, 0, 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_SysConfig VALUES ('Disabled', 'Y', 0, 0, 'N')");
    DB.ExecuteUpdateEx("INSERT INTO AD_SysConfig VALUES ('PerClient', 'client', 11, 0, 'Y')");

    // Values are trimmed on read.
    Equal("Y", Compiere.Model.MSysConfig.GetValue("SYSTEM_NATIVE_SEQUENCE"));
    Equal("Y", Compiere.Model.MSysConfig.GetValue("SYSTEM_NATIVE_SEQUENCE", "N"));
    True(Compiere.Model.MSysConfig.GetBooleanValue("SYSTEM_NATIVE_SEQUENCE", false));
    Equal(5, Compiere.Model.MSysConfig.GetIntValue("Level", 0));
    Equal(0.25, Compiere.Model.MSysConfig.GetDoubleValue("Ratio", 0));
    True(!Compiere.Model.MSysConfig.GetBooleanValue("Level", false), "non-Y/N values fall back to bool.Parse");

    // Inactive and missing names return the default, and the miss is cached.
    Equal("fallback", Compiere.Model.MSysConfig.GetValue("Disabled", "fallback"));
    Equal("fallback", Compiere.Model.MSysConfig.GetValue("Closed", "fallback"));
    Equal(null, Compiere.Model.MSysConfig.GetValue("Closed"));

    // Client-scoped values are honoured through the AD_Client_ID filter.
    Equal("client", Compiere.Model.MSysConfig.GetValue("PerClient", "none", 11));

    // A missing name is cached as a miss; only resetCache makes a later insert visible.
    Equal("fresh", Compiere.Model.MSysConfig.GetValue("Late", "fresh"));
    DB.ExecuteUpdateEx("INSERT INTO AD_SysConfig VALUES ('Late', 'now', 0, 0, 'Y')");
    Equal("fresh", Compiere.Model.MSysConfig.GetValue("Late", "fresh"), "the miss stays cached");
    Compiere.Model.MSysConfig.ResetCache();
    Equal("now", Compiere.Model.MSysConfig.GetValue("Late", "fresh"));
});

// ---------------------------------------------------------------- MSequence / DB.GetNextID
Run("MSequence hands out incrementing IDs and honours AdempiereSys", () =>
{
    ConfigureSqlite();
    Ini.SetClient(false);
    Ini.SetProperty(Ini.P_ADEMPIERESYS, false);

    DB.ExecuteUpdateEx("CREATE TABLE AD_Sequence (Name TEXT, CurrentNext INTEGER, CurrentNextSys INTEGER, IncrementNo INTEGER, AD_Sequence_ID INTEGER, IsActive TEXT, IsTableID TEXT, IsAutoSequence TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Sequence VALUES ('C_Order', 100, 900000, 1, 1, 'Y', 'Y', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Sequence VALUES ('C_Invoice', 500, 950000, 5, 2, 'Y', 'Y', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Sequence VALUES ('AD_Table', 10, 800000, 1, 3, 'N', 'Y', 'Y')");

    // Normal sequences advance CurrentNext by IncrementNo and return the pre-increment value.
    Equal(100, DB.GetNextID(0, "C_Order"));
    Equal(101, DB.GetNextID(0, "C_Order"));
    Equal(500, DB.GetNextID(0, "C_Invoice"));
    Equal(505, DB.GetNextID(0, "C_Invoice"));

    // Inactive sequences are not used.
    Equal(-1, DB.GetNextID(0, "AD_Table"));
    Equal(-1, DB.GetNextID(0, "Missing"));

    // AdempiereSys switches to CurrentNextSys.
    Ini.SetProperty(Ini.P_ADEMPIERESYS, true);
    True(Ini.IsPropertyBool(Ini.P_ADEMPIERESYS));
    Equal(900000, DB.GetNextID(0, "C_Order"));
    Equal(900001, DB.GetNextID(0, "C_Order"));

    // … except for clients above 11.
    Equal(102, DB.GetNextID(12, "C_Order"));

    Ini.SetProperty(Ini.P_ADEMPIERESYS, false);
});

Run("DB.GetNextID uses the context client", () =>
{
    ConfigureSqlite();
    Ini.SetClient(false);
    Ini.SetProperty(Ini.P_ADEMPIERESYS, false);

    DB.ExecuteUpdateEx("CREATE TABLE AD_Sequence (Name TEXT, CurrentNext INTEGER, CurrentNextSys INTEGER, IncrementNo INTEGER, AD_Sequence_ID INTEGER, IsActive TEXT, IsTableID TEXT, IsAutoSequence TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Sequence VALUES ('C_Order', 700, 900000, 1, 1, 'Y', 'Y', 'Y')");

    var ctx = new Dictionary<string, object?> { [Env.AD_CLIENT_ID] = "0" };
    Equal(700, DB.GetNextID(ctx, "C_Order"));
    Equal(701, DB.GetNextID(ctx, "C_Order"));
    Throws<ArgumentException>(() => DB.GetNextID((IDictionary<string, object?>)null!, "C_Order"));
    Throws<ArgumentException>(() => DB.GetNextID(ctx, ""));
});

Run("PO saves a new record with a sequence-generated key", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Ini.SetClient(false);
    Ini.SetProperty(Ini.P_ADEMPIERESYS, false);

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsChangeLog TEXT, IsIgnoreMigration TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Sequence (Name TEXT, CurrentNext INTEGER, CurrentNextSys INTEGER, IncrementNo INTEGER, AD_Sequence_ID INTEGER, IsActive TEXT, IsTableID TEXT, IsAutoSequence TEXT)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (259, 'C_Order', '1', 'N', 'N')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (1, 'Order', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (2, 'Grand Total', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (3, 'Active', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (4, 'Updated', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (5, 'Updated By', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (100, 259, 'C_Order_ID', 13, 'Y', 'N', NULL, 1, 'Y', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (101, 259, 'GrandTotal', 12, 'N', 'Y', NULL, 2, 'N', 'N', NULL, 22, NULL, NULL, 'N', NULL, 'N', 'Y', 'Y', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (102, 259, 'IsActive', 20, 'Y', 'Y', NULL, 3, 'N', 'N', NULL, 1, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (103, 259, 'Updated', 16, 'N', 'N', NULL, 4, 'N', 'N', NULL, 7, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (104, 259, 'UpdatedBy', 19, 'N', 'N', NULL, 5, 'N', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");

    DB.ExecuteUpdateEx("CREATE TABLE C_Order (C_Order_ID INTEGER, GrandTotal NUMERIC, IsActive TEXT, Updated TEXT, UpdatedBy INTEGER)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Sequence VALUES ('C_Order', 1000, 900000, 1, 1, 'Y', 'Y', 'Y')");

    var ctx = Env.GetCtx();
    ctx[Env.AD_CLIENT_ID] = "0";

    var order = new TestOrder(ctx, 0, null);
    True(order.IsNewRecord());
    order.TrySet("GrandTotal", 99.5m);
    order.TrySet("IsActive", true);

    True(order.Save(), "save should report success");
    True(!order.IsNewRecord(), "after save the record is no longer new");
    Equal(1000, order.GetID(), "the key comes from AD_Sequence");
    True(!order.Is_Changed(), "changes are cleared after save");

    // The row is really there, with the boolean stored as Y/N.
    Equal(99.5m, Convert.ToDecimal(DB.GetSQLValueBDEx(null, "SELECT GrandTotal FROM C_Order WHERE C_Order_ID = ?", 1000), CultureInfo.InvariantCulture));
    Equal("Y", DB.GetSQLValueStringEx(null, "SELECT IsActive FROM C_Order WHERE C_Order_ID = ?", 1000));

    // A second insert takes the next sequence number.
    var second = new TestOrder(ctx, 0, null);
    second.TrySet("GrandTotal", 1m);
    True(second.Save());
    Equal(1001, second.GetID());

    // Saving a loaded record now updates it rather than throwing.
    order.TrySet("GrandTotal", 123m);
    True(order.Save(), "update after insert should succeed");
    Equal(123m, Convert.ToDecimal(DB.GetSQLValueBDEx(null, "SELECT GrandTotal FROM C_Order WHERE C_Order_ID = 1000"), CultureInfo.InvariantCulture));

    Env.ResetCtx();
});

Run("PO updates an existing record and clears the change state", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Ini.SetClient(false);
    Ini.SetProperty(Ini.P_ADEMPIERESYS, false);

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsChangeLog TEXT, IsIgnoreMigration TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Sequence (Name TEXT, CurrentNext INTEGER, CurrentNextSys INTEGER, IncrementNo INTEGER, AD_Sequence_ID INTEGER, IsActive TEXT, IsTableID TEXT, IsAutoSequence TEXT)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (259, 'C_Order', '1', 'N', 'N')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (1, 'Order', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (2, 'Grand Total', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (3, 'Updated', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (4, 'Updated By', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (100, 259, 'C_Order_ID', 13, 'Y', 'N', NULL, 1, 'Y', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (101, 259, 'GrandTotal', 12, 'N', 'Y', NULL, 2, 'N', 'N', NULL, 22, NULL, NULL, 'N', NULL, 'N', 'Y', 'Y', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (103, 259, 'Updated', 16, 'N', 'N', NULL, 3, 'N', 'N', NULL, 7, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (104, 259, 'UpdatedBy', 19, 'N', 'N', NULL, 4, 'N', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");

    DB.ExecuteUpdateEx("CREATE TABLE C_Order (C_Order_ID INTEGER, GrandTotal NUMERIC, Updated TEXT, UpdatedBy INTEGER)");
    DB.ExecuteUpdateEx("INSERT INTO C_Order (C_Order_ID, GrandTotal) VALUES (1000, 50)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Sequence VALUES ('C_Order', 1001, 900000, 1, 1, 'Y', 'Y', 'Y')");

    var ctx = Env.GetCtx();
    ctx[Env.AD_CLIENT_ID] = "0";
    ctx[Env.AD_USER_ID] = "77";

    var order = new TestOrder(ctx, 1000, null);
    Equal(50m, Convert.ToDecimal(order.Get_Value("GrandTotal"), CultureInfo.InvariantCulture));
    True(!order.IsNewRecord());
    True(!order.Is_Changed(), "a freshly loaded record has no changes");

    // Nothing changed: still a successful save, and no UPDATE is attempted.
    True(order.Save());
    Equal(50m, Convert.ToDecimal(DB.GetSQLValueBDEx(null, "SELECT GrandTotal FROM C_Order WHERE C_Order_ID = 1000"), CultureInfo.InvariantCulture));

    order.TrySet("GrandTotal", 75m);
    True(order.Is_Changed());
    True(order.Save(), "update should report success");
    True(!order.Is_Changed(), "changes are cleared after update");
    Equal(75m, Convert.ToDecimal(DB.GetSQLValueBDEx(null, "SELECT GrandTotal FROM C_Order WHERE C_Order_ID = 1000"), CultureInfo.InvariantCulture));

    // Updated/UpdatedBy are stamped from the context.
    Equal(77, DB.GetSQLValueEx(null, "SELECT UpdatedBy FROM C_Order WHERE C_Order_ID = 1000"));
    True(DB.GetSQLValueStringEx(null, "SELECT Updated FROM C_Order WHERE C_Order_ID = 1000") is not null);

    Env.ResetCtx();
});

// ---------------------------------------------------------------- MTable
Run("MTable loads a dictionary row and its flags", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    // AD_Table describes itself, so MTable can load its own metadata.
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (259, 'C_Order', '1', 'N', 'Y', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (300, 'V_Order', '1', 'Y', 'N', 'N', 'Y', 'U')");

    var element = 0;
    void Column(int id, string name, int referenceId, string isKey)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column VALUES (?, 100, ?, ?, 'N', 'Y', NULL, ?, ?, 'N', NULL, 30, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)",
            new object?[] { id, name, referenceId, element, isKey });
    }

    Column(1, "AD_Table_ID", 13, "Y");
    Column(2, "TableName", 10, "N");
    Column(3, "AccessLevel", 10, "N");
    Column(4, "IsView", 20, "N");
    Column(5, "IsChangeLog", 20, "N");
    Column(6, "IsDeleteable", 20, "N");
    Column(7, "IsSecurityEnabled", 20, "N");
    Column(8, "EntityType", 10, "N");

    var ctx = Env.GetCtx();

    Equal(259, Compiere.Model.MTable.GetTableID("C_Order"));
    // Java returns DB.getSQLValue's -1 for an unknown table name (and caches it).
    Equal(-1, Compiere.Model.MTable.GetTableID("Missing"));

    var order = Compiere.Model.MTable.Get(ctx, 259)!;
    Equal("C_Order", order.GetTableName());
    Equal("1", order.GetAccessLevel());
    True(order.IsChangeLog());
    True(order.IsDeleteable());
    True(!order.IsView());
    True(!order.IsSecurityEnabled());
    Equal("U", order.GetEntityType());
    Equal(259, order.GetID());

    // The PO metadata name and the dictionary row's own name are different things.
    Equal("AD_Table", order.Get_TableName());

    var view = Compiere.Model.MTable.Get(ctx, "V_Order")!;
    True(view.IsView());
    True(view.IsSecurityEnabled());
    True(!view.IsChangeLog());

    True(Compiere.Model.MTable.Get(ctx, "Missing") is null);

    Env.ResetCtx();
});

// ---------------------------------------------------------------- MColumn
Run("MColumn loads a dictionary column and its flags", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();
    Compiere.Model.MColumn.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    // AD_Table and AD_Column describe themselves.
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (101, 'AD_Column', '4', 'N', 'N', 'Y', 'N', 'U')");

    var element = 0;
    void AdTableColumn(int id, string name, int referenceId, string isKey, string? fieldName = null)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, 100, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, 'N', 'N', 'Y', 'N', 'Y')",
            new object?[] { id, name, fieldName ?? name, referenceId, element, isKey });
    }

    AdTableColumn(1, "AD_Table_ID", 13, "Y");
    AdTableColumn(2, "TableName", 10, "N");

    // AD_Column also describes itself, so MColumn can load through PO.
    void AdColumnOwn(int id, string name, int referenceId, string isKey)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, 101, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, 'N', 'N', 'Y', 'N', 'Y')",
            new object?[] { id, name, name, referenceId, element, isKey });
    }

    AdColumnOwn(200, "AD_Column_ID", 13, "Y");
    AdColumnOwn(201, "ColumnName", 10, "N");
    AdColumnOwn(202, "Name", 10, "N");
    AdColumnOwn(203, "AD_Reference_ID", 13, "N");
    AdColumnOwn(204, "FieldLength", 11, "N");
    AdColumnOwn(205, "IsMandatory", 20, "N");
    AdColumnOwn(206, "IsUpdateable", 20, "N");
    AdColumnOwn(207, "IsKey", 20, "N");
    AdColumnOwn(208, "IsParent", 20, "N");
    AdColumnOwn(209, "IsTranslated", 20, "N");
    AdColumnOwn(210, "IsEncrypted", 20, "N");
    AdColumnOwn(211, "IsAllowLogging", 20, "N");
    AdColumnOwn(212, "IsAllowCopy", 20, "N");
    AdColumnOwn(213, "ColumnSQL", 10, "N");
    AdColumnOwn(214, "DefaultValue", 10, "N");
    AdColumnOwn(215, "AD_Table_ID", 13, "N");
    AdColumnOwn(216, "AD_Reference_Value_ID", 13, "N");

    // AD_Column's own dictionary, and the C_Order columns we will read.
    AdTableColumn(10, "AD_Column_ID", 13, "Y", null);
    foreach (var (colId, colName, refId, keyFlag, mandatoryFlag, updateableFlag, fieldLen, encFlag, copyFlag, parentFlag) in new[]
             {
                 (100, "C_Order_ID", 13, "Y", "Y", "N", 10, "N", "N", "N"),
                 (101, "GrandTotal", 12, "N", "N", "Y", 22, "N", "Y", "N"),
                 (102, "Description", 10, "N", "N", "Y", 255, "N", "Y", "N"),
                 (103, "C_BPartner_ID", 19, "N", "Y", "Y", 10, "N", "Y", "Y")
             })
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, colName });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, 259, ?, ?, ?, ?, ?, ?, ?, ?, ?, 'N', ?, 'Y', ?, 'Y')",
            new object?[] { colId, colName, colName, refId, mandatoryFlag, updateableFlag, element, keyFlag, parentFlag, fieldLen, encFlag, copyFlag });
    }

    var ctx = Env.GetCtx();

    var total = Compiere.Model.MColumn.Get(ctx, 101);
    Equal("GrandTotal", total.GetColumnName());
    Equal(DisplayType.Amount, total.GetAD_Reference_ID());
    Equal(22, total.GetFieldLength());
    True(total.IsUpdateable());
    True(total.IsAllowCopy());
    True(!total.IsMandatory());
    True(!total.IsKey());
    True(!total.IsVirtualColumn());
    Equal(259, total.GetAD_Table_ID());

    var keyColumn = Compiere.Model.MColumn.Get(ctx, 100);
    True(keyColumn.IsKey());
    True(!keyColumn.IsUpdateable());

    var parentColumn = Compiere.Model.MColumn.Get(ctx, 103);
    True(parentColumn.IsParent());

    // Encrypted columns are flagged.
    Equal("Description", Compiere.Model.MColumn.GetColumnName(ctx, 102));
    // A missing column still has an ID (the requested one), so Java returns an empty name rather than null.
    Equal("", Compiere.Model.MColumn.GetColumnName(ctx, 999));

    // The cache returns the same instance.
    True(ReferenceEquals(total, Compiere.Model.MColumn.Get(ctx, 101)));

    Env.ResetCtx();
});

// ---------------------------------------------------------------- generated X_* classes
Run("Generated X_* classes exist for the whole dictionary", () =>
{
    var assembly = typeof(Adempiere.Core.Domains.Models.I_C_Order).Assembly;
    var classes = assembly.GetTypes()
        .Count(t => t.IsClass && t.Namespace == "Adempiere.Core.Domains.Models" && t.Name.StartsWith("X_", StringComparison.Ordinal));

    True(classes >= 1000, $"expected at least 1000 generated X_ classes, found {classes}");
    True(classes <= 1200, $"unexpected X_ class count {classes}");
});

Run("Generated X_C_Order loads and saves through the typed API", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Ini.SetClient(false);
    Ini.SetProperty(Ini.P_ADEMPIERESYS, false);

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsChangeLog TEXT, IsIgnoreMigration TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Sequence (Name TEXT, CurrentNext INTEGER, CurrentNextSys INTEGER, IncrementNo INTEGER, AD_Sequence_ID INTEGER, IsActive TEXT, IsTableID TEXT, IsAutoSequence TEXT)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (259, 'C_Order', '1', 'N', 'N')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (1, 'Order', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (2, 'Grand Total', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (3, 'Date Ordered', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (4, 'Document No', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (5, 'Updated', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (6, 'Updated By', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (100, 259, 'C_Order_ID', 13, 'Y', 'N', NULL, 1, 'Y', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (101, 259, 'GrandTotal', 12, 'N', 'N', NULL, 2, 'N', 'N', NULL, 22, NULL, NULL, 'N', NULL, 'N', 'Y', 'Y', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (102, 259, 'DateOrdered', 15, 'N', 'Y', NULL, 3, 'N', 'N', NULL, 7, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (103, 259, 'DocumentNo', 10, 'N', 'N', NULL, 4, 'N', 'N', NULL, 30, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (104, 259, 'Updated', 16, 'N', 'N', NULL, 5, 'N', 'N', NULL, 7, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column VALUES (105, 259, 'UpdatedBy', 19, 'N', 'N', NULL, 6, 'N', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");

    DB.ExecuteUpdateEx("CREATE TABLE C_Order (C_Order_ID INTEGER, GrandTotal NUMERIC, DateOrdered TEXT, DocumentNo TEXT, Updated TEXT, UpdatedBy INTEGER)");
    DB.ExecuteUpdateEx("INSERT INTO C_Order (C_Order_ID, GrandTotal, DateOrdered, DocumentNo) VALUES (555, 42.75, '2026-11-30', 'DOC-1')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Sequence VALUES ('C_Order', 900, 900000, 1, 1, 'Y', 'Y', 'Y')");

    var ctx = Env.GetCtx();
    ctx[Env.AD_CLIENT_ID] = "0";

    // Load through the generated typed properties.
    var order = new Adempiere.Core.Domains.Models.X_C_Order(ctx, 555);
    Equal(555, order.C_Order_ID);
    // GrandTotal and DocumentNo are calculated/read-only in the dictionary, so they only expose getters.
    Equal(42.75m, order.GrandTotal);
    Equal("DOC-1", order.DocumentNo);

    // Update through an updateable generated setter.
    order.DateOrdered = new DateTime(2026, 12, 1);
    True(order.Save());
    True(DB.GetSQLValueStringEx(null, "SELECT DateOrdered FROM C_Order WHERE C_Order_ID = 555")!.StartsWith("2026-12-01", StringComparison.Ordinal));

    // Insert through a generated setter and the sequence.
    var fresh = new Adempiere.Core.Domains.Models.X_C_Order(ctx, 0);
    True(fresh.IsNewRecord());
    fresh.DateOrdered = new DateTime(2026, 12, 2);
    True(fresh.Save());
    Equal(900, fresh.C_Order_ID);

    var reloaded = new Adempiere.Core.Domains.Models.X_C_Order(ctx, 900);
    Equal(new DateTime(2026, 12, 2), reloaded.DateOrdered!.Value.Date);

    Env.ResetCtx();
});

// ---------------------------------------------------------------- Query
Run("Query filters, orders, limits and counts", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (259, 'C_Order', '1', 'N', 'N', 'Y', 'N', 'U')");

    var element = 0;
    void Column(int tableId, int id, string name, int referenceId, string isKey)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, ?, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, 'N', 'N', 'Y', 'N', 'Y')",
            new object?[] { id, tableId, name, name, referenceId, element, isKey });
    }

    // AD_Table describes itself.
    Column(100, 1, "AD_Table_ID", 13, "Y");
    Column(100, 2, "TableName", 10, "N");

    // C_Order dictionary.
    Column(259, 100, "C_Order_ID", 13, "Y");
    Column(259, 101, "DocumentNo", 10, "N");
    Column(259, 102, "GrandTotal", 12, "N");
    Column(259, 103, "IsActive", 20, "N");
    Column(259, 104, "AD_Client_ID", 19, "N");

    DB.ExecuteUpdateEx("CREATE TABLE C_Order (C_Order_ID INTEGER, DocumentNo TEXT, GrandTotal NUMERIC, IsActive TEXT, AD_Client_ID INTEGER)");
    DB.ExecuteUpdateEx("INSERT INTO C_Order VALUES (1, 'DOC-1', 10, 'Y', 11)");
    DB.ExecuteUpdateEx("INSERT INTO C_Order VALUES (2, 'DOC-2', 20, 'Y', 11)");
    DB.ExecuteUpdateEx("INSERT INTO C_Order VALUES (3, 'DOC-3', 30, 'N', 11)");
    DB.ExecuteUpdateEx("INSERT INTO C_Order VALUES (4, 'DOC-4', 40, 'Y', 0)");

    var ctx = Env.GetCtx();
    ctx[Env.AD_CLIENT_ID] = "11";

    var table = Compiere.Model.MTable.Get(ctx, 259)!;


    // Parameterised where clause.
    var byNo = new Compiere.Model.Query(ctx, table, "DocumentNo=?", null).SetParameters("DOC-2");
    var found = byNo.First<Adempiere.Core.Domains.Models.X_C_Order>()!;
    Equal(2, found.C_Order_ID);
    Equal("DOC-2", found.DocumentNo);

    // Only active records.
    var active = new Compiere.Model.Query(ctx, table, null, null).SetOnlyActiveRecords(true);
    Equal(3, active.Count());
    Equal(3, active.List<Adempiere.Core.Domains.Models.X_C_Order>().Count);

    // Client filter: AD_Client_ID IN (0, 11) keeps all four.
    var client = new Compiere.Model.Query(ctx, table, null, null).SetClient_ID();
    Equal(4, client.Count());

    // Order and limit.
    var top = new Compiere.Model.Query(ctx, table, "IsActive='Y'", null)
        .SetOrderBy("C_Order_ID DESC")
        .SetLimit(2);
    // Active rows are 1, 2 and 4 (row 3 is inactive); DESC + LIMIT 2 yields 4 and 2.
    var list = top.List<Adempiere.Core.Domains.Models.X_C_Order>();
    Equal(2, list.Count);
    Equal(4, list[0].C_Order_ID);
    Equal(2, list[1].C_Order_ID);

    // No match.
    True(!new Compiere.Model.Query(ctx, table, "DocumentNo=?", null).SetParameters("none").Exists<Adempiere.Core.Domains.Models.X_C_Order>());

    Env.ResetCtx();
});

// ---------------------------------------------------------------- MOrg
Run("MOrg loads, caches and lists organizations", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();
    Compiere.Model.MOrg.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (155, 'AD_Org', '3', 'N', 'N', 'Y', 'N', 'U')");

    var element = 0;
    void Column(int tableId, int id, string name, int referenceId, string isKey)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, ?, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, 'N', 'N', 'Y', 'N', 'Y')",
            new object?[] { id, tableId, name, name, referenceId, element, isKey });
    }

    Column(100, 1, "AD_Table_ID", 13, "Y");
    Column(100, 2, "TableName", 10, "N");

    Column(155, 300, "AD_Org_ID", 13, "Y");
    Column(155, 301, "AD_Client_ID", 19, "N");
    Column(155, 302, "Value", 10, "N");
    Column(155, 303, "Name", 10, "N");
    Column(155, 304, "IsSummary", 20, "N");
    Column(155, 305, "IsActive", 20, "N");

    DB.ExecuteUpdateEx("CREATE TABLE AD_Org (AD_Org_ID INTEGER, AD_Client_ID INTEGER, Value TEXT, Name TEXT, IsSummary TEXT, IsActive TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Org VALUES (0, 11, '0', 'System', 'N', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Org VALUES (1, 11, 'HQ', 'Headquarters', 'N', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Org VALUES (2, 11, 'BR', 'Branch', 'Y', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Org VALUES (3, 11, 'OLD', 'Old Org', 'N', 'N')");

    DB.ExecuteUpdateEx("CREATE TABLE C_BPartner (C_BPartner_ID INTEGER, AD_OrgBP_ID INTEGER)");
    DB.ExecuteUpdateEx("INSERT INTO C_BPartner VALUES (5000, 2)");

    var ctx = Env.GetCtx();
    ctx[Env.AD_CLIENT_ID] = "11";

    var hq = Compiere.Model.MOrg.Get(ctx, 1);
    Equal("HQ", hq.Value);
    Equal("Headquarters", hq.Name);
    Equal("N", hq.IsSummary);
    Equal(1, hq.GetID());

    // Cached: the same instance comes back.
    True(ReferenceEquals(hq, Compiere.Model.MOrg.Get(ctx, 1)));

    // Active organizations of the client, ordered by Value: 0, BR, HQ.
    var orgs = Compiere.Model.MOrg.GetOfClient(hq);
    Equal(3, orgs.Length);
    Equal("0", orgs[0].Value);
    Equal("BR", orgs[1].Value);
    Equal("HQ", orgs[2].Value);

    // Linked business partner (C_BPartner.AD_OrgBP_ID).
    Equal(5000, Compiere.Model.MOrg.Get(ctx, 2).GetLinkedC_BPartner_ID(null));
    Equal(0, Compiere.Model.MOrg.Get(ctx, 1).GetLinkedC_BPartner_ID(null));

    // A new organization defaults to not being a summary.
    var fresh = new Compiere.Model.MOrg(ctx, 0);
    Equal("N", fresh.IsSummary);

    Env.ResetCtx();
});

// ---------------------------------------------------------------- PO hooks / MOrgInfo
Run("PO invokes beforeSave/afterSave around persistence", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();
    Ini.SetClient(false);
    Ini.SetProperty(Ini.P_ADEMPIERESYS, false);

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Sequence (Name TEXT, CurrentNext INTEGER, CurrentNextSys INTEGER, IncrementNo INTEGER, AD_Sequence_ID INTEGER, IsActive TEXT, IsTableID TEXT, IsAutoSequence TEXT)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (259, 'C_Order', '1', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (1, 'Order', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (2, 'Grand Total', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (100, 259, 'C_Order_ID', 13, 'Y', 'N', NULL, 1, 'Y', 'N', NULL, 10, NULL, NULL, 'N', NULL, 'N', 'Y', 'N', 'Y', NULL)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, AD_Reference_ID, IsMandatory, IsUpdateable, DefaultValue, AD_Element_ID, IsKey, IsParent, AD_Reference_Value_ID, FieldLength, ValueMin, ValueMax, IsTranslated, ColumnSQL, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive, AD_Val_Rule_ID) VALUES (101, 259, 'GrandTotal', 12, 'N', 'Y', NULL, 2, 'N', 'N', NULL, 22, NULL, NULL, 'N', NULL, 'N', 'Y', 'Y', 'Y', NULL)");
    DB.ExecuteUpdateEx("CREATE TABLE C_Order (C_Order_ID INTEGER, GrandTotal NUMERIC)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Sequence VALUES ('C_Order', 100, 900000, 1, 1, 'Y', 'Y', 'Y')");

    var ctx = Env.GetCtx();
    ctx[Env.AD_CLIENT_ID] = "0";

    var blocked = new HookedOrder(ctx) { BlockBeforeSave = true };
    True(!blocked.Save(), "beforeSave=false must abort the save");
    Equal("before:True", blocked.Trace);
    Equal(0, DB.GetSQLValueEx(null, "SELECT COUNT(*) FROM C_Order"));

    var order = new HookedOrder(ctx);
    order.TrySetGrandTotal(5m);
    True(order.Save());
    Equal("before:True|after:True", order.Trace);
    Equal(1, DB.GetSQLValueEx(null, "SELECT COUNT(*) FROM C_Order"));

    Env.ResetCtx();
});

Run("MOrgInfo loads organization details and MOrg exposes them", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();
    Compiere.Model.MOrg.ResetCache();
    Compiere.Model.MOrgInfo.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (155, 'AD_Org', '3', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (228, 'AD_OrgInfo', '3', 'N', 'N', 'Y', 'N', 'U')");

    var element = 0;
    void Column(int tableId, int id, string name, int referenceId, string isKey)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, ?, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, 'N', 'N', 'Y', 'N', 'Y')",
            new object?[] { id, tableId, name, name, referenceId, element, isKey });
    }

    Column(100, 1, "AD_Table_ID", 13, "Y");
    Column(100, 2, "TableName", 10, "N");

    Column(155, 300, "AD_Org_ID", 13, "Y");
    Column(155, 301, "AD_Client_ID", 19, "N");
    Column(155, 302, "Value", 10, "N");
    Column(155, 303, "Name", 10, "N");
    Column(155, 304, "IsSummary", 20, "N");

    Column(228, 400, "AD_OrgInfo_ID", 13, "Y");
    Column(228, 401, "AD_Org_ID", 19, "N");
    Column(228, 402, "DUNS", 10, "N");
    Column(228, 403, "TaxID", 10, "N");
    Column(228, 404, "UnidentifiedARDocType_ID", 19, "N");
    Column(228, 405, "UnidentifiedAPDocType_ID", 19, "N");

    DB.ExecuteUpdateEx("CREATE TABLE AD_Org (AD_Org_ID INTEGER, AD_Client_ID INTEGER, Value TEXT, Name TEXT, IsSummary TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Org VALUES (1, 11, 'HQ', 'Headquarters', 'N')");
    DB.ExecuteUpdateEx("CREATE TABLE AD_OrgInfo (AD_OrgInfo_ID INTEGER, AD_Org_ID INTEGER, DUNS TEXT, TaxID TEXT, UnidentifiedARDocType_ID INTEGER, UnidentifiedAPDocType_ID INTEGER)");
    DB.ExecuteUpdateEx("INSERT INTO AD_OrgInfo VALUES (1, 1, 'DUNS-1', 'TAX-1', 700, 701)");

    var ctx = Env.GetCtx();
    ctx[Env.AD_CLIENT_ID] = "11";

    var info = Compiere.Model.MOrg.Get(ctx, 1).GetInfo()!;
    Equal("DUNS-1", info.DUNS);
    Equal("TAX-1", info.TaxID);
    Equal(700, info.GetUnidentifiedDocumentType(true));
    Equal(701, info.GetUnidentifiedDocumentType(false));

    // Cached: same instance.
    True(ReferenceEquals(info, Compiere.Model.MOrgInfo.Get(ctx, 1)));

    Env.ResetCtx();
});

// ---------------------------------------------------------------- MClient
Run("MClient loads and resolves its language", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();
    Compiere.Model.MClient.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (112, 'AD_Client', '4', 'N', 'Y', 'N', 'N', 'U')");

    var element = 0;
    void Column(int tableId, int id, string name, int referenceId, string isKey)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, ?, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, 'N', 'N', 'Y', 'N', 'Y')",
            new object?[] { id, tableId, name, name, referenceId, element, isKey });
    }

    Column(100, 1, "AD_Table_ID", 13, "Y");
    Column(100, 2, "TableName", 10, "N");

    Column(112, 500, "AD_Client_ID", 13, "Y");
    Column(112, 501, "Name", 10, "N");
    Column(112, 502, "AD_Language", 19, "N");

    DB.ExecuteUpdateEx("CREATE TABLE AD_Client (AD_Client_ID INTEGER, Name TEXT, AD_Language TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Client VALUES (0, 'System', 'en_US')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Client VALUES (11, 'GardenWorld', 'de_DE')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Client VALUES (12, 'NoLanguage', NULL)");

    var ctx = Env.GetCtx();

    var garden = Compiere.Model.MClient.Get(ctx, 11);
    Equal("GardenWorld", garden.Name);
    Equal("de_DE", garden.GetAD_Language());
    Equal("de_DE", garden.GetLanguage().GetAD_Language());
    Equal("de-DE", garden.GetLocale().Name);

    // A client without a language falls back to the base language.
    Equal("en_US", Compiere.Model.MClient.Get(ctx, 12).GetAD_Language());
    Equal("en_US", Compiere.Model.MClient.Get(ctx, 12).GetLanguage().GetAD_Language());

    // Context lookup via #AD_Client_ID, and the cache.
    ctx[Env.AD_CLIENT_ID] = "11";
    True(ReferenceEquals(garden, Compiere.Model.MClient.Get(ctx)));

    // GetAll loads every client.
    Equal(3, Compiere.Model.MClient.GetAll(ctx).Length);

    // AD_Language is a TableDir in the dictionary but must surface as text (ADEMPIERE-101).
    Equal("String", typeof(Adempiere.Core.Domains.Models.X_AD_Client).GetProperty("AD_Language")!.PropertyType.Name);

    Env.ResetCtx();
});

// ---------------------------------------------------------------- MLanguage
Run("MLanguage resolves codes, locales and date patterns", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (111, 'AD_Language', '4', 'N', 'N', 'N', 'N', 'U')");

    var element = 0;
    void Column(int tableId, int id, string name, int referenceId, string isKey)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, ?, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, 'N', 'N', 'Y', 'N', 'Y')",
            new object?[] { id, tableId, name, name, referenceId, element, isKey });
    }

    Column(100, 1, "AD_Table_ID", 13, "Y");
    Column(100, 2, "TableName", 10, "N");

    Column(111, 600, "AD_Language_ID", 13, "Y");
    Column(111, 601, "AD_Language", 10, "N");
    Column(111, 602, "Name", 10, "N");
    Column(111, 603, "LanguageISO", 10, "N");
    Column(111, 604, "CountryCode", 10, "N");
    Column(111, 605, "DatePattern", 10, "N");
    Column(111, 606, "IsBaseLanguage", 20, "N");
    Column(111, 607, "IsSystemLanguage", 20, "N");
    Column(111, 608, "IsActive", 20, "N");

    DB.ExecuteUpdateEx("CREATE TABLE AD_Language (AD_Language_ID INTEGER, AD_Language TEXT, Name TEXT, LanguageISO TEXT, CountryCode TEXT, DatePattern TEXT, IsBaseLanguage TEXT, IsSystemLanguage TEXT, IsActive TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Language VALUES (1, 'en_US', 'English', 'en', 'US', NULL, 'Y', 'Y', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Language VALUES (2, 'de_DE', 'Deutsch', 'de', 'DE', 'dd.MM.yyyy', 'N', 'Y', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Language VALUES (3, 'de_AT', 'Deutsch (AT)', 'de', 'AT', NULL, 'N', 'N', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Language VALUES (4, 'fr_FR', 'Français', 'fr', 'FR', NULL, 'N', 'N', 'N')");

    var ctx = Env.GetCtx();

    var german = Compiere.Model.MLanguage.Get(ctx, "de_DE")!;
    Equal("Deutsch", german.Name);
    Equal("de_DE", german.GetAD_Language());
    Equal("de-DE", german.GetLocale().Name);
    Equal("dd.MM.yyyy", german.GetDateFormat().Pattern);

    // Lookup by Language object.
    Equal("en_US", Compiere.Model.MLanguage.Get(ctx, Language.GetLanguage("en_US"))!.GetAD_Language());

    // Variants sharing the ISO code.
    Equal(2, Compiere.Model.MLanguage.GetWithLanguage(ctx, "de").Length);

    // Maintainable languages: active, system, non-base → only de_DE.
    var maintain = Compiere.Model.MLanguage.GetMaintainLanguage(ctx);
    Equal(1, maintain.Length);
    Equal("de_DE", maintain[0].GetAD_Language());

    // Missing code yields null.
    True(Compiere.Model.MLanguage.Get(ctx, "xx_XX") is null);

    // maintain(false) walks AD_Table for *_Trl tables; with none present it reports zero rows.
    Equal(0, Compiere.Model.MLanguage.Get(ctx, "de_DE")!.Maintain(false));
    True(Compiere.Model.TranslationTable.IsActiveLanguages(true));

    // A language without a dictionary pattern falls back to the Language-derived format.
    Equal("MM/dd/yyyy", Compiere.Model.MLanguage.Get(ctx, "en_US")!.GetDateFormat().Pattern);

    Env.ResetCtx();
});

// ---------------------------------------------------------------- MCountry
Run("MCountry caches countries and resolves the default", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();
    Compiere.Model.MClient.ResetCache();
    Compiere.Model.MCountry.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (111, 'AD_Language', '4', 'N', 'N', 'N', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (112, 'AD_Client', '4', 'N', 'Y', 'N', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (170, 'C_Country', '4', 'N', 'N', 'N', 'N', 'U')");

    var element = 0;
    void Column(int tableId, int id, string name, int referenceId, string isKey)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, ?, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, 'N', 'N', 'Y', 'N', 'Y')",
            new object?[] { id, tableId, name, name, referenceId, element, isKey });
    }

    Column(100, 1, "AD_Table_ID", 13, "Y");
    Column(100, 2, "TableName", 10, "N");

    Column(111, 600, "AD_Language_ID", 13, "Y");
    Column(111, 601, "AD_Language", 10, "N");
    Column(111, 602, "Name", 10, "N");
    Column(111, 603, "LanguageISO", 10, "N");
    Column(111, 604, "CountryCode", 10, "N");
    Column(111, 605, "DatePattern", 10, "N");
    Column(111, 606, "IsBaseLanguage", 20, "N");
    Column(111, 607, "IsSystemLanguage", 20, "N");

    Column(112, 500, "AD_Client_ID", 13, "Y");
    Column(112, 501, "Name", 10, "N");
    Column(112, 502, "AD_Language", 19, "N");

    Column(170, 700, "C_Country_ID", 13, "Y");
    Column(170, 701, "Name", 10, "N");
    Column(170, 702, "CountryCode", 10, "N");
    Column(170, 703, "DisplaySequence", 10, "N");
    Column(170, 704, "DisplaySequenceLocal", 10, "N");
    Column(170, 705, "HasRegion", 20, "N");
    Column(170, 706, "HasPostal_Add", 20, "N");
    Column(170, 707, "IsAddressLinesLocalReverse", 20, "N");
    Column(170, 708, "IsAddressLinesReverse", 20, "N");
    Column(170, 709, "IsActive", 20, "N");

    DB.ExecuteUpdateEx("CREATE TABLE AD_Client (AD_Client_ID INTEGER, Name TEXT, AD_Language TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Client VALUES (11, 'GardenWorld', 'de_DE')");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Language (AD_Language_ID INTEGER, AD_Language TEXT, Name TEXT, LanguageISO TEXT, CountryCode TEXT, DatePattern TEXT, IsBaseLanguage TEXT, IsSystemLanguage TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO AD_Language VALUES (2, 'de_DE', 'Deutsch', 'de', 'DE', 'dd.MM.yyyy', 'N', 'Y')");
    DB.ExecuteUpdateEx("CREATE TABLE C_Country (C_Country_ID INTEGER, Name TEXT, CountryCode TEXT, DisplaySequence TEXT, DisplaySequenceLocal TEXT, HasRegion TEXT, HasPostal_Add TEXT, IsAddressLinesLocalReverse TEXT, IsAddressLinesReverse TEXT, IsActive TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO C_Country VALUES (100, 'United States', 'US', '@P@ @C@', NULL, 'Y', 'N', 'N', 'N', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO C_Country VALUES (101, 'Deutschland', 'DE', NULL, NULL, 'N', 'N', 'N', 'N', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO C_Country VALUES (102, 'Österreich', 'AT', NULL, NULL, 'N', 'N', 'N', 'N', 'Y')");

    var ctx = Env.GetCtx();
    ctx[Env.AD_CLIENT_ID] = "11";

var germany = Compiere.Model.MCountry.Get(ctx, 101)!;
    Equal("Deutschland", germany.Name);
    Equal("DE", germany.CountryCode);

    // Cached by id.
    True(ReferenceEquals(germany, Compiere.Model.MCountry.Get(ctx, 101)));

    // Lookup by ISO code (goes to the database).
    Equal("United States", Compiere.Model.MCountry.Get(ctx, "US")!.Name);

    // Default comes from the client language (de_DE -> DE).
    Equal("Deutschland", Compiere.Model.MCountry.GetDefault(ctx)!.Name);

    // All active countries, sorted by name.
    var all = Compiere.Model.MCountry.GetCountries(ctx);
    Equal(3, all.Length);
    Equal("Deutschland", all[0].Name);
    Equal("United States", all[1].Name);
    Equal("Österreich", all[2].Name);

    // Display sequence falls back to the default when empty.
    Equal(DefaultDisplaySequenceForTest, germany.GetDisplaySequence());
    Equal(DefaultDisplaySequenceForTest, germany.GetDisplaySequenceLocal());
    Equal("@P@ @C@", Compiere.Model.MCountry.Get(ctx, 100)!.GetDisplaySequence());

    // A new country gets the Java defaults.
    var fresh = new Compiere.Model.MCountry(ctx, 0);
    Equal("N", fresh.HasRegion);
    Equal(DefaultDisplaySequenceForTest, fresh.GetDisplaySequence());

    Env.ResetCtx();
});

// ---------------------------------------------------------------- MRegion / translations
Run("MRegion caches, sorts and validates against its country", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();
    Compiere.Model.MCountry.ResetCache();
    Compiere.Model.MRegion.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (164, 'C_Region', '4', 'N', 'N', 'N', 'N', 'U')");

    var element = 0;
    void Column(int tableId, int id, string name, int referenceId, string isKey)
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, ?, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, 'N', 'N', 'Y', 'N', 'Y')",
            new object?[] { id, tableId, name, name, referenceId, element, isKey });
    }

    Column(100, 1, "AD_Table_ID", 13, "Y");
    Column(100, 2, "TableName", 10, "N");

    Column(164, 800, "C_Region_ID", 13, "Y");
    Column(164, 801, "C_Country_ID", 19, "N");
    Column(164, 802, "Name", 10, "N");
    Column(164, 803, "IsDefault", 20, "N");
    Column(164, 804, "IsActive", 20, "N");

    // C_Country is needed by the parent constructor.
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (170, 'C_Country', '4', 'N', 'N', 'N', 'N', 'U')");
    Column(170, 700, "C_Country_ID", 13, "Y");
    Column(170, 701, "Name", 10, "N");
    Column(170, 702, "CountryCode", 10, "N");
    Column(170, 703, "HasRegion", 20, "N");

    DB.ExecuteUpdateEx("CREATE TABLE C_Country (C_Country_ID INTEGER, Name TEXT, CountryCode TEXT, HasRegion TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO C_Country VALUES (101, 'Germany', 'DE', 'Y')");
    DB.ExecuteUpdateEx("CREATE TABLE C_Region (C_Region_ID INTEGER, C_Country_ID INTEGER, Name TEXT, IsDefault TEXT, IsActive TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO C_Region VALUES (1, 101, 'Bayern', 'N', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO C_Region VALUES (2, 101, 'Berlin', 'Y', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO C_Region VALUES (3, 100, 'California', 'N', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO C_Region VALUES (4, 101, 'Inactive', 'N', 'N')");

    var ctx = Env.GetCtx();

    var berlin = Compiere.Model.MRegion.Get(ctx, 2)!;
    Equal("Berlin", berlin.Name);
    Equal("Berlin", berlin.ToString());

    // Default region from the IsDefault flag.
    Equal("Berlin", Compiere.Model.MRegion.GetDefault(ctx)!.Name);

    // All active regions, sorted by name.
    var all = Compiere.Model.MRegion.GetRegions(ctx);
    Equal(3, all.Length);
    Equal("Bayern", all[0].Name);
    Equal("Berlin", all[1].Name);
    Equal("California", all[2].Name);

    // Regions of one country.
    var german = Compiere.Model.MRegion.GetRegions(ctx, 101);
    Equal(2, german.Length);
    Equal("Bayern", german[0].Name);

    // A new region takes its country from the parent.
    var country = new Compiere.Model.MCountry(ctx, 101, null);
    var fresh = new Compiere.Model.MRegion(country, "Sachsen");
    Equal(101, fresh.C_Country_ID);
    Equal("Sachsen", fresh.Name);

    Env.ResetCtx();
});

Run("MCountry translates its name and validates regions", () =>
{
    ConfigureSqlite();
    Compiere.Model.POInfo.ResetPOInfoColumnList();
    Compiere.Model.MTable.ResetCache();
    Compiere.Model.MClient.ResetCache();
    Compiere.Model.MCountry.ResetCache();
    Compiere.Model.MRegion.ResetCache();

    DB.ExecuteUpdateEx("CREATE TABLE AD_Table (AD_Table_ID INTEGER, TableName TEXT, AccessLevel TEXT, IsView TEXT, IsChangeLog TEXT, IsDeleteable TEXT, IsSecurityEnabled TEXT, EntityType TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Column (AD_Column_ID INTEGER, AD_Table_ID INTEGER, ColumnName TEXT, Name TEXT, AD_Reference_ID INTEGER, IsMandatory TEXT, IsUpdateable TEXT, DefaultValue TEXT, AD_Element_ID INTEGER, IsKey TEXT, IsParent TEXT, AD_Reference_Value_ID INTEGER, FieldLength INTEGER, ValueMin TEXT, ValueMax TEXT, IsTranslated TEXT, ColumnSQL TEXT, IsEncrypted TEXT, IsAllowLogging TEXT, IsAllowCopy TEXT, IsActive TEXT, AD_Val_Rule_ID INTEGER)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Element (AD_Element_ID INTEGER, Name TEXT, Description TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Val_Rule (AD_Val_Rule_ID INTEGER, Code TEXT)");
    DB.ExecuteUpdateEx("CREATE TABLE AD_Ref_Table (AD_Reference_ID INTEGER, AD_Key INTEGER)");

    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (100, 'AD_Table', '4', 'N', 'N', 'Y', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (164, 'C_Region', '4', 'N', 'N', 'N', 'N', 'U')");
    DB.ExecuteUpdateEx("INSERT INTO AD_Table VALUES (170, 'C_Country', '4', 'N', 'N', 'N', 'N', 'U')");

    var element = 0;
    void Column(int tableId, int id, string name, int referenceId, string isKey, string translated = "N")
    {
        element++;
        DB.ExecuteUpdateEx("INSERT INTO AD_Element VALUES (?, ?, NULL)", new object?[] { element, name });
        DB.ExecuteUpdateEx(
            "INSERT INTO AD_Column (AD_Column_ID, AD_Table_ID, ColumnName, Name, AD_Reference_ID, IsMandatory, IsUpdateable, AD_Element_ID, IsKey, IsParent, FieldLength, IsTranslated, IsEncrypted, IsAllowLogging, IsAllowCopy, IsActive) " +
            "VALUES (?, ?, ?, ?, ?, 'N', 'Y', ?, ?, 'N', 30, ?, 'N', 'Y', 'N', 'Y')",
            new object?[] { id, tableId, name, name, referenceId, element, isKey, translated });
    }

    Column(100, 1, "AD_Table_ID", 13, "Y");
    Column(100, 2, "TableName", 10, "N");

    Column(164, 800, "C_Region_ID", 13, "Y");
    Column(164, 801, "C_Country_ID", 19, "N");
    Column(164, 802, "Name", 10, "N");
    Column(164, 803, "IsDefault", 20, "N");

    Column(170, 700, "C_Country_ID", 13, "Y");
    Column(170, 701, "Name", 10, "N", "Y");
    Column(170, 702, "CountryCode", 10, "N");
    Column(170, 703, "HasRegion", 20, "N");
    Column(170, 704, "DisplaySequence", 10, "N");
    Column(170, 705, "DisplaySequenceLocal", 10, "N");
    Column(170, 706, "IsActive", 20, "N");

    DB.ExecuteUpdateEx("CREATE TABLE C_Country (C_Country_ID INTEGER, Name TEXT, CountryCode TEXT, HasRegion TEXT, DisplaySequence TEXT, DisplaySequenceLocal TEXT, IsActive TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO C_Country VALUES (101, 'Germany', 'DE', 'Y', NULL, NULL, 'Y')");
    DB.ExecuteUpdateEx("CREATE TABLE C_Country_Trl (C_Country_ID INTEGER, AD_Language TEXT, Name TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO C_Country_Trl VALUES (101, 'de_DE', 'Deutschland')");
    DB.ExecuteUpdateEx("CREATE TABLE C_Region (C_Region_ID INTEGER, C_Country_ID INTEGER, Name TEXT, IsDefault TEXT, IsActive TEXT)");
    DB.ExecuteUpdateEx("INSERT INTO C_Region VALUES (1, 101, 'Bayern', 'N', 'Y')");
    DB.ExecuteUpdateEx("INSERT INTO C_Region VALUES (2, 100, 'California', 'N', 'Y')");

    var ctx = Env.GetCtx();
    ctx[Env.LANGUAGE] = "de_DE";

    var germany = new Compiere.Model.MCountry(ctx, 101, null);
    Equal("Deutschland", germany.Get_Translation("Name", "de_DE"));
    // Translated name from C_Country_Trl, and toString uses it.
    Equal("Deutschland", germany.GetTrlName("de_DE"));
    Equal("Deutschland", germany.GetTrlName("de_DE"));
    Equal("Deutschland", germany.ToString());
    // Region validity: only regions of this country, and only when the country has regions.
    True(germany.IsValidRegion(1));
    True(!germany.IsValidRegion(2), "California belongs to another country");
    True(!germany.IsValidRegion(0));

    Env.ResetCtx();
});

// ---------------------------------------------------------------- Database and transactions (SQLite in-memory)
Run("DB requires a configured connection provider",
    () =>
    {
        DB.ResetConnectionProvider();
        Throws<InvalidOperationException>(() => DB.GetConnectionRW());
    });

Run("DB provider opens and classifies a connection",
    () =>
    {
        ConfigureSqlite();
        True(DB.IsConfigured);
        True(DB.IsConnected(), "IsConnected failed for: " + DB.GetDatabaseInfo());
        True(!DB.IsPostgreSQL() && !DB.IsOracle());
        True(DB.GetDatabaseInfo().Contains("SQLite", StringComparison.OrdinalIgnoreCase));
    });

Run("DB executes parameterized updates and scalar queries",
    () =>
    {
        ConfigureSqlite();
        Equal(0, DB.ExecuteUpdateEx("CREATE TABLE sample (id INTEGER PRIMARY KEY, value TEXT, amount NUMERIC)"));
        Equal(1, DB.ExecuteUpdateEx(
            "INSERT INTO sample(id, value, amount) VALUES(?, ?, ?)",
            new object?[] { 1, "it's ? a question", 12.50m }));
        Equal(1, DB.GetSQLValueEx(null, "SELECT id FROM sample WHERE value = ?", "it's ? a question"));
        Equal("it's ? a question", DB.GetSQLValueStringEx(null, "SELECT value FROM sample WHERE id = ?", 1));
        Equal(12.5m, DB.GetSQLValueBDEx(null, "SELECT amount FROM sample WHERE id = ?", 1));
    });

Run("SQL binder skips quoted strings and comments",
    () =>
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var command = connection.CreateCommand();
        var sql = "SELECT '?' AS a, \"?\" AS b, `?` AS c, [?] AS d, ? AS value -- ?\\n/* ? */";
        Equal("SELECT '?' AS a, \"?\" AS b, `?` AS c, [?] AS d, @p0 AS value -- ?\\n/* ? */",
            SqlParameterBinder.Bind(command, sql, new object?[] { 3 }));
        Equal(1, command.Parameters.Count);
        Equal(3, ((SqliteParameter)command.Parameters[0]!).Value);
    });

Run("SQL binder rejects placeholder count mismatches",
    () =>
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var command = connection.CreateCommand();
        Throws<ArgumentException>(() => SqlParameterBinder.Bind(command, "SELECT ?", Array.Empty<object?>()));
        Throws<ArgumentException>(() => SqlParameterBinder.Bind(command, "SELECT ?", new object?[] { 1, 2 }));
    });

Run("Trx commit persists and rollback discards changes",
    () =>
    {
        ConfigureSqlite();
        DB.ExecuteUpdateEx("CREATE TABLE trx_test (value INTEGER)");
        var commitName = DB.CreateTrxName("check_commit");
        var commitTrx = Trx.Get(commitName)!;
        DB.ExecuteUpdateEx("INSERT INTO trx_test(value) VALUES(?)", new object?[] { 11 }, commitName);
        True(commitTrx.IsActive);
        True(commitTrx.Commit(throwException: true));
        Equal(11, DB.GetSQLValueEx(null, "SELECT value FROM trx_test"));
        commitTrx.Close();

        var rollbackName = DB.CreateTrxName("check_rollback");
        var rollbackTrx = Trx.Get(rollbackName)!;
        DB.ExecuteUpdateEx("INSERT INTO trx_test(value) VALUES(?)", new object?[] { 12 }, rollbackName);
        True(rollbackTrx.Rollback(throwException: true));
        Equal(1, DB.GetSQLValueEx(null, "SELECT COUNT(*) FROM trx_test"));
        rollbackTrx.Close();
    });

Run("Trx.Run commits success and rolls back callback failure",
    () =>
    {
        ConfigureSqlite();
        DB.ExecuteUpdateEx("CREATE TABLE trx_run (value INTEGER)");
        Trx.Run(name => DB.ExecuteUpdateEx("INSERT INTO trx_run(value) VALUES(?)", new object?[] { 1 }, name));
        Equal(1, DB.GetSQLValueEx(null, "SELECT COUNT(*) FROM trx_run"));
        Throws<AdempiereException>(() => Trx.Run(name =>
        {
            DB.ExecuteUpdateEx("INSERT INTO trx_run(value) VALUES(?)", new object?[] { 2 }, name);
            throw new ApplicationException("abort");
        }));
        Equal(1, DB.GetSQLValueEx(null, "SELECT COUNT(*) FROM trx_run"));
    });

Run("Trx.Run existing transaction rolls back only to savepoint",
    () =>
    {
        ConfigureSqlite();
        DB.ExecuteUpdateEx("CREATE TABLE trx_savepoint (value INTEGER)");
        var name = DB.CreateTrxName("check_savepoint");
        var trx = Trx.Get(name)!;
        DB.ExecuteUpdateEx("INSERT INTO trx_savepoint(value) VALUES(?)", new object?[] { 1 }, name);
        Throws<AdempiereException>(() => Trx.Run(name, trxName =>
        {
            DB.ExecuteUpdateEx("INSERT INTO trx_savepoint(value) VALUES(?)", new object?[] { 2 }, trxName);
            throw new ApplicationException("abort inner scope");
        }));
        Equal(1, DB.GetSQLValueEx(name, "SELECT COUNT(*) FROM trx_savepoint"));
        True(trx.Commit(throwException: true));
        trx.Close();
        Equal(1, DB.GetSQLValueEx(null, "SELECT COUNT(*) FROM trx_savepoint"));
    });

Run("DB wraps SQL errors with SQL text and preserves causes",
    () =>
    {
        ConfigureSqlite();
        var exception = Throws<DBException>(() => DB.ExecuteUpdateEx("INSERT INTO missing_table VALUES(?)", new object?[] { 1 }));
        True(exception.Message.Contains("INSERT INTO missing_table", StringComparison.Ordinal));
        True(exception.InnerException is not null);
    });

// ---------------------------------------------------------------- PostgreSQL CConnection mapping
Run("PostgreSQL configuration defaults match the supplied CConnection record",
    () =>
    {
        var config = new AdempierePostgresConfiguration();
        Equal("server", config.Host);
        Equal(5432, config.Port);
        Equal("xe", config.Database);
        Equal("adempiere", config.Username);
        Equal("", config.Password, "Password must default to empty rather than a committed secret");
    });

Run("PostgreSQL configuration installs the provider without connecting",
    () =>
    {
        try
        {
            var provider = new AdempierePostgresConfiguration { Password = "not-committed" }.Configure();
            True(provider is ConnectionProvider);
            True(DB.IsConfigured);
            True(DB.IsPostgreSQL());
            True(!DB.IsOracle());
            True(DB.GetDatabaseInfo().Contains("PostgreSql", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            DB.ResetConnectionProvider();
        }
    });

Run("PostgreSQL configuration validates port and host",
    () =>
    {
        Throws<ArgumentOutOfRangeException>(
            () => new AdempierePostgresConfiguration { Port = 0 }.Configure());
        Throws<ArgumentException>(
            () => new AdempierePostgresConfiguration { Host = " " }.Configure());
    });

Run("PostgreSQL configuration reads ADempiere environment overrides",
    () =>
    {
        var names = new[]
        {
            "ADEMPIERE_DB_HOST", "ADEMPIERE_DB_PORT", "ADEMPIERE_DB_NAME",
            "ADEMPIERE_DB_USER", "ADEMPIERE_DB_PASSWORD", "ADEMPIERE_DB_TIMEOUT"
        };
        var saved = names.ToDictionary(n => n, Environment.GetEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable("ADEMPIERE_DB_HOST", "server");
            Environment.SetEnvironmentVariable("ADEMPIERE_DB_PORT", "5432");
            Environment.SetEnvironmentVariable("ADEMPIERE_DB_NAME", "xe");
            Environment.SetEnvironmentVariable("ADEMPIERE_DB_USER", "adempiere");
            Environment.SetEnvironmentVariable("ADEMPIERE_DB_PASSWORD", "from-env");
            Environment.SetEnvironmentVariable("ADEMPIERE_DB_TIMEOUT", "30");

            var config = AdempierePostgresConfiguration.FromEnvironment();
            Equal("server", config.Host);
            Equal(5432, config.Port);
            Equal("xe", config.Database);
            Equal("adempiere", config.Username);
            Equal("from-env", config.Password);
            Equal(30, config.TimeoutSeconds);
        }
        finally
        {
            foreach (var (name, value) in saved)
            {
                Environment.SetEnvironmentVariable(name, value);
            }
        }
    });

Run("CLogger save and retrieve is context scoped",
    () =>
    {
        Env.ResetCtx();
        var logger = CLogger.GetCLogger("check.logger");
        logger.SaveError("Key", "text", issueError: false);
        Equal("text", CLogger.RetrieveError()!.Name);
        Equal(null, CLogger.RetrieveError());
        Env.ResetCtx();
    });

Run("CCache expires on access and honors veto listeners",
    () =>
    {
        var cache = new CCache<string, int>("check", 4, expireMinutes: 1);
        cache.Put("a", 1);
        Equal(1, cache.Get("a"));
        var listener = new VetoCacheReset();
        cache.AddVetoableChangeListener(listener);
        Equal(1, cache.Reset());
        Equal(1, cache.Get("a"));
        cache.RemoveVetoableChangeListener(listener);
        Equal(1, cache.Reset());
        Equal(0, cache.Get("a"));
    });

// ---------------------------------------------------------------- ILoggable
Run("ConsoleLoggable writes to its writer",
    () =>
    {
        var writer = new StringWriter();
        new ConsoleLoggable(writer).AddLog("hello");
        True(writer.ToString().Contains("hello", StringComparison.Ordinal));
    });

Run("NullLoggable discards messages", () => NullLoggable.Instance.AddLog("gone"));

// ---------------------------------------------------------------- ColumnInfo
Run("ColumnInfo strips the header mnemonic and tracks the key-pair SQL",
    () =>
    {
        var column = new Compiere.MiniGrid.ColumnInfo("&Name", "c.Name", typeof(string));
        Equal("Name", column.GetColHeader());
        True(column.IsReadOnly());
        True(!column.IsKeyPairCol());
        column.SetKeyPairColSQL("c.C_BPartner_ID");
        True(column.IsKeyPairCol());
        Equal("c.C_BPartner_ID", column.GetKeyPairColSQL());
        column.SetColWidth(120);
        Equal(120, column.GetColWidth());
    });

// ---------------------------------------------------------------- CLogFilter
Run("CLogFilter keeps warnings and drops framework loggers",
    () =>
    {
        var filter = CLogFilter.Get();
        True(ReferenceEquals(filter, CLogFilter.Get()));
        True(filter.IsLoggable(LogLevel.Warning, "sun.misc.Unsafe", "java.awt.Frame"));
        True(filter.IsLoggable(LogLevel.Info, "Compiere.Model.PO", "Compiere.Model.PO"));
        True(!filter.IsLoggable(LogLevel.Info, "sun.misc.Unsafe", "Compiere.Model.PO"));
        True(!filter.IsLoggable(LogLevel.Info, "Compiere.Model.PO", "javax.swing.JFrame"));
    });

// ---------------------------------------------------------------- DocTax
Run("DocTax computes included-tax difference and AP account type",
    () =>
    {
        var tax = new Compiere.Model.DocTax(7, "VAT 10%", 10m, 100m, 50m, true);
        Equal(7, tax.GetC_Tax_ID());
        Equal("VAT 10%", tax.GetName());
        Equal(50m, tax.GetAmount());
        Equal(0m, tax.GetIncludedTax());
        Equal(50m, tax.GetIncludedTaxDifference()!.Value);
        tax.AddIncludedTax(20m);
        Equal(20m, tax.GetIncludedTax());
        Equal(30m, tax.GetIncludedTaxDifference()!.Value);
        True(tax.IsIncludedTaxDifference());
        Equal(Compiere.Model.DocTax.ACCTTYPE_TaxExpense, tax.GetAPTaxType());
        True(tax.IsSalesTax());
        True(tax.ToString().Contains("VAT 10%", StringComparison.Ordinal));
        // Upstream bug preserved: the constructor never assigns taxBaseAmt.
        True(tax.GetTaxBaseAmt() is null);
    });

// ---------------------------------------------------------------- MRule
Run("MRule converts window and global context keys",
    () =>
    {
        Equal("W_AD_Org_ID", Compiere.Model.MRule.ConvertKey("5|AD_Org_ID", 5));
        Equal("G_AD_Client_ID", Compiere.Model.MRule.ConvertKey("#AD_Client_ID", 0));
        Equal("P_Value", Compiere.Model.MRule.ConvertKey("P_Value", 0));
        Equal("A_B_C", Compiere.Model.MRule.ConvertKey("A#B#C", 0));
        Equal("W_A_B", Compiere.Model.MRule.ConvertKey("7|A|B", 7));
    });

// ---------------------------------------------------------------- ModelValidator constants
Run("ModelValidator exposes the Java event and timing constants",
    () =>
    {
        Equal(1, Compiere.Util.ModelValidator.TYPE_BEFORE_NEW);
        Equal(4, Compiere.Util.ModelValidator.TYPE_AFTER_NEW);
        Equal(9, Compiere.Util.ModelValidator.TYPE_BEFORE_DELETE_REPLICATION);
        Equal(16, Compiere.Util.ModelValidator.TIMING_AFTER_POST);
        Equal("TBN", Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeNew);
        Equal("DAPO", Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPost);
        Equal("DBPR", Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePrepare);
    });

// ---------------------------------------------------------------- Postcode
Run("Postcode stores the address fields",
    () =>
    {
        var postcode = new Compiere.Util.Postcode();
        Equal(1, postcode.Size());
        postcode.SetStreet1("1 High Street");
        postcode.SetCity("London");
        postcode.SetPostcode("EC1A 1BB");
        postcode.SetCountry("United Kingdom");
        postcode.SetCountryCode("GB");
        postcode.SetTradCounty("Middlesex");
        postcode.SetLonLocation("Central");
        Equal("1 High Street", postcode.GetStreet1());
        Equal("London", postcode.GetCity());
        Equal("EC1A 1BB", postcode.GetPostcode());
        Equal("GB", postcode.GetCountryCode());
        Equal("Middlesex", postcode.GetTradCounty());
        Equal("Central", postcode.GetLonLocation());
    });
// ---------------------------------------------------------------- acct/report constants
Run("MAcctSchema exposes the Java costing and tax constants",
    () =>
    {
        Equal("S", Compiere.Model.Acct.Core.MAcctSchema.COSTINGMETHOD_StandardCosting);
        Equal("A", Compiere.Model.Acct.Core.MAcctSchema.COSTINGMETHOD_AveragePO);
        Equal("B", Compiere.Model.Acct.Core.MAcctSchema.COSTINGLEVEL_BatchLot);
        Equal("UN", Compiere.Model.Acct.Core.MAcctSchema.GAAP_InternationalGAAP);
        Equal("C", Compiere.Model.Acct.Core.MAcctSchema.COMMITMENTTYPE_POCommitmentOnly);
        Equal("B", Compiere.Model.Acct.Core.MAcctSchema.TAXCORRECTIONTYPE_Write_OffAndDiscount);
        Equal(122, Compiere.Model.Acct.Core.MAcctSchema.COSTINGMETHOD_AD_Reference_ID);
    });

Run("MAcctSchemaElement and MReportSource share the element-type codes",
    () =>
    {
        Equal("AC", Compiere.Model.Acct.Core.MAcctSchemaElement.ELEMENTTYPE_Account);
        Equal("OO", Compiere.Model.Acct.Core.MAcctSchemaElement.ELEMENTTYPE_Organization);
        Equal("SR", Compiere.Model.Acct.Core.MAcctSchemaElement.ELEMENTTYPE_SalesRegion);
        Equal("AD_Org_ID", Compiere.Model.Acct.Core.MAcctSchemaElement.GetColumnName(
            Compiere.Model.Acct.Core.MAcctSchemaElement.ELEMENTTYPE_Organization));
        Equal("Account_ID", Compiere.Model.Acct.Core.MAcctSchemaElement.GetColumnName(
            Compiere.Model.Acct.Core.MAcctSchemaElement.ELEMENTTYPE_Account));
        Equal("CO", Compiere.Model.MReportSource.ELEMENTTYPE_Combination);
        Equal("U4", Compiere.Model.MReportSource.ELEMENTTYPE_UserList4);
        True(Compiere.Model.Acct.Core.MAcctSchemaElement.GetValueQuery(
            Compiere.Model.Acct.Core.MAcctSchemaElement.ELEMENTTYPE_UserElement1) is null);
    });

Run("MReportColumn and MReportLine expose the period and amount-type codes",
    () =>
    {
        Equal("B", Compiere.Model.MReportColumn.PAAMOUNTTYPE_BalanceExpectedSign);
        Equal("R", Compiere.Model.MReportColumn.PAAMOUNTTYPE_QuantityAccountedSign);
        Equal("P", Compiere.Model.MReportColumn.PAPERIODTYPE_Period);
        Equal("C", Compiere.Model.MReportColumn.COLUMNTYPE_Calculation);
        Equal("R", Compiere.Model.MReportColumn.CALCULATIONTYPE_AddRangeOp1ToOp2);
        Equal("S", Compiere.Model.MReportLine.LINETYPE_SegmentValue);
        Equal("C", Compiere.Model.MReportLine.LINETYPE_Calculation);
        Equal("B", Compiere.Model.MReportLine.POSTINGTYPE_Budget);
        Equal("d_D", Compiere.Model.MReportLine.UNDERLINESTROKETYPE_DoubleDashed);
        Equal("Y", Compiere.Model.MReportLine.PAPERIODTYPE_Year);
    });

Run("MPrintFormatItem keeps the print-format type codes",
    () =>
    {
        Equal("F", Compiere.Print.MPrintFormatItem.PRINTFORMATTYPE_Field);
        Equal("P", Compiere.Print.MPrintFormatItem.PRINTFORMATTYPE_PrintFormat);
        Equal("I", Compiere.Print.MPrintFormatItem.PRINTFORMATTYPE_Image);
        Equal("L", Compiere.Print.MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft);
        Equal("T", Compiere.Print.MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight);
        Equal("B", Compiere.Print.MPrintFormatItem.FIELDALIGNMENTTYPE_Block);
    });
// ---------------------------------------------------------------- Lookup base
Run("Lookup keeps data, selection and pair helpers consistent",
    () =>
    {
        var lookup = new TestLookup(DisplayType.StringType, 7);
        Equal(0, lookup.GetSize());
        lookup.Put(1, "One");
        lookup.Put(2, "Two");
        Equal(2, lookup.GetSize());
        True(lookup.GetElementAt(0) is KeyNamePair);
        // first element becomes selected automatically
        True(lookup.GetSelectedItem() is KeyNamePair);
        Equal("One", lookup.GetDisplay(new KeyNamePair(1, "One")));
        True(lookup.ContainsKey(2));
        True(!lookup.ContainsKey(9));
        // unknown selection is rejected and clears the selection
        lookup.SetSelectedItem(new KeyNamePair(99, "Nope"));
        True(lookup.GetSelectedItem() is null);
        // selecting a contained element works
        var second = lookup.GetElementAt(1);
        lookup.SetSelectedItem(second);
        True(ReferenceEquals(second, lookup.GetSelectedItem()));
        Equal(1, lookup.GetIndexOf(second));
        // removing the selected element shifts selection to the previous one
        lookup.RemoveElementAt(1);
        Equal(1, lookup.GetSize());
        True(ReferenceEquals(lookup.GetElementAt(0), lookup.GetSelectedItem()));
        lookup.RemoveAllElements();
        Equal(0, lookup.GetSize());
        True(!lookup.IsLoaded());
    });

Run("Lookup FillComboBox saves and restores temporary data",
    () =>
    {
        var lookup = new TestLookup(DisplayType.StringType, 0);
        lookup.Put("A", "Alpha");
        lookup.Put("B", "Beta");
        Equal(2, lookup.GetSize());
        // temporary fill replaces data but keeps the old snapshot
        lookup.FillComboBox(false, false, false, true);
        Equal(1, lookup.GetSize());
        True(lookup.IsLoaded());
        // restore brings the two original values back
        lookup.FillComboBox(true);
        Equal(2, lookup.GetSize());
        Equal("A", ((ValueNamePair)lookup.GetElementAt(0)!).GetID());
        lookup.FillComboBox(false, false, false, false);
        Equal(1, lookup.GetSize());
        lookup.Dispose();
    });
Run("ExtensionFileFilter accepts the configured extension and completes file names",
    () =>
    {
        var filter = new ExtensionFileFilter("csv", "CSV files");
        Equal("CSV files", filter.GetDescription());
        Equal("csv", filter.GetExtension());
        // matching extension, case-insensitive
        True(filter.Accept(new FileInfo(Path.Combine(Path.GetTempPath(), "report.CSV"))));
        False(filter.Accept(new FileInfo(Path.Combine(Path.GetTempPath(), "report.txt"))));
        // names without a dot are rejected
        False(filter.Accept(new FileInfo(Path.Combine(Path.GetTempPath(), "nodot"))));
        // directories are always accepted
        True(filter.Accept(new FileInfo(Path.GetTempPath())));
        // a dot-less name gets the filter extension appended
        var completed = ExtensionFileFilter.GetFile(
            new FileInfo(Path.Combine(Path.GetTempPath(), "Adempiere")), filter);
        Equal(Path.Combine(Path.GetTempPath(), "Adempiere") + ".csv", completed.FullName);
        // an already-correct extension is kept
        var kept = new FileInfo(Path.Combine(Path.GetTempPath(), "keep.csv"));
        Equal(kept.FullName, ExtensionFileFilter.GetFile(kept, filter).FullName);
    });

Run("HtmlCode renders its elements in insertion order and replaces keys",
    () =>
    {
        var code = new HtmlCode();
        code.AddElement("a", "<b>one</b>");
        code.AddElement("b", "<i>two</i>");
        Equal("<b>one</b><i>two</i>", code.ToString());
        // same key replaces in place
        code.AddElement("a", "<b>ONE</b>");
        Equal("<b>ONE</b><i>two</i>", code.ToString());
        // removing a key drops only that element
        code.RemoveElement("b");
        Equal("<b>ONE</b>", code.ToString());
    });
Run("PdfWriter emits a valid single-page PDF from the recorded print surface",
    () =>
    {
        var page = new Compiere.Print.Pdf.PdfPage(595f, 842f);
        var surface = new Compiere.Print.Pdf.PdfPrintSurface(page);
        surface.SetColor(new Rgb(0, 0, 0));
        surface.SetFont(new FontSpec("Helvetica", FontSpec.PLAIN, 10));
        surface.DrawString("Report (test)", 50f, 60f);
        surface.DrawLine(50, 70, 300, 70);
        surface.FillRect(50, 80, 100, 20);
        var bytes = Compiere.Print.Pdf.PdfWriter.ToArray([page]);
        var text = System.Text.Encoding.Latin1.GetString(bytes);
        True(text.StartsWith("%PDF-1.7", StringComparison.Ordinal));
        True(text.TrimEnd().EndsWith("%%EOF", StringComparison.Ordinal));
        True(text.Contains("/Type /Page", StringComparison.Ordinal));
        True(text.Contains("/Count 1", StringComparison.Ordinal));
        True(text.Contains("startxref", StringComparison.Ordinal));
        True(text.Contains("/MediaBox [0 0 595 842]", StringComparison.Ordinal));
        True(bytes.Length > 300);
        // the content stream is Flate-compressed, so the operators are not visible in the raw text
        True(text.Contains("/Filter /FlateDecode", StringComparison.Ordinal));
        // parentheses and backslashes are escaped in literal strings
        var page2 = new Compiere.Print.Pdf.PdfPage(200f, 200f);
        var surface2 = new Compiere.Print.Pdf.PdfPrintSurface(page2);
        surface2.DrawString(@"a(b)c\d", 10f, 10f);
        True(page2.Content.ToString().Contains(@"a\(b\)c\\d", StringComparison.Ordinal));
        // multi-page documents declare the right page count
        var second = new Compiere.Print.Pdf.PdfPage(595f, 842f);
        var multi = Compiere.Print.Pdf.PdfWriter.ToArray([page, second]);
        True(System.Text.Encoding.Latin1.GetString(multi).Contains("/Count 2", StringComparison.Ordinal));
    });
Run("XlsxWriter produces a valid Office Open XML workbook",
    () =>
    {
        var sheet1 = new Compiere.Print.Export.XlsxSheet("Data", [
            new Compiere.Print.Export.XlsxRow([
                Compiere.Print.Export.XlsxCell.ForText("Name", bold: true),
                Compiere.Print.Export.XlsxCell.ForText("Amount", bold: true),
                Compiere.Print.Export.XlsxCell.ForText("Date", bold: true),
            ]),
            new Compiere.Print.Export.XlsxRow([
                Compiere.Print.Export.XlsxCell.ForText("A&B <test>"),
                Compiere.Print.Export.XlsxCell.ForNumber(1234.5m, "#,##0.00"),
                Compiere.Print.Export.XlsxCell.ForDate(new DateTime(2024, 5, 6)),
            ]),
        ]);
        var sheet2 = new Compiere.Print.Export.XlsxSheet("Page 2", [
            new Compiere.Print.Export.XlsxRow([Compiere.Print.Export.XlsxCell.ForBoolean(true)]),
        ]);
        var bytes = Compiere.Print.Export.XlsxWriter.ToArray(
            new Compiere.Print.Export.XlsxWorkbook([sheet1, sheet2]));
        True(bytes.Length > 800);
        using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(bytes));
        var names = archive.Entries.Select(entry => entry.FullName).ToArray();
        True(names.Contains("[Content_Types].xml"));
        True(names.Contains("xl/workbook.xml"));
        True(names.Contains("xl/styles.xml"));
        True(names.Contains("xl/worksheets/sheet1.xml"));
        True(names.Contains("xl/worksheets/sheet2.xml"));
        string Read(string name)
        {
            using var stream = archive.GetEntry(name)!.Open();
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        var workbook = Read("xl/workbook.xml");
        True(workbook.Contains("name=\"Data\""), "sheet 1 name");
        True(workbook.Contains("name=\"Page 2\""), "sheet 2 name");
        var sheet = Read("xl/worksheets/sheet1.xml");
        True(sheet.Contains("t=\"inlineStr\""), "inline strings");
        True(sheet.Contains("A&amp;B &lt;test&gt;"), "xml escaping");
        True(sheet.Contains("<v>1234.5</v>"), "numeric cell");
        True(sheet.Contains("state=\"frozen\""), "frozen header row");
        True(sheet.Contains("<col "), "column widths");
        var styles = Read("xl/styles.xml");
        True(styles.Contains("numFmt"), "number formats");
        True(styles.Contains("<b/>"), "bold font");
    });

    //	Port rule (was checked by the removed ADempiere.Client.Checks): a Java class name may only travel as data through
    //	JavaClassNameMapper — never as a reflection literal. Walk up from the check binary to the csharp/ root and scan sources.
    Run("Java names are never reflection literals", () =>
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ADempiere.sln")))
        {
            directory = directory.Parent;
        }

        True(directory is not null, "csharp/ root not found");
        var regex = new Regex("(?:typeof|Type\\.GetType|GetType)\\s*\\(\\s*\"org\\.", RegexOptions.Compiled);
        var offenders = Directory
            .EnumerateFiles(Path.Combine(directory!.FullName, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                           && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(path => regex.IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(directory.FullName, path))
            .ToArray();
        Equal(0, offenders.Length, "Java reflection literals: " + string.Join(", ", offenders));
    });

    //	Architecture rule (2026-12-23): ADempiere.Core is the model/process/print library and must stay independent of the client layer and
    //	of the client/server transport. These checks keep the decoupling from regressing.
    Run("Core depends on neither the WinForms client nor the transport assembly", () =>
    {
        var coreAssembly = typeof(Compiere.Model.PO).Assembly;
        var referenced = coreAssembly.GetReferencedAssemblies().Select(reference => reference.Name ?? string.Empty).ToArray();
        var forbidden = referenced
            .Where(name => name.Contains("System.Windows.Forms", StringComparison.Ordinal)
                           || name.Contains("AspNetCore", StringComparison.Ordinal)
                           || name.Contains("Grpc", StringComparison.Ordinal)
                           || name.Contains("Adempiere.Rpc", StringComparison.Ordinal)
                           || name.Contains("ADempiere.Client", StringComparison.Ordinal)
                           || name.Contains("ADempiere.Setup", StringComparison.Ordinal))
            .ToArray();
        Equal(0, forbidden.Length, "forbidden Core references: " + string.Join(", ", forbidden));
        Equal("ADempiere.Core", coreAssembly.GetName().Name);
    });

    //	The client half of client/server must stay outside Core: the gRPC proxy lives in the WinForms project, Core only publishes the hooks.
    Run("the gRPC proxy lives in the client project and Core only publishes the hooks", () =>
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ADempiere.sln")))
        {
            directory = directory.Parent;
        }

        True(directory is not null, "csharp/ root not found");
        var proxyPath = Path.Combine(directory!.FullName, "src", "ADempiere.Client.WinForms", "Servers", "Remote", "ServerGrpcProxy.cs");
        True(File.Exists(proxyPath), "the proxy file is missing from the client project");
        var proxySource = File.ReadAllText(proxyPath);
        True(proxySource.Contains("class ServerGrpcProxy", StringComparison.Ordinal), "the proxy class");
        True(proxySource.Contains(": Server", StringComparison.Ordinal), "the proxy implements the ported Server contract");

        //	Core must not declare the transport namespace any more.
        var coreRemote = Directory
            .EnumerateFiles(Path.Combine(directory.FullName, "src", "ADempiere.Core"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                           && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(path => File.ReadAllText(path).Contains("namespace Compiere.Servers.Remote", StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(directory.FullName, path))
            .ToArray();
        Equal(0, coreRemote.Length, "remote transport in Core: " + string.Join(", ", coreRemote));

        var boot = typeof(Compiere.Adempiere.ClientBoot);
        True(boot.GetProperty("GetServer") is not null, "ClientBoot.GetServer hook");
        True(boot.GetProperty("IsAppsServerOK") is not null, "ClientBoot.IsAppsServerOK hook");
    });

    //	No UI toolkit types may appear in the Core sources (the client owns all of them).
    Run("Core sources use no UI toolkit", () =>
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ADempiere.sln")))
        {
            directory = directory.Parent;
        }

        True(directory is not null, "csharp/ root not found");
        var regex = new Regex("System\\.Windows\\.Forms|System\\.Windows\\.Controls|Avalonia|Monogame", RegexOptions.Compiled);
        var offenders = Directory
            .EnumerateFiles(Path.Combine(directory!.FullName, "src", "ADempiere.Core"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                           && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(path => regex.IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(directory.FullName, path))
            .ToArray();
        Equal(0, offenders.Length, "UI toolkit usages in Core: " + string.Join(", ", offenders));
    });

    Console.WriteLine(new string('-', 60));
Console.WriteLine($"{passed} passed, {failed} failed.");
return failed == 0 ? 0 : 1;

static void False(bool condition, string? message = null)
{
    if (condition)
    {
        throw new InvalidOperationException(message ?? "Expected false but got true.");
    }
}

void ConfigureSqlite()
{
    DB.ResetConnectionProvider();
    sqliteAnchor?.Dispose();
    var dataSource = $"adempiere-checks-{Guid.NewGuid():N}";
    sqliteAnchor = new SqliteConnection($"Data Source={dataSource};Mode=Memory;Cache=Shared");
    sqliteAnchor.Open();
    DB.SetConnectionProvider(new ConnectionProvider(
        Microsoft.Data.Sqlite.SqliteFactory.Instance,
        $"Data Source={dataSource};Mode=Memory;Cache=Shared",
        DbProviderKind.Sqlite));
}

/// <summary>Minimal singleton service used by the checks.</summary>
public interface IMessageService : ISingletonService
{
    string Greet(string name);
}

/// <inheritdoc />
public sealed class MessageService : IMessageService
{
    public string Greet(string name) => $"Hello, {name}";
}

/// <summary>Minimal multiton service used by the checks.</summary>
public interface ICounter : IMultitonService
{
    int Id { get; }
}

/// <inheritdoc />
public sealed class Counter : ICounter
{
    private static int next;

    public int Id { get; } = Interlocked.Increment(ref next);
}

/// <summary>Service API with no implementation, used to check registration validation.</summary>
public interface IUnrelated : ISingletonService
{
}

/// <summary>Listener recording the last event it received.</summary>
public sealed class RecordingListener : ValueChangeListener
{
    public ValueChangeEvent? Last { get; private set; }

    public void ValueChange(ValueChangeEvent evt) => Last = evt;
}

/// <summary>Vetoes every cache reset.</summary>
public sealed class VetoCacheReset : IVetoableChangeListener
{
    public void VetoableChange(PropertyChangeEvent evt)
        => throw new PropertyVetoException("cache retained by test", evt);
}

/// <summary>Evaluatee backed by a dictionary.</summary>
public sealed class MapEvaluatee(Dictionary<string, string?> values) : Evaluatee
{
    public string? Get_ValueAsString(string? variableName)
        => variableName is not null && values.TryGetValue(variableName, out var value) ? value : null;
}

/// <summary>Minimal persistent object over the C_Order test table.</summary>
public sealed class TestOrder(IDictionary<string, object?> ctx, int id, string? trxName)
    : Compiere.Model.PO(ctx, id, trxName)
{
    protected override Compiere.Model.POInfo InitPO(IDictionary<string, object?> context)
        => Compiere.Model.POInfo.GetPOInfo(context, 259);

    public bool TrySet(string columnName, object? value) => Set_Value(columnName, value);
}

/// <summary>Order subclass that records the before/after-save hooks.</summary>
public sealed class HookedOrder(IDictionary<string, object?> ctx)
    : Compiere.Model.PO(ctx, 0, null)
{
    private readonly List<string> trace = [];

    public bool BlockBeforeSave { get; init; }

    public string Trace => string.Join("|", trace);

    protected override Compiere.Model.POInfo InitPO(IDictionary<string, object?> context)
        => Compiere.Model.POInfo.GetPOInfo(context, 259);

    public void TrySetGrandTotal(decimal value) => Set_Value("GrandTotal", value);

    protected override bool BeforeSave(bool newRecord)
    {
        trace.Add("before:" + newRecord);
        return !BlockBeforeSave;
    }

    protected override bool AfterSave(bool newRecord, bool success)
    {
        trace.Add("after:" + success);
        return success;
    }
}

/// <summary>Minimal <see cref="Compiere.Model.Lookup.Lookup"/> subclass for the check suite.</summary>
public sealed class TestLookup(int displayType, int windowNo) : Compiere.Model.Lookup.Lookup(displayType, windowNo)
{
    public override string? GetDisplay(object? key) => (key as NamePair)?.Name;

    public override NamePair? Get(object? key) => key as NamePair;

    public override List<object?> GetData(bool mandatory, bool onlyValidated, bool onlyActive, bool temporary)
        => [new ValueNamePair("A", "Alpha")];

    public override string? GetColumnName() => "Value";

    public override bool ContainsKey(object? key) => p_data.Any(e => e is NamePair pair && Equals(pair.GetID(), key?.ToString()));
}
