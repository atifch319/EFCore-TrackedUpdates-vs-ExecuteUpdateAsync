using AppointmentUpdate.Benchmarks;
using BenchmarkDotNet.Running;

if (args.Contains("--list", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine("UpdateStrategyMemoryBenchmarks");
    return;
}

BenchmarkRunner.Run<UpdateStrategyMemoryBenchmarks>();
