namespace ChessEngine.Core.Pieces;

public class Bishop : Piece
{
    public override string Indicator { get; } = "B";
    public override PieceType Type { get; } = PieceType.Bishop;

    public Bishop(PieceColor c) : base(c) { }
}