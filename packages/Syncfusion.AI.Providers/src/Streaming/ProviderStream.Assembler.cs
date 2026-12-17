using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal static partial class ProviderStream
{
    private sealed class PartialCall
    {
        public string? Id;
        public string? Name;
        public StringBuilder Args = new();
        public string? Input;
        public bool IsStarted;
    }

    /// <summary>
    /// Adds up the pieces of one streamed answer.
    /// </summary>
    private sealed class Assembler(Action<string> onText, Action<string> onReasoning, IStreamFailures fail)
    {
        public readonly StreamedTurn Turn = new();
        private readonly SortedDictionary<int, PartialCall> _partial = [];
        private readonly StringBuilder _text = new();
        private readonly StringBuilder _reasoning = new();
        private int? _inputTokens;
        private int? _outputTokens;
        private int? _cached;
        private int? _cacheWrite;
        private int? _reasoningTokens;
        private int _wholeCalls;

        public void Text(string? delta)
        {
            if (string.IsNullOrEmpty(delta)) return;
            _text.Append(delta);
            onText(delta);
        }

        public void Reasoning(string? delta)
        {
            if (string.IsNullOrEmpty(delta)) return;
            _reasoning.Append(delta);
            onReasoning(delta);
        }

        /// <summary>
        /// Starts or extends the call at <paramref name="index"/>; the arguments arrive as
        /// fragments of one JSON text.
        /// </summary>
        public void Fragment(int index, string? id = null, string? name = null, string? args = null)
        {
            if (!_partial.TryGetValue(index, out var call)) _partial[index] = call = new PartialCall();
            if (!string.IsNullOrEmpty(id)) call.Id = id;
            if (!string.IsNullOrEmpty(name)) call.Name = name;
            if (!string.IsNullOrEmpty(args)) call.Args.Append(args);
            if (!call.IsStarted && !string.IsNullOrEmpty(call.Id) && !string.IsNullOrEmpty(call.Name))
            {
                call.IsStarted = true;
                ToolInputStreamScope.EmitStart(call.Id, call.Name);
                if (call.Args.Length > 0) ToolInputStreamScope.EmitDelta(call.Id, call.Args.ToString());
            }
            else if (call.IsStarted && !string.IsNullOrEmpty(args))
            {
                ToolInputStreamScope.EmitDelta(call.Id!, args);
            }
        }

        /// <summary>
        /// A call whose arguments came whole. Its id is <c>&lt;prefix&gt;&lt;n&gt;</c> when the
        /// provider sends none.
        /// </summary>
        public void Whole(string prefix, string? id, string? name, string inputJson)
        {
            _wholeCalls++;
            _partial[1_000_000 + _wholeCalls] = new PartialCall { Id = id ?? $"{prefix}{_wholeCalls}", Name = name, Input = inputJson };
        }

        /// <summary>
        /// <paramref name="input"/> and <paramref name="output"/> are the provider's totals; the
        /// breakdown is kept when the provider reports it.
        /// </summary>
        public void Usage(int? input, int? output, int? cached = null, int? cacheWrite = null, int? reasoning = null)
        {
            if (input is not null) _inputTokens = input;
            if (output is not null) _outputTokens = output;
            if (cached is not null) _cached = cached;
            if (cacheWrite is not null) _cacheWrite = cacheWrite;
            if (reasoning is not null) _reasoningTokens = reasoning;
        }

        /// <summary>
        /// Anthropic reports <c>input_tokens</c> without cached tokens, so the total adds them
        /// (RG-08 D2).
        /// </summary>
        public void AnthropicUsage(JsonNode? usage)
        {
            if (usage is null) return;
            var input = Int(Prop(usage, "input_tokens"));
            var read = Int(Prop(usage, "cache_read_input_tokens"));
            var write = Int(Prop(usage, "cache_creation_input_tokens"));
            Usage(input is null && read is null && write is null ? null : (input ?? 0) + (read ?? 0) + (write ?? 0), Int(Prop(usage, "output_tokens")), read, write);
        }

        public StreamedTurn Finish()
        {
            Turn.Text = _text.ToString();
            Turn.Reasoning = _reasoning.ToString();
            var i = 0;
            foreach (var (_, call) in _partial)
            {
                i++;
                if (call.IsStarted) ToolInputStreamScope.EmitEnd(call.Id!);
                var input = call.Input;
                if (input is null)
                {
                    var args = call.Args.ToString();
                    if (args.Trim().Length == 0)
                    {
                        input = "{}";
                    }
                    else
                    {
                        try
                        {
                            using var _ = JsonDocument.Parse(args);
                            input = args;
                        }
                        catch (JsonException)
                        {
                            throw fail.Malformed($"the stream ended inside the arguments of tool call {call.Name ?? i.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
                        }
                    }
                }
                Turn.ToolCalls.Add((call.Id ?? "", call.Name ?? "tool", input));
            }
            if (_inputTokens is not null || _outputTokens is not null)
                Turn.TokenCounts = new ModelTokenCounts(_inputTokens ?? 0, _outputTokens ?? 0, _cached, _cacheWrite, _reasoningTokens);
            return Turn;
        }
    }
}
