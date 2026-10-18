using System;
using System.Collections.Generic;
using System.Text;
using D365KnowledgeBase.Devbox;

namespace D365LabelCreator.Services;

/// <summary>
/// Applies plain-text character-span replacements to files, preserving encoding. Reading and writing go through
/// <see cref="MetadataFile"/> (D365KnowledgeBase.Devbox), which keeps the byte order mark and clears read-only.
/// </summary>
public static class FileRewriter
{
    public readonly struct Edit
    {
        public int Start { get; init; }
        public int Length { get; init; }
        public string Replacement { get; init; }
    }

    /// <summary>
    /// Applies the given edits to the file. Edits are applied from the highest offset to the
    /// lowest so that earlier offsets remain valid within this call. Encoding (UTF-8 with/without
    /// BOM) is preserved.
    /// </summary>
    public static void Apply(string path, IEnumerable<Edit> edits)
    {
        string text = MetadataFile.ReadAllText(path, out bool hadBom);

        var ordered = new List<Edit>(edits);
        ordered.Sort((a, b) => b.Start.CompareTo(a.Start)); // descending

        var sb = new StringBuilder(text);
        foreach (var e in ordered)
        {
            sb.Remove(e.Start, e.Length);
            sb.Insert(e.Start, e.Replacement);
        }

        MetadataFile.WriteAllText(path, sb.ToString(), hadBom);
    }
}
