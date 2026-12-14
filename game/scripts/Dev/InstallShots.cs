using Godot;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=installs (JOB1, best with --from=act4): one picture per install type, x-install-&lt;type&gt;: the job started in a
/// customer's front room, what's being fitted on its box on the rug, its first step on PIP's phone. Each prints an INSTALLSHOT
/// line with the type's steps as the order's task has them (a step on every socket multiplied out).
/// </summary>
public partial class GameRoot
{
    private async Task InstallShots(string path, Camera3D cam)
    {
        cam.Current = false; _player.Camera.Current = true;
        _holdClock = true; _kitEverywhere = true;
        var s = Sim.State;
        var used = new HashSet<string>();
        foreach (var def in _content.Installs.Values)
        {
            if (_content.Products.Values.FirstOrDefault(p => p.Install == def.Id) is not { } product) { GD.Print($"INSTALLSHOT {def.Id}: no product"); continue; }
            // a house in town with a customer and nothing on order: the job, its box in the van
            var cust = s.Customers.Where(x => x.Live && x.LotId is { } l && _content.Lots.TryGetValue(l, out var lot) && lot.Kind == LotKind.House && !used.Contains(l)
                                              && !TownRules.FarTowns.Contains(lot.Site) && s.Orders.All(o => o.CustomerId != x.Id) && !x.Products.Contains(product.Id))
                .OrderBy(x => x.Id, StringComparer.Ordinal).FirstOrDefault();
            if (cust is null || _town.Lots.FirstOrDefault(v => v.Lot.Id == cust.LotId) is not { } view) { GD.Print($"INSTALLSHOT {def.Id}: no house"); continue; }
            used.Add(view.Lot.Id);
            var order = new Order { Id = s.NewId("order"), CustomerId = cust.Id, ProductId = product.Id, PlacedDay = s.Day };
            s.Orders.Add(order);
            s.Boxes[product.Id] = s.Boxes.GetValueOrDefault(product.Id) + 1;
            s.PlayerJobsToday = 0;   // the day's cap on jobs (bookings) would stop the fourth picture
            view.Door.OnUse!();
            await Frames(4);
            if (!_oddJobs.TryGetValue(view.Lot.Id, out var job)) { GD.Print($"INSTALLSHOT {def.Id}: the job didn't start at {view.Lot.Id}"); continue; }
            var eye = job.Bench.ToGlobal(new Vector3(-0.35f, -0.17f, 0.85f));
            _player.PlaceAt(eye, job.Bench.GlobalPosition - eye);
            _player.Camera.Transform = new Transform3D(Basis.Identity, new Vector3(0, 1.62f, 0));
            await Physics(10);
            LookAtPoint(job.Bench.ToGlobal(new Vector3(0, 0.12f, 0)));
            await Physics(4);
            await Frames(10);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", $"-install-{def.Thing}.png"));
            GD.Print($"INSTALLSHOT {def.Id} ({product.Name} at {view.Lot.Resident}): {string.Join(" / ", job.Task.Steps.Select(st => $"{st.Verb} x{st.Clicks}"))}");
            EndOddJob(view.Lot.Id);
            s.Orders.Remove(order);
        }
        _kitEverywhere = false;
    }
}
