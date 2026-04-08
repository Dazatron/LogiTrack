using System.ComponentModel.DataAnnotations;

namespace LogiTrack.Models
{
    public class Order
    {
        public int OrderId { get; set; }

        [Required]
        [StringLength(100)]
        public string CustomerName { get; set; }

        public DateTime DatePlaced { get; set; }

        public List<OrderItem> Items { get; set; } = new();

        public Order() 
        { 
        }

        public Order(int orderId, string customerName, DateTime datePlaced)
        {
            OrderId = orderId;
            CustomerName = customerName;
            DatePlaced = datePlaced;
        }

        public void AddItem(int inventoryItemId, int quantity)
        {
            OrderItem? existing = Items.FirstOrDefault(i => i.InventoryItemId == inventoryItemId);

            if (existing != null)
            {
                existing.Quantity += quantity;
            }
            else
            {
                Items.Add(new OrderItem
                {
                    InventoryItemId = inventoryItemId,
                    Quantity = quantity
                });
            }
        }

        public void RemoveItem(int itemId)
        {
            OrderItem? item = Items.FirstOrDefault(i => i.InventoryItemId == itemId);

            if (item != null)
            {
                Items.Remove(item);
            }
        }

        //old version with side effect
        //public void GetOrderSummary()
        //{
        //    Console.WriteLine($"Order: #{OrderId} for {CustomerName} | Items: {Items.Count()} | Placed: {DatePlaced}");
        //}

        //new version without side effect and cleaner separation of concerns
        public override string ToString()
        {
            return $"Order: #{OrderId} for {CustomerName} | Items: {Items.Count} | Placed: {DatePlaced}";
        }
    }
}
