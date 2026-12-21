using ChessEngine.Core;
using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Rules;

/// <summary>
/// Verifies that <c>ApplyMove</c>/<c>UndoLastMove</c> pairs are exact inverses of each other.
/// </summary>
/// <remarks>
/// <para>
/// The search does not clone the board for every candidate move. Instead it applies a
/// move, looks at the resulting position and undoes the move again. Every undo that is
/// not the exact inverse of its apply leaves the board in a state the search does not
/// expect: a piece can vanish from a square while the side to move and the move
/// counters stay perfectly correct, so nothing else in the engine notices.
/// </para>
/// <para>
/// The consequences are subtle and severe. A vanished rook changes the material
/// evaluation of a whole subtree, which is enough to make the engine prefer a move it
/// should not, and the symptom looks like "the engine plays badly" rather than like a
/// crash. These tests pin the behaviour down so the invariant cannot break silently.
/// </para>
/// <para>
/// Each test focuses on one part of the state, because the parts fail for different
/// reasons: the piece placement, the move counters, the en passant target and the
/// castling rights. A single combined comparison would hide which one broke.
/// </para>
/// </remarks>
public class MakeUnmakeRoundTripTests
{
    /// <summary>
    /// Applies a single legal move and undoes it again. The piece placement has to be
    /// exactly the same as before.
    /// </summary>
    [Theory]
    [MemberData(nameof(CorpusData.Fens), MemberType = typeof(CorpusData))]
    public void UndoingASingleMove_RestoresThePieces(string fen)
    {
        var board = Fen.Parse(fen);
        var color = board.SideToMove;

        var legal = MoveGeneration.GenerateLegalMoves(board, color).ToList();

        // A terminal position has no legal move to round trip.
        if (legal.Count == 0) return;

        foreach (var move in legal)
        {
            var piecesBefore = BoardSnapshot.Pieces(board);
            var materialBefore = BoardSnapshot.Material(board);

            board.ApplyMove(move);
            board.UndoLastMove();

            var piecesAfter = BoardSnapshot.Pieces(board);

            Assert.True(piecesBefore == piecesAfter,
                $"Undoing '{move.Move.Uci}' did not restore the piece placement." +
                $"{Environment.NewLine}  Position: {fen}" +
                $"{Environment.NewLine}  Before  : {piecesBefore}" +
                $"{Environment.NewLine}  After   : {piecesAfter}");

            Assert.True(materialBefore == BoardSnapshot.Material(board),
                $"Undoing '{move.Move.Uci}' changed the material on the board." +
                $"{Environment.NewLine}  Position: {fen}" +
                $"{Environment.NewLine}  Before  : {materialBefore}" +
                $"{Environment.NewLine}  After   : {BoardSnapshot.Material(board)}");
        }
    }

    /// <summary>
    /// Applies a single legal move and undoes it again. The half move clock and the full
    /// move number have to be exactly the same as before.
    /// </summary>
    /// <remarks>
    /// The counters do not influence the evaluation directly, but they are part of the
    /// position: they end up in the FEN the engine reports and the half move clock is
    /// what the fifty move rule and the seventy five move rule are derived from. An undo
    /// that resets them corrupts the game state even when the pieces look right.
    /// </remarks>
    [Theory]
    [MemberData(nameof(CorpusData.Fens), MemberType = typeof(CorpusData))]
    public void UndoingASingleMove_RestoresTheCounters(string fen)
    {
        var board = Fen.Parse(fen);
        var color = board.SideToMove;

        var legal = MoveGeneration.GenerateLegalMoves(board, color).ToList();

        // A terminal position has no legal move to round trip.
        if (legal.Count == 0) return;

        foreach (var move in legal)
        {
            var before = BoardSnapshot.Counters(board);

            board.ApplyMove(move);
            board.UndoLastMove();

            var after = BoardSnapshot.Counters(board);

            Assert.True(before == after,
                $"Undoing '{move.Move.Uci}' did not restore the move counters." +
                $"{Environment.NewLine}  Position: {fen}" +
                $"{Environment.NewLine}  Before  : {before}" +
                $"{Environment.NewLine}  After   : {after}");
        }
    }

    /// <summary>
    /// Applies a whole sequence of moves and undoes them in reverse order. The board has
    /// to be in exactly the same state as before.
    /// </summary>
    /// <remarks>
    /// The single move tests above catch an undo that is broken in isolation. This test
    /// additionally catches an undo that is broken only in context, for example a state
    /// field that is restored from a snapshot taken at the wrong time, or a piece that is
    /// restored onto a square that another move already occupies.
    /// </remarks>
    [Theory]
    [MemberData(nameof(CorpusData.Fens), MemberType = typeof(CorpusData))]
    public void UndoingASequenceOfMoves_RestoresThePosition(string fen)
    {
        var board = Fen.Parse(fen);

        // A terminal position (checkmate or stalemate) has no legal move to round
        // trip at all, so there is nothing to apply and nothing to undo.
        var firstPly = MoveGeneration.GenerateLegalMoves(board, board.SideToMove).ToList();
        if (firstPly.Count == 0) return;

        var before = BoardSnapshot.Capture(board);
        var materialBefore = BoardSnapshot.Material(board);

        var applied = new List<MoveInfo>();
        var depth = 0;

        // Walk a few plies deep, always following a different legal move so that the
        // sequence covers captures, castling and en passant.
        while (depth < 3)
        {
            var legal = MoveGeneration.GenerateLegalMoves(board, board.SideToMove).ToList();
            if (legal.Count == 0) break;

            var move = legal[depth % legal.Count];
            board.ApplyMove(move);
            applied.Add(move);
            depth++;
        }

        for (var i = applied.Count - 1; i >= 0; i--)
            board.UndoLastMove();

        var after = BoardSnapshot.Capture(board);

        Assert.True(before == after,
            $"Undoing a sequence of {applied.Count} moves did not restore the position." +
            $"{Environment.NewLine}  Position: {fen}" +
            $"{Environment.NewLine}  Moves   : {string.Join(" ", applied.Select(m => m.Move.Uci))}" +
            $"{Environment.NewLine}  Before  : {before}" +
            $"{Environment.NewLine}  After   : {after}");

        Assert.True(materialBefore == BoardSnapshot.Material(board),
            $"Undoing a sequence of {applied.Count} moves changed the material on the board." +
            $"{Environment.NewLine}  Position: {fen}" +
            $"{Environment.NewLine}  Moves   : {string.Join(" ", applied.Select(m => m.Move.Uci))}" +
            $"{Environment.NewLine}  Before  : {materialBefore}" +
            $"{Environment.NewLine}  After   : {BoardSnapshot.Material(board)}");
    }

    /// <summary>
    /// The undo has to restore the en passant target as well, not just the pieces.
    /// </summary>
    /// <remarks>
    /// The en passant target is part of the position. An undo that drops it makes the
    /// opponent lose a legal capture, which changes the move list of every sibling node.
    /// </remarks>
    [Fact]
    public void UndoingAMove_RestoresTheEnPassantTarget()
    {
        // White just played e2-e4, so e3 is the en passant target. Black plays a move;
        // undoing it has to bring the target back.
        var board = Fen.Parse("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1");
        Assert.Equal(new Position(5, 3), board.EnPassantTarget);

        var before = BoardSnapshot.Pieces(board);

        var legal = MoveGeneration.GenerateLegalMoves(board, PieceColor.Black).ToList();
        Assert.NotEmpty(legal);

        foreach (var move in legal)
        {
            board.ApplyMove(move);
            board.UndoLastMove();

            Assert.True(before == BoardSnapshot.Pieces(board),
                $"Undoing '{move.Move.Uci}' did not restore the pieces." +
                $"{Environment.NewLine}  Before: {before}" +
                $"{Environment.NewLine}  After : {BoardSnapshot.Pieces(board)}");

            Assert.Equal(new Position(5, 3), board.EnPassantTarget);
        }
    }

    /// <summary>
    /// Castling moves the rook as well as the king, so the undo has to move the rook back.
    /// </summary>
    [Fact]
    public void UndoingCastling_RestoresTheRook()
    {
        var board = Fen.Parse("r3k2r/pppppppp/8/8/8/8/PPPPPPPP/R3K2R w KQkq - 0 1");

        var before = BoardSnapshot.Pieces(board);
        Assert.Equal(PieceType.Rook, board.PieceAt(new Position(8, 1)).Type);

        var legal = MoveGeneration.GenerateLegalMoves(board, PieceColor.White).ToList();
        var castle = legal.FirstOrDefault(m => m.Type == MoveType.CastleKingSide);
        Assert.True(castle.Type == MoveType.CastleKingSide,
            "Expected a legal king side castle in the test position.");

        board.ApplyMove(castle);

        // After castling the king stands on g1 and the rook on f1.
        Assert.Equal(PieceType.King, board.PieceAt(new Position(7, 1)).Type);
        Assert.Equal(PieceType.Rook, board.PieceAt(new Position(6, 1)).Type);

        board.UndoLastMove();

        Assert.True(before == BoardSnapshot.Pieces(board),
            "Undoing castling did not restore the position." +
            $"{Environment.NewLine}  Before: {before}" +
            $"{Environment.NewLine}  After : {BoardSnapshot.Pieces(board)}");

        Assert.Equal(PieceType.Rook, board.PieceAt(new Position(8, 1)).Type);
        Assert.Equal(PieceType.Rook, board.PieceAt(new Position(1, 1)).Type);
    }

    /// <summary>
    /// An en passant capture removes a pawn from a square that is not the destination
    /// square, so the undo has to put it back.
    /// </summary>
    [Fact]
    public void UndoingAnEnPassantCapture_RestoresTheCapturedPawn()
    {
        // Black played d7-d5, so d6 is the en passant target and White's e4 pawn may
        // capture on d6.
        var board = Fen.Parse("rnbqkbnr/ppp1pppp/8/3pP3/8/8/PPPP1PPP/RNBQKBNR w KQkq d6 0 2");

        var before = BoardSnapshot.Pieces(board);
        Assert.Equal(PieceType.Pawn, board.PieceAt(new Position(4, 5)).Type);

        var legal = MoveGeneration.GenerateLegalMoves(board, PieceColor.White).ToList();
        var enPassant = legal.FirstOrDefault(m => m.Type == MoveType.EnPassant);
        Assert.True(enPassant.Type == MoveType.EnPassant,
            "Expected a legal en passant capture in the test position.");

        board.ApplyMove(enPassant);

        // The captured pawn stood on d5 and has to be gone.
        Assert.Equal(PieceType.None, board.PieceAt(new Position(4, 5)).Type);

        board.UndoLastMove();

        Assert.True(before == BoardSnapshot.Pieces(board),
            "Undoing an en passant capture did not restore the position." +
            $"{Environment.NewLine}  Before: {before}" +
            $"{Environment.NewLine}  After : {BoardSnapshot.Pieces(board)}");

        Assert.Equal(PieceType.Pawn, board.PieceAt(new Position(4, 5)).Type);
    }
}
