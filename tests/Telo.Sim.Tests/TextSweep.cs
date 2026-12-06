using Telo.Sim.Act;
using Telo.Sim.Planet;
using Telo.Sim.Town;
using Telo.Sim.World;
namespace Telo.Sim.Tests;
/// <summary>
/// Not a check: a tool. With TELO_SWEEP=/abs/out.txt, the script player plays seeds 1983 and 42 to Act 6 and writes every
/// distinct "what next" line and event text (numbers as #) to that file, to read for slips ("The Achterbergs's" was found
/// this way, 2026-12-05). Without the variable it does nothing.
///   TELO_SWEEP=/tmp/x.txt dotnet test tests/Telo.Sim.Tests --filter TextSweep
/// </summary>
public class TextSweep
{
    [Fact]
    public void Sweep()
    {
        if (Environment.GetEnvironmentVariable("TELO_SWEEP") is not { } outPath) return;
        var lines = new SortedSet<string>();
        foreach (ulong seed in new[] { 1983, 42 })
        {
            var sim = Simulation.NewGame(TestContent.Db, seed);
            var me = sim.Actor(); var gen = TestContent.Planet(seed); var s = sim.State;
            Telo.Sim.Core.GameEvent? last = null;
            Bot.Play(sim, me, gen, () => s.ActIndex >= 6 || s.Day > Simulation.StartDate.Day + 365 * 30, 500000, (id, why) =>
            {
                lines.Add("G " + System.Text.RegularExpressions.Regex.Replace(Guidance.Next(s, sim.Content).Text, @"[0-9]+", "#"));
                int from = last is null ? 0 : s.Log.FindLastIndex(e => ReferenceEquals(e, last)) + 1;
                for (int i = from; i < s.Log.Count; i++) lines.Add("E " + System.Text.RegularExpressions.Regex.Replace(s.Log[i].Text, @"[0-9]+", "#"));
                if (s.Log.Count > 0) last = s.Log[^1];
            });
        }
        File.WriteAllLines(outPath, lines);
    }
}
