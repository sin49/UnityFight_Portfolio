// AI-written minimal test runner (no NuGet packages needed).
using System.Reflection;

[AttributeUsage(AttributeTargets.Method)] public sealed class TestAttribute : Attribute { }

public static class Assert
{
    public static void True(bool c, string m) { if (!c) throw new Exception(m); }
    public static void Equal<T>(T expected, T actual, string m)
    { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{m} (expected {expected}, actual {actual})"); }
    public static void Near(float expected, float actual, string m, float eps = 1e-4f)
    { if (Math.Abs(expected - actual) > eps) throw new Exception($"{m} (expected {expected}, actual {actual})"); }
    public static void NoAlloc(Action a, string m)
    {
        for (int i = 0; i < 10; i++) a();                      // warm up (JIT, buffer growth)
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) a();
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        if (bytes != 0) throw new Exception($"{m} (allocated {bytes} bytes over 1000 calls)");
    }
}

public static class Runner
{
    public static int Main(string[] args)
    {
        string filter = args.Length > 0 ? args[0] : null;
        var tests = typeof(Runner).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(m => m.GetCustomAttribute<TestAttribute>() != null)
            .Where(m => filter == null || m.DeclaringType.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.DeclaringType.Name).ThenBy(m => m.MetadataToken).ToList();
        if (tests.Count == 0)
        {
            Console.WriteLine("No tests active yet: create classes in Battle/Core (see docs/redesign-guide.md). Tests turn on per file.");
            return 0;
        }
        int failed = 0; string group = null;
        foreach (var t in tests)
        {
            if (group != t.DeclaringType.Name) { group = t.DeclaringType.Name; Console.WriteLine($"\n[{group}]"); }
            try { t.Invoke(null, null); Console.WriteLine($"  PASS {t.Name}"); }
            catch (TargetInvocationException e) { failed++; Console.WriteLine($"  FAIL {t.Name}: {e.InnerException?.Message}"); }
        }
        Console.WriteLine($"\n{tests.Count - failed}/{tests.Count} passed");
        return failed == 0 ? 0 : 1;
    }
}
