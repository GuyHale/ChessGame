using Chess.GamesApi.Entities;
using Chess.GamesApi.Games;
using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Pieces;

namespace Chess.GamesApi.Contracts;

public enum GameEventType
{
    Started = 0,
    Turn = 1,
    DrawOffer = 2,
    Ended = 3,
}

public record TurnDto(Player Player,
    Move Move,
    Piece MovedPiece,
    Piece? CapturedPiece,
    bool IsCheck,
    bool IsCheckmate);

// One entry in a game's event stream. Which properties are set depends on Type:
// Started: White, Black, Board. Turn: Turn, Before, After. DrawOffer: DrawOfferedBy (null when withdrawn). Ended: Outcome.
public record GameEventDto(GameEventType Type)
{
    public Player? White { get; init; }
    public Player? Black { get; init; }
    public BoardSnapshot? Board { get; init; }
    public TurnDto? Turn { get; init; }
    public BoardSnapshot? Before { get; init; }
    public BoardSnapshot? After { get; init; }
    public ColourType? DrawOfferedBy { get; init; }
    public GameOutcome? Outcome { get; init; }

    public static GameEventDto Started(Player white, Player black, BoardSnapshot board)
        => new(GameEventType.Started) { White = white, Black = black, Board = board };

    public static GameEventDto FromTurn(PlayedTurn playedTurn)
    {
        var turn = playedTurn.Snapshot.Turn;

        return new GameEventDto(GameEventType.Turn)
        {
            Turn = new TurnDto(turn.Player,
                turn.Move,
                turn.MovedPiece,
                turn.CapturedPiece,
                playedTurn.IsCheck,
                playedTurn.IsCheckmate),
            Before = playedTurn.Snapshot.Before,
            After = playedTurn.Snapshot.After,
        };
    }

    public static GameEventDto DrawOffer(ColourType? offeredBy)
        => new(GameEventType.DrawOffer) { DrawOfferedBy = offeredBy };

    public static GameEventDto Ended(GameOutcome outcome)
        => new(GameEventType.Ended) { Outcome = outcome };
}
