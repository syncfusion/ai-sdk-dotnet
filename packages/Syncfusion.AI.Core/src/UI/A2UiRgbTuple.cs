using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// A color as red, green and blue values, each from 0 to 255.
/// </summary>
/// <param name="R">
/// The red value.
/// </param>
/// <param name="G">
/// The green value.
/// </param>
/// <param name="B">
/// The blue value.
/// </param>
/// <seealso cref="A2UiTokenMapper"/>
public sealed record A2UiRgbTuple(int R, int G, int B);
