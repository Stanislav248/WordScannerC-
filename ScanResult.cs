using System.Collections.Generic;

namespace WordScanner
{
    public class ScanResult
    {
        public int                     FilesFound        { get; set; }
        public int                     TotalReplacements { get; set; }
        public string                  ReportPath        { get; set; } = string.Empty;
        public bool                    WasCancelled      { get; set; }
        public Dictionary<string, int> WordFrequency     { get; set; } = new();
    }
}
