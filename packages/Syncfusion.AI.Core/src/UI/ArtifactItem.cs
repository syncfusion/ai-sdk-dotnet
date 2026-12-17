using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// A generated item, such as a document or a table, shown in the artifact workspace.
/// </summary>
/// <param name="Id">
/// The artifact identifier.
/// </param>
/// <param name="Title">
/// The title.
/// </param>
/// <param name="Type">
/// The type, such as <c>document</c> or <c>table</c>.
/// </param>
/// <param name="Version">
/// The version number.
/// </param>
/// <param name="ContentPayload">
/// The content.
/// </param>
/// <seealso cref="ArtifactWorkspaceViewModel"/>
public sealed record ArtifactItem(
    string Id,
    string Title,
    string Type,
    int Version,
    object ContentPayload);
