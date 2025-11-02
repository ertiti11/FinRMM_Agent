using System;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        var inventoryJson = Inventory.GetInventoryAsJson();
        Console.WriteLine(inventoryJson);
        // O enviar directamente a PocketBase
    }
}