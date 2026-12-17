using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// The model behind the artifact workspace: it keeps each artifact's versions and lets the user
/// switch version and view.
/// </summary>
/// <seealso cref="ArtifactItem"/>
public sealed class ArtifactWorkspaceViewModel
{
    private readonly Dictionary<string, List<ArtifactItem>> _versionsByArtifact = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets whether the workspace is open.
    /// </summary>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    public bool IsOpen { get; private set; }
    /// <summary>
    /// Gets the artifact being shown, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    public string? ActiveArtifactId { get; private set; }
    /// <summary>
    /// Gets the version being shown.
    /// </summary>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    public int ActiveVersion { get; private set; }
    /// <summary>
    /// Gets how the artifact is shown. The default is <see cref="ArtifactViewMode.Preview"/>.
    /// </summary>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    /// <seealso cref="ArtifactViewMode"/>
    public ArtifactViewMode ActiveViewMode { get; private set; } = ArtifactViewMode.Preview;

    /// <summary>
    /// Gets the version of the artifact that is being shown, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    /// <seealso cref="ArtifactItem"/>
    public ArtifactItem? CurrentArtifact
    {
        get
        {
            if (ActiveArtifactId is null || !_versionsByArtifact.TryGetValue(ActiveArtifactId, out var list) || list.Count == 0)
                return null;
            return list.FirstOrDefault(v => v.Version == ActiveVersion) ?? list[^1];
        }
    }

    /// <summary>
    /// Gets all versions of an artifact.
    /// </summary>
    /// <param name="artifactId">
    /// The artifact, or <c>null</c> for the active one.
    /// </param>
    /// <returns>
    /// The versions, oldest first.
    /// </returns>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    /// <seealso cref="ArtifactItem"/>
    public IReadOnlyList<ArtifactItem> GetVersionHistory(string? artifactId = null)
    {
        var id = artifactId ?? ActiveArtifactId;
        if (id is null || !_versionsByArtifact.TryGetValue(id, out var list))
            return [];
        return list;
    }

    /// <summary>
    /// Adds a new version of an artifact, or creates the artifact, and makes it the active one.
    /// </summary>
    /// <param name="artifactId">
    /// The artifact identifier.
    /// </param>
    /// <param name="title">
    /// The title.
    /// </param>
    /// <param name="artifactType">
    /// The type.
    /// </param>
    /// <param name="contentPayload">
    /// The content.
    /// </param>
    /// <returns>
    /// The new version.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="artifactId"/> is empty or white space.
    /// </exception>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    /// <seealso cref="ArtifactItem"/>
    public ArtifactItem OpenOrUpdateArtifact(string artifactId, string title, string artifactType, object contentPayload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(artifactId);
        if (!_versionsByArtifact.TryGetValue(artifactId, out var list))
        {
            list = [];
            _versionsByArtifact[artifactId] = list;
        }
        var nextVersion = list.Count + 1;
        var item = new ArtifactItem(artifactId, title, artifactType, nextVersion, contentPayload);
        list.Add(item);
        ActiveArtifactId = artifactId;
        ActiveVersion = nextVersion;
        IsOpen = true;
        return item;
    }

    /// <summary>
    /// Shows a version of the active artifact.
    /// </summary>
    /// <param name="version">
    /// The version number.
    /// </param>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    public void SelectVersion(int version)
    {
        if (ActiveArtifactId is null || !_versionsByArtifact.TryGetValue(ActiveArtifactId, out var list))
            return;
        if (list.Any(v => v.Version == version))
            ActiveVersion = version;
    }

    /// <summary>
    /// Changes how the artifact is shown.
    /// </summary>
    /// <param name="mode">
    /// The view.
    /// </param>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    /// <seealso cref="ArtifactViewMode"/>
    public void SwitchViewMode(ArtifactViewMode mode) => ActiveViewMode = mode;

    /// <summary>
    /// Gets the active artifact's content as JSON text.
    /// </summary>
    /// <returns>
    /// The JSON, or an empty string if there is no active artifact.
    /// </returns>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    public string GetSourceJson()
    {
        var current = CurrentArtifact;
        return current is null ? "" : JsonSerializer.Serialize(current.ContentPayload, JsonWireFormat.Options);
    }

    /// <summary>
    /// Builds a review of the differences between the active version and an earlier one.
    /// </summary>
    /// <param name="baseVersion">
    /// The version to compare with, or <c>null</c> for the previous version.
    /// </param>
    /// <returns>
    /// The review, or <c>null</c> if there is no artifact.
    /// </returns>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    /// <seealso cref="ChangeReviewViewModel"/>
    public ChangeReviewViewModel? BuildVersionDiff(int? baseVersion = null)
    {
        if (ActiveArtifactId is null || !_versionsByArtifact.TryGetValue(ActiveArtifactId, out var list) || list.Count == 0)
            return null;

        var current = list.FirstOrDefault(v => v.Version == ActiveVersion) ?? list[^1];
        var prevVer = baseVersion ?? Math.Max(1, current.Version - 1);
        var previous = list.FirstOrDefault(v => v.Version == prevVer) ?? list[0];
        var oldJson = JsonSerializer.Serialize(previous.ContentPayload, JsonWireFormat.Options);
        var newJson = JsonSerializer.Serialize(current.ContentPayload, JsonWireFormat.Options);

        return new ChangeReviewViewModel(
            ChangeReviewKind.JsonOrCode,
            [new ChangeReviewHunk($"v{previous.Version}-to-v{current.Version}", $"v{previous.Version} -> v{current.Version}", IsAccepted: true, OldText: oldJson, NewText: newJson)]);
    }
}
