namespace Syncfusion.AI.Contract;

/// <summary>
/// Carries instructions, output schema, call settings, and a warning sink from a runner to a model
/// callback in the current asynchronous flow. Use nested scopes in last-in, first-out order.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
///
/// var warnings = new List&lt;string&gt;();
/// using (ModelCallScopes.EnterWarningSink(warnings.Add))
/// using (ModelCallScopes.EnterCallSettings(new ModelCallSettings { Temperature = 0.2 }))
/// {
///     ModelCallScopes.AddWarning("setting.unsupported");
///     Console.WriteLine(ModelCallScopes.CallSettings?.Temperature); // 0.2
/// }
/// Console.WriteLine(string.Join(",", warnings)); // setting.unsupported
/// </code>
/// </example>
/// <seealso cref="EnterCallSettings(ModelCallSettings)"/>
public static class ModelCallScopes
{
    private static readonly AsyncLocal<string?> CurrentInstructions = new();
    private static readonly AsyncLocal<string?> CurrentOutputSchema = new();
    private static readonly AsyncLocal<ModelCallSettings?> CurrentCallSettings = new();

    /// <summary>
    /// Gets the current call settings, or <c>null</c> when no settings are in scope.
    /// </summary>
    /// <seealso cref="EnterCallSettings(ModelCallSettings)"/>
    public static ModelCallSettings? CallSettings => CurrentCallSettings.Value;

    /// <summary>
    /// Sets the options for the current model call.
    /// </summary>
    /// <param name="settings">
    /// The call options, or <c>null</c> to clear them in this scope.
    /// </param>
    /// <returns>
    /// The scope that restores the previous settings when disposed.
    /// </returns>
    /// <seealso cref="CallSettings"/>
    public static IDisposable EnterCallSettings(ModelCallSettings? settings)
    {
        var previous = CurrentCallSettings.Value;
        CurrentCallSettings.Value = settings;
        return new RestoreSettings(previous);
    }

    private static readonly AsyncLocal<Action<string>?> CurrentWarningSink = new();

    /// <summary>
    /// Reports a warning to the current sink synchronously. With no sink, this method does nothing.
    /// An exception from the sink propagates to the caller.
    /// </summary>
    /// <param name="code">
    /// The warning code for the model call.
    /// </param>
    /// <seealso cref="EnterWarningSink(Action{string})"/>
    public static void AddWarning(string code) => CurrentWarningSink.Value?.Invoke(code);

    /// <summary>
    /// Sets the callback that receives model call warnings.
    /// </summary>
    /// <param name="sink">
    /// The callback, or <c>null</c> to suppress delivery in this scope.
    /// </param>
    /// <returns>
    /// The scope that restores the previous sink when disposed.
    /// </returns>
    /// <seealso cref="AddWarning(string)"/>
    public static IDisposable EnterWarningSink(Action<string>? sink)
    {
        var previous = CurrentWarningSink.Value;
        CurrentWarningSink.Value = sink;
        return new RestoreSink(previous);
    }

    private sealed class RestoreSink(Action<string>? previous) : IDisposable
    {
        public void Dispose() => CurrentWarningSink.Value = previous;
    }

    private sealed class RestoreSettings(ModelCallSettings? previous) : IDisposable
    {
        public void Dispose() => CurrentCallSettings.Value = previous;
    }

    /// <summary>
    /// Gets the current system instructions, or <c>null</c> when no instructions are in scope.
    /// </summary>
    /// <seealso cref="EnterInstructions(string)"/>
    public static string? Instructions => CurrentInstructions.Value;

    /// <summary>
    /// Gets the JSON Schema for the model's answer, or <c>null</c> when no schema is in scope.
    /// </summary>
    /// <seealso cref="EnterOutputSchema(string)"/>
    public static string? OutputSchemaJson => CurrentOutputSchema.Value;

    private static readonly AsyncLocal<(bool Json, string? Name, string? Description, bool Strict)> CurrentOutputInfo = new();

    /// <summary>
    /// <c>true</c> when the answer must be JSON with no schema (<c>Output.Json</c>).
    /// </summary>
    /// <seealso cref="ModelCallScopes"/>
    public static bool IsJsonOutput => CurrentOutputInfo.Value.Json;

    /// <summary>
    /// The schema name for providers that take one, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ModelCallScopes"/>
    public static string? OutputName => CurrentOutputInfo.Value.Name;

    /// <summary>
    /// What the answer is, for providers that take a description, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ModelCallScopes"/>
    public static string? OutputDescription => CurrentOutputInfo.Value.Description;

    /// <summary>
    /// The answer must be JSON, with or without a schema.
    /// </summary>
    /// <seealso cref="ModelCallScopes"/>
    public static bool IsJsonRequested => IsJsonOutput || !string.IsNullOrWhiteSpace(OutputSchemaJson);

    /// <summary>
    /// <c>true</c> when the run asked for strict structured output.
    /// </summary>
    /// <seealso cref="ModelCallScopes"/>
    public static bool IsStrictOutput => CurrentOutputInfo.Value.Strict;

    /// <summary>
    /// Sets structured-output options for the current model call.
    /// </summary>
    /// <param name="settings">
    /// The format, name, description and strictness of the answer.
    /// </param>
    /// <returns>
    /// The scope that restores the previous options when disposed.
    /// </returns>
    /// <seealso cref="ModelCallScopes"/>
    /// <seealso cref="OutputInfoOptions"/>
    public static IDisposable EnterOutputInfo(OutputInfoOptions settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var previous = CurrentOutputInfo.Value;
        CurrentOutputInfo.Value = (settings.IsJson, settings.Name, settings.Description, settings.IsStrict);
        return new RestoreInfo(previous);
    }

    private sealed class RestoreInfo((bool Json, string? Name, string? Description, bool Strict) previous) : IDisposable
    {
        public void Dispose() => CurrentOutputInfo.Value = previous;
    }

    /// <summary>
    /// Sets system instructions for the current model call.
    /// </summary>
    /// <param name="instructions">
    /// The instructions, or <c>null</c> to clear them.
    /// </param>
    /// <returns>
    /// The scope that restores the previous instructions when disposed.
    /// </returns>
    /// <seealso cref="Instructions"/>
    public static IDisposable EnterInstructions(string? instructions) => Enter(CurrentInstructions, instructions);

    /// <summary>
    /// Sets the output schema to pass to the model callback as JSON text.
    /// </summary>
    /// <param name="schemaJson">
    /// The JSON Schema, or <c>null</c> to clear it in this scope.
    /// </param>
    /// <returns>
    /// The scope that restores the previous schema when disposed.
    /// </returns>
    /// <seealso cref="OutputSchemaJson"/>
    public static IDisposable EnterOutputSchema(string? schemaJson) => Enter(CurrentOutputSchema, schemaJson);

    private static Restore Enter(AsyncLocal<string?> slot, string? value)
    {
        var previous = slot.Value;
        slot.Value = value;
        return new Restore(slot, previous);
    }

    private sealed class Restore(AsyncLocal<string?> slot, string? previous) : IDisposable
    {
        public void Dispose() => slot.Value = previous;
    }
}
