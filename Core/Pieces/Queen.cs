namespace ChessEngine.Core.Pieces;

public class Queen : Piece
{
    public override string Indicator { get; } = "Q";
    public override PieceType Type { get; } = PieceType.Queen;

    public Queen(PieceColor c) : base(c) { }
}