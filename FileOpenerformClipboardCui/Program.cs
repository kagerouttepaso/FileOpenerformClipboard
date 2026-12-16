using FileOpenerformClipboard.Helper;
using FileOpenerformClipboard.Search;
using System.Diagnostics;
using System.Threading;

namespace FileOpenerformClipboardCui
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            var clipboardString = ClipboardHelper.Instance.GetText();
            if (clipboardString == null) return;

            var Searcher = new Searcher(clipboardString);

            Debug.WriteLine("search {0} file paths", Searcher.CandidatesSize);

            var hitPaths = Searcher.GetValidPathsAsync();
            while (!hitPaths.IsCompleted)
            {
                Debug.WriteLine(Searcher.Progress.ToString("##.0%"));
                Thread.Sleep(500);
            }

            //ヒットしていれば開く
            PathOpener.Open(hitPaths.Result);
        }
    }
}