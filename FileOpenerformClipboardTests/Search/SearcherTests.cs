using FileOpenerformClipboard.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;

namespace FileOpenerformClipboard.Search.Tests
{
    [TestClass()]
    public class SearcherTests
    {
        private string _root;
        private string _folderA;
        private string _folderB;
        private string _fileA;
        private string _fileB;

        [TestInitialize()]
        public void Initialize()
        {
            _root = Path.Combine(Path.GetTempPath(), "FileOpenerTests_" + Guid.NewGuid().ToString("N"));
            _folderA = Directory.CreateDirectory(Path.Combine(_root, "資料 A")).FullName;
            _folderB = Directory.CreateDirectory(Path.Combine(_root, "資料 B")).FullName;
            _fileA = Path.Combine(_folderA, "ファイルA.txt");
            _fileB = Path.Combine(_folderB, "ファイルB.txt");
            File.WriteAllText(_fileA, "");
            File.WriteAllText(_fileB, "");
            File.WriteAllText(Path.Combine(_folderA, "ファイルA2.txt"), "");
        }

        [TestCleanup()]
        public void Cleanup() => Directory.Delete(_root, true);

        private static void AssertPaths(string clipboard, params string[] expected)
            => CollectionAssert.AreEqual(expected, new Searcher(clipboard).GetValidPathsAsync(32).Result.ToArray(), clipboard);

        [TestMethod()]
        public void フォルダーの下にファイル名が並ぶときは最初のファイルだけ()
            => AssertPaths($"{_folderA}\r\nファイルA.txt\r\nファイルA2.txt", _fileA);

        [TestMethod()]
        public void フォルダーとファイル名の組が複数あれば全部()
            => AssertPaths($"{_folderA}\r\nファイルA.txt\r\n \r\n{_folderB}\r\nファイルB.txt", _fileA, _fileB);

        [TestMethod()]
        public void フォルダーが並ぶときは全部()
            => AssertPaths($"{_folderA}\r\n{_folderB}", _folderA, _folderB);

        [TestMethod()]
        public void 途中で改行されたパスや飾りの付いたパスが複数あっても全部()
        {
            AssertPaths(
                $"> {_fileA.Insert(_fileA.Length - 6, "\r\n> ")}\r\n以上です。\r\n\"{_fileB}\"",
                _fileA, _fileB);
            // 空白の位置での折り返し
            AssertPaths($"{_fileA.Replace("資料 A", "資料\r\nA")}\r\n<{_fileB}>", _fileA, _fileB);
        }

        [TestMethod()]
        public void 見つからないパスは飛ばし同じパスは1回だけ()
            => AssertPaths($"{_fileB}\r\n{_root}\\none\\x.txt\r\n{_fileA}\r\n{_fileB}", _fileB, _fileA);

        [TestMethod()]
        public void ファイルかURLのどちらか一方だけ()
        {
            AssertPaths($"https://example.com/{new string('a', 300)}\r\n{_fileA}\r\nhttps://example.com/", _fileA);
            AssertPaths("https://example.com/a\r\nhttps://example.com/b", "https://example.com/a", "https://example.com/b");
            AssertPaths($"{_root}\\none\\x.txt\r\nhttps://example.com/c", "https://example.com/c");
        }

        [TestMethod()]
        public void フォルダーとその中のファイルがどちらもフルパスなら両方()
            => AssertPaths($"{_folderA}\r\n{_fileA}", _folderA, _fileA);

        [TestMethod()]
        public void ファイルのパスは空行をまたいでもつながる()
            => AssertPaths($"{_folderA}\r\n\r\nファイルA.txt", _fileA);

        [TestMethod()]
        public void URLは折り返しだけつながり空行の先とはつながらない()
        {
            AssertPaths("https://example.com/a\r\n\r\nThanks,\r\nJohn", "https://example.com/a");
            AssertPaths("https://example.com/aaaa/\r\nbbbb?x=1", "https://example.com/aaaa/bbbb?x=1");
            AssertPaths("> https://example.com\r\n> /aaaa/", "https://example.com/aaaa/");
            AssertPaths("/ <https://example.com/a> /", "https://example.com/a");
        }

        [TestMethod()]
        public void 実行されるものか5件以上なら開く前に確認()
        {
            var bat = Path.Combine(_folderB, "実行.BAT");
            File.WriteAllText(bat, "");
            var comFolder = Directory.CreateDirectory(Path.Combine(_root, "example.com")).FullName;

            Assert.IsNull(PathOpener.GetConfirmMessage(new string[0]));
            Assert.IsNull(PathOpener.GetConfirmMessage(new[] { _fileA, _fileB, _folderA, comFolder }));
            Assert.IsNull(PathOpener.GetConfirmMessage(new[] { "https://example.com" }));
            StringAssert.Contains(PathOpener.GetConfirmMessage(new[] { _fileA, _fileB, _folderA, _folderB, comFolder }), "次の 5 件");
            StringAssert.Contains(PathOpener.GetConfirmMessage(new[] { bat }), "【実行】" + bat);
            // Windowsは末尾の.を無視するので、付いていても実行される
            StringAssert.Contains(PathOpener.GetConfirmMessage(new[] { bat + "." }) ?? "", "【実行】" + bat);
            // 件数が多くても、実行されるものは一覧から漏れない
            var many = Enumerable.Range(0, 20).Select(i => $"{_fileA}{i}").Append(bat).ToArray();
            StringAssert.Contains(PathOpener.GetConfirmMessage(many), "【実行】" + bat);
            StringAssert.Contains(PathOpener.GetConfirmMessage(many), "ほか 11 件");
        }

        [TestMethod()]
        public void 何も見つからなければ空()
        {
            AssertPaths("");
            AssertPaths("お疲れ様です。\r\n以上です。");
        }
    }
}
