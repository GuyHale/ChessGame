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

    public string GamesPath { get; set; } = "api/games";

    /// <summary>Used when nothing else is configured; matches GamesApi's launchSettings.</summary>
    public string FallbackBaseUrl { get; set; } = "http://localhost:5154";

    public Uri ResolveBaseAddress(IConfiguration configuration)
    {
        var url = BaseUrl;
        if (string.IsNullOrWhiteSpace(url))
        {
            url = configuration[$"services:{ServiceName}:https:0"];
        }

        if (string.IsNullOrWhiteSpace(url))
        {
            url = configuration[$"services:{ServiceName}:http:0"];
        }

        if (string.IsNullOrWhiteSpace(url))
        {
            url = FallbackBaseUrl;
        }

        return new Uri(url.EndsWith('/') ? url : url + "/");
    }
}

/// <summary>The outcome of a game command. Error holds the API's explanation when it was refused.</summary>
public sealed record CommandResult(bool Succeeded, string? Error = null, GameStateInfo? State = null);

/// <summary>
/// Talks to GamesApi's /api/games endpoints. A game's events arrive as a JSON array written one element
/// at a time (an IAsyncEnumerable response); each is mapped to a UI event.
/// </summary>
public sealed class GamesApiClient(HttpClient http, Microsoft.Extensions.Options.IOptions<GamesApiOptions> options)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly GamesApiOptions _options = options.Value;

    public string Endpoint => $"{http.BaseAddress}{_options.GamesPath}";

    public async Task<Guid> CreateGameAsync(GameMode mode, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync(_options.GamesPath, new { mode = (int)mode }, Json, ct);
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(Json, ct);
        return created.GetProperty("gameId").GetGuid();
    }

    public async Task<GameStateInfo> GetStateAsync(Guid gameId, CancellationToken ct = default)
    {
        var state = await http.GetFromJsonAsync<JsonElement>($"{_options.GamesPath}/{gameId}", Json, ct);
        return GameStateJson.Parse(state);
    }

    public Task<CommandResult> SubmitMoveAsync(Guid gameId, MoveOption move, CancellationToken ct = default)
        => SendAsync($"{gameId}/moves", new
        {
            start = new { rowIdx = move.From.Rank, colIdx = move.From.File },
            end = new { rowIdx = move.To.Rank, colIdx = move.To.File },
            promoteTo = move.PromoteTo is { } kind ? GameStateJson.ToApiPieceType(kind) : (int?)null,
        }, ct);

    public Task<CommandResult> ResignAsync(Guid gameId, PieceColour colour, CancellationToken ct = default)
        => SendAsync($"{gameId}/resign", new { colour = GameStateJson.ToApiColour(colour) }, ct);

    public Task<CommandResult> OfferDrawAsync(Guid gameId, PieceColour colour, CancellationToken ct = default)
        => SendAsync($"{gameId}/draw-offer", new { colour = GameStateJson.ToApiColour(colour) }, ct);

    public Task<CommandResult> RespondToDrawOfferAsync(Guid gameId, bool accept, CancellationToken ct = default)
        => SendAsync($"{gameId}/draw-offer/{(accept ? "accept" : "decline")}", new { }, ct);

    /// <summary>Everything that has happened in the game so far, then live events until it ends.</summary>
    public async IAsyncEnumerable<GameEvent> StreamEventsAsync(Guid gameId, [EnumeratorCancellation] CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{_options.GamesPath}/{gameId}/events");
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        await foreach (var element in response.Content.ReadFromJsonAsAsyncEnumerable<JsonElement>(ct))
        {
            if (GameEventJson.Parse(element) is { } gameEvent)
            {
                yield return gameEvent;
            }
        }
    }

    private async Task<CommandResult> SendAsync(string path, object body, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync($"{_options.GamesPath}/{path}", body, Json, ct);
        var content = await response.Content.ReadFromJsonAsync<JsonElement>(Json, ct);

        if (response.IsSuccessStatusCode)
        {
            return new CommandResult(true, State: GameStateJson.Parse(content));
        }

        // Refusals come back as ProblemDetails with the reason in "detail".
        var error = content.ValueKind == JsonValueKind.Object && content.TryGetProperty("detail", out var detail)
            ? detail.GetString()
            : null;
        return new CommandResult(false, error ?? $"The API refused the request ({(int)response.StatusCode}).");
    }
}

/// <summary>Maps a GameEventDto (type: Started=0, Turn=1, DrawOffer=2, Ended=3) to a UI event.</summary>
internal static class GameEventJson
{
    public static GameEvent? Parse(JsonElement gameEvent)
    {
        var type = gameEvent.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetInt32() : -1;

        switch (type)
        {
            case 0:
                var white = Name(gameEvent, "white") ?? "White";
                var black = Name(gameEvent, "black") ?? "Black";
                var board = TurnJson.ParseBoard(gameEvent.TryGetProperty("board", out var b) ? b : null);
                return new GameStarted(white, black, board ?? Position.Standard());

            case 1:
                var turn = TurnJson.Parse(gameEvent);
                return new TurnPlayed(turn.Move, turn.After);

            case 2:
                return new DrawOfferChanged(GameStateJson.ParseColour(gameEvent, "drawOfferedBy"));

            case 3:
                return GameStateJson.ParseOutcome(gameEvent.TryGetProperty("outcome", out var o) ? o : default)
                       ?? new GameEnded("Game over", null);

            default:
                return null;
        }
    }

    private static string? Name(JsonElement element, string property)
        => element.TryGetProperty(property, out var player) && player.ValueKind == JsonValueKind.Object
           && player.TryGetProperty("name", out var name)
            ? name.GetString()
            : null;
}

/// <summary>Reads GameStateDto and outcomes. Library enums arrive as numbers.</summary>
internal static class GameStateJson
{
    public static GameStateInfo Parse(JsonElement state)
    {
        var moves = new List<MoveOption>();
        if (state.TryGetProperty("legalMoves", out var legalMoves) && legalMoves.ValueKind == JsonValueKind.Array)
        {
            foreach (var move in legalMoves.EnumerateArray())
            {
                var promoteTo = move.TryGetProperty("promoteTo", out var p) && p.ValueKind == JsonValueKind.Number
                    ? FromApiPieceType(p.GetInt32())
                    : null;
                moves.Add(new MoveOption(Location(move.GetProperty("start")), Location(move.GetProperty("end")), promoteTo));
            }
        }

        var isOver = state.TryGetProperty("outcome", out var outcome) && outcome.ValueKind == JsonValueKind.Object;

        return new GameStateInfo(
            state.GetProperty("gameId").GetGuid(),
            state.GetProperty("mode").GetInt32() == 1 ? GameMode.Manual : GameMode.Random,
            state.GetProperty("ply").GetInt32(),
            ParseColour(state, "sideToMove") ?? PieceColour.White,
            moves,
            state.TryGetProperty("isCheck", out var check) && check.ValueKind == JsonValueKind.True,
            isOver,
            ParseColour(state, "drawOfferedBy"));
    }

    // GameOutcomeType: Draw=1, WhiteWin=2, BlackWin=3. GameEndReason: Checkmate=1 … Agreement=7.
    public static GameEnded? ParseOutcome(JsonElement outcome)
    {
        if (outcome.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var result = outcome.GetProperty("result").GetInt32();
        var reason = outcome.GetProperty("reason").GetInt32();

        var resultText = result switch
        {
            2 => "White wins",
            3 => "Black wins",
            _ => "Draw"
        };

        var loser = result == 2 ? "Black" : "White";
        var reasonText = reason switch
        {
            1 => "by checkmate",
            2 => $"{loser} resigned",
            3 => "by stalemate",
            4 => "by threefold repetition",
            5 => "by the fifty-move rule",
            6 => "by insufficient material",
            7 => "by agreement",
            _ => null
        };

        return new GameEnded(resultText, reasonText);
    }

    public static PieceColour? ParseColour(JsonElement element, string property)
        => element.TryGetProperty(property, out var colour) && colour.ValueKind == JsonValueKind.Number
            ? colour.GetInt32() == 2 ? PieceColour.Black : PieceColour.White
            : null;

    public static int ToApiColour(PieceColour colour) => colour == PieceColour.White ? 1 : 2;

    // Library PieceType: Pawn=1, Knight=2, Bishop=3, Rook=4, Queen=5, King=6.
    public static int ToApiPieceType(PieceKind kind) => (int)kind + 1;

    private static PieceKind? FromApiPieceType(int pieceType)
        => pieceType is >= 1 and <= 6 ? (PieceKind)(pieceType - 1) : null;

    private static Square Location(JsonElement location)
        => new(location.GetProperty("colIdx").GetInt32(), location.GetProperty("rowIdx").GetInt32());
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

    public static Position? ParseBoard(JsonElement? board)
    {
        if (board is not { } b)
        {
            return null;
        }

        // BoardSnapshot wraps the Board in "value"; Board serialises as a flat array of its 64 squares.
        if (b.ValueKind == JsonValueKind.Object && Prop(b, "value") is { } value)
        {
            b = value;
        }

        IEnumerable<JsonElement> squares = b.ValueKind == JsonValueKind.Array ? b.EnumerateArray() : [];

        var result = new PieceInfo?[64];
        var any = false;
        foreach (var square in squares)
        {
            if (square.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var location = new Square(Int(Prop(square, "colIdx")), Int(Prop(square, "rowIdx")));
            if (!location.IsValid)
            {
                continue;
            }

            result[location.Index] = ParsePiece(Prop(square, "piece"));
            any = true;
        }
        return any ? new Position(result) : null;
    }

    private static PieceInfo? ParsePiece(JsonElement? piece)
    {
        if (piece is not { ValueKind: JsonValueKind.Object } p)
        {
            return null;
        }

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
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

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
