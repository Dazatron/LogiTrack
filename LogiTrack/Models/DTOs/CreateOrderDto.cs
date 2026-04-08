namespace LogiTrack.Models.DTOs
{
    public class CreateOrderDto
    {
        public string CustomerName { get; set; }
        public List<CreateOrderItemDto> Items { get; set; }
    }
}
