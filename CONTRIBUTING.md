# Contributing

Contributions are welcome.

## Development

Build and test the repository with:

```powershell
dotnet build Docfx.RoslynHighlight.sln
dotnet test Docfx.RoslynHighlight.sln
```

Keep changes focused. Add tests for behavior changes, especially classifier output, HTML rewriting, and CLI diagnostics.

## Pull Requests

Before opening a pull request:

- Run `dotnet test Docfx.RoslynHighlight.sln`.
- Include a short explanation of the behavior change.
- Mention any known classification gaps or DocFX template assumptions.
