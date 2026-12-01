namespace SupplySmart.Integrations.Models.DTO
{
    public class InventoryItemDto
    {
        public int Id { get; set; }
        public Guid Revision { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string LotNumber { get; set; } = string.Empty;
        public string ExpirationDate { get; set; } = string.Empty;
        public DateTime? ExpirationTimestamp { get; set; }
        public int Quantity { get; set; }
        public int MinimumThreshold { get; set; }
        public decimal UnitCost { get; set; }
        public List<string> Statuses { get; set; } = new();
        public string Category { get; set; } = string.Empty;
        public int Type { get; set; } // (0 = Consumable, 1 = Reusable)
    }
}