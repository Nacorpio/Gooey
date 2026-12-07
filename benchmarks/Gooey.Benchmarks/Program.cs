using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.NoEmit;
using Gooey.Benchmarks;

// With --allocations the app only checks that every benchmark allocates nothing, and exits with the number of those that do.
if (args.Contains("--allocations"))
    return AllocationCheck.Run() == 0 ? 0 : 1;

// The benchmarks run in this process, so that a run needs no build of a generated project, and a base commit is measured by running its own copy of this app.
var config = DefaultConfig.Instance
    .AddJob(Job.Default.WithToolchain(InProcessNoEmitToolchain.Instance).WithWarmupCount(2).WithIterationCount(12))
    .AddExporter(JsonExporter.Full);

BenchmarkSwitcher.FromAssembly(typeof(LayoutBenchmark).Assembly).Run(args, config);

return 0;
