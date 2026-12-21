# NetSorter

NetSorter is a .NET 10 console application that compares several sorting
implementations for comparable values. It measures each algorithm with random
and already ordered integer data; the results are intended for experimentation,
not rigorous benchmarking.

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
dotnet run --project NetSorter
```

The application runs warm-up passes, measures the sorters on random and ordered
data, and prints their average elapsed times.

## Tests

Run the test suite from the repository root:

```sh
dotnet test NetSorterTest
```

Tests check each sorter with strings, numbers, characters, empty and
single-element lists, and duplicate values.
