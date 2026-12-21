namespace NetSorter
{
    /// <summary>
    /// A Sorter can sort Lists with comparable objects. Classes that implement
    /// this interface usually use different sort algorithms such as bubble
    /// sort, quick sort, merge sort and others.
    /// </summary>
    public interface ISorter<T> where T : IComparable
    {
        /// <summary>
        /// Sorts the specified list and returns the result. Does not change
        /// the parameter.
        /// </summary>
        /// <param name="input">the list to be sorted</param>
        /// <returns>a sorted list of all input elements</returns>
        List<T> Sort(List<T> input);
    }

    /// <summary>
    /// Sorts Lists using the standard mechanism of the .NET API (IntroSort).
    /// </summary>
    public class StandardApiSorter<T> : ISorter<T> where T : IComparable
    {
        public List<T> Sort(List<T> input)
        {
            List<T> result = new(input);
            result.Sort();
            return result;
        }
    }

    /// <summary>
    /// Sorts Lists using the bubble sort algorithm.
    /// </summary>
    public class BubbleSorter<T> : ISorter<T> where T : IComparable
    {
        public List<T> Sort(List<T> input)
        {
            List<T> result = new(input);
            for (int i = 0; i < result.Count - 1; ++i)
            {
                for (int j = 0; j < result.Count - 1 - i; ++j)
                {
                    if (result[j].CompareTo(result[j + 1]) > 0)
                    {
                        T temp = result[j];
                        result[j] = result[j + 1];
                        result[j + 1] = temp;
                    }
                }
            }
            return result;
        }
    }

    /// <summary>
    /// Abstract base class for quicksort implementations. Uses three-way
    /// partitioning and falls back to the .NET sorter after excessive depth.
    /// Each partition creates new lists instead of modifying the input list.
    /// </summary>
    public abstract class AbstractCreatingQuickSorter<T> : ISorter<T> where T : IComparable
    {
        public List<T> Sort(List<T> input)
        {
            if (input.Count < 2)
            {
                // already sorted
                return input;
            }

            int depthLimit = 2 * (int)Math.Log2(input.Count);
            return Sort(input, depthLimit, Environment.ProcessorCount);
        }

        protected List<T> Sort(List<T> input, int depthLimit,
            int parallelismBudget)
        {
            if (input.Count < 2)
            {
                return input;
            }

            if (depthLimit == 0)
            {
                input.Sort();
                return input;
            }

            int pivotIndex = ComputePivotIndex(input);
            T pivot = input[pivotIndex];
            List<T> smaller = new();
            List<T> equal = new();
            List<T> bigger = new();

            foreach (T value in input)
            {
                int comparison = value.CompareTo(pivot);
                if (comparison < 0)
                {
                    smaller.Add(value);
                }
                else if (comparison > 0)
                {
                    bigger.Add(value);
                }
                else
                {
                    equal.Add(value);
                }
            }

            return SortSublistsAndConcatenate(smaller, equal, bigger,
                depthLimit - 1, parallelismBudget);
        }

        /// <summary>
        /// Can be overridden in subclasses to facilitate parallel processing.
        /// </summary>
        /// <param name="smaller">items that are smaller than the pivot</param>
        /// <param name="equal">items that are equal to the pivot</param>
        /// <param name="bigger">items that are larger than the pivot</param>
        /// <param name="depthLimit">remaining partition depth before fallback</param>
        /// <param name="parallelismBudget">available parallel workers</param>
        /// <returns>the fully sorted list</returns>
        internal virtual List<T> SortSublistsAndConcatenate(List<T> smaller,
            List<T> equal, List<T> bigger, int depthLimit,
            int parallelismBudget)
        {
            List<T> result = Sort(smaller, depthLimit, parallelismBudget);
            result.AddRange(equal);
            result.AddRange(Sort(bigger, depthLimit, parallelismBudget));
            return result;
        }

        /// <summary>
        /// Returns the index within the specified list from which the pivot
        /// element shall be taken.
        /// </summary>
        /// <param name="input">the list to be sorted</param>
        /// <returns>the pivot element</returns>
        internal abstract int ComputePivotIndex(List<T> input);
    }

    /// <summary>
    /// Sorts Lists using the quicksort algorithm. The pivot element is the
    /// first element of the sublist to be sorted.
    /// </summary>
    public class FirstIsPivotQuickSorter<T> : AbstractCreatingQuickSorter<T> where T : IComparable
    {
        internal override int ComputePivotIndex(List<T> input)
        {
            return 0;
        }
    }

    /// <summary>
    /// Sorts Lists using the quicksort algorithm. It picks a random pivot and
    /// thus should perform better on already sorted lists.
    /// </summary>
    public class RandomPivotQuickSorter<T> : AbstractCreatingQuickSorter<T> where T : IComparable
    {
        private static readonly Random Random = new();

        internal override int ComputePivotIndex(List<T> input)
        {
            #pragma warning disable SCS0005
            return Random.Next(input.Count);
            #pragma warning restore SCS0005
        }
    }

    /// <summary>
    /// Sorts Lists using the quicksort algorithm. The pivot is the median of
    /// the first, the middle and the last element of the sublist to be sorted.
    /// </summary>
    public class MedianPivotQuickSorter<T> : AbstractCreatingQuickSorter<T> where T : IComparable
    {
        internal override int ComputePivotIndex(List<T> input)
        {
            int startIndex = 0;
            int middleIndex = input.Count / 2;
            int endIndex = input.Count - 1;

            T a = input[startIndex];
            T b = input[middleIndex];
            T c = input[endIndex];

            if (a.CompareTo(b) > 0)
            {
                if (b.CompareTo(c) > 0)
                {
                    return middleIndex;
                }
                else
                {
                    return a.CompareTo(c) > 0 ? endIndex : startIndex;
                }
            }
            else
            {
                if (b.CompareTo(c) < 0)
                {
                    return middleIndex;
                }
                else
                {
                    return a.CompareTo(c) < 0 ? endIndex : startIndex;
                }
            }
        }
    }

    /// <summary>
    /// Encapsulates a sorting operation and stores its result.
    /// </summary>
    internal class SortExecutor<T> where T : IComparable
    {
        private Func<List<T>> Sort { get; }
        internal List<T> Output { get; set; }

        internal SortExecutor(Func<List<T>> sort)
        {
            Sort = sort;
            Output = new();
        }

        internal void Execute()
        {
            Output = Sort();
        }
    }

    /// <summary>
    /// Sorts lists using quicksort with a median-of-three pivot. Uses threads
    /// for sufficiently large partitions.
    /// </summary>
    public class ThreadQuickSorter<T> : MedianPivotQuickSorter<T> where T : IComparable
    {
        private const int ParallelPartitionThreshold = 256;

        /// <summary>
        /// Sorts large partitions on separate threads.
        /// </summary>
        internal override List<T> SortSublistsAndConcatenate(List<T> smaller,
            List<T> equal, List<T> bigger, int depthLimit,
            int parallelismBudget)
        {
            if (parallelismBudget <= 1
                || smaller.Count < ParallelPartitionThreshold
                || bigger.Count < ParallelPartitionThreshold)
            {
                return base.SortSublistsAndConcatenate(smaller, equal, bigger,
                    depthLimit, parallelismBudget);
            }

            int smallerBudget = parallelismBudget / 2;
            int biggerBudget = parallelismBudget - smallerBudget;
            SortExecutor<T> runner = new(() =>
                Sort(smaller, depthLimit, smallerBudget));

            Thread thread = new(runner.Execute);

            thread.Start();
            List<T> last;
            try
            {
                last = Sort(bigger, depthLimit, biggerBudget);
            }
            finally
            {
                thread.Join();
            }

            List<T> first = runner.Output;

            List<T> result = first;
            result.AddRange(equal);
            result.AddRange(last);
            return result;
        }
    }

    /// <summary>
    /// Sorts lists using quicksort with a median-of-three pivot. Uses tasks
    /// for sufficiently large partitions.
    /// </summary>
    public class TaskQuickSorter<T> : MedianPivotQuickSorter<T> where T : IComparable
    {
        private const int ParallelPartitionThreshold = 256;

        internal override List<T> SortSublistsAndConcatenate(List<T> smaller,
            List<T> equal, List<T> bigger, int depthLimit,
            int parallelismBudget)
        {
            if (parallelismBudget <= 1
                || smaller.Count < ParallelPartitionThreshold
                || bigger.Count < ParallelPartitionThreshold)
            {
                return base.SortSublistsAndConcatenate(smaller, equal, bigger,
                    depthLimit, parallelismBudget);
            }

            int smallerBudget = parallelismBudget / 2;
            int biggerBudget = parallelismBudget - smallerBudget;
            Task<List<T>> smallerTask = Task.Run(() =>
                Sort(smaller, depthLimit, smallerBudget));

            List<T> last = Sort(bigger, depthLimit, biggerBudget);
            List<T> first = smallerTask.GetAwaiter().GetResult();

            List<T> result = first;
            result.AddRange(equal);
            result.AddRange(last);
            return result;
        }
    }

    /// <summary>
    /// Sorts lists using in-place three-way quicksort with a depth-limited
    /// fallback to the .NET sorting implementation.
    /// </summary>
    public class RemovingInsertingQuickSorter<T> : ISorter<T> where T : IComparable
    {
        public List<T> Sort(List<T> input)
        {
            List<T> copy = new(input);
            if (copy.Count > 1)
            {
                int depthLimit = 2 * (int)Math.Log2(copy.Count);
                Sort(copy, 0, copy.Count - 1, depthLimit);
            }
            return copy;
        }

        private static void Sort(List<T> list, int start, int end,
            int depthLimit)
        {
            while (start < end)
            {
                if (depthLimit == 0)
                {
                    list.Sort(start, end - start + 1, null);
                    return;
                }

                depthLimit--;
                T pivot = list[start + ((end - start) / 2)];
                int smallerEnd = start;
                int current = start;
                int biggerStart = end;

                while (current <= biggerStart)
                {
                    int comparison = list[current].CompareTo(pivot);
                    if (comparison < 0)
                    {
                        Swap(list, smallerEnd, current);
                        smallerEnd++;
                        current++;
                    }
                    else if (comparison > 0)
                    {
                        Swap(list, current, biggerStart);
                        biggerStart--;
                    }
                    else
                    {
                        current++;
                    }
                }

                if (smallerEnd - start < end - biggerStart)
                {
                    Sort(list, start, smallerEnd - 1, depthLimit);
                    start = biggerStart + 1;
                }
                else
                {
                    Sort(list, biggerStart + 1, end, depthLimit);
                    end = smallerEnd - 1;
                }
            }
        }

        private static void Swap(List<T> list, int first, int second)
        {
            T temp = list[first];
            list[first] = list[second];
            list[second] = temp;
        }
    }
}
