using System;
using System.Collections.Generic;
using System.IO;
using D365KnowledgeBase.Labels;
using D365LabelCreator.Models;

namespace D365LabelCreator.Services;

/// <summary>
/// Loads the big SYS label file into memory once per language and searches it (plus the current
/// label file) for existing labels whose text contains any word of a given input.
/// </summary>
public sealed class LabelSearchService
{
    private IReadOnlyList<LabelEntry> _sys = Array.Empty<LabelEntry>();
    private string? _loadedLanguage;
    private string? _loadedPackagesDir;

    public int SysCount => _sys.Count;

    /// <summary>Parses the SYS file for a language, unless it is already loaded. Safe to call repeatedly.</summary>
    public void EnsureSysLoaded(string packagesDir, string language)
    {
        if (_loadedLanguage == language && _loadedPackagesDir == packagesDir && _sys.Count > 0)
            return;

        _loadedLanguage = language;
        _loadedPackagesDir = packagesDir;
        _sys = Array.Empty<LabelEntry>();

        // SYS is an old-format file: every id carries its "@" (@SYS7149=Customer account).
        string path = SystemLabels.ContentFilePath(packagesDir, language);
        if (!File.Exists(path))
            return;

        _sys = LabelResourceFile.Read(path).Entries;
    }

    /// <summary>
    /// Returns every SYS and current-file label whose text contains at least one whitespace-split
    /// word of <paramref name="input"/> (case-insensitive substring), sorted alphabetically by text.
    /// Relevance is the number of distinct input words found.
    /// </summary>
    public List<LabelSuggestion> Search(string input, IEnumerable<LabelEntry> currentEntries, string currentFileId)
    {
        var results = new List<LabelSuggestion>();
        string[] tokens = Tokenize(input);
        if (tokens.Length == 0)
            return results;

        // SYS entries, then the current label file. LabelReference.Build gives "@File:Id", or the id
        // itself for SYS's old inline form, whose ids already start with "@".
        AddMatches(results, _sys, "SYS", tokens);
        AddMatches(results, currentEntries, currentFileId, tokens);

        results.Sort((a, b) =>
        {
            int c = string.Compare(a.Text, b.Text, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
        });
        return results;
    }

    private static void AddMatches(List<LabelSuggestion> results, IEnumerable<LabelEntry> entries, string fileId, string[] tokens)
    {
        foreach (var e in entries)
        {
            int score = Score(e.Text, tokens);
            if (score > 0)
                results.Add(new LabelSuggestion
                {
                    Source = fileId,
                    Id = e.Id,
                    Text = e.Text,
                    Description = e.Description,
                    Relevance = score,
                    Reference = LabelReference.Build(fileId, e.Id),
                });
        }
    }

    private static int Score(string text, string[] tokens)
    {
        int score = 0;
        foreach (var t in tokens)
            if (ContainsWord(text, t))
                score++;
        return score;
    }

    /// <summary>
    /// True if <paramref name="word"/> occurs in <paramref name="text"/> as a whole word — bounded
    /// on both sides by a non-alphanumeric character or the string ends — case-insensitive. So
    /// "date" matches "Test date." but not "Update".
    /// </summary>
    private static bool ContainsWord(string text, string word)
    {
        int from = 0;
        while (true)
        {
            int i = text.IndexOf(word, from, StringComparison.OrdinalIgnoreCase);
            if (i < 0)
                return false;

            bool leftOk = i == 0 || !char.IsLetterOrDigit(text[i - 1]);
            int after = i + word.Length;
            bool rightOk = after >= text.Length || !char.IsLetterOrDigit(text[after]);
            if (leftOk && rightOk)
                return true;

            from = i + 1;
        }
    }

    private static string[] Tokenize(string input)
    {
        var tokens = input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length <= 1)
            return tokens;

        // De-duplicate (case-insensitive) so a repeated word does not inflate relevance.
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var distinct = new List<string>(tokens.Length);
        foreach (var t in tokens)
            if (seen.Add(t))
                distinct.Add(t);
        return distinct.ToArray();
    }
}
