# Test suite

Regression tests for `ChessEngine.Core` (and the thin CLI layer above it).

```bash
# run everything
dotnet test tests/ChessEngine.Tests/ChessEngine.Tests.csproj

# run a single area
dotnet test tests/ChessEngine.Tests/ChessEngine.Tests.csproj --filter "FullyQualifiedName~Perft"
```

The suite is hermetic: no network, no Python and no external chess engine are needed at
test time. The reference data is generated once with `python-chess` (an independent rules
implementation) and committed to the repository.

## Layout

| Path | What it covers |
| --- | --- |
| `Core/` | `Position`, `Move` and `Piece` value types: parsing, formatting, edge cases |
| `Notation/` | FEN parsing and generation, invalid FEN handling, castling/en passant normalisation |
| `Rules/MoveGenerationTests.cs` | Legal move generation, compared against the reference implementation |
| `Rules/MoveApplicationTests.cs` | Move application: the resulting position has to match the reference |
| `Rules/PerftTests.cs` | Perft node counts (the classic engine regression net) |
| `Rules/SpecialMoveTests.cs` | Castling, en passant, promotion, move counters |
| `Rules/DrawTests.cs` | Stalemate, checkmate, dead positions, repetition, fifty/seventy five move rule |
| `Api/EngineTests.cs` | The public `Engine` API: events, error codes, game state |
| `Cli/CommandTests.cs` | The CLI command layer (move/start/fen/quit) |
| `Bot/BotContractTests.cs` | The contract every bot implementation has to fulfil |
| `Support/` | Test helpers: corpus loader, perft, assertions, bot abstractions |
| `TestData/reference_corpus.json` | The generated reference data (embedded resource) |
| `tools/generate_reference_corpus.py` | The generator for the reference data |

## The reference corpus

`TestData/reference_corpus.json` holds 250 legal positions. For every position it
contains

* the FEN,
* the exact set of legal moves,
* the position (as FEN) after every legal move,
* the perft(2) node count,
* tags such as `in-check`, `en-passant-available` or `promotion-available`.

The data was produced with `python-chess` and cross checked against Stockfish. The
expected values describe *correct chess*, not the current behaviour of the engine, so a
regression in the engine shows up as a failing test.

### Regenerating or extending the corpus

```bash
pip install chess
python3 tests/tools/generate_reference_corpus.py                     # default: 250 positions
python3 tests/tools/generate_reference_corpus.py --positions 1000    # more positions
python3 tests/tools/generate_reference_corpus.py --seed 12345        # different games
```

The generator picks hand written corner cases (castling, en passant, promotion, dead
positions, ...) plus positions from random legal games. To add a specific position, add
its FEN to the `seeds` list in the generator and regenerate the file.

Only legal positions are kept (`Board.is_valid()`): in an illegal position the two
implementations legitimately disagree about whether the king may be captured.

## Writing tests for the bot

The bot in `src/ChessEngine.Bot` is still a stub, so the bot tests are written against
an abstraction that lives in the test project:

```csharp
public interface IBotUnderTest
{
    string Name { get; }
    bool IsImplemented { get; }
    Move? ChooseMove(Engine engine);
}
```

To test a bot, implement that interface (either directly on the bot class or in a thin
adapter) and register it in `Support/BotContracts.cs`:

```csharp
public static IReadOnlyList<IBotUnderTest> Bots()
{
    var bots = new List<IBotUnderTest>
    {
        new FirstLegalMoveBot(),
        new CaptureGreedyBot(),
        new RandomBot(),
        new MyRealBotAdapter(),   // <-- add your bot here
    };
    ...
}
```

`ReflectiveBotAdapter` does this automatically for the real bot: it looks for a public
method that returns a move and accepts either the `Engine` or the list of legal moves,
so `Move ChooseMove(Engine engine)`, `MoveInfo ChooseMove(IReadOnlyList<MoveInfo> moves)`
and `string ChooseMove(Engine engine)` (UCI) all work without touching the test code.
While the bot has no such method the adapter reports `IsImplemented = false` and the
bot tests are skipped instead of failing.

Every bot is then checked against the full contract in `Bot/BotContractTests.cs`:

* it only ever returns legal moves,
* it returns no move when there is no legal move,
* it never throws, whatever the position,
* it answers within the time limit,
* it promotes when a promotion is the only option,
* it can play a complete game against another bot.

## Behaviour that the tests encode

A few engine behaviours are worth knowing about when a test fails:

* **The FEN only contains an en passant square when the capture is actually legal.**
  This matches the "legal" en passant mode of most tools.
* **Castling rights are cleaned up** when the king or the rook is not on its home
  square, so the FEN of a position never advertises a right that cannot be used.
* **Automatic draws end the game.** After a draw by insufficient material, the
  seventy five move rule or fivefold repetition the engine refuses further moves
  (`MoveError.GameNotRunning`). Perft comparisons through the public API therefore stop
  at such positions; the internal perft does not.
* **A position that is already a dead position can still be inspected.** The engine
  generates the legal moves of the position even though the game is over.
* **The king can never be captured.** Moves that would capture a king are not
  generated.
