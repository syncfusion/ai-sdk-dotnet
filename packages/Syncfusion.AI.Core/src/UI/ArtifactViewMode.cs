using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// How the artifact workspace shows an artifact.
/// </summary>
/// <seealso cref="ArtifactWorkspaceViewModel"/>
public enum ArtifactViewMode
{
    /// <summary>
    /// The rendered result.
    /// </summary>
    /// <seealso cref="ArtifactViewMode"/>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    Preview,
    /// <summary>
    /// The differences from an earlier version.
    /// </summary>
    /// <seealso cref="ArtifactViewMode"/>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    Diff,
    /// <summary>
    /// The content as JSON.
    /// </summary>
    /// <seealso cref="ArtifactViewMode"/>
    /// <seealso cref="ArtifactWorkspaceViewModel"/>
    Source,
}
