using FileOpenerformClipboard.Helper;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FileOpenerformClipboard.Search
{
    public class Searcher
    {
        private static readonly char[] s_icPre = Constants.InvalidCharsWindowsPath
            .Except(Constants.ValidCharsUrlPath)
            .ToArray();

        private static readonly char[] s_icPost = s_icPre
            .Append('\\')
            .ToArray();

        /// <summary>
        /// URLの一部として両端の/を残すときに、削除する文字
        /// </summary>
        private static readonly char[] s_icUrl = s_icPost
            .Except(new[] { '/' })
            .ToArray();

        /// <summary>
        /// くっ付ける行数
        /// 5行より多く分割する人はめったにいないはず
        /// </summary>
        private static readonly int s_concatLineSize = 5;

        /// <summary>
        /// ファイルパスの候補。先頭行ごとに1要素
        /// </summary>
        private readonly Lazy<string[][]> _filePathCandidates;

        /// <summary>
        /// URLの候補。先頭行ごとに1要素
        /// </summary>
        private readonly Lazy<string[][]> _urlCandidates;

        /// <summary>
        /// 候補数
        /// </summary>
        public long CandidatesSize => _filePathCandidates.Value.Concat(_urlCandidates.Value).Sum(x => x.LongLength);

        /// <summary>
        /// 進捗
        /// </summary>
        public double Progress { get => _nowCount == 0 ? 0.0 : (double)_nowCount / CandidatesSize; }

        /// <summary>
        /// 検査策済みの候補数
        /// </summary>
        public int NowCount => _nowCount;

        /// <summary>
        /// 検索済みの候補数
        /// </summary>
        private volatile int _nowCount;

        /// <summary>
        /// 検索ヒット数
        /// </summary>
        public int Hits => _hits;

        private volatile int _hits;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="clipboardString"></param>
        public Searcher(string clipboardString)
        {
            var rows = new Lazy<Row[]>(() => ParseRows(clipboardString));

            _filePathCandidates = new Lazy<string[][]>(() =>
                SplitBlocks(rows.Value, x => x.IsFilePath, x => !x.IsHead)
                    .Select(block => block.Select(x => x.Text).FilePathBuilder().ToArray())
                    .ToArray());

            _urlCandidates = new Lazy<string[][]>(() =>
                // 折り返されたURLの途中に空行は入らないので、空行でも区切る
                SplitBlocks(rows.Value, x => x.IsUrl, x => !x.IsHead && !x.IsAfterBlank)
                    .Select(block => BuildUrls(block.Select(x => x.UrlText))
                        .Concat(BuildUrls(block.Select(x => x.Text)))
                        .Distinct()
                        .ToArray())
                    .ToArray());
        }

        /// <summary>
        /// 有効なパス検索
        /// ファイルかフォルダーが1つでもあればそれだけを返し、1つもなければURLを返す
        /// </summary>
        /// <returns>先頭行ごとに最も文字数の多い有効なパス(書かれた順、重複なし)</returns>
        public async Task<IReadOnlyList<string>> GetValidPathsAsync(int? parallelCount = null)
        {
            _hits = 0;
            _nowCount = 0;

            return await Task.Run(() =>
            {
                Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;

                var paths = SearchLongest(_filePathCandidates.Value, x => Directory.Exists(x) || File.Exists(x), parallelCount)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                if (paths.Length > 0) { return paths; }

                return SearchLongest(_urlCandidates.Value, x => x.IsUrl(), parallelCount)
                    .Distinct()
                    .ToArray();
            })
            .ConfigureAwait(false);
        }

        /// <summary>
        /// 先頭行ごとに、最も長い有効な候補を1つずつ探す
        /// </summary>
        private IEnumerable<string> SearchLongest(string[][] candidates, Func<string, bool> isValid, int? parallelCount)
        {
            var hitNames = new string[candidates.Length];
            Parallel.ForEach(
                source: candidates
                    .SelectMany((names, index) => names.Select(name => (index, name)))
                    // 長い候補から調べる
                    .OrderByDescending(x => x.name.Length),
                parallelOptions: new ParallelOptions()
                {
                    MaxDegreeOfParallelism = parallelCount ?? -1,
                },
                body: x =>
                {
                    ref var hitName = ref hitNames[x.index];
                    if ((hitName?.Length ?? 0) >= x.name.Length) { return; }

                    Interlocked.Increment(ref _nowCount);
                    Thread.Sleep(10);
                    if (!isValid(x.name)) { return; }

                    Interlocked.Increment(ref _hits);
                    Debug.WriteLine(x.name);

                    // Lock Free Update
                    string baseValue;
                    do
                    {
                        baseValue = hitName;
                        if ((baseValue?.Length ?? 0) >= x.name.Length) { return; }
                    } while (baseValue != Interlocked.CompareExchange(ref hitName, x.name, baseValue));
                });

            return hitNames.Where(x => x != null);
        }

        /// <summary>
        /// 先頭行と、それに続く行を、最大5行ずつ取り出す
        /// </summary>
        private static IEnumerable<Row[]> SplitBlocks(Row[] rows, Func<Row, bool> isHead, Func<Row, bool> isContinued)
            => Enumerable.Range(0, rows.Length)
                .Where(i => isHead(rows[i]))
                .Select(i => rows
                    .Skip(i + 1)
                    .Take(s_concatLineSize - 1)
                    .TakeWhile(isContinued)
                    .Prepend(rows[i])
                    .ToArray());

        /// <summary>
        /// URLに空白や\は使えないので、そのままつなげるだけ
        /// </summary>
        private static IEnumerable<string> BuildUrls(IEnumerable<string> rows) => rows.JointTailStrings(new[] { "" });

        private static Row[] ParseRows(string clipboardString)
        {
            var rows = new List<Row>();
            var isAfterBlank = false;
            foreach (var line in clipboardString.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
            {
                var text = TrimDecoration(line, s_icPre, s_icPost);
                if (text.Length == 0)
                {
                    isAfterBlank = true;
                    continue;
                }
                rows.Add(new Row(text, TrimDecoration(line, s_icUrl, s_icUrl), isAfterBlank));
                isAfterBlank = false;
            }
            return rows.ToArray();
        }

        /// <summary>
        /// 行両端の無効文字を削除する
        /// 単純に空白だけでなく、下記のURLのような
        /// 両側にファイルパスに使えない記号で修飾された文字も削除する
        /// __&lt;__URL__&gt;
        /// </summary>
        private static string TrimDecoration(string str, char[] pre, char[] post)
        {
            var t = str.Trim().TrimStart(pre).TrimEnd(post);
            // 除去する文字がなくなるまで再帰する
            return t.Length == str.Length ? t : TrimDecoration(t, pre, post);
        }

        /// <summary>
        /// 装飾を削除した行
        /// </summary>
        private class Row
        {
            public Row(string text, string urlText, bool isAfterBlank)
            {
                Text = text;
                UrlText = urlText;
                IsAfterBlank = isAfterBlank;
                IsFilePath = text.IsFilePath();
                IsUrl = text.IsUrl();
            }

            public string Text { get; }

            /// <summary>
            /// 両端の/を残した文字列
            /// </summary>
            public string UrlText { get; }

            /// <summary>
            /// 直前が空行か
            /// </summary>
            public bool IsAfterBlank { get; }

            public bool IsFilePath { get; }

            public bool IsUrl { get; }

            public bool IsHead => IsFilePath || IsUrl;
        }
    }
}
