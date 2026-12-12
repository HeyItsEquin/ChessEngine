using System.Diagnostics.CodeAnalysis;
using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

internal static class MoveResolver
{
    internal static LegalMoveSet Resolve(Board board)
    {
        var moves = MoveGeneration.GenerateLegalMoves(board,board.SideToMove);
        
        return new(moves);
    }
}

internal sealed class LegalMoveSet(List<MoveInfo> moves)
{
    IReadOnlyList<MoveInfo> Moves { get; } = moves;
    public bool TryGet(Position from, Position to, PieceType? promo, [MaybeNullWhen(false)] out MoveInfo info)
    {
        try
        {
            Move m = new() { From = from, To = to, Promotion = promo ?? PieceType.None };
            info = Moves.First((info) => info.Move == m);
            return true;
        }
        catch (Exception)
        {
            info = default;
            return false;
        }
    }
}