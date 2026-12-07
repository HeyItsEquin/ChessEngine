namespace ChessEngine.Core.Pieces;

public class Pawn : Piece
{
    public override string Indicator { get; } = "P";
    public override PieceType Type { get; } = PieceType.Pawn;
    
    public Pawn(PieceColor c) : base(c) { }
}