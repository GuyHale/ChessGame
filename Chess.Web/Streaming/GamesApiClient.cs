using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Chess.Web.Model;

namespace Chess.Web.Streaming;

public sealed class GamesApiOptions
{
    public const string SectionName = "GamesApi";

    /// <summary>
    /// Explicit base URL. Leave empty to use the address Aspire injects for the "gamesapi" resource
    /// (services:gamesapi:https:0 / services:gamesapi:http:0).
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>Name of the API resource in the Aspire AppHost.</summary>
    public string ServiceName { get; set; } = "gamesapi";

    public string StreamMethod { get; set; } = "POST";

    public string StreamPath { get; set; } = "api/game";

    /// <summary>Used when nothing else is configured; matches GamesApi's launchSettings.</summary>
    public string FallbackBaseUrl { get; set; } = "http://localhost:5154";

    public Uri ResolveBaseAddress(IConfiguration configuration)
    {
        var url = BaseUrl;
        if (string.IsNullOrWhiteSpace(url)) url = configuration[$"services:{ServiceName}:https:0"];
        if (string.IsNullOrWhiteSpace(url)) url = configuration[$"services:{ServiceName}:http:0"];
        if (string.IsNullOrWhiteSpace(url)) url = FallbackBaseUrl;
        return new Uri(url.EndsWith('/') ? url : url + "/");
    }
}

/// <summary>
/// Reads the GamesApi stream (GameController.StreamAsync): a JSON array of TurnSnapshot objects written
/// one at a time, as ASP.NET Core does for IAsyncEnumerable responses, and maps each to UI events.
/// </summary>
public sealed class GamesApiClient(HttpClient http, Microsoft.Extensions.Options.IOptions<GamesApiOptions> options)
{
    private readonly GamesApiOptions _options = options.Value;

    public string Endpoint => $"{_options.StreamMethod} {http.BaseAddress}{_options.StreamPath}";

    public async IAsyncEnumerable<GameEvent> StreamAsync([EnumeratorCancellation] CancellationToken ct)
    {
        using var request = new HttpRequestMessage(new HttpMethod(_options.StreamMethod), _options.StreamPath);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var started = false;
        Position? last = null;
        var turns = 0;

        await foreach (var element in response.Content.ReadFromJsonAsAsyncEnumerable<JsonElement>(ct))
        {
            var turn = TurnJson.Parse(element);

            if (!started)
            {
                started = true;
                last = turn.Before ?? Position.Standard();
                var (white, black) = turn.Move.Colour == PieceColour.White
                    ? (turn.Move.PlayerName, "Black")
                    : ("White", turn.Move.PlayerName);
                yield return new GameStarted(white, black, last);
            }

            var after = turn.After ?? last!.Apply(turn.Move.From, turn.Move.To, out _);
            yield return new TurnPlayed(turn.Move, after);
            last = after;
            turns++;
        }

        // The TurnSnapshot stream carries no outcome, so all we can say is that it finished.
        yield return new GameEnded("Game over", $"Stream ended after {turns} moves");
    }
}

/// <summary>
/// Reads the library's TurnSnapshot as System.Text.Json writes it:
/// { turn: { player, move: { start, end }, movedPiece, capturedPiece },
///   before: { value: [squares] }, after: { value: [squares] } }
/// Property names are matched case-insensitively and enums may be numbers or strings.
/// </summary>
internal static class TurnJson
{
    public sealed record ParsedTurn(MoveInfo Move, Position? Before, Position? After);

    public static ParsedTurn Parse(JsonElement snapshot)
    {
        var turn = Prop(snapshot, "turn") ?? throw new JsonException("TurnSnapshot has no 'turn'.");

        var player = Prop(turn, "player");
        var name = player is { } p ? Prop(p, "name")?.GetString() ?? "" : "";

        var move = Prop(turn, "move") ?? throw new JsonException("Turn has no 'move'.");
        var from = ParseLocation(Prop(move, "start"));
        var to = ParseLocation(Prop(move, "end"));
        var piece = ParsePiece(Prop(turn, "movedPiece")) ?? throw new JsonException("Turn has no 'movedPiece'.");

        var colour = player is { } pl && Prop(pl, "colour") is { } c ? ParseColour(c) : piece.Colour;
        var captured = ParsePiece(Prop(turn, "capturedPiece"));

        var before = ParseBoard(Prop(snapshot, "before"));
        var after = ParseBoard(Prop(snapshot, "after"));

        // Optional fields the backend may add later; ignored if absent.
        var isCheck = Prop(turn, "isCheck") is { ValueKind: JsonValueKind.True };
        var isCheckmate = Prop(turn, "isCheckmate") is { ValueKind: JsonValueKind.True };

        return new ParsedTurn(new MoveInfo(name, colour, piece, from, to, captured, isCheck || isCheckmate, isCheckmate), before, after);
    }

    private static Position? ParseBoard(JsonElement? board)
    {
        if (board is not { } b) return null;

        // BoardSnapshot wraps the Board in "value"; Board serialises as a flat array of its 64 squares.
        if (b.ValueKind == JsonValueKind.Object && Prop(b, "value") is { } value) b = value;

        IEnumerable<JsonElement> squares = b.ValueKind == JsonValueKind.Array ? b.EnumerateArray() : [];

        var result = new PieceInfo?[64];
        var any = false;
        foreach (var square in squares)
        {
            if (square.ValueKind != JsonValueKind.Object) continue;
            var location = new Square(Int(Prop(square, "colIdx")), Int(Prop(square, "rowIdx")));
            if (!location.IsValid) continue;
            result[location.Index] = ParsePiece(Prop(square, "piece"));
            any = true;
        }
        return any ? new Position(result) : null;
    }

    private static PieceInfo? ParsePiece(JsonElement? piece)
    {
        if (piece is not { ValueKind: JsonValueKind.Object } p) return null;
        var kind = ParseKind(Prop(p, "pieceType"));
        var colour = Prop(p, "colourType") is { } c ? ParseColour(c) : PieceColour.White;
        return kind is null ? null : new PieceInfo(kind.Value, colour);
    }

    private static Square ParseLocation(JsonElement? location)
        => location is { } l
            ? new Square(Int(Prop(l, "colIdx")), Int(Prop(l, "rowIdx")))
            : throw new JsonException("Missing board location.");

    // Library enum values: PieceType None=0, Pawn=1 … King=6; ColourType White=1, Black=2.
    private static PieceKind? ParseKind(JsonElement? value) => value switch
    {
        { ValueKind: JsonValueKind.Number } n => n.GetInt32() switch
        {
            1 => PieceKind.Pawn, 2 => PieceKind.Knight, 3 => PieceKind.Bishop,
            4 => PieceKind.Rook, 5 => PieceKind.Queen, 6 => PieceKind.King, _ => null
        },
        { ValueKind: JsonValueKind.String } s when Enum.TryParse<PieceKind>(s.GetString(), true, out var k) => k,
        _ => null
    };

    private static PieceColour ParseColour(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number => value.GetInt32() == 2 ? PieceColour.Black : PieceColour.White,
        JsonValueKind.String => string.Equals(value.GetString(), "black", StringComparison.OrdinalIgnoreCase)
            ? PieceColour.Black
            : PieceColour.White,
        _ => PieceColour.White
    };

    private static int Int(JsonElement? value) => value is { ValueKind: JsonValueKind.Number } n ? n.GetInt32() : -1;

    private static JsonElement? Prop(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object) return null;
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind == JsonValueKind.Null ? null : property.Value;
            }
        }
        return null;
    }
}
