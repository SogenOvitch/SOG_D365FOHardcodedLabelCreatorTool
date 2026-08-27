using System;
using System.Collections.Generic;
using System.IO;
using D365LabelCreator.Models;

namespace D365LabelCreator.Services;

/// <summary>
/// Loads the big SYS label file into memory once per language and searches it (plus the current
/// label file) for existing labels whose text contains any word of a given input.
/// </summary>
public sealed class LabelSearchService
{
    // Parallel arrays keep the ~200k SYS entries compact.
    private string[] _sysIds = Array.Empty<string>();
    private string[] _sysTexts = Array.Empty<string>();
    private string[] _sysDescs = Array.Empty<string>();
    private string? _loadedLanguage;
    private string? _loadedPackagesDir;

    public int SysCount => _sysIds.Length;

    public static string SysFilePath(string packagesDir, string language) =>
        Path.Combine(packagesDir, "ApplicationPlatform", "ApplicationPlatform",
            "AxLabelFile", "LabelResources", language, $"SYS.{language}.label.txt");

    /// <summary>Parses the SYS file for a language, unless it is already loaded. Safe to call repeatedly.</summary>
    public void EnsureSysLoaded(string packagesDir, string language)
    {
        if (_loadedLanguage == language && _loadedPackagesDir == packagesDir && _sysIds.Length > 0)
            return;

        _loadedLanguage = language;
        _loadedPackagesDir = packagesDir;
        _sysIds = _sysTexts = _sysDescs = Array.Empty<string>();

        string path = SysFilePath(packagesDir, language);
        if (!File.Exists(path))
            return;

        var ids = new List<string>();
        var texts = new List<string>();
        var descs = new List<string>();

        // Entry line: no leading whitespace and contains '='. A following " ;…" line is its
        // description (present for some SYS entries, absent for most).
        foreach (var line in File.ReadLines(path))
        {
            if (line.Length == 0)
                continue;

            if (!char.IsWhiteSpace(line[0]))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0)
                    continue;
                ids.Add(line[..eq]);
                texts.Add(line[(eq + 1)..]);
                descs.Add("");
            }
            else
            {
                string trimmed = line.TrimStart();
                if (trimmed.StartsWith(';') && descs.Count > 0 && descs[^1].Length == 0)
                    descs[^1] = trimmed[1..];
            }
        }

        _sysIds = ids.ToArray();
        _sysTexts = texts.ToArray();
        _sysDescs = descs.ToArray();
    }

    /// <summary>
    /// Returns every SYS and current-file label whose text contains at least one whitespace-split
    /// word of <paramref name="input"/> (case-insensitive substring), sorted alphabetically by text.
    /// Relevance is the number of distinct input words found.
    /// </summary>
    public List<LabelSuggestion> Search(string input, IEnumerable<LabelFileEntry> currentEntries, string currentFileId)
    {
        var results = new List<LabelSuggestion>();
        string[] tokens = Tokenize(input);
        if (tokens.Length == 0)
            return results;

        // SYS entries. Their ids already carry the "@SYS…" reference form, but the rule is applied
        // uniformly in case an id ever lacks the "@".
        for (int i = 0; i < _sysIds.Length; i++)
        {
            int score = Score(_sysTexts[i], tokens);
            if (score > 0)
                results.Add(new LabelSuggestion
                {
                    Source = "SYS",
                    Id = _sysIds[i],
                    Text = _sysTexts[i],
                    Description = _sysDescs[i],
                    Relevance = score,
                    Reference = BuildReference("SYS", _sysIds[i]),
                });
        }

        // Current label file.
        foreach (var e in currentEntries)
        {
            int score = Score(e.Text, tokens);
            if (score > 0)
                results.Add(new LabelSuggestion
                {
                    Source = currentFileId,
                    Id = e.Id,
                    Text = e.Text,
                    Description = e.Description,
                    Relevance = score,
                    Reference = BuildReference(currentFileId, e.Id),
                });
        }

        results.Sort((a, b) =>
        {
            int c = string.Compare(a.Text, b.Text, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
        });
        return results;
    }

    /// <summary>
    /// The reference to write for a found label: the id itself when it already starts with "@"
    /// (SYS's old inline form), otherwise "@File:Id".
    /// </summary>
    private static string BuildReference(string file, string id) =>
        id.StartsWith('@') ? id : $"@{file}:{id}";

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
