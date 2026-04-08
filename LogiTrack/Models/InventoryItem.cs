using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LogiTrack.Models
{
    public class InventoryItem
    {
        public int InventoryItemId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        public int Quantity { get; set; }

        [Required]
        [StringLength(100)]
        public string Location { get; set; }

        [JsonIgnore]
        public List<OrderItem> OrderItems { get; set; } = new();

        public void DisplayInfo()
        {
            Console.WriteLine($"Item: {Name} | Quantity: {Quantity} | Location: {Location}");
        }
    }
}
