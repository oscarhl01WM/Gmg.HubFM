using System.Text.Json;

namespace Hub.Api.Development;

/// <summary>Contrato local de conteos; no contiene registros ni credenciales.</summary>
public sealed record LocalPreviewReport(bool IsComplete, string Environment, string PipelineId, int Total, int Archived,
    int Active, int Historical, int UnknownState, int NoContact, int OneContact, int MultipleContacts,
    int? ActiveConflicts, string? Failure, string? FailureStage, bool? FailureArchived)
{
    private static readonly string[] Failures = ["Unauthorized", "Forbidden", "SearchLimit", "InvalidResponse", "Network", "RateLimited", "Unavailable"];
    private static readonly string[] Stages = ["NonArchivedDeals", "ArchivedDeals", "Associations"];

    public static LocalPreviewReport Parse(string json, int exitCode)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw Invalid();
            var complete = Bool(root, "isComplete");
            var environment = Text(root, "environment");
            var pipeline = Text(root, "pipelineId");
            var total = Number(root, "total");
            var archived = Number(root, "archived");
            var active = Number(root, "active");
            var historical = Number(root, "historical");
            var unknown = Number(root, "unknownState");
            var none = Number(root, "noContact");
            var one = Number(root, "oneContact");
            var multiple = Number(root, "multipleContacts");
            var conflicts = NullableNumber(root, "activeConflicts");
            var failure = NullableText(root, "failure");
            var stage = NullableText(root, "failureStage");
            var failureArchived = NullableBool(root, "failureArchived");
            if (environment != "Development" || string.IsNullOrWhiteSpace(pipeline) || pipeline != pipeline.Trim() ||
                pipeline.Any(char.IsControl) || archived > total || (long)active + historical + unknown != total ||
                (long)none + one + multiple != total || conflicts > active || (!complete && conflicts is not null) ||
                (failure is not null && !Failures.Contains(failure, StringComparer.Ordinal)) ||
                (stage is not null && !Stages.Contains(stage, StringComparer.Ordinal)) ||
                (complete && (failure is not null || stage is not null)) || (complete ? exitCode != 0 : exitCode != 2))
                throw Invalid();
            return new(complete, environment, pipeline, total, archived, active, historical, unknown, none, one,
                multiple, conflicts, failure, stage, failureArchived);
        }
        catch (JsonException) { throw Invalid(); }
        catch (InvalidOperationException) { throw Invalid(); }
    }

    private static JsonElement Required(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) ? value : throw Invalid();

    private static bool Bool(JsonElement root, string name) => Required(root, name).ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => throw Invalid()
    };

    private static string Text(JsonElement root, string name) => NullableText(root, name) ?? throw Invalid();

    private static string? NullableText(JsonElement root, string name)
    {
        var value = Required(root, name);
        return value.ValueKind switch { JsonValueKind.Null => null, JsonValueKind.String => value.GetString(), _ => throw Invalid() };
    }

    private static int Number(JsonElement root, string name) => NullableNumber(root, name) ?? throw Invalid();

    private static int? NullableNumber(JsonElement root, string name)
    {
        var value = Required(root, name);
        if (value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) || number < 0) throw Invalid();
        return number;
    }

    private static bool? NullableBool(JsonElement root, string name)
    {
        var value = Required(root, name);
        return value.ValueKind switch { JsonValueKind.Null => null, JsonValueKind.True => true, JsonValueKind.False => false, _ => throw Invalid() };
    }

    private static InvalidOperationException Invalid() => new("La lectura local no produjo un resultado válido.");
}
