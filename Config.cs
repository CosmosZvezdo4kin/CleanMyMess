using CleanMyMess.Configs;

namespace CleanMyMess;

public class Config
{
    public bool Debug { get; set; } = false;
    public bool DummyMode { get; set; } = false;
    public Pickups Pickups { get; set; } = new Pickups();
    public Ragdolls Ragdolls { get; set; } = new Ragdolls();
}