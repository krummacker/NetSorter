using Microsoft.VisualStudio.TestTools.UnitTesting;
using NetSorter;

namespace SorterTest
{
    /// <summary>
    /// Helper class for formatting the contents of a list to a comma-separated
    /// string.
    /// </summary>
    /// <typeparam name="T">the type of elements in the list</typeparam>
    internal static class ListToStringFormatter<T> where T : IConvertible
    {
        internal static string Format(List<T> list)
        {
            string result = "";
            for (int j = 0; j < list.Count - 1; ++j)
            {
                result += "'" + list[j] + "'";
                result += ", ";
            }
            result += "'" + list[^1] + "'";
            return result;
        }
    }

    /// <summary>
    /// Central place where to define which different sort algorithms we
    /// support.
    /// </summary>
    /// <typeparam name="T">the type that shall be sorted</typeparam>
    internal static class SorterCreator<T> where T : IComparable
    {
        internal static List<ISorter<T>> CreateAll()
        {
            return new()
            {
                new StandardApiSorter<T>(),
                new BubbleSorter<T>(),
                new FirstIsPivotQuickSorter<T>(),
                new RandomPivotQuickSorter<T>(),
                new MedianPivotQuickSorter<T>(),
                new ThreadQuickSorter<T>(),
                new TaskQuickSorter<T>(),
                new RemovingInsertingQuickSorter<T>()
            };
        }
    }

    [TestClass]
    public class SorterTest
    {
        private sealed class ComparisonTracker
        {
            private int _activeComparisons;
            private int _maximumConcurrentComparisons;

            internal int MaximumConcurrentComparisons =>
                Volatile.Read(ref _maximumConcurrentComparisons);

            internal int Compare(int left, int right)
            {
                int activeComparisons =
                    Interlocked.Increment(ref _activeComparisons);
                int maximum;
                while (activeComparisons >
                    (maximum = Volatile.Read(ref _maximumConcurrentComparisons))
                    && Interlocked.CompareExchange(
                        ref _maximumConcurrentComparisons,
                        activeComparisons, maximum) != maximum)
                {
                }

                try
                {
                    Thread.SpinWait(1_000);
                    return left.CompareTo(right);
                }
                finally
                {
                    Interlocked.Decrement(ref _activeComparisons);
                }
            }
        }

        private sealed class TrackedInt : IComparable
        {
            private readonly ComparisonTracker _tracker;

            internal int Value { get; }

            internal TrackedInt(ComparisonTracker tracker, int value)
            {
                _tracker = tracker;
                Value = value;
            }

            public int CompareTo(object? obj)
            {
                if (obj is null)
                {
                    return 1;
                }

                if (obj is not TrackedInt other)
                {
                    throw new ArgumentException("Object must be a TrackedInt");
                }

                return _tracker.Compare(Value, other.Value);
            }
        }

        [TestMethod]
        public void Sorters_With5Strings_SortCorrectly()
        {
            // Arrange
            List<string> input = new() { "bb", "cd", "aa", "cc", "ab" };
            List<string> expected = new() { "aa", "ab", "bb", "cc", "cd" };
            List<ISorter<string>> sorters = SorterCreator<string>.CreateAll();

            foreach (ISorter<string> sorter in sorters)
            {
                // Act
                List<string> actual = sorter.Sort(input);

                // Assert
                bool equal = expected.SequenceEqual(actual);
                Assert.IsTrue(equal, sorter.GetType().Name
                    + "did not sort correctly: "
                    + ListToStringFormatter<string>.Format(actual));
            }
        }

        [TestMethod]
        public void Sorters_With5Longs_SortCorrectly()
        {
            // Arrange
            List<long> input = new() { 3, 4, 2, 1, 5 };
            List<long> expected = new() { 1, 2, 3, 4, 5 };
            List<ISorter<long>> sorters = SorterCreator<long>.CreateAll();

            foreach (ISorter<long> sorter in sorters)
            {
                // Act
                List<long> actual = sorter.Sort(input);

                // Assert
                bool equal = expected.SequenceEqual(actual);
                Assert.IsTrue(equal, sorter.GetType().Name
                    + "did not sort correctly: "
                    + ListToStringFormatter<long>.Format(actual));
            }
        }

        [TestMethod]
        public void Sorters_With5Chars_SortCorrectly()
        {
            // Arrange
            List<char> input = new() { 'g', 'i', 'c', 'e', 'a' };
            List<char> expected = new() { 'a', 'c', 'e', 'g', 'i' };
            List<ISorter<char>> sorters = SorterCreator<char>.CreateAll();

            foreach (ISorter<char> sorter in sorters)
            {
                // Act
                List<char> actual = sorter.Sort(input);

                // Assert
                bool equal = expected.SequenceEqual(actual);
                Assert.IsTrue(equal, sorter.GetType().Name
                    + "did not sort correctly: "
                    + ListToStringFormatter<char>.Format(actual));
            }
        }

        [TestMethod]
        public void Sorters_WithEmptyList_ReturnEmptyList()
        {
            // Arrange
            List<string> input = new();
            List<ISorter<string>> sorters = SorterCreator<string>.CreateAll();

            foreach (ISorter<string> sorter in sorters)
            {
                // Act
                List<string> actual = sorter.Sort(input);

                // Assert
                Assert.AreEqual(0, actual.Count, sorter.GetType().Name
                    + "did not return empty list");
            }
        }

        [TestMethod]
        public void Sorters_With1Element_Return1Element()
        {
            // Arrange
            List<int> input = new() { 42 };
            List<int> expected = new() { 42 };
            List<ISorter<int>> sorters = SorterCreator<int>.CreateAll();

            foreach (ISorter<int> sorter in sorters)
            {
                // Act
                List<int> actual = sorter.Sort(input);

                // Assert
                bool equal = expected.SequenceEqual(actual);
                Assert.IsTrue(equal, sorter.GetType().Name
                    + "did not sort correctly: "
                    + ListToStringFormatter<int>.Format(actual));
            }
        }

        [TestMethod]
        public void Sorters_WithMultipleEqualElements_SortCorrectly()
        {
            // Arrange
            List<int> input = new() { 42, 1927345, 42, 42, 1927345 };
            List<int> expected = new() { 42, 42, 42, 1927345, 1927345 };
            List<ISorter<int>> sorters = SorterCreator<int>.CreateAll();

            foreach (ISorter<int> sorter in sorters)
            {
                // Act
                List<int> actual = sorter.Sort(input);

                // Assert
                bool equal = expected.SequenceEqual(actual);
                Assert.IsTrue(equal, sorter.GetType().Name
                    + "did not sort correctly: "
                    + ListToStringFormatter<int>.Format(actual));
            }
        }

        [TestMethod]
        public void QuickSorters_WithAdversarialInputs_SortWithoutMutatingInput()
        {
            const int size = 20_000;
            (string Name, List<int> Values)[] inputs =
            {
                ("sorted", Enumerable.Range(0, size).ToList()),
                ("reverse-sorted", Enumerable.Range(0, size).Reverse().ToList()),
                ("all-equal", Enumerable.Repeat(42, size).ToList())
            };
            List<ISorter<int>> sorters = new()
            {
                new FirstIsPivotQuickSorter<int>(),
                new RandomPivotQuickSorter<int>(),
                new MedianPivotQuickSorter<int>(),
                new ThreadQuickSorter<int>(),
                new TaskQuickSorter<int>(),
                new RemovingInsertingQuickSorter<int>()
            };

            foreach ((string name, List<int> input) in inputs)
            {
                List<int> original = new(input);
                List<int> expected = input.OrderBy(value => value).ToList();

                foreach (ISorter<int> sorter in sorters)
                {
                    List<int> actual = sorter.Sort(input);

                    Assert.IsTrue(expected.SequenceEqual(actual),
                        $"{sorter.GetType().Name} failed for {name} input");
                    Assert.IsTrue(original.SequenceEqual(input),
                        $"{sorter.GetType().Name} modified its input");
                }
            }
        }

        [TestMethod]
        public void ParallelSorters_DoNotExceedProcessorCount()
        {
            const int size = 4_096;
            List<ISorter<TrackedInt>> sorters = new()
            {
                new ThreadQuickSorter<TrackedInt>(),
                new TaskQuickSorter<TrackedInt>()
            };

            foreach (ISorter<TrackedInt> sorter in sorters)
            {
                ComparisonTracker tracker = new();
                List<TrackedInt> input = Enumerable.Range(0, size)
                    .Reverse()
                    .Select(value => new TrackedInt(tracker, value))
                    .ToList();

                List<TrackedInt> actual = sorter.Sort(input);

                Assert.IsTrue(actual.Select(value => value.Value)
                    .SequenceEqual(Enumerable.Range(0, size)),
                    $"{sorter.GetType().Name} failed to sort the input");
                Assert.IsTrue(tracker.MaximumConcurrentComparisons
                    <= Environment.ProcessorCount,
                    $"{sorter.GetType().Name} exceeded the processor limit");
            }
        }
    }
}
