using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace FileOpenerformClipboard.Helper
{
    public static class PathOpener
    {
        /// <summary>
        /// 開く前に確認する件数
        /// </summary>
        private const int ConfirmCount = 5;

        /// <summary>
        /// 確認画面に並べる最大件数
        /// </summary>
        private const int ConfirmLines = 10;

        /// <summary>
        /// 開くと実行されるファイルの拡張子
        /// </summary>
        private static readonly HashSet<string> s_executableExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".com", ".scr", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".wsf", ".hta", ".msi", ".reg", ".lnk",
        };

        /// <summary>
        /// 書かれた順に全部開く。必要なら先に確認する
        /// </summary>
        public static void Open(IReadOnlyList<string> paths)
        {
            var message = GetConfirmMessage(paths);
            if (message != null
                && MessageBox.Show(message, "コピーしたパスを開く", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            foreach (var path in paths)
            {
                Trace.WriteLine($"Open {path}");
                try
                {
                    Process.Start(path);
                }
                catch (Exception ex) when (ex is Win32Exception || ex is FileNotFoundException)
                {
                    // 開けないものは飛ばして、残りを開く
                    Trace.WriteLine(ex);
                }
            }
        }

        /// <summary>
        /// 開く前の確認文
        /// </summary>
        /// <returns>確認が要らなければnull</returns>
        public static string GetConfirmMessage(IReadOnlyList<string> paths)
        {
            var executables = paths.Where(IsExecutable).ToArray();
            if (paths.Count < ConfirmCount && executables.Length == 0) { return null; }

            // 実行されるものが「ほか n 件」に隠れないよう、先に並べる
            var lines = executables.Select(x => $"・【実行】{x}")
                .Concat(paths.Except(executables).Select(x => $"・{x}"))
                .Take(Math.Max(ConfirmLines, executables.Length))
                .ToList();
            if (paths.Count > lines.Count) { lines.Add($"ほか {paths.Count - lines.Count} 件"); }

            var question = executables.Length > 0
                ? $"exeやバッチなど、開くと実行されるものが {executables.Length} 件あります。\n次の {paths.Count} 件を開いていいですか？"
                : $"次の {paths.Count} 件を開いていいですか？";
            return $"{question}\n\n{string.Join("\n", lines)}";
        }

        private static bool IsExecutable(string path)
            // 名前が.comで終わるフォルダーやURLは除く
            => !path.IsUrl()
                // Windowsは末尾の.や空白を無視して開く
                && s_executableExtensions.Contains(Path.GetExtension(path.TrimEnd('.', ' ')))
                && File.Exists(path);
    }
}
