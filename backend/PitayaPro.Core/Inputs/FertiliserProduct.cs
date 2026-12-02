namespace PitayaPro.Core.Inputs;

/// <summary>A fertiliser product (reference data). Nutrient columns are percentages (0-100).</summary>
public class FertiliserProduct
{
    public long ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? Brand { get; set; }

    /// <summary>Organic, Pelletised, Mineral, Liquid...</summary>
    public string? FertiliserType { get; set; }

    public decimal? NutrientN { get; set; }

    public decimal? NutrientP { get; set; }

    public decimal? NutrientK { get; set; }

    public decimal? NutrientCa { get; set; }

    public decimal? NutrientMg { get; set; }

    public decimal? NutrientS { get; set; }
}
