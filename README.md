# FileOpenerformClipboard

[![Build Status](https://dev.azure.com/gothwasawasa/FileOpenerformClipboard/_apis/build/status/github_master?branchName=master)](https://dev.azure.com/gothwasawasa/FileOpenerformClipboard/_build/latest?definitionId=6&branchName=master)
[![FOSSA Status](https://app.fossa.io/api/projects/git%2Bgithub.com%2Fkagerouttepaso%2FFileOpenerformClipboard.svg?type=shield)](https://app.fossa.io/projects/git%2Bgithub.com%2Fkagerouttepaso%2FFileOpenerformClipboard?ref=badge_shield)

## ダウンロード

[Release](https://github.com/kagerouttepaso/FileOpenerformClipboard/releases)からダウンロードできます。

## 使い方

1. リンクをコピーする
1. アプリケーションを起動する
1. 複数行に渡るリンク文字列を検索し、最もそれらしいリンクを規定のアプリケーションで開きます(リンクが複数あれば全部開きます)

### 開けるリンクの例

#### URLとか

``` text
http://google.com
https://google.com
```

#### サーバー上のfolderとか

``` text
\\server\folder
```

#### 複数行で記述されたファイルとか

``` text
ex1)
\\server\folder
filename.cpp

ex2)
\\server\folder\
filename.cpp
```

#### ファイルパスが装飾されていても大丈夫(Windowsのファイルパスに使えない記号に限る)

``` text
ex1)
  * \\server\folder\filename.cpp
```

→ Open `\\server\folder\filename.cpp`

``` text
ex2)
  < \\server\folder\
filename.cpp >
```

→ Open `\\server\folder\filename.cpp`

#### 前後に関係ない文字列があってもファイルが開ける

``` text
ex)
ファイルパスをお送りします。
\\Localserver\folder\sub folder\sub_fol
der2\longlongforlder

filename.cpp

以上よろしくお願いいたします。
```

-> Open `\\Localserver\folder\sub folder\sub_folder2\longlongforlder\filename.cpp`

#### 複数のファイルやフォルダーもまとめて開ける

リンクの先頭行(`C:` などのドライブ、`\\`、`http` で始まる行)ごとに1つずつ開きます。
ファイルかフォルダーが1つでも見つかれば、URLは開きません。
5件以上のときと、exeやバッチなど実行されるものがあるときは、開く前に確認します。

``` text
ex)
\\server\folder1
filename1.cpp

\\server\folder2
filename2.cpp
```

-> Open `\\server\folder1\filename1.cpp` and `\\server\folder2\filename2.cpp`

## License
[![FOSSA Status](https://app.fossa.io/api/projects/git%2Bgithub.com%2Fkagerouttepaso%2FFileOpenerformClipboard.svg?type=large)](https://app.fossa.io/projects/git%2Bgithub.com%2Fkagerouttepaso%2FFileOpenerformClipboard?ref=badge_large)