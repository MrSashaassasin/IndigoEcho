# IndigoEcho — 2D Platformer

A high-performance 2D platformer developed using **.NET 9** and **C#**.

## 🚀 Features

- **Smooth Movement:** Responsive controls for a classic platformer feel.
- **Scene Management:** Support for multiple game modes (Menu, Play, Victory, Game Over).
- **Testing Suite:** Built-in unit tests for core game logic.
- **Screenshot Tool:** Capture gameplay moments directly from the console.

## 🛠 Tech Stack

- **Runtime:** .NET 9
- **Language:** C#
- **Platform:** Windows

## 🎮 How to Run

### Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) installed on your system.

### 1. Fast Start (Directly from folder)
Simply run the provided batch scripts:
- `run.bat` — Launches the game menu.
- `run_game.bat` — Starts directly at Level 1.
- `run_menu.bat` — Launches the main menu.
- `run_tests.bat` — Executes the unit tests.

### 2. Command Line (dotnet CLI)
Navigate to the project folder and run:
```bash
dotnet run --project IndigoEcho.csproj
```

### 3. Advanced Commands
You can pass arguments to control the game state:
```bash
# Start directly in play mode
dotnet run --project IndigoEcho.csproj -- --scene play

# Run tests
dotnet run --project IndigoEcho.csproj -- --tests

# Take a screenshot of the menu
dotnet run --project IndigoEcho.csproj -- --screenshot menu.png --scene menu
```

## 🏗 Building the Project

To build the solution, use:
```bash
dotnet build IndigoEcho.sln
```

## 🕹 Controls

| Key | Action |
|---|---|
| **Arrows / WASD** | Movement |
| **Space / Enter** | Jump |
| **ESC / P** | Pause |
| **F11** | Toggle Fullscreen |
| **R** | Restart |

---
*Developed as part of an OOP Coursework.*
