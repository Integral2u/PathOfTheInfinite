using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml.Linq;

namespace PathOfTheInfiniteCore.World
{
    public record StatBuff(string Name, int BuffStatAmount, int BuffStatTurns)
    {
        public override string ToString() => Name;
    }
    public class InventoryItem(string name, int cost, bool discard, StatBuff[]? buffs)
    {
        public string Name { get; } = name;
        public int Cost { get; } = cost;
        public bool Discard { get; } = discard;
        public StatBuff[]? Buffs { get; } = buffs;

        public InventoryItem Clone() => new InventoryItem(Name, Cost, Discard, Buffs);
        public override string ToString() => Name;
    }
}
