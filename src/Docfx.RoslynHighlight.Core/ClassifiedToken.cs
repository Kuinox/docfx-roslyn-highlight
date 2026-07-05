namespace Docfx.RoslynHighlight.Core;

public sealed class ClassifiedToken
{
    public ClassifiedToken(int start, int length, string classification)
    {
        Start = start;
        Length = length;
        Classification = classification;
    }

    public int Start { get; }

    public int Length { get; }

    public string Classification { get; }
}
