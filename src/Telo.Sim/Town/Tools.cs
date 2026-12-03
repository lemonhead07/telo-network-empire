namespace Telo.Sim.Town;

/// <summary>Kit that lives in the van and has to be carried to where the work is.</summary>
[Flags]
public enum Tools { None = 0, CableDrum = 1, Ladder = 2, Toolbox = 4, ModemBox = 8, Pole = 16, LineCard = 32, Parts = 64, ModuleBox = 128, All = 255 }
// ModuleBox (SB2): a module of eight numbers for the frame, bought at Sol's like a line card, carried from the van.
// Parts (EA2b): a crate of a project's parts, bought at the Yard; it rides on the van until it is carried to the site.
