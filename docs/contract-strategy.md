# Contract strategy

This document defines how service contracts and DTOs should be handled for `WcfPerformanceLab`.

It must stay aligned with:

- `README.md`, which defines the benchmark purpose and comparison scope;
- `docs/project-structure.md`, which defines `WcfPerformanceLab.Contracts` as the shared contract project;
- `docs/benchmark-methodology.md`, which requires the same contract, DTOs, payload shape, client path, binding/security, metric conditions, and reporting format for both targets.

## Goal

Keep the contract boundary stable so the benchmark compares the server hosting stack rather than accidental differences in service contracts, DTOs, serialization metadata, or client code.

The benchmark should support comparisons where both targets use equivalent contract metadata:

```text
Legacy WCF host
  -> same service contract
  -> same DTOs
  -> same payload shape

CoreWCF host
  -> same service contract
  -> same DTOs
  -> same payload shape
```

The contract strategy must not introduce a second intentional variable.

## Primary rule

`WcfPerformanceLab.Contracts` is the benchmark contract boundary.

It should contain or expose the service contract interfaces, request DTOs, response DTOs, and contract-level types used consistently by:

- the external Legacy WCF host;
- the external CoreWCF host;
- `WcfPerformanceLab.WcfClient`;
- `WcfPerformanceLab.Benchmarking`;
- `WcfPerformanceLab.Performance.Tests`.

The preferred outcome is that both external hosts and the benchmark client use the same benchmark contract assembly.

If that is not possible, any difference in contract source must be recorded as a benchmark limitation in run metadata and the comparison report.

## Preferred option: shared contract assembly

Reference a single shared service contract assembly wherever possible.

The shared contract assembly must provide the same:

```text
ServiceContract name and namespace
OperationContract names
request DTO shape
response DTO shape
DataContract names and namespaces
DataMember names, namespaces, and order where relevant
fault contract shape where relevant
known types where relevant
binding and security expectations
```

## Alternative option: generated contract/proxy from metadata

If the real contract assembly cannot be referenced directly, generate contract-compatible client types from WSDL or service metadata.

When using generated types:

- keep the WSDL or metadata snapshot used for generation;
- record when the snapshot was captured;
- record which endpoint produced it;
- use the generated types consistently for both targets where possible;
- avoid editing generated contract types by hand unless documented.

## Alternative option: copied contract

If neither a shared assembly nor generated metadata is practical, copy the contract interface and DTOs into `WcfPerformanceLab.Contracts`.

A copied contract must match:

```text
ServiceContract name and namespace
OperationContract names
request DTO shape
response DTO shape
DataContract names and namespaces
DataMember names, namespaces, and order where relevant
fault contract shape where relevant
known types where relevant
binding and security expectations
```

Copied contracts have the highest drift risk and should be used only when safer options are not practical.

## Target framework

`WcfPerformanceLab.Contracts` should target:

```text
netstandard2.0
```

This permits references from modern .NET projects and compatible .NET Framework host projects.

Example:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="System.ServiceModel.Primitives" Version="8.*" />
  </ItemGroup>
</Project>
```

## Project responsibility alignment

| Responsibility | Project |
|---|---|
| Service contract interfaces, request DTOs, response DTOs, and contract-level types | `WcfPerformanceLab.Contracts` |
| Client proxy/channel creation and request execution | `WcfPerformanceLab.WcfClient` |
| Benchmark scenarios, execution, target selection, and run metadata recording the contract strategy | `WcfPerformanceLab.Benchmarking` |
| Request and server-process metric models, collection, and aggregation | `WcfPerformanceLab.Metrics` |
| Human-readable and machine-readable reporting of contract strategy and limitations | `WcfPerformanceLab.Reporting` |
| Performance tests that exercise the benchmark workload | `WcfPerformanceLab.Performance.Tests` |

`WcfPerformanceLab.Contracts` should not reference `WcfPerformanceLab.WcfClient`, `WcfPerformanceLab.Benchmarking`, `WcfPerformanceLab.Metrics`, or `WcfPerformanceLab.Reporting`.

## What the contract strategy must preserve

The following must remain equivalent between Legacy WCF and CoreWCF measured runs:

```text
Same contract
Same DTOs
Same payload shape
Same binding/security expectations
Same client-side call path
Same reporting of contract source
```

Server-process metric collection does not change the contract boundary. It observes the external host process and must not introduce contract or payload differences.

## Contract compatibility checks

Before treating a result as official evidence, confirm:

- both targets use the same contract assembly, or the difference is documented;
- service contract names and namespaces match;
- operation names and action/reply action values match where relevant;
- request and response DTO shapes match;
- data contract names and namespaces match;
- data member names, order, and required/default semantics match;
- known types and fault contracts match where relevant;
- the same binding and security expectations are used;
- the same `WcfPerformanceLab.WcfClient` path is used;
- generated or copied contract sources are traceable.

## Reporting requirement

The report should state which contract strategy was used.

Suggested notes:

> The benchmark used a shared contract assembly referenced by both measured hosts and the benchmark client.

> The benchmark used generated client-side contract types from a captured WSDL or metadata snapshot.

> The benchmark used a copied client-side contract matching the service metadata at the time of testing.

## Drift warning

Contract drift weakens the benchmark.

If the contract differs between the Legacy WCF host, CoreWCF host, and client, the benchmark may measure serialization, payload, operation metadata, or client proxy differences in addition to the hosting stack.

Do not treat a result as official benchmark evidence unless the contract source is known, traceable, and recorded.
