# Chess Engine
Little backstory, a friend is making a chess-based game and wanted to have his players play against bots. Pretty reasonable, right? Now, the problem is, neither of us could find a Chess bot that would play at a low enough Elo to be fair.
Stockfish can't even play lower than 1500. So I decided that I would just make my own, and that's where this came from.

## Requirements
  - For the app to work properly, it has to be run in a terminal emulator that supports 16-bit true color (this is PowerShell on Win10, Windows Terminal on Win11, or basically any terminal emulator on Linux)

## How To Play
Download and unzip the latest release and run the executable (`ChessEngine` on Linux, or `ChessEngine.exe` on Windows) <br>
You will enter into a CLI environment with a game started. Type `move xXxX` to make a move for the current color (Moves are made in UCI notation, so that is starting square + end square + a promotion letter if promoting. <br>
For example: `move e2e4` or `move e7e8q` (to promote to a queen) <br>

You can type `quit`, `e`, `exit`, or `q` to exit the application at any time <br>

## Building from source
Requires the .NET 10 SDK
```
# Clone the repo
git clone https://github.com/HeyItsEquin/ChessEngine.git && cd ChessEngine

# Build
dotnet build
# OR
dotnet run
```

To produce the same release binaries that are on the Releases page, run `make publish` (requires the .NET 10 SDK as well).

## Using in Unity
The `ChessEngine.Core` library is published as a Unity package, so it can be installed from the package manager
directly (and now it's on npm so you get easy updates!)

To install it, open **Project Settings -> Package Manager -> Scoped Registried -> Add (+)**:
- Name: npm
- URL: https://registry.npmjs.org
- Scope: org.equin

Save, then open **Window -> Package Manager -> My Registries -> org.equin.chessengine -> Install**

You've got the library! You can update via the package manager GUI too, yay :3

## Technologies
  - Built with .NET 10/C#

## Third-Party Libraries
This project uses [Pastel](https://github.com/adamralph/pastel),
a .NET library for colored console output, licensed under the
[MIT License](https://github.com/adamralph/pastel/blob/master/LICENSE).
