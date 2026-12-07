using System.Reflection;
using BenchmarkDotNet.Attributes;

namespace Gooey.Benchmarks;

/// <summary>Runs every benchmark a number of times and checks that it allocates nothing, which takes seconds, where timing them takes minutes. A benchmark marked <see cref="AllocatesAttribute"/> is left out.</summary>
public static class AllocationCheck
{
    /// <summary>The number of times a benchmark runs while it is watched.</summary>
    private const int Runs = 200;

    /// <summary>Runs the check.</summary>
    /// <returns>The number of benchmarks that allocated.</returns>
    public static int Run()
    {
        var failures = 0;
        foreach (var type in typeof(LayoutBenchmark).Assembly.GetTypes().Where(static type => !type.IsAbstract && type.GetMethods().Any(static method => method.GetCustomAttribute<GlobalSetupAttribute>() is not null)).OrderBy(static type => type.Name))
        {
            foreach (var method in type.GetMethods().Where(static method => method.GetCustomAttribute<BenchmarkAttribute>() is not null && method.GetCustomAttribute<AllocatesAttribute>() is null).OrderBy(static method => method.Name))
            {
                var benchmark = Activator.CreateInstance(type)!;
                Invoke<GlobalSetupAttribute>(type, benchmark);
                var action = method.CreateDelegate<Action>(benchmark);
                for (var i = 0; i < Runs; i++)
                    action();

                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < Runs; i++)
                    action();

                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Invoke<GlobalCleanupAttribute>(type, benchmark);

                Console.WriteLine($"{type.Name}.{method.Name}: {allocated} B in {Runs} frames");
                if (allocated != 0)
                    failures++;
            }
        }

        return failures;
    }

    /// <summary>Runs the methods of a benchmark that carry an attribute.</summary>
    /// <typeparam name="TAttribute">The attribute, such as <see cref="GlobalSetupAttribute"/>.</typeparam>
    /// <param name="type">The benchmark type.</param>
    /// <param name="benchmark">The benchmark.</param>
    private static void Invoke<TAttribute>(Type type, object benchmark)
        where TAttribute : Attribute
    {
        foreach (var method in type.GetMethods().Where(static method => method.GetCustomAttribute<TAttribute>() is not null))
            method.Invoke(benchmark, null);
    }
}
