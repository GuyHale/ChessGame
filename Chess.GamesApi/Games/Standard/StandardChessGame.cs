using System.Runtime.CompilerServices;
using System.Text.Json;
using Chess.GamesApi.Entities;
using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.Entities;
using Chess.Library.Evaluators;
using Chess.Library.Movement;
using Chess.Library.Movement.Stores;
using Chess.Library.Turns;

namespace Chess.GamesApi.Games.Standard;

public class StandardChessGame
{
    private readonly PossibleMovesStore _possibleMovesStore;
    private readonly CaptureMovesStore _captureMovesStore;
    private readonly LegalMovesStore _legalMovesStore;
    private readonly CheckmateEvaluator _checkmateEvaluator;
    private StalemateEvaluator _stalemateEvaluator;
    private readonly CheckEvaluator _checkEvaluator;
    private readonly BoardStateMachine _boardStateMachine;
    private readonly TurnEngine _turnEngine;
    private readonly CastleMoveGenerator  _castleMoveGenerator;
    private readonly CastlingOptionsEvaluator _castlingOptionsEvaluator;

    private readonly object _readTurnsLockObj = new();
    
    public StandardChessGame()
    {
        White = new("Bod", ColourType.White);
        Black = new("Wood", ColourType.Black);

        Board = new(true);
        StandardChessGameBoardInitialiser.Initialise(Board);
        
        _boardStateMachine = new(Board);
        _possibleMovesStore = new PossibleMovesStore(Board);
        _captureMovesStore = new CaptureMovesStore(Board);
        _checkEvaluator = new(_captureMovesStore);
        _legalMovesStore = new(_boardStateMachine, _possibleMovesStore, _captureMovesStore, _checkEvaluator);
        _checkmateEvaluator = new(_captureMovesStore, _checkEvaluator);
        _stalemateEvaluator = new(_legalMovesStore, _checkEvaluator);
        _castlingOptionsEvaluator = new(Board, _captureMovesStore, _checkEvaluator);
        _castleMoveGenerator = new(_boardStateMachine, Board, _castlingOptionsEvaluator);
        _turnEngine = new(_boardStateMachine);
    }
    
    public Board Board { get; private set; }
    public Player White { get; init; }
    public Player Black { get; init; }

    private readonly List<TurnSnapshot> _turns = [];

    public List<TurnSnapshot> Turns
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
    public async IAsyncEnumerable<TurnSnapshot> Play([EnumeratorCancellation] CancellationToken ct)
    {
        var colourToPlay = ColourType.White;
        
        while (IsInProgress() && !ct.IsCancellationRequested)
        {
            var playing = Playing(colourToPlay);
            
            var castleMoves = _castleMoveGenerator.Generate(colourToPlay);
            var shouldCastle = castleMoves.Count > 0 && Random.Shared.Next(0, 2) == 0;
            
             var turnSnapshot = shouldCastle 
                 ? Castle(castleMoves, playing)
                 : Move(colourToPlay, playing);
             
             _castlingOptionsEvaluator.ProcessMove(turnSnapshot.Turn.Move);
             _possibleMovesStore.Refresh();
             _captureMovesStore.Refresh();
             
            yield return turnSnapshot;
            
            lock (_readTurnsLockObj)
            {
                _turns.Add(turnSnapshot);
                Console.WriteLine("Turn number {0}, Player: {1}, Details {2}", _turns.Count, playing, JsonSerializer.Serialize(turnSnapshot.Turn.Move));
            }
            
            if (turnSnapshot.Turn.CapturedPiece is not null)
            {
                Console.WriteLine("Player: {0}, Captured {1}", playing, turnSnapshot.Turn.CapturedPiece);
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

    private TurnSnapshot Castle(List<CastleMove> castleMoves, 
        Player playing)
    {
        var castleMove = castleMoves[Random.Shared.Next(0, castleMoves.Count)];
        
        _ = _turnEngine.Execute(playing, Board, castleMove.King);
        var turnSnapshot = _turnEngine.Execute(playing, Board, castleMove.Rook);
        
        return turnSnapshot;
    }
    
    private TurnSnapshot Move(ColourType colourToPlay,
        Player playing)
    {
        var moves = _legalMovesStore.Get(colourToPlay);
        var move = moves.ToList()[Random.Shared.Next(moves.Count())];

        return _turnEngine.Execute(playing, Board, move);
    }

    private bool IsInProgress()
    {
        return GameProgression().StateType is GameStateType.InProgress;
    }
    
    private (GameStateType StateType, GameOutcomeType OutcomeType) GameProgression()
    {
        if (_stalemateEvaluator.IsStalemate()
            || InsufficientMaterialEvaluator.IsDraw(Board))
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