using Docfx.RoslynHighlight.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Docfx.RoslynHighlight.Tests;

public sealed class RoslynCSharpCodeClassifierTests
{
    [Fact]
    public async Task ClassifyAsync_ClassifiesProjectTypesAndMembers()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = "var widget = new Sample.Widget(); widget.Run(); var count = widget.Count;";

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);

        Assert.Contains(result.Tokens, token => IsToken(source, token, "Widget", "class-name"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "Run", "method-name"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "Count", "property-name"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "widget", "local-name"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "var", "keyword"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "Widget", "class-name", "T:Sample.Widget"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "Run", "method-name", "M:Sample.Widget.Run"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "Count", "property-name", "P:Sample.Widget.Count"));
    }

    [Fact]
    public async Task ClassifyAsync_UsesProjectDefaultNamespaceForStatementSnippets()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = "var widget = new Widget(); widget.Run();";

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);

        Assert.Contains(result.Tokens, token => IsToken(source, token, "Widget", "class-name"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "Run", "method-name"));
    }

    [Fact]
    public async Task ClassifyAsync_WrapsMemberSnippets()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = "public Sample.Widget Value { get; }";

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);

        Assert.Contains(result.Tokens, token => IsToken(source, token, "Widget", "class-name"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "Value", "property-name"));
    }

    [Fact]
    public async Task ClassifyAsync_UsesOriginalDefinitionsForGenericSymbols()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = "Sample.Box<int> box = default; var value = box.Value;";

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);

        Assert.Contains(result.Tokens, token => IsToken(source, token, "Box", "class-name", "T:Sample.Box`1"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "Value", "property-name", "P:Sample.Box`1.Value"));
    }

    [Fact]
    public async Task ClassifyAsync_UsesExactMethodOverloadDocumentationId()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = "var widget = new Sample.Widget(); widget.Set(1); widget.Set(\"value\");";

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);

        Assert.Contains(result.Tokens, token => IsToken(source, token, "Set", "method-name", "M:Sample.Widget.Set(System.Int32)"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "Set", "method-name", "M:Sample.Widget.Set(System.String)"));
    }

    [Fact]
    public async Task ClassifyAsync_AttachesDocumentationIdsToContextualMemberCalls()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = """
            var reader = new Sample.Reader();
            var metadata = reader.Metadata;
            var rowGroup = metadata.RowGroup(0);
            var column = metadata.ColumnSchema(0);
            """;

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);
        string dump = DumpTokens(source, result);

        Assert.True(
            result.Tokens.Any(token => IsToken(source, token, "Metadata", "property-name", "P:Sample.Reader.Metadata")),
            dump);
        Assert.True(
            result.Tokens.Any(token => IsToken(source, token, "RowGroup", "method-name", "M:Sample.Metadata.RowGroup(System.Int32)")),
            dump);
        Assert.True(
            result.Tokens.Any(token => IsToken(source, token, "ColumnSchema", "method-name", "M:Sample.Metadata.ColumnSchema(System.Int32)")),
            dump);
    }

    [Fact]
    public async Task ClassifyAsync_ClassifiesConstructorDeclarations()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = "namespace Sample; public sealed class SnippetCtor { public SnippetCtor() { } }";

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);

        Assert.Contains(result.Tokens, token => IsToken(source, token, "SnippetCtor", "method-name", "M:Sample.SnippetCtor.#ctor"));
    }

    [Fact]
    public async Task ClassifyAsync_ClassifiesCommentsStringsNumbersAndKeywords()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = "int value = 42; // comment\nstring text = \"hello\";";

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);

        Assert.Contains(result.Tokens, token => IsToken(source, token, "int", "keyword"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "42", "number"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "// comment", "comment"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "\"hello\"", "string"));
    }

    [Fact]
    public async Task ClassifyAsync_DoesNotTreatUnresolvedMembersAsTypes()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = "var metadata = reader.Metadata;";

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);

        Assert.DoesNotContain(result.Tokens, token => IsToken(source, token, "reader", "type-name"));
        Assert.DoesNotContain(result.Tokens, token => IsToken(source, token, "Metadata", "type-name"));
    }

    [Fact]
    public async Task ClassifyAsync_DoesNotUseAncestorParameterSymbolForTypeToken()
    {
        using AdhocWorkspace workspace = new();
        Project project = CreateProject(workspace);
        using RoslynCSharpCodeClassifier classifier = new(workspace, project);
        string source = "public void Reset(IParquetReadSource source)";

        CSharpClassificationResult result = await classifier.ClassifyAsync(source);

        Assert.DoesNotContain(result.Tokens, token => IsToken(source, token, "IParquetReadSource", "parameter-name"));
        Assert.Contains(result.Tokens, token => IsToken(source, token, "source", "parameter-name"));
    }

    static Project CreateProject(Workspace workspace)
    {
        ProjectId projectId = ProjectId.CreateNewId();
        Solution solution = workspace.CurrentSolution
            .AddProject(projectId, "SampleProject", "SampleProject", LanguageNames.CSharp)
            .WithProjectDefaultNamespace(projectId, "Sample")
            .WithProjectCompilationOptions(projectId, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .WithProjectParseOptions(projectId, new CSharpParseOptions(LanguageVersion.Preview))
            .AddMetadataReference(projectId, MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
            .AddMetadataReference(projectId, MetadataReference.CreateFromFile(typeof(Console).Assembly.Location));

        Project project = solution.GetProject(projectId)!;
        return project.AddDocument("Widget.cs", """
            namespace Sample;

            public sealed class Widget
            {
                public int Count { get; }

                public void Run()
                {
                }

                public void Set(int value)
                {
                }

                public void Set(string value)
                {
                }
            }

            public sealed class Box<T>
            {
                public T Value { get; }
            }

            public sealed class Reader
            {
                public Metadata Metadata { get; } = new();
            }

            public sealed class Metadata
            {
                public RowGroupInfo RowGroup(int ordinal) => default;

                public ColumnInfo ColumnSchema(int ordinal) => default;
            }

            public readonly struct RowGroupInfo
            {
            }

            public readonly struct ColumnInfo
            {
            }
            """).Project;
    }

    static bool IsToken(string source, ClassifiedToken token, string text, string classification) =>
        token.Classification == classification
            && token.Length == text.Length
            && token.Start >= 0
            && token.Start + token.Length <= source.Length
            && source.Substring(token.Start, token.Length) == text;

    static bool IsToken(
        string source,
        ClassifiedToken token,
        string text,
        string classification,
        string documentationCommentId) =>
        IsToken(source, token, text, classification)
            && token.DocumentationCommentId == documentationCommentId;

    static string DumpTokens(string source, CSharpClassificationResult result) =>
        string.Join(Environment.NewLine, result.Tokens.Select(token =>
            $"{source.Substring(token.Start, token.Length)} => {token.Classification} => {token.DocumentationCommentId}"));
}
