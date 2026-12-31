# BenchmarkDotNet status

BenchmarkDotNet 0.15.8, the current stable package, failed on this .NET 11 runtime:

```text
Unhandled exception. System.NotImplementedException: GetRuntimeVersion not implemented for NotRecognized
   at BenchmarkDotNet.Extensions.RuntimeMonikerExtensions.GetRuntimeVersion(RuntimeMoniker runtimeMoniker)
```

The project targets .NET 11 as specified. The runtime was not downgraded.

Memory and elapsed-time measurements in this repository therefore come from the integration runner:

- `GC.GetTotalAllocatedBytes(precise: true)` around each measured operation
- process working set snapshots
- command interceptor counters

These allocation figures are process-wide totals for the measured operation. They are not BenchmarkDotNet MemoryDiagnoser results, and they should not be compared as if they were.
