# Sudoku

Fill the grid so every row, column and box has each number once. No timer.

- Levels: MINI (4x4), SMALL (6x6), EASY and MEDIUM (9x9), chosen on the pause screen.
- Puzzles are generated on the device (`Runtime/SudokuGenerator.cs`). None need guessing, so each
  has exactly one answer.
- Tap a square, then a number. Repeated numbers turn red; the answer is never revealed.
- Each level saves its unfinished puzzle, including after the app is closed.
- The home card counts puzzles solved.

Not done yet: pencil notes, undo, hints, sound.
