using System.Diagnostics;

namespace MatrixCalculator
{
    internal class Program
    {
        static readonly int[] Sizes = [10, 100, 1000, 2000, 3000];
        static readonly int Threads = 20;

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var rng = new Random(42);

            Warmup(rng);
            PrintHeader();

            var summary = new List<(int size, double single, double parallel, double? speedup)>();

            foreach (int n in Sizes)
            {
                Console.WriteLine($"\n  Matrica {n} x {n}");
                

                double[]? A = null, B = null, Bt = null;
                try
                {
                    A  = GenerateMatrix(n, rng);
                    B  = GenerateMatrix(n, rng);
                    Bt = Transpose(B, n);
                }
                catch (OutOfMemoryException)
                {
                    Console.WriteLine("    Nepakanka atminties");
                    summary.Add((n, 0, 0, null));
                    continue;
                }

                var (_, tSingle) = Bench(() => MultiplySingle(A, Bt, n));
                var (_, tPar)    = Bench(() => MultiplyThreaded(A, Bt, n, Threads));

                double? speedup = tPar > 0 ? tSingle / tPar : null;

                Console.WriteLine($"    Paprastas  (1 gija):       {FmtTime(tSingle),10}");

                Console.WriteLine($"    Daugiagijis ({Threads} g.):      {FmtTime(tPar),10}");

                if (speedup.HasValue)
                    Console.WriteLine($"    Pagreitejimas:             {speedup.Value:F2}x");

                summary.Add((n, tSingle, tPar, speedup));

            }

            PrintSummary(summary);
        }

     

        static double[] MultiplySingle(double[] A, double[] Bt, int n)
        {
            var C = new double[n * n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    double sum = 0;
                    int rowA  = i * n;
                    int rowBt = j * n;
                    for (int k = 0; k < n; k++)
                        sum += A[rowA + k] * Bt[rowBt + k];
                    C[i * n + j] = sum;
                }
            }
            return C;
        }

        static double[] MultiplyThreaded(double[] A, double[] Bt, int n, int threadCount)
        {
            var C = new double[n * n];
            var threads = new Thread[threadCount];

            int rowsPerThread = n / threadCount;
            int remainder = n % threadCount;

            int startRow = 0;
            for (int t = 0; t < threadCount; t++)
            {
                int from = startRow;
                int rowCount = rowsPerThread + (t < remainder ? 1 : 0);
                int to = from + rowCount;
                startRow = to;

                threads[t] = new Thread(() =>
                {
                    for (int i = from; i < to; i++)
                    {
                        int rowA = i * n;
                        for (int j = 0; j < n; j++)
                        {
                            double sum = 0;
                            int rowBt = j * n;
                            for (int k = 0; k < n; k++)
                                sum += A[rowA + k] * Bt[rowBt + k];
                            C[i * n + j] = sum;
                        }
                    }
                });

                threads[t].Start();
            }

            foreach (var thread in threads)
                thread.Join();

            return C;
        }

        static double[] Transpose(double[] B, int n)
        {
            var Bt = new double[n * n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    Bt[j * n + i] = B[i * n + j];
            return Bt;
        }


        static double[] GenerateMatrix(int n, Random rng)
        {
            var m = new double[n * n];
            for (int i = 0; i < m.Length; i++)
                m[i] = rng.NextDouble();
            return m;
        }

        static (double[] result, double elapsed) Bench(Func<double[]> fn)
        {
            var sw = Stopwatch.StartNew();
            var r = fn();
            sw.Stop();
            return (r, sw.Elapsed.TotalSeconds);
        }

        static void Warmup(Random rng)
        {
            var a  = GenerateMatrix(50, rng);
            var bt = Transpose(GenerateMatrix(50, rng), 50);
            MultiplySingle(a, bt, 50);
            MultiplyThreaded(a, bt, 50, Threads);
        }

      

        static void PrintHeader()
        {
            Console.WriteLine(new string('=', 70));
            Console.WriteLine("  MATRICU DAUGINIMO GREICIO PALYGINIMAS");
            Console.WriteLine($"  Loginiai procesoriai (threads) : {Threads}");
            Console.WriteLine($"  Metodai : paprastas (1 gija) vs Thread ({Threads} giju)");
            Console.WriteLine(new string('=', 70));
        }

        static void PrintSummary(List<(int size, double single, double parallel, double? speedup)> rows)
        {
            Console.WriteLine($"\n{new string('=', 70)}");
            Console.WriteLine("  Rezultatai");
            Console.WriteLine(new string('=', 70));
            Console.WriteLine($"  {"Dydis",7}  {"1 gija",10}  {$"{Threads} giju",10}  {"Pagreit.",10}");
            Console.WriteLine($"  {new string('-', 52)}");
            foreach (var (size, single, parallel, speedup) in rows)
            {
                string sp = speedup.HasValue ? $"{speedup.Value:F2}x" : "N/A";
                string par = parallel > 0 ? FmtTime(parallel) : "N/A";
                Console.WriteLine($"  {size,7}  {FmtTime(single),10}  {par,10}  {sp,10}");
            }
            Console.WriteLine();
        }

        static string FmtTime(double? t)
        {
            if (t is null)  return "N/A";
            if (t < 0.0001) return $"{t * 1e6:F0} us";
            if (t < 1)      return $"{t * 1000:F1} ms";
            return $"{t:F2} s";
        }
    }
}
