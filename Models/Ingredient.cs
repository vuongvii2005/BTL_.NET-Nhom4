namespace MocCafe.Models;

public sealed record Ingredient(string Name, string Unit, int InitialStock, int WarningLevel);
