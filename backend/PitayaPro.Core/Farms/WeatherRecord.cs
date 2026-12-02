namespace PitayaPro.Core.Farms;

/// <summary>One row per farm per day (from OpenWeatherMap via Hangfire, or entered manually).</summary>
public class WeatherRecord
{
    public long WeatherId { get; set; }

    public long FarmId { get; set; }

    public DateOnly RecordDate { get; set; }

    public decimal? TemperatureMin { get; set; }

    public decimal? TemperatureMax { get; set; }

    public decimal? RainfallMm { get; set; }

    public decimal? Humidity { get; set; }

    /// <summary>"Manual", "OpenWeatherMap", "Open-Meteo", "Weather station"...</summary>
    public string? Source { get; set; }

    /// <summary>"Observed" or "Forecast". Needed once the weather API is connected.</summary>
    public string RecordType { get; set; } = "Observed";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Farm Farm { get; set; } = null!;
}