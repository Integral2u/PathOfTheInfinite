using PathOfTheInfiniteCore.World;

namespace PathOfTheInfiniteCore.Interaction
{
    public class ShopState
    {
        public string Name { get; set; } = "The Shop";
        public List<InventoryItem> Stock { get; set; } = [];
        public List<string> Purchases { get; set; } = [];
        public bool Exited { get; set; }
    }
}
