using Chess.Web.Streaming;

namespace Chess.Web.Model;

/// <summary>
/// Every frame received so far plus the cursor the viewer is looking at.
/// Not thread-safe: the component only touches it on the renderer's dispatcher.
/// </summary>
public sealed class GameTimeline
{
    private readonly List<GameFrame> _frames = [];
    private Position? _lastPosition;
    private int _nextId;

    public IReadOnlyList<GameFrame> Frames => _frames;
    public int Cursor { get; private set; }
    public GameFrame? Current => _frames.Count == 0 ? null : _frames[Cursor];
    public int LastIndex => _frames.Count - 1;
    public bool AtEnd => Cursor >= LastIndex;

    public string WhiteName { get; private set; } = "White";
    public string BlackName { get; private set; } = "Black";
    public GameEnded? Result { get; private set; }

    public void Reset()
    {
        _frames.Clear();
        _lastPosition = null;
        _nextId = 0;
        Cursor = 0;
        Result = null;
        WhiteName = "White";
        BlackName = "Black";
    }

    public void Apply(GameEvent gameEvent)
    {
        switch (gameEvent)
        {
            case GameStarted started:
                Reset();
                WhiteName = started.WhiteName;
                BlackName = started.BlackName;
                _lastPosition = started.Initial;
                _frames.Add(GameFrameBuilder.Initial(started.Initial, ref _nextId));
                break;

            case TurnPlayed turn:
                if (_frames.Count == 0)
                {
                    Apply(new GameStarted(WhiteName, BlackName, Position.Standard()));
                }

                if (!string.IsNullOrWhiteSpace(turn.Move.PlayerName))
                {
                    if (turn.Move.Colour == PieceColour.White) WhiteName = turn.Move.PlayerName;
                    else BlackName = turn.Move.PlayerName;
                }

                var after = turn.After ?? _lastPosition!.Apply(turn.Move.From, turn.Move.To, out _);
                _frames.Add(GameFrameBuilder.Next(_frames[^1], turn.Move, after, ref _nextId));
                _lastPosition = after;
                break;

            case GameEnded ended:
                Result = ended;
                break;
        }
    }

    public bool StepForward()
    {
        if (AtEnd) return false;
        Cursor++;
        return true;
    }

    public bool StepBack()
    {
        if (Cursor == 0) return false;
        Cursor--;
        return true;
    }

    public void Seek(int index) => Cursor = Math.Clamp(index, 0, Math.Max(0, LastIndex));

    /// <summary>Pieces captured up to and including the current frame, grouped by the side that lost them.</summary>
    public (List<PieceInfo> WhiteLost, List<PieceInfo> BlackLost) CapturedSoFar()
    {
        var white = new List<PieceInfo>();
        var black = new List<PieceInfo>();
        for (var i = 1; i <= Cursor && i < _frames.Count; i++)
        {
            foreach (var removed in _frames[i].Removed)
            {
                (removed.Piece.Colour == PieceColour.White ? white : black).Add(removed.Piece);
            }
        }
        white.Sort((a, b) => b.Value.CompareTo(a.Value));
        black.Sort((a, b) => b.Value.CompareTo(a.Value));
        return (white, black);
    }

    /// <summary>Material on the board for White minus Black at the current frame.</summary>
    public int MaterialBalance()
        => Current?.Pieces.Sum(p => p.Piece.Colour == PieceColour.White ? p.Piece.Value : -p.Piece.Value) ?? 0;
}
