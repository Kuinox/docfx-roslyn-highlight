using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Docfx.RoslynHighlight.Core;

public sealed class XrefMap
{
    readonly Dictionary<string, XrefMapEntry> entriesByCommentId;
    readonly Dictionary<string, XrefMapEntry> entriesByUid;
    readonly Dictionary<string, XrefMapEntry> entriesByHref;
    readonly Dictionary<string, XrefMapEntry> uniqueTypeEntriesByIdentifier;

    XrefMap(
        Dictionary<string, XrefMapEntry> entriesByCommentId,
        Dictionary<string, XrefMapEntry> entriesByUid,
        Dictionary<string, XrefMapEntry> entriesByHref,
        Dictionary<string, XrefMapEntry> uniqueTypeEntriesByIdentifier)
    {
        this.entriesByCommentId = entriesByCommentId;
        this.entriesByUid = entriesByUid;
        this.entriesByHref = entriesByHref;
        this.uniqueTypeEntriesByIdentifier = uniqueTypeEntriesByIdentifier;
    }

    public static XrefMap Empty { get; } = new([], [], [], []);

    public static async Task<XrefMap> LoadAsync(string? path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return Empty;

        string yaml = await File.ReadAllTextAsync(path, cancellationToken);
        IDeserializer deserializer = new DeserializerBuilder()
            .IgnoreUnmatchedProperties()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();

        XrefMapDocument? document = deserializer.Deserialize<XrefMapDocument>(yaml);

        if (document?.References is null || document.References.Count == 0)
            return Empty;

        Dictionary<string, XrefMapEntry> entriesByCommentId = new(StringComparer.Ordinal);
        Dictionary<string, XrefMapEntry> entriesByUid = new(StringComparer.Ordinal);
        Dictionary<string, XrefMapEntry> entriesByHref = new(StringComparer.Ordinal);
        Dictionary<string, XrefMapEntry> uniqueTypeEntriesByIdentifier = new(StringComparer.Ordinal);
        HashSet<string> ambiguousTypeIdentifiers = new(StringComparer.Ordinal);

        foreach (XrefMapReference reference in document.References)
        {
            if (string.IsNullOrWhiteSpace(reference.Uid)
                || string.IsNullOrWhiteSpace(reference.CommentId)
                || string.IsNullOrWhiteSpace(reference.Href))
                continue;

            XrefMapEntry entry = new(reference.Uid, reference.Name, reference.CommentId, reference.Href);
            entriesByCommentId.TryAdd(reference.CommentId, entry);
            entriesByUid.TryAdd(reference.Uid, entry);
            entriesByHref.TryAdd(reference.Href, entry);
            AddUniqueTypeEntry(uniqueTypeEntriesByIdentifier, ambiguousTypeIdentifiers, entry);
        }

        return new XrefMap(entriesByCommentId, entriesByUid, entriesByHref, uniqueTypeEntriesByIdentifier);
    }

    public bool TryGetHref(string documentationCommentId, out string href)
    {
        if (entriesByCommentId.TryGetValue(documentationCommentId, out XrefMapEntry? entry))
        {
            href = entry.Href;
            return true;
        }

        href = "";
        return false;
    }

    public bool TryGetEntryByCommentId(string documentationCommentId, out XrefMapEntry entry) =>
        entriesByCommentId.TryGetValue(documentationCommentId, out entry!);

    public bool TryGetEntryByUid(string uid, out XrefMapEntry entry) =>
        entriesByUid.TryGetValue(uid, out entry!);

    public bool TryGetEntryByHref(string href, out XrefMapEntry entry) =>
        entriesByHref.TryGetValue(href, out entry!);

    public bool TryGetUniqueTypeEntry(string identifier, out XrefMapEntry entry) =>
        uniqueTypeEntriesByIdentifier.TryGetValue(identifier, out entry!);

    static void AddUniqueTypeEntry(
        Dictionary<string, XrefMapEntry> uniqueTypeEntriesByIdentifier,
        HashSet<string> ambiguousTypeIdentifiers,
        XrefMapEntry entry)
    {
        if (!entry.CommentId.StartsWith("T:", StringComparison.Ordinal))
            return;

        string? identifier = GetIdentifier(entry.Name ?? entry.Uid);

        if (identifier is null || ambiguousTypeIdentifiers.Contains(identifier))
            return;

        if (uniqueTypeEntriesByIdentifier.TryGetValue(identifier, out XrefMapEntry? existing))
        {
            if (!string.Equals(existing.Uid, entry.Uid, StringComparison.Ordinal))
            {
                uniqueTypeEntriesByIdentifier.Remove(identifier);
                ambiguousTypeIdentifiers.Add(identifier);
            }

            return;
        }

        uniqueTypeEntriesByIdentifier.Add(identifier, entry);
    }

    static string? GetIdentifier(string name)
    {
        string identifier = name;
        int parenthesisIndex = identifier.IndexOf('(', StringComparison.Ordinal);

        if (parenthesisIndex >= 0)
            identifier = identifier[..parenthesisIndex];

        int dotIndex = identifier.LastIndexOf('.');

        if (dotIndex >= 0)
            identifier = identifier[(dotIndex + 1)..];

        int genericIndex = identifier.IndexOf('<', StringComparison.Ordinal);

        if (genericIndex >= 0)
            identifier = identifier[..genericIndex];

        int arityIndex = identifier.IndexOf('`', StringComparison.Ordinal);

        if (arityIndex >= 0)
            identifier = identifier[..arityIndex];

        return string.IsNullOrWhiteSpace(identifier) ? null : identifier;
    }

    sealed class XrefMapDocument
    {
        public List<XrefMapReference> References { get; set; } = [];
    }

    sealed class XrefMapReference
    {
        public string? Uid { get; set; }

        public string? Name { get; set; }

        public string? CommentId { get; set; }

        public string? Href { get; set; }
    }
}
