#!/usr/bin/env python3
"""
Reference data generator for the ChessEngine test suite.

This script uses python-chess (an independent, well tested chess rules
implementation) as an ORACLE. It produces:

  * authoritative perft (node count) numbers for a set of classic positions
  * a corpus of legal positions together with the exact set of legal moves
    that a correct rules implementation must produce for each of them

The generated file (tests/ChessEngine.Tests/TestData/reference_corpus.json) is
committed to the repository so that the test suite stays hermetic and does not
require Python at test time.

Usage:
    python3 tests/tools/generate_reference_corpus.py [--out PATH] [--positions N]

Requires:  pip install chess
"""

from __future__ import annotations

import argparse
import json
import os
import random
import sys
import time
from typing import Any

try:
    import chess
except ImportError:  # pragma: no cover - developer convenience only
    sys.exit("python-chess is required: pip install chess")


# Classic perft positions. The depths are chosen so the test suite stays fast;
# extend them freely if you want a slower but deeper regression net.
PERFT_POSITIONS = [
    {
        "name": "startpos",
        "fen": chess.STARTING_FEN,
        "depths": [1, 2, 3, 4],
    },
    {
        "name": "kiwipete",
        "fen": "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1",
        "depths": [1, 2, 3],
    },
    {
        "name": "position3",
        "fen": "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1",
        "depths": [1, 2, 3, 4],
    },
    {
        "name": "position4",
        "fen": "r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1",
        "depths": [1, 2, 3],
    },
    {
        "name": "position5",
        "fen": "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8",
        "depths": [1, 2, 3],
    },
    {
        "name": "position6",
        "fen": "r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/2KR3R w - - 0 10",
        "depths": [1, 2, 3],
    },
    {
        "name": "promotion",
        "fen": "8/P6k/8/8/8/8/8/K7 w - - 0 1",
        "depths": [1, 2, 3],
    },
    {
        "name": "enpassant",
        "fen": "8/8/8/2k5/3Pp3/8/8/4K3 b - d3 0 1",
        "depths": [1, 2, 3],
    },
]


def perft(board, depth):
    """Counts leaf nodes of the legal move tree, python-chess flavoured."""
    if depth == 0:
        return 1
    # Only a lack of legal moves ends the tree. Note that python-chess also reports
    # "game over" for insufficient material and the move counters, which must not
    # influence the node counts.
    if not any(board.legal_moves):
        return 0
    total = 0
    for move in board.legal_moves:
        board.push(move)
        total += perft(board, depth - 1)
        board.pop()
    return total


def perft_counts(board, depths):
    counts = {}
    for depth in depths:
        started = time.time()
        counts[str(depth)] = perft(board, depth)
        print(
            "    perft({}) = {}  ({:.1f}s)".format(depth, counts[str(depth)], time.time() - started),
            file=sys.stderr,
        )
    return counts


def outcome_of(board):
    """Only the unambiguous, history independent outcomes are recorded here."""
    if board.is_checkmate():
        return "checkmate"
    if board.is_stalemate():
        return "stalemate"
    return None


def tags_of(board):
    tags = []
    if board.is_check():
        tags.append("in-check")
    if board.is_checkmate():
        tags.append("checkmate")
    if board.is_stalemate():
        tags.append("stalemate")
    if board.is_insufficient_material():
        # python-chess considers a few positions insufficient that FIDE does not
        # (for example knight against knight). The tag is informational only.
        tags.append("python-chess-insufficient-material")
    if board.has_castling_rights(chess.WHITE) or board.has_castling_rights(chess.BLACK):
        tags.append("castling-available")
    if board.ep_square is not None:
        tags.append("en-passant-available")
    for square in chess.SQUARES:
        piece = board.piece_at(square)
        if piece is None or piece.piece_type != chess.PAWN:
            continue
        rank = chess.square_rank(square)
        if (piece.color == chess.WHITE and rank == 6) or (piece.color == chess.BLACK and rank == 1):
            tags.append("promotion-available")
    if len(board.piece_map()) <= 6:
        tags.append("endgame")
    return sorted(set(tags))


def describe(board):
    return {
        "fen": board.fen(en_passant="legal"),
        "sideToMove": "w" if board.turn == chess.WHITE else "b",
        "legalMoves": sorted(move.uci() for move in board.legal_moves),
        "after": positions_after_moves(board),
        "perft2": perft(board, 2),
        "outcome": outcome_of(board),
        "tags": tags_of(board),
    }


def positions_after_moves(board):
    """The position after every legal move, used to verify move application."""
    result = {}
    for move in list(board.legal_moves):
        board.push(move)
        result[move.uci()] = board.fen(en_passant="legal")
        board.pop()
    return result


def random_position(rng):
    """Plays a random legal game and returns one of its positions."""
    board = chess.Board()
    for _ in range(rng.randint(1, 90)):
        moves = list(board.legal_moves)
        if not moves:
            break
        board.push(rng.choice(moves))
        if board.is_game_over():
            break
    return board


def collect_positions(count, seed):
    rng = random.Random(seed)
    seen = set()
    results = []
    invalid = 0

    # Hand picked positions that exercise the interesting corners.
    seeds = [
        chess.STARTING_FEN,
        "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1",
        "r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1",
        "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1",
        "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8",
        "r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/2KR3R w - - 0 10",
        "4k3/8/8/8/8/8/8/4K2R w K - 0 1",
        "8/8/8/8/8/8/6k1/4K2R w K - 0 1",
        "8/8/8/1k6/3Pp3/8/8/4K3 b - d3 0 1",
        "8/P6k/8/8/8/8/8/K7 w - - 0 1",
        "k7/8/8/8/8/8/8/K6R w - - 0 1",
        "8/8/8/8/8/4k3/4p3/4K3 w - - 0 1",
        "5k2/8/8/8/8/8/8/4K2R w K - 99 60",
        "7k/8/8/8/8/8/8/K6R w - - 0 1",
        "8/8/8/8/1k6/8/K7/8 w - - 0 1",
        "8/8/8/8/8/8/5k2/4K3 w - - 0 1",
        "5k2/8/8/8/8/8/8/4K2R w K - 0 1",
        "4k3/8/8/8/8/8/8/4K2R b K - 0 1",
        "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R b KQkq - 0 1",
    ]
    for fen in seeds:
        board = chess.Board(fen)
        if not board.is_valid():
            # Only legal positions are used: in an illegal position the two reference
            # implementations disagree about capturing the king.
            continue
        key = board.fen(en_passant="legal")
        if key in seen:
            continue
        seen.add(key)
        results.append(describe(board))

    while len(results) < count:
        board = random_position(rng)
        if not board.is_valid():
            continue
        key = board.fen(en_passant="legal")
        if key in seen:
            continue
        seen.add(key)
        results.append(describe(board))

    return results


def main():
    parser = argparse.ArgumentParser(description="Generate the reference corpus.")
    default_out = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "ChessEngine.Tests",
        "TestData",
        "reference_corpus.json",
    )
    parser.add_argument("--out", default=default_out)
    parser.add_argument("--positions", type=int, default=250)
    parser.add_argument("--seed", type=int, default=20240501)
    args = parser.parse_args()

    payload = {
        "generatedBy": "python-chess {}".format(getattr(chess, "__version__", "unknown")),
        "seed": args.seed,
        "perftPositions": [],
        "positions": [],
    }

    print("Generating perft reference data...", file=sys.stderr)
    for entry in PERFT_POSITIONS:
        board = chess.Board(entry["fen"])
        print("  {}".format(entry["name"]), file=sys.stderr)
        payload["perftPositions"].append(
            {
                "name": entry["name"],
                "fen": entry["fen"],
                "counts": perft_counts(board, entry["depths"]),
            }
        )

    print("Generating {} reference positions...".format(args.positions), file=sys.stderr)
    payload["positions"] = collect_positions(args.positions, args.seed)

    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    with open(args.out, "w", encoding="utf-8") as handle:
        json.dump(payload, handle, indent=1)
        handle.write("\n")
    print("Wrote {}".format(args.out), file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
