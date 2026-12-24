namespace ChessEngine.Core;

internal readonly record struct UndoInfo
{
    internal PieceColor SideToMove { get; init; }
    internal Position? EnPassantTarget { get; init; }
    internal CastlingRights Castling { get; init; }
    internal int HalfMoveClock { get; init; }
    internal int FullMoveNumber { get; init; }

    internal static UndoInfo FromState(_BoardState state) => new()
    {
        SideToMove = state.SideToMove,
        EnPassantTarget = state.EnPassant,
        Castling = state.Castling,
        HalfMoveClock = state.HalfMoveClock,
        FullMoveNumber = state.FullMoveNumber
    };
}