namespace ChessEngine.Core.Pieces;

public class Knight : Piece
{
    public override string Indicator { get; } = "N";
    public override PieceType Type { get; } = PieceType.Knight;
    
    public Knight(PieceColor c) : base(c) { }
}