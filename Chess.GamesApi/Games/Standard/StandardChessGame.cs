using System.Runtime.CompilerServices;
using Chess.GamesApi.Entities;
using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Evaluators;
using Chess.Library.Movement.MoveStores;
using Chess.Library.Turns;

namespace Chess.GamesApi.Games.Standard;

public class StandardChessGame
{
    private readonly AvailableMoveStore _movesStore;
    private readonly CheckmateEvaluator _checkmateEvaluator;
    private StalemateEvaluator _stalemateEvaluator;
    private readonly CheckEvaluator _checkEvaluator;
    private readonly InsufficientMaterialEvaluator _insufficientMaterialEvaluator;

    private readonly object _readTurnsLockObj = new();
    
    public StandardChessGame()
    {
        White = new("Bod", ColourType.White);
        Black = new("Wood", ColourType.Black);

        Board = new(true);
        StandardChessGameBoardInitialiser.Initialise(Board);
        
        var boardLocationsUnderAttackStore = new BoardLocationsUnderAttackStore(Board);
        _checkEvaluator = new(boardLocationsUnderAttackStore);
        _movesStore = new(Board, boardLocationsUnderAttackStore);
        _checkmateEvaluator = new(_movesStore, _checkEvaluator);
        _stalemateEvaluator = new(_movesStore, _checkEvaluator);
        _insufficientMaterialEvaluator = new(_movesStore);
    }
    
    public Board Board { get; private set; }
    public Player White { get; init; }
    public Player Black { get; init; }

    private readonly List<Turn> _turns = [];

    public List<Turn> Turns
    {
        get
        {
            lock (_readTurnsLockObj)
            {
                return _turns.ToList();
            }
        }
    }

    // TODO Draws by repetition
    // TODO Prawn promotion
    // TODO Castling as a possible move
    public async IAsyncEnumerable<Turn> Play([EnumeratorCancellation] CancellationToken ct)
    {
        var colourToPlay = ColourType.White;
        
        while (IsInProgress() && !ct.IsCancellationRequested)
        {
            var playing = Playing(colourToPlay);
            
            var possibleMovesByPiece = _movesStore.AvailableMoves(colourToPlay);
            var pieceToPlayMoves = possibleMovesByPiece.ToList()[Random.Shared.Next(0, possibleMovesByPiece.Count)];
            var endLocation = pieceToPlayMoves.Value.ToList()[Random.Shared.Next(0, pieceToPlayMoves.Value.Count)];
            
            var move = new Move(pieceToPlayMoves.Key, endLocation);

            var turn = TurnEngine.Execute(playing, _movesStore, Board, move);
            
            yield return turn;
            
            lock (_readTurnsLockObj)
            {
                _turns.Add(turn);
                Console.WriteLine("Turn number {0}, Player: {1}, Details {2}", _turns.Count, playing, move);
            }
            
            _movesStore.Refresh(turn.AfterState);
            Board = turn.AfterState;

            if (turn.CapturedPiece is not null)
            {
                Console.WriteLine("Player: {0}, Captured {1}", playing, turn.CapturedPiece);
            }

            colourToPlay = colourToPlay.ToOpposite();
            
            if (_checkEvaluator.IsInCheck(colourToPlay))
            {
                Console.WriteLine("Player: {0}, is in check", playing);
            }
            
            await Task.Delay(50, ct);
        }

        if (ct.IsCancellationRequested)
        {
            throw new OperationCanceledException();
        }
        
        var gameProgression = GameProgression();
        Console.WriteLine("Conclusion: {0}", gameProgression.OutcomeType);
    }

    private bool IsInProgress()
    {
        return GameProgression().StateType is GameStateType.InProgress;
    }
    
    private (GameStateType StateType, GameOutcomeType OutcomeType) GameProgression()
    {
        if (_stalemateEvaluator.IsStalemate()
            || _insufficientMaterialEvaluator.IsDraw())
        {
            return (GameStateType.Complete, GameOutcomeType.Draw);
        }
        if (_checkmateEvaluator.IsCheckmate(ColourType.White))
        {
            return (GameStateType.Complete,  GameOutcomeType.BlackWin);
        }
        if (_checkmateEvaluator.IsCheckmate(ColourType.Black))
        {
            return (GameStateType.Complete,  GameOutcomeType.WhiteWin);
        }
        
        return (GameStateType.InProgress, GameOutcomeType.None);
    }
    
    private Player Playing(ColourType colourType) 
        => colourType.IsWhite() ? White : Black;
}