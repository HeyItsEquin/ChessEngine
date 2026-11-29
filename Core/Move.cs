using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

public enum MoveType
{
    Normal,
    DoublePawnPush,
    EnPassant,
    CastleKingSide,
    CastleQueenSide,
    Promotion
}

public readonly record struct Move
{
    public Position From { get; init; }
    public Position To { get; init; }
    public Piece? Piece { get; init; }

    public Position? CaptureSquare { get; init; }
    public Piece? Captured { get; init; }

    public MoveType Type { get; init; }
    public PieceType? Promotion { get; init; }

    public bool IsCapture => Captured is not null;

    public override string ToString() => $"{Piece?.FenIndicator}{From}{To}";

    public string UCI() => $"{From}{To}{(Promotion is PieceType p ? p.ToString()[..1].ToLowerInvariant() : "")}";
}