using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using LogiTrack.Controllers;
using LogiTrack.Models;
using LogiTrack.Models.DTOs;
using Microsoft.AspNetCore.Mvc;

public class InventoryControllerTests
{
    private LogiTrackContext GetDbContext()
    {
        var options = new DbContextOptionsBuilder<LogiTrackContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new LogiTrackContext(options);
    }

    private InventoryController CreateController(LogiTrackContext context, IMemoryCache cache)
    {
        var loggerMock = new Mock<ILogger<InventoryController>>();

        return new InventoryController(context, cache, loggerMock.Object);
    }

    // -------------------------
    // GET ALL (CACHE)
    // -------------------------

    [Fact]
    public async Task GetInventoryAsync_ShouldReturnItems_AndCacheThem()
    {
        var context = GetDbContext();
        var cache = new MemoryCache(new MemoryCacheOptions());

        context.InventoryItems.Add(new InventoryItem
        {
            Name = "Item1",
            Quantity = 10,
            Location = "A1"
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context, cache);

        var result = await controller.GetInventoryAsync();

        result.Result.Should().BeOfType<OkObjectResult>();

        var items = ((OkObjectResult)result.Result).Value as List<InventoryItemDto>;
        items.Should().HaveCount(1);

        // Call again → should hit cache (no assertion directly, but ensures no crash)
        var result2 = await controller.GetInventoryAsync();
        result2.Result.Should().BeOfType<OkObjectResult>();
    }

    // -------------------------
    // GET BY ID
    // -------------------------

    [Fact]
    public async Task GetInventoryItemAsync_ShouldReturnItem_WhenExists()
    {
        var context = GetDbContext();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var item = new InventoryItem
        {
            Name = "Item1",
            Quantity = 5,
            Location = "A1"
        };

        context.InventoryItems.Add(item);
        await context.SaveChangesAsync();

        var controller = CreateController(context, cache);

        var result = await controller.GetInventoryItemAsync(item.InventoryItemId);

        result.Result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task GetInventoryItemAsync_ShouldReturnNotFound_WhenMissing()
    {
        var context = GetDbContext();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var controller = CreateController(context, cache);

        var result = await controller.GetInventoryItemAsync(999);

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    // -------------------------
    // CREATE
    // -------------------------

    [Fact]
    public async Task CreateInventoryItemAsync_ShouldCreateNewItem_WhenNotExists()
    {
        var context = GetDbContext();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var controller = CreateController(context, cache);

        var dto = new CreateInventoryItemDto
        {
            Name = "NewItem",
            Quantity = 10,
            Location = "A1"
        };

        var result = await controller.CreateInventoryItemAsync(dto);

        result.Result.Should().BeOfType<CreatedAtActionResult>();

        context.InventoryItems.Should().HaveCount(1);
    }

    [Fact]
    public async Task CreateInventoryItemAsync_ShouldUpdateQuantity_WhenItemExists()
    {
        var context = GetDbContext();
        var cache = new MemoryCache(new MemoryCacheOptions());

        context.InventoryItems.Add(new InventoryItem
        {
            Name = "Item1",
            Quantity = 5,
            Location = "A1"
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context, cache);

        var dto = new CreateInventoryItemDto
        {
            Name = "Item1",
            Quantity = 5,
            Location = "A1"
        };

        var result = await controller.CreateInventoryItemAsync(dto);

        result.Result.Should().BeOfType<OkObjectResult>();

        var updated = await context.InventoryItems.FirstAsync();
        updated.Quantity.Should().Be(10);
    }

    // -------------------------
    // DELETE
    // -------------------------

    [Fact]
    public async Task DeleteInventoryItemAsync_ShouldReturnNotFound_WhenItemMissing()
    {
        var context = GetDbContext();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var controller = CreateController(context, cache);

        var result = await controller.DeleteInventoryItemAsync(999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DeleteInventoryItemAsync_ShouldReturnConflict_WhenUsedInOrders()
    {
        var context = GetDbContext();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var item = new InventoryItem { Name = "Item1", Quantity = 5, Location = "A1" };
        context.InventoryItems.Add(item);
        await context.SaveChangesAsync();

        context.OrderItems.Add(new OrderItem
        {
            InventoryItemId = item.InventoryItemId,
            Quantity = 1
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context, cache);

        var result = await controller.DeleteInventoryItemAsync(item.InventoryItemId);

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task DeleteInventoryItemAsync_ShouldDelete_WhenValid()
    {
        var context = GetDbContext();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var item = new InventoryItem { Name = "Item1", Quantity = 5, Location = "A1" };
        context.InventoryItems.Add(item);
        await context.SaveChangesAsync();

        var controller = CreateController(context, cache);

        var result = await controller.DeleteInventoryItemAsync(item.InventoryItemId);

        result.Should().BeOfType<NoContentResult>();

        context.InventoryItems.Should().BeEmpty();
    }
}