# Performance

[Benchmark results from November 21, 2026](../../../benchmarks/timewarp-nuru-benchmarks/results/2026-11-21-analysis.md) on an AMD Ryzen 9 7950X3D running Ubuntu 26.04 LTS with .NET 11.

The cold job measures the first call in a fresh process, including JIT compilation. The warm job measures repeated calls in the same process. Compare results within the same job. Other builds were running on the benchmark machine.

For native executable startup and binary size, see the [January 21, 2026 AOT measurements](../../../benchmarks/aot-benchmarks/results/2026-01-21-aot-benchmark.md).

## Related Documentation

- **[Architecture Choices](../guides/architecture-choices.md)** - Choose the right approach
- **[Deployment](../guides/deployment.md)** - AOT compilation guide
- **[Calculator Samples](../../../samples/endpoints/02-calculator/)** - Explore the endpoint implementation
