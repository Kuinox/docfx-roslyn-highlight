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

The command rewrites matching C# blocks in place. If DocFX produced an `xrefmap.yml`, documented project symbols are linked to their generated API reference pages. If a block cannot be classified, it is left unchanged and reported as a warning.

On conceptual pages, earlier C# blocks on the same page are used as semantic context for later blocks. This lets progressive documentation examples keep setup code in one block while still highlighting and linking member calls in following blocks.

Use a `csharp-invisible` fence for setup that should contribute semantic context without appearing in the rendered page:

````markdown
```csharp-invisible
IService service = CreateService();
```
````

The post-processor removes the block after adding its source to the context for later C# blocks.

## CLI

```text
docfx-roslyn-highlight html --site <docs/_site> --project <project.csproj> [options]
```

Options:

- `--include <glob>`: HTML glob. Can be repeated. Default: `**/*.html`.
- `--css-mode <mode>`: `inject` or `external`. Default: `inject`.
- `--theme <theme>`: `auto`, `light`, or `dark`. Default: `auto`.
- `--xrefmap <path>`: Optional DocFX xref map path. Default: `<site>/xrefmap.yml` when present.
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

When a classified token maps to a DocFX xref entry, the token is rendered as a link with `rh-symbol` while keeping its semantic color class.

Inline DocFX xref code such as ``[`MyType`](xref:My.Namespace.MyType)`` is also restyled with the same token classes after DocFX resolves it to HTML.

## Build

```powershell
dotnet build Docfx.RoslynHighlight.sln
dotnet test Docfx.RoslynHighlight.sln
```

## License

MIT.
