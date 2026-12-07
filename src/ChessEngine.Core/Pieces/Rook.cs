namespace ChessEngine.Core.Pieces;

public class Rook : Piece
{
    public override string Indicator { get; } = "R";
    public override PieceType Type { get; } = PieceType.Rook;

    public Rook(PieceColor c) : base(c) { }
}