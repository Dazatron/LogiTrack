namespace LogiTrack.Models.DTOs
{
    public class OrderItemDto
    {
        public int InventoryItemId { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public string Location { get; set; }
        public int OrderedQuantity { get; set; }
    }
}
