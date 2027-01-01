using System.Numerics;
namespace Sudoku.Core;

public enum Level { Łatwy, Średni, Trudny, Ekspert }
public enum Status { W_toku, Wygrana, Porzucona }
public record Step(int Index, int Value, int Notes);

public class Game
{
    public Level Level { get; set; }
    public Status Status { get; set; }
    public DateTime Started { get; set; } = DateTime.Now;
    public int Seconds { get; set; }
    public int Errors { get; set; }
    public int[] Puzzle { get; set; } = [];
    public int[] Solution { get; set; } = [];
    public int[] Values { get; set; } = [];
    public int[] Notes { get; set; } = [];          // bitmaska: bit d = notatka d
    public List<List<Step>> History { get; set; } = [];

    public static bool Related(int a, int b) =>
        a / 9 == b / 9 || a % 9 == b % 9 || (a / 27 == b / 27 && a % 9 / 3 == b % 9 / 3);

    public void Enter(int i, int digit, bool pencil)
    {
        if (Status != Status.W_toku || Puzzle[i] != 0) return;
        var move = new List<Step> { new(i, Values[i], Notes[i]) };
        if (pencil)
        {
            if (Values[i] != 0) return;
            Notes[i] ^= 1 << digit;
        }
        else
        {
            if (Values[i] == digit) return;
            Values[i] = digit;
            Notes[i] = 0;
            if (digit != Solution[i]) Errors++;
            else
                for (var p = 0; p < 81; p++)
                    if (p != i && Related(i, p) && (Notes[p] & (1 << digit)) != 0)
                    {
                        move.Add(new(p, Values[p], Notes[p]));
                        Notes[p] &= ~(1 << digit);
                    }
        }
        History.Add(move);
        if (Values.SequenceEqual(Solution)) Status = Status.Wygrana;
    }

    public void Erase(int i)
    {
        if (Status != Status.W_toku || Puzzle[i] != 0 || (Values[i] == 0 && Notes[i] == 0)) return;
        History.Add([new(i, Values[i], Notes[i])]);
        Values[i] = Notes[i] = 0;
    }

    public void Undo()
    {
        if (Status != Status.W_toku || History.Count == 0) return;
        foreach (var s in History[^1]) (Values[s.Index], Notes[s.Index]) = (s.Value, s.Notes);
        History.RemoveAt(History.Count - 1);
    }

    // Poziom = liczba cyfr startowych (cel; generator może zatrzymać się wyżej, by zachować jedno rozwiązanie).
    public static Game Create(Level level)
    {
        var solution = new int[81];
        Solve(solution, 1, solution);
        var puzzle = (int[])solution.Clone();
        var target = level switch { Level.Łatwy => 40, Level.Średni => 34, Level.Trudny => 30, _ => 25 };
        var left = 81;
        var order = Enumerable.Range(0, 81).ToArray();
        Random.Shared.Shuffle(order);
        foreach (var i in order)
        {
            if (left <= target) break;
            var keep = puzzle[i];
            puzzle[i] = 0;
            if (Solve((int[])puzzle.Clone(), 2, null) == 1) left--;
            else puzzle[i] = keep;
        }
        return new Game { Level = level, Puzzle = puzzle, Solution = solution, Values = (int[])puzzle.Clone(), Notes = new int[81] };
    }

    // Backtracking: zaczyna od komórki z najmniejszą liczbą kandydatów; zwraca liczbę rozwiązań (do limit).
    static int Solve(int[] g, int limit, int[]? first)
    {
        int best = -1, mask = 0, min = 10;
        for (var i = 0; i < 81; i++)
        {
            if (g[i] != 0) continue;
            var free = 0b1111111110;
            for (var p = 0; p < 81; p++) if (Related(i, p)) free &= ~(1 << g[p]);
            var n = BitOperations.PopCount((uint)free);
            if (n < min) (best, mask, min) = (i, free, n);
        }
        if (best < 0)
        {
            if (first != null) g.CopyTo(first, 0);
            return 1;
        }
        var digits = Enumerable.Range(1, 9).Where(d => (mask & (1 << d)) != 0).ToArray();
        Random.Shared.Shuffle(digits);
        var found = 0;
        foreach (var d in digits)
        {
            g[best] = d;
            found += Solve(g, limit - found, first);
            if (found >= limit) break;
        }
        g[best] = 0;
        return found;
    }
}
