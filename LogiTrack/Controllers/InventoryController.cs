using LogiTrack.Models;
using LogiTrack.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;

namespace LogiTrack.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InventoryController : ControllerBase
    {
        private readonly LogiTrackContext _context;
        private readonly IMemoryCache _cache;
        private const string inventoryItemsCache = "inventory_items_all";
        private readonly ILogger<InventoryController> _logger;

        public InventoryController(LogiTrackContext context, IMemoryCache cache, ILogger<InventoryController> logger)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Client)]
        [Authorize(Roles = "User,Manager")]
        [HttpGet]
        public async Task<ActionResult<List<InventoryItemDto>>> GetInventoryAsync()
        {
            var stopwatch = Stopwatch.StartNew();
            const string cacheKey = inventoryItemsCache;
            bool cacheHit = true;

            var items = await _cache.GetOrCreateAsync(cacheKey, async entry =>
            {
                cacheHit = false;
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60);

                return await _context.InventoryItems
                    .AsNoTracking()
                    .Select(i => new InventoryItemDto
                    {
                        Id = i.InventoryItemId,
                        Name = i.Name,
                        Quantity = i.Quantity,
                        Location = i.Location
                    })
                    .ToListAsync();
            });

            stopwatch.Stop();

            _logger.LogInformation(
                "GetInventoryAsync took {Time} ms | CacheHit: {CacheHit}",
                stopwatch.ElapsedMilliseconds,
                cacheHit
                );

            return Ok(items);
        }

        [Authorize(Roles = "User,Manager")]
        [HttpGet("{id:int:min(1)}")]
        public async Task<ActionResult<InventoryItemDto>> GetInventoryItemAsync(int id)
        {
            var item = await _context.InventoryItems
                .AsNoTracking()
                .Where(i => i.InventoryItemId == id)
                .Select(i => new InventoryItemDto
                {
                    Id = i.InventoryItemId,
                    Name = i.Name,
                    Quantity = i.Quantity,
                    Location = i.Location
                })
                .FirstOrDefaultAsync();

            if (item == null)
                return NotFound();

            return Ok(item);
        }

        [Authorize(Roles = "Manager")]
        [HttpPost]
        public async Task<ActionResult<InventoryItemDto>> CreateInventoryItemAsync([FromBody] CreateInventoryItemDto newItem)
        {
            var existingItem = await _context.InventoryItems
                .FirstOrDefaultAsync(i => i.Name == newItem.Name && i.Location == newItem.Location);

            if (existingItem == null)
            {
                var item = new InventoryItem
                {
                    Name = newItem.Name,
                    Quantity = newItem.Quantity,
                    Location = newItem.Location
                };

                _context.InventoryItems.Add(item);
                await _context.SaveChangesAsync();

                _cache.Remove(inventoryItemsCache);

                return CreatedAtAction(nameof(GetInventoryItemAsync), new { id = item.InventoryItemId },
                    new InventoryItemDto
                    {
                        Id = item.InventoryItemId,
                        Name = item.Name,
                        Quantity = item.Quantity,
                        Location = item.Location
                    });
            }

            existingItem.Quantity += newItem.Quantity;
            await _context.SaveChangesAsync();

            _cache.Remove(inventoryItemsCache);

            return Ok(new InventoryItemDto
            {
                Id = existingItem.InventoryItemId,
                Name = existingItem.Name,
                Quantity = existingItem.Quantity,
                Location = existingItem.Location
            });
        }

        [Authorize(Roles = "Manager")]
        [HttpDelete("{id:int:min(1)}")]
        public async Task<ActionResult> DeleteInventoryItemAsync(int id)
        {
            var exists = await _context.InventoryItems
                .AnyAsync(i => i.InventoryItemId == id);

            if (!exists)
                return NotFound();

            var hasOrders = await _context.OrderItems
                .AnyAsync(oi => oi.InventoryItemId == id);

            if (hasOrders)
                return Conflict("Cannot delete inventory item because it is used in existing orders.");

            //var item = new InventoryItem { InventoryItemId = id };
            //_context.InventoryItems.Attach(item);
            //_context.InventoryItems.Remove(item);
            var item = await _context.InventoryItems.FindAsync(id);

            if (item == null)
                return NotFound();

            _context.InventoryItems.Remove(item);

            await _context.SaveChangesAsync();

            _cache.Remove(inventoryItemsCache);

            return NoContent();
        }
    }
}
