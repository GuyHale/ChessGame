using System.Text.Json;
using System.Text.Json.Serialization;
using Chess.Library.Movement.MoveStores;

namespace Chess.GamesApi.Serialization;

/// <summary>
/// AvailableMoves is keyed by PieceBoardLocation, which System.Text.Json can't use as a
/// dictionary key. Writes it as a list instead:
/// [{ "piece": {...}, "location": {...}, "moves": [{...}] }]
/// </summary>
public sealed class AvailableMovesJsonConverter : JsonConverter<AvailableMoves>
{
    public override AvailableMoves Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => throw new NotSupportedException("AvailableMoves is only serialised for output.");

    public override void Write(Utf8JsonWriter writer, AvailableMoves value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var (pieceBoardLocation, moves) in value)
        {
            writer.WriteStartObject();
            writer.WritePropertyName(options.PropertyNamingPolicy?.ConvertName("Piece") ?? "Piece");
            JsonSerializer.Serialize(writer, pieceBoardLocation.Piece, options);
            writer.WritePropertyName(options.PropertyNamingPolicy?.ConvertName("Location") ?? "Location");
            JsonSerializer.Serialize(writer, pieceBoardLocation.Location, options);
            writer.WritePropertyName(options.PropertyNamingPolicy?.ConvertName("Moves") ?? "Moves");
            JsonSerializer.Serialize(writer, moves, options);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
    }
}
