# SLANG IDE

Slang IDE is created in order to use Slang Interpreter which both Slang IDE and Slang Interpreter are personal project for a Technical Seminar.

You can download built version from here : [Download](https://github.com/HaruTzuki/Slang)

## What Support

Support some of major things of an IDE, Syntax Highlighting, File Manager etc and at this moment support only Slang. 


## Features

* Solution Explorer
* Text editor with Slang syntax highlighting, code folding, find and replace, go to line
* Bookmarks and breakpoint markers
* Output window, run without debugging
* Preferences (editor font, Slang middleware path)
* Insert new GUID
* Runs on Windows, Linux and macOS (built with [Avalonia](https://avaloniaui.net/))

Running a Slang program needs the Slang compiler (`slangcli`), which is only available for Windows at the moment.

## Future Features

* Support extra languages such as PHP, HTML, JS, CSS
* Intellisence for Slang and extra languages
* Debugger
* Better performance
* A native Slang compiler build for Linux and macOS

## Build and run

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet run --project Source/Slang.IDE.Avalonia
dotnet test Source/Slang.IDE.Core.Tests
```

Self-contained packages for Windows, Linux and macOS: `bash Source/publish.sh` (or download the artifacts of a CI run).

Your settings are kept in the per-user app-data folder (`settings.json`); crash reports are written to `crash/` next to the cache.
