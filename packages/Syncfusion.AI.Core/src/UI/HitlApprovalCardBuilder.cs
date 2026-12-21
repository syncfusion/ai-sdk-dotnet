using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// Builds and validates the human approval card, with a single-shot decision lock and a 45 second
/// timeout.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// var parameters = new Dictionary&lt;string, string&gt; { ["file"] = "a.txt" };
/// var card = HitlApprovalCardBuilder.BuildApprovalCard("req-1", "delete_file", parameters);
/// Console.WriteLine(HitlApprovalCardBuilder.ValidateApprovalCard(card)); // True
///
/// var builder = new HitlApprovalCardBuilder();
/// Console.WriteLine(builder.TryRecordSingleShotDecision("req-1")); // True
/// Console.WriteLine(builder.TryRecordSingleShotDecision("req-1")); // False
/// </code>
/// </example>
/// <seealso cref="AssistViewFormatting"/>
public sealed class HitlApprovalCardBuilder
{
    /// <summary>
    /// The default time to wait for a decision: 45,000 ms (45 seconds).
    /// </summary>
    /// <seealso cref="HitlApprovalCardBuilder"/>
    public const int DefaultTimeout = 45_000;
    private readonly HashSet<string> _resolvedRequestIds = new(StringComparer.Ordinal);

    /// <summary>
    /// Builds an approval card, as a UI definition, that shows a tool call's parameters with
    /// Approve and Reject buttons.
    /// </summary>
    /// <param name="requestId">
    /// The approval request.
    /// </param>
    /// <param name="toolName">
    /// The tool that needs approval.
    /// </param>
    /// <param name="parameters">
    /// The tool parameters to show.
    /// </param>
    /// <returns>
    /// The card, as a JSON object.
    /// </returns>
    /// <seealso cref="HitlApprovalCardBuilder"/>
    public static JsonObject BuildApprovalCard(string requestId, string toolName, IReadOnlyDictionary<string, string> parameters)
    {
        var paramIds = new JsonArray();
        var components = new JsonArray();

        var idx = 0;
        foreach (var kv in parameters)
        {
            var curIdx = idx++;
            var rowId = $"param_row_{curIdx}";
            var keyTextId = $"param_key_{curIdx}";
            var valTextId = $"param_val_{curIdx}";
            paramIds.Add(rowId);
            components.Add(new JsonObject
            {
                ["id"] = keyTextId,
                ["component"] = "Text",
                ["text"] = kv.Key,
                ["variant"] = "caption",
            });
            components.Add(new JsonObject
            {
                ["id"] = valTextId,
                ["component"] = "Text",
                ["text"] = kv.Value,
                ["variant"] = "body",
            });
            components.Add(new JsonObject
            {
                ["id"] = rowId,
                ["component"] = "Row",
                ["children"] = new JsonArray(keyTextId, valTextId),
                ["key"] = kv.Key,
                ["value"] = kv.Value,
            });
        }

        components.Add(new JsonObject
        {
            ["id"] = "lbl_approve",
            ["component"] = "Text",
            ["text"] = "Approve",
        });
        components.Add(new JsonObject
        {
            ["id"] = "btn_approve",
            ["component"] = "Button",
            ["child"] = "lbl_approve",
            ["label"] = "Approve",
            ["action"] = "approve",
            ["onClick"] = new JsonObject
            {
                ["event"] = new JsonObject
                {
                    ["name"] = "approve",
                    ["context"] = new JsonObject { ["requestId"] = requestId, ["toolName"] = toolName },
                },
            },
        });
        components.Add(new JsonObject
        {
            ["id"] = "lbl_reject",
            ["component"] = "Text",
            ["text"] = "Reject",
        });
        components.Add(new JsonObject
        {
            ["id"] = "btn_reject",
            ["component"] = "Button",
            ["child"] = "lbl_reject",
            ["label"] = "Reject",
            ["action"] = "reject",
            ["onClick"] = new JsonObject
            {
                ["event"] = new JsonObject
                {
                    ["name"] = "reject",
                    ["context"] = new JsonObject { ["requestId"] = requestId, ["toolName"] = toolName },
                },
            },
        });
        components.Add(new JsonObject
        {
            ["id"] = "action_row",
            ["component"] = "Row",
            ["children"] = new JsonArray("btn_approve", "btn_reject"),
        });
        var bodyColChildren = new JsonArray(paramIds.Select(p => JsonValue.Create(p!.GetValue<string>())).Append(JsonValue.Create("action_row")).ToArray());
        components.Add(new JsonObject
        {
            ["id"] = "card_body",
            ["component"] = "Column",
            ["children"] = bodyColChildren,
        });
        components.Insert(0, new JsonObject
        {
            ["id"] = "root",
            ["component"] = "Card",
            ["title"] = $"Approve {toolName}",
            ["requestId"] = requestId,
            ["child"] = "card_body",
            ["children"] = new JsonArray(paramIds.Select(p => JsonValue.Create(p!.GetValue<string>())).Append(JsonValue.Create("action_row")).ToArray()),
        });

        var surfaceId = $"hitl-{requestId}";
        var messages = new JsonArray(
            new JsonObject
            {
                ["version"] = "v0.9",
                ["createSurface"] = new JsonObject
                {
                    ["surfaceId"] = surfaceId,
                    ["catalogId"] = "syncfusion-a2ui-catalog",
                },
            },
            new JsonObject
            {
                ["version"] = "v0.9",
                ["updateComponents"] = new JsonObject
                {
                    ["surfaceId"] = surfaceId,
                    ["components"] = JsonNode.Parse(components.ToJsonString())!.AsArray(),
                },
            });

        return new JsonObject
        {
            ["surfaceId"] = surfaceId,
            ["version"] = "v0.9",
            ["components"] = components,
            ["messages"] = messages,
        };
    }

    /// <summary>
    /// Checks that an approval card has a root card, an Approve button and a Reject button.
    /// </summary>
    /// <param name="card">
    /// The card.
    /// </param>
    /// <returns>
    /// <c>true</c> if the card is valid.
    /// </returns>
    /// <seealso cref="HitlApprovalCardBuilder"/>
    public static bool ValidateApprovalCard(JsonObject card)
    {
        if (card["components"] is not JsonArray comps) return false;
        var hasRootCard = comps.Any(c => c?["id"]?.GetValue<string>() == "root" && c?["component"]?.GetValue<string>() == "Card");
        var hasApprove = comps.Any(c => c?["component"]?.GetValue<string>() == "Button"
            && (c?["action"]?.GetValue<string>() == "approve"
                || c?["onClick"]?["event"]?["name"]?.GetValue<string>() == "approve"));
        var hasReject = comps.Any(c => c?["component"]?.GetValue<string>() == "Button"
            && (c?["action"]?.GetValue<string>() == "reject"
                || c?["onClick"]?["event"]?["name"]?.GetValue<string>() == "reject"));
        return hasRootCard && hasApprove && hasReject;
    }

    /// <summary>
    /// Records that a request was decided, so a second decision for the same request is refused.
    /// </summary>
    /// <param name="requestId">
    /// The approval request.
    /// </param>
    /// <returns>
    /// <c>true</c> the first time a request is recorded; <c>false</c> afterwards.
    /// </returns>
    /// <seealso cref="HitlApprovalCardBuilder"/>
    public bool TryRecordSingleShotDecision(string requestId) => _resolvedRequestIds.Add(requestId);
}
