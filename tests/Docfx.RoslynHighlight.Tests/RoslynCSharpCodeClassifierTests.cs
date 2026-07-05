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

    static Project CreateProject(Workspace workspace)
    {
        ProjectId projectId = ProjectId.CreateNewId();
        Solution solution = workspace.CurrentSolution
            .AddProject(projectId, "SampleProject", "SampleProject", LanguageNames.CSharp)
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
            }
            """).Project;
    }

    static bool IsToken(string source, ClassifiedToken token, string text, string classification) =>
        token.Classification == classification
            && token.Length == text.Length
            && token.Start >= 0
            && token.Start + token.Length <= source.Length
            && source.Substring(token.Start, token.Length) == text;
}
