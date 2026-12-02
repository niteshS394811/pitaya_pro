using PitayaPro.Core.Farms;

namespace PitayaPro.Core.Inputs;

/// <summary>Each time a fertiliser product is applied to a farm or block.</summary>
public class FertiliserApplication
{
    public long ApplicationId { get; set; }

    public long FarmId { get; set; }

    public long? BlockId { get; set; }

    public long? ProductId { get; set; }

    public DateOnly ApplicationDate { get; set; }

    public decimal? ApplicationRate { get; set; }

    /// <summary>kg/plant, kg/ha, ml/L...</summary>
    public string? RateUnit { get; set; }

    /// <summary>Ground, Foliar, Fertigation.</summary>
    public string? ApplicationMethod { get; set; }

    /// <summary>Growth, Flowering, Fruit development, Recovery.</summary>
    public string? Purpose { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Farm Farm { get; set; } = null!;

    public FarmBlock? Block { get; set; }

    public FertiliserProduct? Product { get; set; }
}
