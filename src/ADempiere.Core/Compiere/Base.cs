using Compiere.Model;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere;

/// <summary>
/// Base library benchmark: loads a window definition/data, reports managed-memory use and checks the currency/UOM
/// conversion API.
/// Port of <c>org.compiere.Base</c> (161 Java lines); Java package <c>org.compiere</c> → C# namespace
/// <c>Compiere</c>. Java's class is package-private (<c>class Base</c>), hence <see langword="internal"/>.
/// </summary>
/// <remarks>
/// <para><b>Source-path note.</b> The batch brief listed this file as <c>org\adempiere\print\export\Base.java</c>, but
/// no such file exists in the Java tree: <c>org/adempiere/print/export/</c> contains only
/// <c>PrintDataExcelExporter.java</c>, and the exporter family's real base
/// (<c>org.adempiere.impexp.AbstractExcelExporter</c>) is already ported in the integrated tree. The only
/// <c>Base.java</c> in the tree with the brief's stated 161 lines is <c>org/compiere/Base.java</c> — the benchmark
/// harness ported here (its Java javadoc: "Base Library Test Classes mainly for Optimize it"). It is therefore not an
/// exporter; if the brief meant another file, this is the file its line count identifies.</para>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// the lead relocates it by its declared namespace — <c>Compiere</c> — to <c>Compiere\Base.cs</c>.</para>
/// <para><b>Ported members</b> (Java line ranges): the class (35), <c>test</c> (40-103), <c>getMemoryUsed</c> (109-120),
/// <c>listThreads</c> (141-150) and <c>main</c> (156-160).</para>
/// <para><b>Documented omissions</b>:</para>
/// <list type="bullet">
/// <item><c>sleep()</c> (125-136): a private method that Java only calls from commented-out lines (<c>// sleep();</c> in
/// <c>test</c>). No caller exists, so it is omitted under the house rule against unused members.</item>
/// <item>The <c>if (1==2)</c> optional step (61-66): a deliberately constant-false branch (an optional
/// <c>loadCompete()</c> timing). In C# a constant condition inside <c>if</c> is a compile-time unreachable-code warning
/// (CS0162), which this port treats as an error; the never-executed block is therefore omitted instead of rewritten with
/// an artificial non-constant condition. The unconditional <c>LoadCompete()</c> timing at 70-72 is kept.</item>
/// <item><c>Env.exitEnv(0)</c> in <c>main</c> (159): the ported <see cref="Env"/> declares no <c>ExitEnv</c> (the
/// <c>Login</c> port documents the same gap); process shutdown is the host application's responsibility.</item>
/// <item><c>//	sleep();</c> / <c>//	getMemoryUsed();</c> comments: Java comments, not code.</item>
/// </list>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>Runtime.getRuntime().totalMemory()/freeMemory()</c> → <see cref="GC.GetGCMemoryInfo"/>'s
/// <c>TotalAvailableMemoryBytes</c> as <c>total</c> and <see cref="GC.GetTotalMemory(bool)"/> as <c>used</c>
/// (<c>free = total - used</c>). .NET has no per-process Java-style heap counters, so the printed totals are the
/// closest managed-memory counterparts, not byte-identical values.</item>
/// <item><c>Thread.activeCount()</c> → <c>System.Diagnostics.Process.GetCurrentProcess().Threads.Count</c> (Fully
/// qualified because inside namespace <c>Compiere</c> the simple name <c>Process</c> resolves to the
/// <c>Compiere.Process</c> namespace); <c>System.gc()</c> → <see cref="GC.Collect()"/>;
/// <c>System.currentTimeMillis()</c> → <see cref="DateTimeOffset.UtcNow"/>'s
/// <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/> (wall-clock milliseconds, as Java's method is).</item>
/// <item><c>System.out.println</c> → <see cref="Console.WriteLine"/>; <c>String.valueOf(long)</c> → the value itself in
/// string concatenation; <c>new BigDecimal(100.0)</c> → <c>new decimal(100.0)</c> (same double-to-decimal construction,
/// as the ported <c>BrowserCallOutExample</c> documents).</item>
/// <item><c>GridWindowVO.create</c> → <see cref="GridWindowVO.Create(IDictionary{string,object?},int,int)"/> (declared
/// nullable in the port; Java dereferences it unchecked, so the null-forgiving operator reproduces that);
/// <c>w.getTab(0).navigate(0)</c> → <see cref="GridWindow.GetTab(int)"/>! + <see cref="GridTab.Navigate(int)"/>;
/// <c>w = null</c> → <c>w = null!</c> (the Java assignment exists to make the object collectable; the null-forgiving
/// operator only silences the nullable warning for the final assignment).</item>
/// <item><c>MConversionRate.convert</c>/<c>getRate</c> and <c>MUOMConversion.convert</c> → the same ported static
/// methods (<c>java.math.BigDecimal</c> → <see cref="decimal"/>; Java's <c>null</c> conversion date stays
/// <see langword="null"/>).</item>
/// <item><c>Login.initTest(false)</c> → <see cref="Login.InitTest(bool)"/> (the ported method, which already documents
/// that <c>Adempiere.startupEnvironment</c> and <c>System.exit</c> are not part of it; Java's <c>main</c> here does not
/// call the startup either).</item>
/// </list>
/// </remarks>
internal class Base
{
    /// <summary>
    /// Base test (Java <c>test</c>): load and dispose a window while timing the steps and reporting memory.
    /// </summary>
    public static void Test()
    {
        Console.WriteLine("** Before Init **");	//$NON-NLS-1$
        GetMemoryUsed();
        var ctx = Login.InitTest(false);
        //	Log.printProperties(System.getProperties(), "System", false); — Java comment, not code.
        //
        GC.Collect();	//	cleanup Init
        //
        Console.WriteLine("** Before Creation **");
        var start = GetMemoryUsed();

        //	*******************************************************************

        //	Table=100, Shipper=142, Window=102, Reference=101
        const int AD_WINDOW_ID = 102;
        var startTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var vo = GridWindowVO.Create(Env.GetCtx(), 1, AD_WINDOW_ID)!;
        var window = new GridWindow(vo);
        var endDef = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        Console.WriteLine("Load Definition Time in ms = " + (endDef - startTime));
        //	Java: if (1==2) { optional loadCompete() timing } — omitted, see the type remarks.
        window.Query();
        var endData = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        Console.WriteLine("Load Data Time in ms = " + (endData - startTime));
        window.LoadCompete();
        var endDataComplete = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        Console.WriteLine("Load Data Complete Time in ms = " + (endDataComplete - startTime));
        window.GetTab(0)!.Navigate(0);

        //	*******************************************************************
        //	Java: //	sleep(); — commented-out call to the omitted sleep().

        Console.WriteLine("** Before Dispose **");
        GetMemoryUsed();
        window.Dispose();
        //	Java: //	sleep();
        //
        Console.WriteLine("** Before GC **");
        GetMemoryUsed();
        window = null!;	//	Java: w = null; (make the window collectable)
        GC.Collect();
        Console.WriteLine("** After GC **");
        GetMemoryUsed();
        GC.Collect();

        Console.WriteLine("** Final **");
        var complete = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        Console.WriteLine("Complete Time in ms = " + (complete - startTime));
        var end = GetMemoryUsed();
        Console.WriteLine("Memory increase in kB = End-Start=" + ((end - start) / 1024));
        ListThreads();
        //
        Console.WriteLine("API Test");
        Console.WriteLine("64.72=" + MConversionRate.Convert(ctx, new decimal(100.0), 116, 100, 0, 0));
        Console.WriteLine("0.647169=" + MConversionRate.GetRate(116, 100, null, 0, 0, 0));
        Console.WriteLine("12.5=" + MUOMConversion.Convert(101, 102, new decimal(100.0), true));
    } //	Base

    /// <summary>
    /// Get used memory in bytes (Java <c>getMemoryUsed</c>; see the type remarks for the substitution).
    /// </summary>
    /// <returns>The used memory in bytes.</returns>
    private static long GetMemoryUsed()
    {
        var total = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        var used = GC.GetTotalMemory(false);
        var free = total - used;
        //
        Console.WriteLine("Memory used in kB = Total("
                          + total / 1024 + ")-Free("
                          + free / 1024 + ") = " + used / 1024);
        Console.WriteLine("Active Threads=" + ActiveThreadCount());
        return used;
    } //	getMemoryUsed

    /// <summary>
    /// List threads (Java <c>listThreads</c>): the Java body never fills the array (the <c>enumerate</c> call is
    /// commented out), so every slot stays <see langword="null"/> and nothing is printed; the loop is kept verbatim.
    /// </summary>
    private static void ListThreads()
    {
        var list = new Thread[ActiveThreadCount()];
        //	Java: //	int no = Thread.currentThread().enumerate(list);
        for (var i = 0; i < list.Length; i++)
        {
            var thread = list[i];
            if (thread is not null)
            {
                Console.WriteLine("Thread " + i + " - " + thread);
            }
        }
    } //	listThreads

    /// <summary>
    /// Returns the current thread count (Java <c>Thread.activeCount()</c> substitute; see the type remarks).
    /// </summary>
    /// <returns>The number of threads in the process.</returns>
    private static int ActiveThreadCount()
        => System.Diagnostics.Process.GetCurrentProcess().Threads.Count;

    /// <summary>
    /// Start (Java <c>main</c>); the Java arguments are unused.
    /// </summary>
    public static void Main()
    {
        Test();
        //	Java: Env.exitEnv(0); — the ported Env declares no ExitEnv (see the type remarks).
    } //	main
} //	Base
