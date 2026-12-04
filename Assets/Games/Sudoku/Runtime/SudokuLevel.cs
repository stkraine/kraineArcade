/// <summary>A board size and how many numbers a puzzle aims to start with.</summary>
public class SudokuLevel
{
    public static readonly SudokuLevel[] All =
    {
        new SudokuLevel("MINI", 4, 2, 2, 7),
        new SudokuLevel("SMALL", 6, 2, 3, 16),
        new SudokuLevel("EASY", 9, 3, 3, 40),
        new SudokuLevel("MEDIUM", 9, 3, 3, 30),
    };

    public readonly string Name;
    public readonly int Size, BoxRows, BoxColumns, Givens;

    private SudokuLevel(string name, int size, int boxRows, int boxColumns, int givens)
    {
        Name = name;
        Size = size;
        BoxRows = boxRows;
        BoxColumns = boxColumns;
        Givens = givens;
    }
}
