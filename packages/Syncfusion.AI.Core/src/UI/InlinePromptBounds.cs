using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// A rectangle on screen.
/// </summary>
/// <param name="X">
/// Distance from the left edge.
/// </param>
/// <param name="Y">
/// Distance from the top edge.
/// </param>
/// <param name="Width">
/// The width.
/// </param>
/// <param name="Height">
/// The height.
/// </param>
/// <seealso cref="InlinePromptViewModel"/>
public sealed record InlinePromptBounds(double X, double Y, double Width, double Height);
