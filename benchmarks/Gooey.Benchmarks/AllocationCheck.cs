using System.Reflection;
using BenchmarkDotNet.Attributes;

namespace Gooey.Benchmarks;

/// <summary>Runs every layout benchmark a number of times and checks that it allocates nothing, which takes seconds, where timing them takes minutes.</summary>
public static class AllocationCheck
{
    /// <summary>The number of times a benchmark runs while it is watched.</summary>
    private const int Runs = 200;

    /// <summary>Runs the check.</summary>
    /// <returns>The number of benchmarks that allocated.</returns>
    public static int Run()
    {
        var failures = 0;
        foreach (var type in typeof(LayoutBenchmark).Assembly.GetTypes().Where(static type => type.IsSubclassOf(typeof(LayoutBenchmark)) && !type.IsAbstract).OrderBy(static type => type.Name))
        {
            foreach (var method in type.GetMethods().Where(static method => method.GetCustomAttribute<BenchmarkAttribute>() is not null).OrderBy(static method => method.Name))
            {
                var benchmark = (LayoutBenchmark)Activator.CreateInstance(type)!;
                benchmark.Setup();
                var action = method.CreateDelegate<Action>(benchmark);
                for (var i = 0; i < Runs; i++)
                    action();

                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < Runs; i++)
                    action();

                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                benchmark.Cleanup();

                Console.WriteLine($"{type.Name}.{method.Name}: {allocated} B in {Runs} frames");
                if (allocated != 0)
                    failures++;
            }
        }

        return failures;
    }
}
