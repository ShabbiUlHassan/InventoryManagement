namespace InventoryManagement.Infrastructure.Seed;

using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using InventoryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken ct = default)
    {
        if (await context.Products.AnyAsync(ct))
            return; // Already seeded

        var products = new List<Product>
        {
            new("LAPTOP-001", "Dell XPS 15 Laptop", "15.6\" 4K OLED, 32GB RAM, 1TB SSD", 5),
            new("MOUSE-001", "Logitech MX Master 3S", "Wireless ergonomic mouse, 8000 DPI", 10),
            new("KEYBOARD-001", "Keychron K2 v2", "Mechanical keyboard, 75% layout, RGB", 8),
            new("MONITOR-001", "LG 27\" 4K Monitor", "27\" IPS, 4K UHD, USB-C", 3),
            new("HEADSET-001", "Sony WH-1000XM5", "Noise cancelling wireless headphones", 5),
            new("DOCK-001", "CalDigit TS4 Dock", "Thunderbolt 4, 18 ports", 2),
            new("WEBCAM-001", "Logitech Brio 4K", "4K Ultra HD webcam with HDR", 5),
            new("SSD-001", "Samsung 990 Pro 2TB", "NVMe M.2 SSD, 7450 MB/s", 10)
        };

        await context.Products.AddRangeAsync(products, ct);
        await context.SaveChangesAsync(ct);

        // Add initial stock movements for each product
        var movements = new List<StockMovement>
        {
            // Laptops - 8 in stock
            StockMovement.Create(products[0].Id, MovementType.In, 10, "Initial stock"),
            StockMovement.Create(products[0].Id, MovementType.Out, 2, "Sold to customer"),

            // Mice - 15 in stock
            StockMovement.Create(products[1].Id, MovementType.In, 20, "Initial stock"),
            StockMovement.Create(products[1].Id, MovementType.Out, 5, "Sold to customer"),

            // Keyboards - 12 in stock
            StockMovement.Create(products[2].Id, MovementType.In, 15, "Initial stock"),
            StockMovement.Create(products[2].Id, MovementType.Out, 3, "Sold to customer"),

            // Monitors - 2 in stock (below reorder level of 3)
            StockMovement.Create(products[3].Id, MovementType.In, 5, "Initial stock"),
            StockMovement.Create(products[3].Id, MovementType.Out, 3, "Sold to customer"),

            // Headsets - 7 in stock
            StockMovement.Create(products[4].Id, MovementType.In, 10, "Initial stock"),
            StockMovement.Create(products[4].Id, MovementType.Out, 3, "Sold to customer"),

            // Docks - 1 in stock (below reorder level of 2)
            StockMovement.Create(products[5].Id, MovementType.In, 3, "Initial stock"),
            StockMovement.Create(products[5].Id, MovementType.Out, 2, "Sold to customer"),

            // Webcams - 5 in stock (at reorder level of 5)
            StockMovement.Create(products[6].Id, MovementType.In, 8, "Initial stock"),
            StockMovement.Create(products[6].Id, MovementType.Out, 3, "Sold to customer"),

            // SSDs - 20 in stock
            StockMovement.Create(products[7].Id, MovementType.In, 25, "Initial stock"),
            StockMovement.Create(products[7].Id, MovementType.Out, 5, "Sold to customer"),
        };

        await context.StockMovements.AddRangeAsync(movements, ct);
        await context.SaveChangesAsync(ct);
    }
}