using LogiTrack.Models;
using LogiTrack.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Caching.Memory;

namespace LogiTrack.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly LogiTrackContext _context;
        private readonly IMemoryCache _cache;

        public OrdersController(LogiTrackContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        [Authorize(Roles = "User,Manager")]
        [HttpGet]
        public async Task<ActionResult<List<OrderDto>>> GetOrdersAsync()
        {
            var ordersDto = await _context.Orders
                .Select(o => new OrderDto
                {
                    OrderId = o.OrderId,
                    CustomerName = o.CustomerName,
                    DatePlaced = o.DatePlaced,
                    Items = o.Items.Select(oi => new OrderItemDto
                    {
                        InventoryItemId = oi.InventoryItemId,
                        Name = oi.InventoryItem.Name,
                        Location = oi.InventoryItem.Location,
                        Quantity = oi.InventoryItem.Quantity,
                        OrderedQuantity = oi.Quantity
                    }).ToList()
                })
                .ToListAsync();

            return Ok(ordersDto);
        }

        [Authorize(Roles = "User,Manager")]
        [HttpGet("{id:int:min(1)}")]
        public async Task<ActionResult> GetOrderAsync(int id)
        {
            var orderDto = await _context.Orders
                .AsNoTracking()
                .Where(o => o.OrderId == id)
                .Select(o => new OrderDto
                {
                    OrderId = o.OrderId,
                    CustomerName = o.CustomerName,
                    DatePlaced = o.DatePlaced,
                    Items = o.Items.Select(oi => new OrderItemDto
                    {
                        InventoryItemId = oi.InventoryItemId,
                        Name = oi.InventoryItem.Name,
                        Location = oi.InventoryItem.Location,
                        Quantity = oi.InventoryItem.Quantity,
                        OrderedQuantity = oi.Quantity
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (orderDto == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Order not found",
                    Detail = $"Order with Id {id} does not exist.",
                    Status = 404
                });
            }

            return Ok(orderDto);
        }

        [HttpPost]
        [Authorize(Roles = "Manager")]
        public async Task<ActionResult<OrderDto>> CreateOrder([FromBody] CreateOrderDto order)
        {
            if (order.Items == null || !order.Items.Any())
                return BadRequest("Order must contain at least one item.");

            var itemIds = order.Items.Select(i => i.InventoryItemId).ToList();
            var inventoryItems = await _context.InventoryItems
                .Where(i => itemIds.Contains(i.InventoryItemId))
                .ToDictionaryAsync(i => i.InventoryItemId);

            foreach (var item in order.Items)
            {
                if (!inventoryItems.TryGetValue(item.InventoryItemId, out var inventory))
                    return BadRequest($"InventoryItem {item.InventoryItemId} does not exist.");

                if (item.Quantity <= 0)
                    return BadRequest("Quantity must be positive.");

                if (item.Quantity > inventory.Quantity)
                    return BadRequest($"Not enough stock for item {inventory.Name}.");
            }

            OrderDto createdOrder = null;
            IExecutionStrategy strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                foreach (var item in order.Items)
                {
                    inventoryItems[item.InventoryItemId].Quantity -= item.Quantity;
                }

                var newOrder = new Order
                {
                    CustomerName = order.CustomerName,
                    DatePlaced = DateTime.UtcNow,
                    Items = order.Items.Select(i => new OrderItem
                    {
                        InventoryItemId = i.InventoryItemId,
                        Quantity = i.Quantity
                    }).ToList()
                };

                _context.Orders.Add(newOrder);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // Remove cache after committing
                _cache.Remove("inventory_items_all");

                // Prepare DTO to return
                var orderDto = new OrderDto
                {
                    OrderId = newOrder.OrderId,
                    CustomerName = newOrder.CustomerName,
                    DatePlaced = newOrder.DatePlaced,
                    Items = newOrder.Items.Select(oi => new OrderItemDto
                    {
                        InventoryItemId = oi.InventoryItemId,
                        Name = inventoryItems[oi.InventoryItemId].Name,
                        Location = inventoryItems[oi.InventoryItemId].Location,
                        Quantity = inventoryItems[oi.InventoryItemId].Quantity,
                        OrderedQuantity = oi.Quantity
                    }).ToList()
                };

                createdOrder = orderDto;
                return orderDto; // Return from inside ExecuteAsync
            });

            // EF Core’s ExecuteAsync returns void, so you need to return your DTO after it
            return Ok(createdOrder);
        }

        [Authorize(Roles = "Manager")]
        [HttpDelete("{id:int:min(1)}")]
        public async Task<ActionResult> DeleteOrderAsync(int id)
        {
            Order? order = await _context.Orders.FindAsync(id);

            if (order == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Order not found",
                    Detail = $"Order with Id {id} does not exist.",
                    Status = 404
                });
            }

            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
