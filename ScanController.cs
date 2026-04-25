using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace WordScanner
{
    public class ScanController
    {
        public event Action<string, int>   FileFound;
        public event Action<int, int, int> ProgressChanged;
        public event Action<string>        StatusChanged;
        public event Action<ScanResult>    Finished;

        public bool   IsPaused    => !_pauseEvent.IsSet;
        public string CurrentFile { get; private set; } = string.Empty;

        private readonly List<string> _words;
        private readonly string       _outputFolder;
        private readonly string       _censorMask = "*******";

        private CancellationTokenSource _cts;
        private ManualResetEventSlim    _pauseEvent;
        private Thread                  _mainThread;

        private int _totalReplacements;
        private int _filesFound;
        private readonly ConcurrentDictionary<string, int> _wordFreq
            = new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private ScanResult _result;

        public ScanController(List<string> words, string outputFolder)
        {
            _words        = words;
            _outputFolder = outputFolder;
        }

        public void Start()
        {
            _cts        = new CancellationTokenSource();
            _pauseEvent = new ManualResetEventSlim(true);
            _result     = new ScanResult();
            _wordFreq.Clear();
            _totalReplacements = 0;
            _filesFound        = 0;

            Directory.CreateDirectory(_outputFolder);

            _mainThread = new Thread(ScanAll) { IsBackground = true, Name = "ScanMainThread" };
            _mainThread.Start();
        }

        public void Pause()  => _pauseEvent.Reset();
        public void Resume() => _pauseEvent.Set();

        public void Stop()
        {
            _cts?.Cancel();
            _pauseEvent?.Set();
        }

        private void ScanAll()
        {
            try
            {
                var token = _cts.Token;

                var drives = DriveInfo.GetDrives()
                                      .Where(d => d.IsReady &&
                                             (d.DriveType == DriveType.Fixed ||
                                              d.DriveType == DriveType.Removable))
                                      .ToList();

                OnStatus($"Знайдено дисків: {drives.Count}. Перерахування файлів...");

                var allFiles = new List<string>();
                foreach (var drive in drives)
                {
                    token.ThrowIfCancellationRequested();
                    allFiles.AddRange(EnumerateFilesSafe(drive.RootDirectory.FullName));
                }

                int total = allFiles.Count;
                if (total == 0)
                {
                    OnStatus("Файлів не знайдено.");
                    Finalize(cancelled: false);
                    return;
                }

                OnStatus($"Всього файлів: {total}. Сканування...");

                int workerCount = Math.Max(2, Environment.ProcessorCount);
                using var semaphore = new SemaphoreSlim(workerCount);

                int processed = 0;
                using var allDone = new CountdownEvent(total);

                foreach (var filePath in allFiles)
                {
                    token.ThrowIfCancellationRequested();
                    semaphore.Wait(token);

                    string fp = filePath;
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try
                        {
                            _pauseEvent.Wait();
                            if (!token.IsCancellationRequested)
                                ProcessFile(fp, total, ref processed, token);
                        }
                        finally
                        {
                            semaphore.Release();
                            allDone.Signal();
                        }
                    });
                }

                allDone.Wait(token);
                Finalize(cancelled: false);
            }
            catch (OperationCanceledException)
            {
                Finalize(cancelled: true);
            }
            catch (Exception ex)
            {
                OnStatus($"Помилка: {ex.Message}");
                Finalize(cancelled: false);
            }
        }

        private void ProcessFile(string path, int totalFiles,
                                  ref int processed, CancellationToken token)
        {
            CurrentFile = path;

            try
            {
                var info = new FileInfo(path);
                if (info.Length == 0 || info.Length > 50 * 1024 * 1024) return;

                string content;
                try { content = File.ReadAllText(path, Encoding.UTF8); }
                catch { return; }

                bool hasAny = _words.Any(w =>
                    content.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);

                if (!hasAny) return;

                int replacements = 0;
                string censored = content;
                foreach (var word in _words)
                {
                    token.ThrowIfCancellationRequested();
                    int count = CountOccurrences(content, word);
                    if (count > 0)
                    {
                        replacements += count;
                        Interlocked.Add(ref _totalReplacements, count);
                        _wordFreq.AddOrUpdate(word, count, (k, v) => v + count);
                        censored = ReplaceIgnoreCase(censored, word, _censorMask);
                    }
                }

                Interlocked.Increment(ref _filesFound);

                string safeName   = MakeSafeName(path);
                string origDest   = Path.Combine(_outputFolder, "originals", safeName);
                string censorDest = Path.Combine(_outputFolder, "censored", safeName);

                Directory.CreateDirectory(Path.GetDirectoryName(origDest));
                Directory.CreateDirectory(Path.GetDirectoryName(censorDest));

                File.Copy(path, origDest, overwrite: true);
                File.WriteAllText(censorDest, censored, Encoding.UTF8);

                FileFound?.Invoke(path, replacements);
            }
            catch (OperationCanceledException) { throw; }
            catch { }
            finally
            {
                int done = Interlocked.Increment(ref processed);
                int pct  = (int)((double)done / totalFiles * 100);
                ProgressChanged?.Invoke(pct, 0, _totalReplacements);
            }
        }

        private void Finalize(bool cancelled)
        {
            string reportPath = Path.Combine(_outputFolder, "report.txt");
            WriteReport(reportPath, cancelled);

            _result.FilesFound        = _filesFound;
            _result.TotalReplacements = _totalReplacements;
            _result.ReportPath        = reportPath;
            _result.WasCancelled      = cancelled;
            _result.WordFrequency     = new Dictionary<string, int>(_wordFreq);

            Finished?.Invoke(_result);
        }

        private void WriteReport(string path, bool cancelled)
        {
            try
            {
                using var sw = new StreamWriter(path, false, Encoding.UTF8);
                sw.WriteLine("════════════════════════════════════════════════════");
                sw.WriteLine("          ЗВІТ СКАНУВАННЯ ЗАБОРОНЕНИХ СЛІВ");
                sw.WriteLine("════════════════════════════════════════════════════");
                sw.WriteLine($"Дата/час:            {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
                sw.WriteLine($"Статус:              {(cancelled ? "Зупинено користувачем" : "Завершено")}");
                sw.WriteLine($"Заборонених слів:    {_words.Count}");
                sw.WriteLine($"Файлів знайдено:     {_filesFound}");
                sw.WriteLine($"Всього замін:        {_totalReplacements}");
                sw.WriteLine($"Папка результатів:   {_outputFolder}");
                sw.WriteLine();
                sw.WriteLine("ТОП-10 НАЙПОПУЛЯРНІШИХ ЗАБОРОНЕНИХ СЛІВ:");
                sw.WriteLine(new string('─', 50));
                int rank = 1;
                foreach (var kv in _wordFreq.OrderByDescending(x => x.Value).Take(10))
                    sw.WriteLine($"  {rank++,2}. {kv.Key,-30} {kv.Value,6} разів");
                sw.WriteLine();
                sw.WriteLine("ЗНАЙДЕНІ ФАЙЛИ:");
                sw.WriteLine(new string('─', 50));
                string origDir = Path.Combine(_outputFolder, "originals");
                if (Directory.Exists(origDir))
                {
                    foreach (var f in Directory.GetFiles(origDir, "*", SearchOption.AllDirectories))
                    {
                        var fi = new FileInfo(f);
                        sw.WriteLine($"  {fi.Length,10} байт  {f}");
                    }
                }
            }
            catch { }
        }

        private IEnumerable<string> EnumerateFilesSafe(string root)
        {
            var queue = new Queue<string>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                string dir = queue.Dequeue();
                string[] files = Array.Empty<string>();
                try { files = Directory.GetFiles(dir); } catch { }
                foreach (var f in files) yield return f;

                string[] subdirs = Array.Empty<string>();
                try { subdirs = Directory.GetDirectories(dir); } catch { }
                foreach (var d in subdirs) queue.Enqueue(d);
            }
        }

        private static int CountOccurrences(string text, string word)
        {
            int count = 0, idx = 0;
            while ((idx = text.IndexOf(word, idx, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                count++;
                idx += word.Length;
            }
            return count;
        }

        private static string ReplaceIgnoreCase(string input, string word, string replacement)
        {
            var sb = new StringBuilder();
            int idx = 0;
            while (true)
            {
                int found = input.IndexOf(word, idx, StringComparison.OrdinalIgnoreCase);
                if (found < 0) { sb.Append(input, idx, input.Length - idx); break; }
                sb.Append(input, idx, found - idx);
                sb.Append(replacement);
                idx = found + word.Length;
            }
            return sb.ToString();
        }

        private static string MakeSafeName(string fullPath)
        {
            return fullPath
                .Replace(":\\", "__")
                .Replace("\\", "__")
                .Replace("/", "__")
                .Replace(":", "_");
        }

        private void OnStatus(string msg) => StatusChanged?.Invoke(msg);
    }
}
