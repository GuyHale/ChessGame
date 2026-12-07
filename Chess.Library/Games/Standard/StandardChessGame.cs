using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Evaluators;
using Chess.Library.Movement.MoveStores;
using Chess.Library.Turns;

namespace Chess.Library.Games.Standard;

public class StandardChessGame
{
    public List<Turn> Turns { get; init; }
    private readonly AvailableMoveStore _movesStore;
    private readonly CheckmateEvaluator _checkmateEvaluator;
    private StalemateEvaluator _stalemateEvaluator;
    private readonly CheckEvaluator _checkEvaluator;
    private readonly InsufficientMaterialEvaluator _insufficientMaterialEvaluator;
    
    public StandardChessGame(string player1Name, string player2Name)
    {
        White = new(player1Name, ColourType.White);
        Black = new(player2Name, ColourType.Black);

        Board = new();
        StandardChessGameBoardInitialiser.Initialise(Board);
        
        var boardLocationsUnderAttackStore = new BoardLocationsUnderAttackStore(Board);
        _checkEvaluator = new(boardLocationsUnderAttackStore);
        _movesStore = new(Board, boardLocationsUnderAttackStore);
        _checkmateEvaluator = new(_movesStore, _checkEvaluator);
        _stalemateEvaluator = new(_movesStore, _checkEvaluator);
        _insufficientMaterialEvaluator = new(Board);
    }
    
    public Board Board { get; init; }
    public Player White { get; init; }
    public Player Black { get; init; }

    private readonly List<Turn> _turns = [];
    
    // TODO Draws by repetition
    // TODO Prawn promotion
    // TODO Castling as a possible move
    public async Task<List<Turn>> Play()
    {
        var colourToPlay = ColourType.White;
        
        while (IsInProgress())
        {
            var playing = Playing(colourToPlay);
            
            var possibleMovesByPiece = _movesStore.AvailableMoves(colourToPlay);
            var pieceToPlayMoves = possibleMovesByPiece.ToList()[Random.Shared.Next(0, possibleMovesByPiece.Count)];
            var endLocation = pieceToPlayMoves.Value.ToList()[Random.Shared.Next(0, pieceToPlayMoves.Value.Count)];
            
            var move = new Move(pieceToPlayMoves.Key, endLocation);
            var turn = TurnEngine.Execute(playing, _movesStore, Board, move);
            _turns.Add(turn);
            
            Console.WriteLine("Turn number {0}, Player: {1}, Details {2}", _turns.Count, playing, move);
            
            _movesStore.Refresh(turn.AfterState);

            if (turn.CapturedPiece is not null)
            {
                Console.WriteLine("Player: {0}, Captured {1}", playing, turn.CapturedPiece);
            }

            colourToPlay = colourToPlay.ToOpposite();
            
            if (_checkEvaluator.IsInCheck(colourToPlay))
            {
                Console.WriteLine("Player: {0}, is in check", playing);
            }
            
            await Task.Delay(50);
        }
        
        var gameProgression = GameProgression();
        Console.WriteLine("Conclusion: {0}", gameProgression.OutcomeType);
        
        return _turns;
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