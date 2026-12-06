<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/hero-dark.png">
  <img src=".github/readme/hero-light.png" alt="ModernLrc: every lyric, on time. A song.lrc file with voice markers and word timing, and three lines of C# that find the line playing at 40 seconds.">
</picture>

<p align="center">
  <a href="https://www.nuget.org/packages/ModernLrc"><img src="https://img.shields.io/nuget/v/ModernLrc?style=flat-square" alt="NuGet version"></a>
  <a href="https://www.nuget.org/packages/ModernLrc"><img src="https://img.shields.io/nuget/dt/ModernLrc?style=flat-square" alt="NuGet downloads"></a>
  <a href="https://github.com/Anthonyy232/ModernLrcParser/actions/workflows/checks.yml"><img src="https://img.shields.io/github/actions/workflow/status/Anthonyy232/ModernLrcParser/checks.yml?style=flat-square&label=CI" alt="CI"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Anthonyy232/ModernLrcParser?style=flat-square" alt="License"></a>
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/ModernLrc"><b>Get ModernLrc on NuGet</b></a>
  &nbsp;·&nbsp;
  <a href="https://anthonyy232.github.io/ModernLrcParser/"><b>Documentation</b></a>
  &nbsp;·&nbsp;
  <a href="https://anthonyy232.github.io/ModernLrcParser/api/ModernLrc.html"><b>API reference</b></a>
</p>

ModernLrc is a fast LRC (lyrics) parser and writer for .NET 10 and .NET 11. It reads plain and Enhanced LRC, reports malformed input as diagnostics instead of throwing, looks up the line for a playback position, and writes documents back out. It is Native AOT compatible, trim-safe, and has no dependencies outside the BCL.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/feature-parse-dark.png">
  <img src=".github/readme/feature-parse-light.png" alt="01. Text in, typed lines out. LrcParser.Parse on five lines of LRC prints the title and artist, then four timed lines: the line with two timestamps appears twice.">
</picture>

`LrcParser.Parse` returns the document and the diagnostics reported while parsing. It reads strings, spans, readers, bytes, streams and files, sync and async, and detects the encoding of byte input.

Malformed input doesn't throw. Each problem gets a stable code, a severity and a line and column, and parsing carries on:

```csharp
var result = LrcParser.Parse("""
    [00:12]Paper lanterns on the water
    [0x:17.40]Drifting where the river bends
    [00:23.10]Carry me home
    """);

Console.WriteLine($"{result.Document.Lines.Count} lines, errors: {result.HasErrors}");
foreach (var d in result.Diagnostics)
    Console.WriteLine($"{d.Code} {d.Severity} L{d.Line}:C{d.Column} {d.Message}");
```

```text
2 lines, errors: True
LRC0030 Info L1:C1 Non-standard timestamp variant '[00:12]' accepted.
LRC0002 Error L2:C1 '[0x:17.40]' is not a valid timestamp.
LRC0050 Info L2:C11 Free text without timestamp dropped.
```

`LrcStrictness.Strict` throws on the first error instead. Every code is listed in the [diagnostics reference](https://anthonyy232.github.io/ModernLrcParser/articles/diagnostics-reference.html).

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/feature-karaoke-dark.png">
  <img src=".github/readme/feature-karaoke-light.png" alt="02. Karaoke, word by word. FindLineAt returns the enhanced line at 24 seconds; of its three words, Carry and me are marked sung and home is not.">
</picture>

A line with `<mm:ss.xx>` word timing parses to an `LrcEnhancedLine` with one `LrcWord` per word. `FindLineAt` is a binary search for the line at a playback position, and `LinesInRange` returns the lines coming up. Both apply the file's `[offset:N]`. See [Playback](https://anthonyy232.github.io/ModernLrcParser/articles/playback.html).

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/feature-duet-dark.png">
  <img src=".github/readme/feature-duet-light.png" alt="03. Duets keep their voices. Four lines with M, F and D markers print as Male, Male, Female and Duet: the unmarked second line inherits Male.">
</picture>

Walaoke `M:`, `F:` and `D:` markers apply to their line and every line after it until the next marker. Each line's `EffectiveVoice` is already resolved, so a player can colour lines without tracking state.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/feature-roundtrip-dark.png">
  <img src=".github/readme/feature-roundtrip-light.png" alt="04. Out as it came in. A parsed document is shifted by 1.5 seconds and written back with its offset tag, grouped timestamps, voice marker and word timing; parsing the output gives an equal document, within the documented round-trip limits.">
</picture>

Documents are immutable records. Edit one with `LrcDocumentBuilder` or a `with` expression, then write it to a string, writer, stream, buffer or file. Writing a document and parsing it again gives an equal document, within the [round-trip limits](https://anthonyy232.github.io/ModernLrcParser/articles/getting-started.html#round-trips): timestamps are written as `mm:ss.xx` unless you ask for milliseconds.

## Install

```sh
dotnet add package ModernLrc
```

Requires .NET 10 or later.

## Quick start

```csharp
using ModernLrc;
using ModernLrc.Model;

// Parse
var result = LrcParser.Parse("[ti:Demo]\n[00:01.00]hello\n");
Console.WriteLine(result.Document.Metadata.Title); // Demo

// Author + write
var doc = new LrcDocumentBuilder()
    .WithTitle("My Song")
    .AddLine("00:12.00", "first line")
    .AddLine("00:14.20", "second line", LrcVoice.Female)
    .Build();
string lrc = LrcWriter.Write(doc);
```

[Getting started](https://anthonyy232.github.io/ModernLrcParser/articles/getting-started.html) walks through parsing, editing, writing and async use.

## Supported LRC

| Form | Example | Result |
|---|---|---|
| Basic line | `[00:12.00]text` | One `LrcPlainLine` |
| Multi-timestamp line | `[00:23.10][01:04.60]text` | One line per timestamp, sorted by time; written back as a group |
| Enhanced LRC word timing | `[00:23.10]<00:23.10>Carry <00:23.80>me` | One `LrcEnhancedLine` with a timestamp per word |
| Walaoke voice markers | `[00:30.00]M: text`, `F:`, `D:` | `EffectiveVoice` on that line and the lines after it |
| Metadata tags | `[ti:]` `[ar:]` `[al:]` `[au:]` `[lr:]` `[by:]` `[re:]` / `[tool:]` `[ve:]` `[length:]` `[offset:]` | Typed properties on `LrcMetadata` |
| Other tags | `[foo:bar]` | Kept in `Metadata.RawTags` and written back |
| Non-standard timestamps | `[00:01]` `[00:01.500]` `[1:02:33.45]` `[01:23,45]` | Accepted, with an informational diagnostic |
| ID3 language prefix | `eng\|\|[00:01.00]text` | Prefix removed, with an informational diagnostic |

## Good to know

- Files that aren't UTF-8 and have no BOM are read as Latin-1. Legacy encodings such as Shift-JIS or GBK aren't detected: set `LrcParseOptions.Encoding`. See [Encoding pipeline](https://anthonyy232.github.io/ModernLrcParser/articles/encoding-pipeline.html).
- Lyric text is kept verbatim, including whitespace-only lines and trailing spaces. Filter them when you display lyrics.

## Comparison

ModernLrc 3.0.0 compared with other .NET LRC libraries on 2026-11-15.

### Performance

Mean time on synthetic basic LRC (Small ≈ 20 lines, Medium ≈ 200, Large ≈ 2,000). Lower is better; the ratio is relative to ModernLrc.

#### Parse

| Library                          | Small (µs)     | Medium (µs)    | Large (µs)       | Large alloc |
|----------------------------------|---------------:|---------------:|-----------------:|------------:|
| **ModernLrc**                    | **0.90 (1.00×)** | **6.39 (1.00×)** | **61.7 (1.00×)**   | **331 KB**  |
| Opportunity.LrcParser 1.0.4      | 1.19 (1.33×) | 8.79 (1.38×) | 88.6 (1.44×) | 317 KB |
| Kfstorm.LrcParser 1.0.3          | 6.37 (7.11×) | 51.0 (7.99×) | 535 (8.68×) | 2,140 KB |
| LrcParser 2025.623.0 (karaoke-dev) | 13.3 (14.9×) | 128 (20.1×) | 1,357 (22.0×) | 5,418 KB |
| SharpLyrics 1.0.0.2 (archived)   | 127 (142×) | 204 (31.9×) | 715 (11.6×) | 2,252 KB |

#### Write

| Library                          | Small (µs)     | Medium (µs)    | Large (µs)       | Large alloc |
|----------------------------------|---------------:|---------------:|-----------------:|------------:|
| **ModernLrc**                    | **1.43 (1.00×)** | **13.0 (1.00×)** | **195 (1.00×)**    | **197 KB**  |
| Opportunity.LrcParser 1.0.4      | 1.75 (1.23×) | 16.1 (1.23×) | 254 (1.30×) | 648 KB |
| LrcParser 2025.623.0 (karaoke-dev) | 2.98 (2.08×) | 28.5 (2.19×) | 406 (2.08×) | 1,997 KB |
| Kfstorm.LrcParser 1.0.3          | — | — | — | (no write API) |
| SharpLyrics 1.0.0.2 (archived)   | — | — | — | (no write API) |

Inputs are in-memory strings of basic LRC, and each library is called through its simplest public entry point. Measured with BenchmarkDotNet on .NET 11, Windows 11 and an AMD Ryzen 7 9850X3D; absolute numbers vary by machine, so compare the ratios. The harness is in [`bench/ModernLrc.Benchmarks.Comparison`](bench/ModernLrc.Benchmarks.Comparison).

### Features

| Capability                              | ModernLrc | Opportunity | karaoke-dev | Kfstorm | SharpLyrics |
|-----------------------------------------|:---------:|:-----------:|:-----------:|:-------:|:-----------:|
| Basic LRC `[mm:ss.xx]text`              |    ✓     |     ✓       |     ✓       |    ✓    |     ✓       |
| Enhanced LRC (word-level `<…>`)         |    ✓     |     ✗       |     ✓       |    ✗    |   partial¹  |
| Walaoke voice markers (`M:`/`F:`/`D:`)  |    ✓     |  partial²   |     ✗       |    ✗    |     ✗       |
| ID3 metadata tags (`ti`, `ar`, `al`, …) |    ✓     |     ✓       |     ✓       |    ✓    |     ✗       |
| `[offset:N]` semantics                  |    ✓     |     ✓       |     ✗       |    ✓    |     ✗       |
| ID3-style language prefix (`eng\|\|…`)  |    ✓     |     ✗       |     ✗       |    ✗    |     ✗       |
| Error recovery (continue past bad input)|    ✓     |  partial³   |     ✗       |    ✗    |     ✗       |
| Structured diagnostics with line/column |    ✓     |     ✗       |     ✗       |    ✗    |     ✗       |
| Strict / lenient parse modes            |    ✓     |     ✗       |     ✗       |    ✗    |     ✗       |
| Round-trip parse → write → parse        |    ✓     |     ✓       |     ✓       |    ✗    |     ✗       |
| Async parse / write                     |    ✓     |     ✗       |     ✗       |    ✗    |     ✗       |
| Byte / `Stream` input + encoding detect |    ✓     |     ✗       |     ✗       |    ✗    |     ✗       |
| Native AOT and trim compatible          |    ✓     |     ✗       |     ✗       |    ✗    |     ✗       |
| Target framework                        | net10.0, net11.0 | netstandard1.0 | netstandard2.1 | portable PCL | netstandard2.0 |
| Last release on NuGet                   |  2026-11 |  2018-04    |  2025-06    | 2015-06 | 2023-09 (archived) |

¹ SharpLyrics extracts word timing internally, but its public API only returns single-timestamp lines, and only from a file path.
² Opportunity.LrcParser has `LineWithSpeaker` for `Speaker: text`, not Walaoke `M:`/`F:`/`D:` markers carried across lines.
³ Opportunity.LrcParser collects parse exceptions in a list, without codes or severity.

## Contributing

Contributions are welcome. Report bugs in [issues](https://github.com/Anthonyy232/ModernLrcParser/issues), suggest features in [Discussions](https://github.com/Anthonyy232/ModernLrcParser/discussions). Changes are made with coding agents; point yours at [AGENTS.md](AGENTS.md) and open a pull request.

If ModernLrc is useful to you, you can support it through [GitHub Sponsors](https://github.com/sponsors/Anthonyy232).

## License

Copyright (c) 2026 Anthony La.

ModernLrc is free software, licensed under the [GNU General Public License v3.0](LICENSE) only, and comes with no warranty. Versions up to 2.0.2 were released under the MIT License and stay available under it.

[Nagi](https://github.com/Anthonyy232/Nagi), a music player for Windows, uses ModernLrc for its synced lyrics.
