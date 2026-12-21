using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

namespace NetSorter;

internal class Program
{
    private static void Main(string[] args)
    {
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}

public enum InputDistribution
{
    Random,
    Ordered
}

[MemoryDiagnoser]
public class SorterBenchmarks
{
    private readonly ISorter<int> _standardApiSorter = new StandardApiSorter<int>();
    private readonly ISorter<int> _bubbleSorter = new BubbleSorter<int>();
    private readonly ISorter<int> _firstPivotQuickSorter = new FirstIsPivotQuickSorter<int>();
    private readonly ISorter<int> _randomPivotQuickSorter = new RandomPivotQuickSorter<int>();
    private readonly ISorter<int> _medianPivotQuickSorter = new MedianPivotQuickSorter<int>();
    private readonly ISorter<int> _threadQuickSorter = new ThreadQuickSorter<int>();
    private readonly ISorter<int> _taskQuickSorter = new TaskQuickSorter<int>();
    private readonly ISorter<int> _removingInsertingQuickSorter = new RemovingInsertingQuickSorter<int>();
    private List<int> _input = new();

    [Params(100, 1_000)]
    public int Size { get; set; }

    [Params(InputDistribution.Random, InputDistribution.Ordered)]
    public InputDistribution Distribution { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        if (Distribution == InputDistribution.Ordered)
        {
            _input = Enumerable.Range(0, Size).ToList();
            return;
        }

        Random random = new(42);
        _input = Enumerable.Range(0, Size)
            .Select(_ => random.Next())
            .ToList();
    }

    [Benchmark(Baseline = true)]
    public List<int> StandardLibrarySort() => _standardApiSorter.Sort(_input);

    [Benchmark]
    public List<int> BubbleSort() => _bubbleSorter.Sort(_input);

    [Benchmark]
    public List<int> FirstPivotQuickSort() => _firstPivotQuickSorter.Sort(_input);

    [Benchmark]
    public List<int> RandomPivotQuickSort() => _randomPivotQuickSorter.Sort(_input);

    [Benchmark]
    public List<int> MedianPivotQuickSort() => _medianPivotQuickSorter.Sort(_input);

    [Benchmark]
    public List<int> ThreadQuickSort() => _threadQuickSorter.Sort(_input);

    [Benchmark]
    public List<int> TaskQuickSort() => _taskQuickSorter.Sort(_input);

    [Benchmark]
    public List<int> RemovingInsertingQuickSort() => _removingInsertingQuickSorter.Sort(_input);
}
