using GameHost.Games.Library.Common.Payloads.Responses.GameInfo.StartupParameters;
using GameHost.Games.Library.Common.Providers;
using System.Text.Json.Serialization;

namespace GameHost.Games.Library.Common.Payloads.Responses.GameInfo;

public sealed class GameStartupParameterResponse
{
    public string Key { get; init; } = default!;
    public string Type { get; init; } = default!;
    public string Label { get; init; } = default!;
    public string Description { get; init; } = default!;
    public bool Required { get; init; }
    public bool Editable { get; init; }

    [JsonConverter(typeof(JsonAlwaysStringConverter))]
    public string? DefaultValue { get; init; }
    public string? Separator { get; init; }
    public string? Wrapper { get; init; }
    public ValidationResponse? Validation { get; init; }
    public RelatedToResponse? RelatedTo { get; init; }
    public string Category { get; init; } = default!;
    public string? Warning { get; init; }
}
