using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Diagnostics;

class Program
{
    // ---------- Sorting algorithms ----------

    static void BubbleSort(int[] arr)
    {
        int n = arr.Length;
        for (int i = 0; i < n - 1; i++)
        {
            bool swapped = false;
            for (int j = 0; j < n - 1 - i; j++)
            {
                if (arr[j] > arr[j + 1])
                {
                    int tmp = arr[j];
                    arr[j] = arr[j + 1];
                    arr[j + 1] = tmp;
                    swapped = true;
                }
            }
            if (!swapped) break; // already sorted
        }
    }

    static void InsertionSort(int[] arr)
    {
        for (int i = 1; i < arr.Length; i++)
        {
            int key = arr[i];
            int j = i - 1;
            while (j >= 0 && arr[j] > key)
            {
                arr[j + 1] = arr[j];
                j--;
            }
            arr[j + 1] = key;
        }
    }

    static void BuiltInSort(int[] arr)
    {
        Array.Sort(arr);
    }

    // ---------- Input data generators ----------

    static int[] GenerateRandom(int n, Random rnd)
    {
        int[] a = new int[n];
        for (int i = 0; i < n; i++) a[i] = rnd.Next(0, 1_000_000);
        return a;
    }

    // Sorted array where about 5% of the elements are out of place
    // (n * 0.05 / 2 random swaps, each swap displaces 2 elements).
    static int[] GenerateAlmostSorted(int n, Random rnd)
    {
        int[] a = new int[n];
        for (int i = 0; i < n; i++) a[i] = i;
        int swaps = (int)(n * 0.05 / 2);
        for (int s = 0; s < swaps; s++)
        {
            int x = rnd.Next(n);
            int y = rnd.Next(n);
            (a[x], a[y]) = (a[y], a[x]);
        }
        return a;
    }

    static int[] GenerateReversed(int n)
    {
        int[] a = new int[n];
        for (int i = 0; i < n; i++) a[i] = n - i;
        return a;
    }

    // ---------- Helpers ----------

    static bool IsSorted(int[] a)
    {
        for (int i = 1; i < a.Length; i++)
            if (a[i - 1] > a[i]) return false;
        return true;
    }

    static double TimeSort(Action<int[]> sort, int[] data)
    {
        int[] copy = (int[])data.Clone();   // each algorithm gets the same data
        Stopwatch sw = Stopwatch.StartNew();
        sort(copy);
        sw.Stop();
        if (!IsSorted(copy))
            throw new Exception("Sorting failed: result is not sorted!");
        return sw.Elapsed.TotalMilliseconds;
    }

    static double Mean(List<double> v)
    {
        double sum = 0;
        foreach (double x in v) sum += x;
        return sum / v.Count;
    }

    static double StdDev(List<double> v)
    {
        double m = Mean(v);
        double sum = 0;
        foreach (double x in v) sum += (x - m) * (x - m);
        return Math.Sqrt(sum / (v.Count - 1)); // sample standard deviation
    }

    // ---------- Main experiment ----------

    static void Main()
    {
        int[] sizes = { 100, 500, 1000, 2000, 5000 };
        string[] inputTypes = { "Random", "AlmostSorted", "Reversed" };
        const int runs = 10;

        var algorithms = new (string Name, Action<int[]> Sort)[]
        {
            ("Bubble", BubbleSort),
            ("Insertion", InsertionSort),
            ("Array.Sort", BuiltInSort)
        };

        Random rnd = new Random(12345); // fixed seed: reproducible results

        // Warm-up so JIT compilation does not distort the first measurements
        foreach (var alg in algorithms)
            for (int w = 0; w < 3; w++)
                TimeSort(alg.Sort, GenerateRandom(1000, rnd));

        var csv = new List<string>();
        csv.Add("InputType,Size,Algorithm,MeanMs,StdDevMs");

        foreach (string type in inputTypes)
        {
            Console.WriteLine($"\n=== {type} ===");
            Console.WriteLine($"{"Size",6} {"Algorithm",-12} {"Mean (ms)",12} {"StdDev (ms)",12}");

            foreach (int n in sizes)
            {
                // times[algorithm index] = list of the 10 measured times
                var times = new List<double>[algorithms.Length];
                for (int a = 0; a < algorithms.Length; a++)
                    times[a] = new List<double>();

                for (int r = 0; r < runs; r++)
                {
                    // Fresh data for every run; all algorithms sort the same data
                    int[] data;
                    if (type == "Random")
                        data = GenerateRandom(n, rnd);
                    else if (type == "AlmostSorted")
                        data = GenerateAlmostSorted(n, rnd);
                    else
                        data = GenerateReversed(n);

                    for (int a = 0; a < algorithms.Length; a++)
                        times[a].Add(TimeSort(algorithms[a].Sort, data));
                }

                for (int a = 0; a < algorithms.Length; a++)
                {
                    double mean = Mean(times[a]);
                    double sd = StdDev(times[a]);
                    Console.WriteLine($"{n,6} {algorithms[a].Name,-12} {mean,12:F4} {sd,12:F4}");
                    csv.Add(string.Join(",",
                        type, n, algorithms[a].Name,
                        mean.ToString("F6", CultureInfo.InvariantCulture),
                        sd.ToString("F6", CultureInfo.InvariantCulture)));
                }
            }
        }

        File.WriteAllLines("results.csv", csv);
        Console.WriteLine("\nResults saved to results.csv (open it in Excel to make the graphs).");
    }
}




