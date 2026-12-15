using Chess.Web.Model;

namespace Chess.Web.Streaming;

/// <summary>What the UI consumes. GamesApiClient translates the API's game events into these.</summary>
public abstract record GameEvent;

public sealed record GameStarted(string WhiteName, string BlackName, Position Initial) : GameEvent;

/// <param name="After">The position after the move, or null to have the UI apply the move itself.</param>
public sealed record TurnPlayed(MoveInfo Move, Position? After) : GameEvent;

public sealed record GameEnded(string Result, string? Reason) : GameEvent;

/// <param name="OfferedBy">The side offering a draw, or null once the offer is withdrawn or declined.</param>
public sealed record DrawOfferChanged(PieceColour? OfferedBy) : GameEvent;
