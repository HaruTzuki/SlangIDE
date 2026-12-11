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
* Themes: Light (default), Dark, follow the system, or your own from a `.yml` file
* Runs on Windows, Linux and macOS (built with [Avalonia](https://avaloniaui.net/))

Running a Slang program needs the Slang compiler (`slangcli`), which is only available for Windows at the moment.

## Themes

Choose the theme in **Options > Preferences > Theme**: Light, Dark, System (follows the operating system) or one of your own.

A custom theme is a `.yml` file in the themes folder (Preferences > *Open themes folder*; Windows: `%AppData%\SlangIDE\themes`). The first start puts two examples there, *Tokyo Night* and *Monokai*: copy one, change it, save it. A saved change shows in the IDE at once.

```yaml
name: My Theme
base: dark              # dark or light: every colour you do not list comes from it

colors:                 # names below; "window" is short for "windowBackground"
  windowBackground: "#1a1b26"
  text: "#c0caf5"
  accent: "#7aa2f7"

syntax:                 # comment, string, number, keyword, function, identifier, operator
  comment: "#565f89"
  keyword: "#bb9af7"
```

Colour names in `colors:` (all `#RRGGBB`, `#RGB` works too): `windowBackground`, `sidebarBackground`, `panelBackground`, `cardBackground`, `cardHover`, `border`, `editorBackground`, `accent`, `accentHover`, `orange`, `text`, `mutedText`, `danger`, `dangerBackground`, `hover`, `caret`, `selection`, `currentLine`, `lineNumbers`, `outputBackground`, `outputText`, `success`.

**Theme builder:** Preferences > *Theme builder...* lets you change the colours with a colour picker and see them at once in the whole IDE. Start from any theme, give it a name and press Save: it writes the `.yml` file above into the themes folder. *Export* and *Import* share a single file. You get a warning (it never blocks) when a text colour is hard to read on its background.

A wrong line or colour is skipped and shown in red in Preferences; the rest of the file is still used.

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
