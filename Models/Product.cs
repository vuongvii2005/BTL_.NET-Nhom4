namespace MocCafe.Models;

public sealed record Product(string Name, decimal Price, IReadOnlyDictionary<string, int> Recipe);
