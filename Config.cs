using System.ComponentModel;
using CleanMyMess.Configs;

namespace CleanMyMess;

public class Config
{
    [Description("Read config docs at https://github.com/CosmosZvezdo4kin/CleanMyMess")]
    public bool Debug { get; set; } = false;
    public bool DummyMode { get; set; } = false;
    public Pickups Pickups { get; set; } = new();
    public Ragdolls Ragdolls { get; set; } = new();
}