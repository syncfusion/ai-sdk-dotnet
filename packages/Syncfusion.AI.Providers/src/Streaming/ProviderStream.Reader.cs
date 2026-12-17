using System.Text;

namespace Syncfusion.AI.Providers;

internal static partial class ProviderStream
{
    /// <summary>
    /// Reads one streamed provider answer. The caller reads the HTTP body and calls
    /// <see cref="Feed"/> for each network read, then
    /// <see cref="TryDrain"/> to take the text and reasoning pieces the read produced, in the order
    /// the provider sent them, and
    /// <see cref="Finish"/> at the end of the body.
    /// </summary>
    internal sealed class Reader
    {
        private readonly string _kind;
        private readonly IStreamFailures _fail;
        private readonly Assembler _asm;
        private readonly Queue<(bool IsText, string Text)> _pending = new();
        private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();
        private readonly SseParser _sse = new();
        private readonly NdjsonParser _ndjson = new();
        private readonly EventStreamParser _frames = new();
        private readonly Action<Assembler, IStreamFailures, SseEvent> _readSse;

        public Reader(string kind, IStreamFailures fail)
        {
            _kind = kind;
            _fail = fail;
            _asm = new Assembler(t => _pending.Enqueue((true, t)), t => _pending.Enqueue((false, t)), fail);
            _readSse = kind == "anthropic" ? ReadAnthropicEvent : kind == "gemini" ? ReadGeminiEvent : ReadOpenAiEvent;
        }

        /// <summary>
        /// Takes the pieces produced so far: <c>IsText</c> is <c>true</c> for answer text and
        /// <c>false</c> for reasoning.
        /// </summary>
        public bool TryDrain(out (bool IsText, string Text) piece) => _pending.TryDequeue(out piece);

        /// <summary>
        /// Reads one network read.
        /// </summary>
        public void Feed(ReadOnlySpan<byte> bytes)
        {
            if (_kind == "bedrock")
            {
                List<EventStreamFrame> found;
                try
                {
                    found = _frames.Push(bytes);
                }
                catch (InvalidDataException ex)
                {
                    throw _fail.Malformed(ex.Message);
                }
                foreach (var frame in found) ReadBedrockFrame(_asm, _fail, frame);
                return;
            }
            Consume(Decode(bytes, flush: false), end: false);
        }

        /// <summary>
        /// Ends the body and returns the assembled turn.
        /// </summary>
        public StreamedTurn Finish()
        {
            if (_kind == "bedrock")
            {
                if (_frames.Pending > 0) throw _fail.Malformed("the stream ended inside an event-stream frame");
            }
            else
            {
                Consume(Decode([], flush: true), end: true);
            }
            return _asm.Finish();
        }

        private string Decode(ReadOnlySpan<byte> bytes, bool flush)
        {
            var chars = new char[_decoder.GetCharCount(bytes, flush)];
            var n = _decoder.GetChars(bytes, chars, flush);
            return new string(chars, 0, n);
        }

        private void Consume(string text, bool end)
        {
            if (_kind == "ollama")
            {
                var lines = _ndjson.Push(text);
                if (end) lines.AddRange(_ndjson.End());
                foreach (var line in lines) ReadOllamaLine(_asm, _fail, line);
            }
            else
            {
                var events = _sse.Push(text);
                if (end) events.AddRange(_sse.End());
                foreach (var ev in events) _readSse(_asm, _fail, ev);
            }
        }
    }
}
