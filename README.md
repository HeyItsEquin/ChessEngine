# Chess Engine
Little backstory, a friend is making a chess-based game and wanted to have his players play against bots. Pretty reasonable, right? Now, the problem is, neither of us could find a Chess bot that would play at a low enough Elo to be fair.
Stockfish can't even play lower than 1500. So I decided that I would just make my own, and that's where this came from.

## Requirements
  - You must have the .NET framework 10.0 installed on your system
  - For the app to work properly, it has to be run in a terminal emulator that supports 16-bit true color (this is PowerShell on Win10, Windows Terminal on Win11, or basically any terminal emulator on Linux)

## How To Play
Download and unzip the latest release and run the executable (`ChessEngine` on Linux, or `ChessEngine.exe` on Windows) <br>
You will enter into a CLI environment with a game started. Type `move xXxX` to make a move for the current color (Moves are made in UCI notation, so that is starting square + end square + a promotion letter if promoting. <br>
For example: `move e2e4` or `move e7e8q` (to promote to a queen) <br>

You can type `quit`, `e`, `exit`, or `q` to exit the application at any time <br>

## Building from source
```
# Clone the repo
git clone https://github.com/HeyItsEquin/ChessEngine.git && cd ChessEngine

# Build
dotnet build
# OR
dotnet run
```

## Using in Unity
The `ChessEngine.Core` library is published as a Unity package, so it can be installed
straight from the Package Manager without copying any DLLs around.

To install it, open **Window > Package Manager**, click the **+** button and choose
**Add package from git URL**, then paste:
```
git+https://github.com/HeyItsEquin/ChessEngine.git?path=/src/ChessEngine.Core/unity#v0.4.2
```
You can also add it to `Packages/manifest.json` by hand:
```json
{
  "dependencies": {
    "org.equin.chessengine": "git+https://github.com/HeyItsEquin/ChessEngine.git?path=/src/ChessEngine.Core/unity#v0.4.2"
  }
}
```

## Technologies
  - Built with .NET Framework 10.0/C#

## Third-Party Libraries
This project uses [Pastel](https://github.com/adamralph/pastel),
a .NET library for colored console output, licensed under the
[MIT License](https://github.com/adamralph/pastel/blob/master/LICENSE).
