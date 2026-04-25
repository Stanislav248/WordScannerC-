using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace WordScanner
{
    static class Program
    {
        private const string MutexName = "Global\\WordScanner_SingleInstance_Mutex";

        [STAThread]
        static void Main(string[] args)
        {
            using var mutex = new Mutex(true, MutexName, out bool createdNew);
            if (!createdNew)
            {
                if (!args.Contains("--no-gui"))
                    MessageBox.Show("Програма вже запущена!", "Word Scanner",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    Console.Error.WriteLine("[WordScanner] Програма вже запущена.");
                return;
            }

            if (args.Contains("--no-gui"))
            {
                RunCli(args);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }

        private static void RunCli(string[] args)
        {
            string wordsFile = GetArg(args, "--words");
            string outputDir = GetArg(args, "--output");

            if (wordsFile == null || outputDir == null)
            {
                Console.WriteLine("Використання: WordScanner.exe --no-gui --words=<файл> --output=<папка>");
                return;
            }

            if (!File.Exists(wordsFile))
            {
                Console.Error.WriteLine($"Файл слів не знайдено: {wordsFile}");
                return;
            }

            var words = File.ReadAllLines(wordsFile)
                            .Select(w => w.Trim())
                            .Where(w => w.Length > 0)
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();

            if (words.Count == 0)
            {
                Console.Error.WriteLine("Файл слів порожній.");
                return;
            }

            Console.WriteLine($"[WordScanner] Слів: {words.Count}, результати: {outputDir}");

            using var done = new ManualResetEventSlim(false);
            var controller = new ScanController(words, outputDir);

            controller.FileFound      += (path, repl) => Console.WriteLine($"  [+] ({repl} замін) {path}");
            controller.StatusChanged  += msg           => Console.WriteLine($"  [>] {msg}");
            controller.Finished       += result =>
            {
                Console.WriteLine($"\n[WordScanner] Завершено. Файлів: {result.FilesFound}, замін: {result.TotalReplacements}");
                Console.WriteLine($"  Звіт: {result.ReportPath}");
                int rank = 1;
                foreach (var kv in result.WordFrequency.OrderByDescending(x => x.Value).Take(10))
                    Console.WriteLine($"    {rank++,2}. {kv.Key,-30} {kv.Value} разів");
                done.Set();
            };

            controller.Start();
            done.Wait();
        }

        private static string GetArg(string[] args, string name)
        {
            foreach (var a in args)
                if (a.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))
                    return a.Substring(name.Length + 1);
            return null;
        }
    }
}
