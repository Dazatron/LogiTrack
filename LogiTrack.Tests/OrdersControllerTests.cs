using FluentAssertions;
using LogiTrack.Controllers;
using LogiTrack.Models;
using LogiTrack.Models.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;

public class OrdersControllerTests
{
    private LogiTrackContext GetDbContext()
    {
        var options = new DbContextOptionsBuilder<LogiTrackContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w =>
                w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new LogiTrackContext(options);
    }

    private OrdersController CreateController(LogiTrackContext context)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        return new OrdersController(context, cache);
    }

    // -------------------------
    // GET ALL
    // -------------------------

    [Fact]
    public async Task GetOrdersAsync_ShouldReturnOrders()
    {
        var context = GetDbContext();

        var inventory = new InventoryItem { Name = "Item1", Quantity = 10, Location = "A1" };
        context.InventoryItems.Add(inventory);

        context.Orders.Add(new Order
        {
            CustomerName = "John",
            DatePlaced = DateTime.UtcNow,
            Items = new List<OrderItem>
            {
                new OrderItem
                {
                    InventoryItem = inventory,
                    Quantity = 2
                }
            }
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var result = await controller.GetOrdersAsync();

        result.Result.Should().BeOfType<OkObjectResult>();
    }

    // -------------------------
    // GET BY ID
    // -------------------------

    [Fact]
    public async Task GetOrderAsync_ShouldReturnNotFound_WhenMissing()
    {
        var context = GetDbContext();
        var controller = CreateController(context);

        var result = await controller.GetOrderAsync(999);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task GetOrderAsync_ShouldReturnOrder_WhenExists()
    {
        var context = GetDbContext();

        var order = new Order
        {
            CustomerName = "John",
            DatePlaced = DateTime.UtcNow
        };

        context.Orders.Add(order);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var result = await controller.GetOrderAsync(order.OrderId);

        result.Should().BeOfType<OkObjectResult>();
    }

    // -------------------------
    // CREATE ORDER
    // -------------------------

    [Fact]
    public async Task CreateOrder_ShouldReturnBadRequest_WhenNoItems()
    {
        var context = GetDbContext();
        var controller = CreateController(context);

        var dto = new CreateOrderDto
        {
            CustomerName = "John",
            Items = new List<CreateOrderItemDto>()
        };

        var result = await controller.CreateOrder(dto);

        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateOrder_ShouldReturnBadRequest_WhenItemDoesNotExist()
    {
        var context = GetDbContext();
        var controller = CreateController(context);

        var dto = new CreateOrderDto
        {
            CustomerName = "John",
            Items = new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto { InventoryItemId = 1, Quantity = 1 }
            }
        };

        var result = await controller.CreateOrder(dto);

        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateOrder_ShouldReturnBadRequest_WhenQuantityInvalid()
    {
        var context = GetDbContext();

        var item = new InventoryItem { Name = "Item1", Quantity = 10, Location = "A1" };
        context.InventoryItems.Add(item);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var dto = new CreateOrderDto
        {
            CustomerName = "John",
            Items = new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto { InventoryItemId = item.InventoryItemId, Quantity = 0 }
            }
        };

        var result = await controller.CreateOrder(dto);

        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateOrder_ShouldReturnBadRequest_WhenNotEnoughStock()
    {
        var context = GetDbContext();

        var item = new InventoryItem { Name = "Item1", Quantity = 2, Location = "A1" };
        context.InventoryItems.Add(item);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var dto = new CreateOrderDto
        {
            CustomerName = "John",
            Items = new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto { InventoryItemId = item.InventoryItemId, Quantity = 5 }
            }
        };

        var result = await controller.CreateOrder(dto);

        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateOrder_ShouldCreateOrder_AndReduceStock()
    {
        var context = GetDbContext();

        var item = new InventoryItem { Name = "Item1", Quantity = 10, Location = "A1" };
        context.InventoryItems.Add(item);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var dto = new CreateOrderDto
        {
            CustomerName = "John",
            Items = new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto { InventoryItemId = item.InventoryItemId, Quantity = 3 }
            }
        };

        var result = await controller.CreateOrder(dto);

        result.Result.Should().BeOfType<OkObjectResult>();

        var updatedItem = await context.InventoryItems.FirstAsync();
        updatedItem.Quantity.Should().Be(7);

        context.Orders.Should().HaveCount(1);
    }

    // -------------------------
    // DELETE
    // -------------------------

    [Fact]
    public async Task DeleteOrderAsync_ShouldReturnNotFound_WhenMissing()
    {
        var context = GetDbContext();
        var controller = CreateController(context);

        var result = await controller.DeleteOrderAsync(999);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task DeleteOrderAsync_ShouldDeleteOrder_WhenExists()
    {
        var context = GetDbContext();

        var order = new Order
        {
            CustomerName = "John",
            DatePlaced = DateTime.UtcNow
        };

        context.Orders.Add(order);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var result = await controller.DeleteOrderAsync(order.OrderId);

        result.Should().BeOfType<NoContentResult>();

        context.Orders.Should().BeEmpty();
    }
}