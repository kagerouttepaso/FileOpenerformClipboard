using FileOpenerformClipboard.Helper;
using FileOpenerformClipboard.Search;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;

namespace FileOpenerFromClipboardGui
{
    /// <summary>
    /// ViewModel
    /// </summary>
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// 進捗
        /// </summary>
        public double Progress
        {
            get => _progress;
            private set
            {
                if (_progress == value) { return; }
                _progress = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Progress)));
            }
        }

        private double _progress;

        public MainWindowViewModel()
        {
            Progress = 0;
        }

        /// <summary>
        /// 検索開始
        /// </summary>
        /// <returns></returns>
        public async Task RunAsync()
        {
            Progress = 0;

            //文字列読み取り
            var clipboardString = ClipboardHelper.Instance.GetText();
            if (clipboardString == null) return;

            // 検索クラス生成
            var Searcher = new Searcher(clipboardString);

            Trace.WriteLine($"search {Searcher.CandidatesSize} file paths");

            //検索開始
            var hitPaths = Searcher.GetValidPathsAsync(32);

            // 検索中のプログレスバー更新
            var t = Task.Run(async () =>
            {
                var waitTime = TimeSpan.FromSeconds(1.0 / 60);
                while (!hitPaths.IsCompleted)
                {
                    Trace.WriteLine($"{Searcher.Progress:#0.0%} {Searcher.NowCount}/{Searcher.CandidatesSize} {Searcher.Hits}");
                    Progress = Searcher.Progress * 100;
                    await Task.Delay(waitTime) // = 60fps
                        .ConfigureAwait(false);
                }

                Progress = Searcher.Progress * 100;
                Trace.WriteLine($"{Searcher.Progress:#0.0%} {Searcher.NowCount}/{Searcher.CandidatesSize} {Searcher.Hits}");
            });

            await Task.WhenAll(hitPaths, t);

            //ヒットしていれば開く
            PathOpener.Open(await hitPaths);
        }
    }
}
