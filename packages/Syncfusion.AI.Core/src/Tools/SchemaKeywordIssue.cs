using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Syncfusion.AI.Core;

/// <summary>
/// An unsupported schema keyword, or a rejected pattern, and where it is.
/// </summary>
internal readonly record struct SchemaKeywordIssue(string Keyword, string Pointer);
