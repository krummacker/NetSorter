# NetSorter

NetSorter is a .NET 10 console application that compares several sorting
implementations for comparable values using BenchmarkDotNet. Benchmarks cover
random and already ordered integer data at multiple input sizes, with timing
statistics and memory-allocation diagnostics.

## Algorithms

- .NET `List<T>.Sort`
- Bubble sort
- Quicksort using the first, random, or median-of-three pivot
- Median-of-three quicksort using threads or tasks
- Quicksort that partitions by removing and inserting list elements

## Requirements

- .NET 10 SDK

## Run

From the repository root:

```sh
dotnet run --configuration Release --project NetSorter
```

BenchmarkDotNet runs its standard warmup and measurement jobs and writes
reports under `BenchmarkDotNet.Artifacts/`. Use `--filter` to select benchmarks,
for example:

```sh
dotnet run --configuration Release --project NetSorter -- --filter '*StandardLibrarySort*'
```

## Tests

Run the test suite from the repository root:

```sh
dotnet test NetSorterTest
```

Tests check each sorter with strings, numbers, characters, empty and
single-element lists, and duplicate values.
