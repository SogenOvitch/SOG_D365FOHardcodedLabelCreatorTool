namespace D365LabelCreator.Models;

/// <summary>
/// An existing label proposed in the suggestions pane, found by matching words of the hardcoded
/// text against the SYS label file and the current label file.
/// </summary>
public sealed class LabelSuggestion
{
    /// <summary>Which file it comes from — "SYS" or the current label file id.</summary>
    public required string Source { get; init; }

    /// <summary>The label id as stored in the file (for SYS this already starts with "@").</summary>
    public required string Id { get; init; }

    public required string Text { get; init; }

    public required string Description { get; init; }

    /// <summary>How many of the input words were found in the text.</summary>
    public required int Relevance { get; init; }

    /// <summary>The full reference to write: the id itself for SYS, else "@FileId:Id".</summary>
    public required string Reference { get; init; }
}
