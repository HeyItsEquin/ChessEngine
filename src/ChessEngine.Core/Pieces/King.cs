namespace ChessEngine.Core.Pieces;

public class King : Piece
{
    public override string Indicator { get; } = "K";
    public override PieceType Type { get; } = PieceType.King;
    
    public King(PieceColor c) : base(c) { }
}