# DocFX Roslyn Highlight

Semantic C# syntax highlighting for DocFX generated HTML.

DocFX's default C# highlighting is lexical. It can color keywords and strings, but it does not know that a project type is a type, that `Reset` is a method, or that `Metadata` is a property. `Docfx.RoslynHighlight` runs after DocFX builds and rewrites C# code blocks using Roslyn semantic information from a target project.

## Autonomous Creation

This project was fully autonomously created by an AI coding agent under human direction.

## Install

For local development from this repository:

```powershell
dotnet pack src/Docfx.RoslynHighlight/Docfx.RoslynHighlight.csproj -c Release
dotnet tool install --global --add-source src/Docfx.RoslynHighlight/bin/Release Docfx.RoslynHighlight
```

## Use

Build your DocFX site first, then run the highlighter over the generated `_site` directory:

```powershell
dotnet docfx docs/docfx.json
docfx-roslyn-highlight html --site docs/_site --project src/MyLibrary/MyLibrary.csproj
```

The command rewrites matching C# blocks in place. If a block cannot be classified, it is left unchanged and reported as a warning.

## CLI

```text
docfx-roslyn-highlight html --site <docs/_site> --project <project.csproj> [options]
```

Options:

- `--include <glob>`: HTML glob. Can be repeated. Default: `**/*.html`.
- `--css-mode <mode>`: `inject` or `external`. Default: `inject`.
- `--theme <theme>`: `auto`, `light`, or `dark`. Default: `auto`.
- `--report <path>`: Optional JSON diagnostics report path.
- `--fail-on-warning <bool>`: Return non-zero when warnings are produced. Default: `false`.

## What Gets Highlighted

The v1 classifier supports C# code blocks marked with DocFX-style classes such as `lang-csharp`, `language-csharp`, or `csharp`. It uses the target project to identify types and members, then emits CSS classes such as:

- `rh-class-name`
- `rh-interface-name`
- `rh-method-name`
- `rh-property-name`
- `rh-local-name`
- `rh-parameter-name`
- `rh-keyword`
- `rh-string`
- `rh-comment`

## Build

```powershell
dotnet build Docfx.RoslynHighlight.sln
dotnet test Docfx.RoslynHighlight.sln
```

## License

MIT.
