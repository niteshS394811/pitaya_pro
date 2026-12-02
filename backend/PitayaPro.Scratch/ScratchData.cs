using Microsoft.EntityFrameworkCore;
using PitayaPro.Core.Farms;
using PitayaPro.Core.Flowering;
using PitayaPro.Core.Inputs;
using PitayaPro.Core.LabTests;
using PitayaPro.Infrastructure.Data;

/// <summary>
/// Writes the rows that have no API endpoint yet. Everything is invented (Risk 3: no real client or farm data)
/// and hangs off the farm/blocks the user created through the real API, so it all belongs to that one user.
/// Every value respects the table's CHECK constraints and unique indexes.
/// </summary>
static class ScratchData
{
    public static async Task FillAsync(PitayaProIdentityDbContext db, Guid userId, FarmDto farm, List<BlockDto> apiBlocks)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var rng = new Random(42); // fixed seed -> the same shape of data every run

        // ---- blocks: orientation is a v2 column the API does not expose yet ---------------------------
        var blockIds = apiBlocks.Select(b => b.BlockId).ToList();
        var blocks = await db.FarmBlocks.Where(b => blockIds.Contains(b.BlockId)).OrderBy(b => b.BlockName).ToListAsync();
        for (var i = 0; i < blocks.Count; i++)
        {
            blocks[i].OrientationDegrees = 90m * (i % 2); // 0 = rows run north-south, 90 = east-west
        }
        await db.SaveChangesAsync();
        Console.WriteLine($"   farm_blocks: set orientation on {blocks.Count} block(s)");

        // ---- varieties (shared lookup, created once and reused on later runs) ---------------------------
        var white = await GetOrAddVarietyAsync(db, "Vietnamese White", "White flesh, widely grown (scratch data)");
        var red = await GetOrAddVarietyAsync(db, "American Beauty", "Red flesh (scratch data)");
        var mystery = await GetOrAddVarietyAsync(db, "Unidentified variety (scratch)", "Variety not known yet", unidentified: true);
        var alias = await GetOrAddVarietyAsync(db, "Vietnam White", "Alias of Vietnamese White (scratch data)", canonicalId: white.VarietyId);
        Console.WriteLine("   varieties: Vietnamese White, American Beauty, an unidentified one and an alias");

        // ---- block_rows -----------------------------------------------------------------------------------
        var rows = new List<BlockRow>();
        foreach (var block in blocks.Take(2)) // rows for Block A and Block B
        {
            for (var r = 1; r <= 3; r++)
            {
                rows.Add(new BlockRow
                {
                    BlockId = block.BlockId,
                    RowLabel = $"R{r}",
                    SortOrder = r,
                    OrientationDegrees = block.OrientationDegrees,
                    LengthM = 40m,
                    PostSpacingM = 2m,
                    RowSpacingM = 3.5m,
                    Notes = "Scratch row (fake data)"
                });
            }
        }
        db.BlockRows.AddRange(rows);
        await db.SaveChangesAsync();
        Console.WriteLine($"   block_rows: {rows.Count}");

        // ---- plants: row -> position (the Farm > Block > Row > Position > Plant drill-down) ------------------
        var varietyCycle = new[] { white, red, white, mystery };
        var plants = new List<Plant>();
        foreach (var row in rows)
        {
            for (var pos = 1; pos <= 4; pos++)
            {
                var variety = varietyCycle[(pos - 1) % varietyCycle.Length];
                plants.Add(new Plant
                {
                    BlockId = row.BlockId,
                    RowId = row.RowId,
                    PositionInRow = pos,
                    VarietyId = variety.VarietyId,
                    PlantingDate = today.AddYears(-2),
                    Status = "Active",
                    Source = "Cutting",
                    Notes = "Scratch plant (fake data)"
                });
            }
        }
        db.Plants.AddRange(plants);
        await db.SaveChangesAsync();
        Console.WriteLine($"   plants: {plants.Count}");

        // ---- plant_observations ------------------------------------------------------------------------------
        var observations = new List<PlantObservation>();
        for (var i = 0; i < 6; i++)
        {
            var plant = plants[i * 2];
            observations.Add(new PlantObservation
            {
                BlockId = plant.BlockId,
                PlantId = plant.PlantId,
                VarietyId = plant.VarietyId,
                ObservationDate = today.AddDays(-i * 3),
                Stage = i % 3 == 0 ? ObservationStage.Bud : i % 3 == 1 ? ObservationStage.Flower : ObservationStage.Fruit,
                Growth = GrowthLevel.Normal,
                BudCount = 5 + i,
                FlowerCount = 2 + i,
                FruitCount = i,
                Notes = "Scratch observation (fake data)"
            });
        }
        db.PlantObservations.AddRange(observations);
        await db.SaveChangesAsync();
        Console.WriteLine($"   plant_observations: {observations.Count}");

        // ---- weather_records: 7 observed days + 2 forecast days (unique per farm/date/type) ----------------------
        var weather = new List<WeatherRecord>();
        for (var i = 0; i < 7; i++)
        {
            var rainy = rng.Next(0, 3) == 0;
            weather.Add(new WeatherRecord
            {
                FarmId = farm.FarmId,
                RecordDate = today.AddDays(-i),
                TemperatureMin = 23m + rng.Next(0, 4),
                TemperatureMax = 31m + rng.Next(0, 4),
                RainfallMm = rainy ? rng.Next(5, 40) : 0m,
                Humidity = 60m + rng.Next(0, 30),
                Source = "Scratch (synthetic)",
                RecordType = "Observed"
            });
        }
        for (var i = 1; i <= 2; i++)
        {
            weather.Add(new WeatherRecord
            {
                FarmId = farm.FarmId,
                RecordDate = today.AddDays(i),
                TemperatureMin = 24m,
                TemperatureMax = 33m,
                RainfallMm = 0m,
                Humidity = 70m,
                Source = "Scratch (synthetic)",
                RecordType = "Forecast"
            });
        }
        db.WeatherRecords.AddRange(weather);
        await db.SaveChangesAsync();
        Console.WriteLine($"   weather_records: {weather.Count}");

        // ---- weather_remarks: the client's own notes, written by this user ------------------------------------------
        var remarks = new[]
        {
            (Type: "Heavy rain", Severity: "Moderate", Text: "Scratch remark: 30 mm overnight, water pooling at the end of the rows."),
            (Type: "Strong wind", Severity: "Light", Text: "Scratch remark: gusty afternoon, no trellis damage."),
            (Type: "Hot spell", Severity: "Severe", Text: "Scratch remark: several days above 35 C, shade cloth discussed.")
        };
        var remarkRows = remarks.Select((x, i) => new WeatherRemark
        {
            FarmId = farm.FarmId,
            BlockId = i == 0 ? null : blocks[i % blocks.Count].BlockId,
            RemarkDate = today.AddDays(-i),
            WeatherRecordId = weather[i].WeatherId,
            EventType = x.Type,
            Severity = x.Severity,
            Remark = x.Text,
            CreatedBy = userId
        }).ToList();
        db.WeatherRemarks.AddRange(remarkRows);
        await db.SaveChangesAsync();
        Console.WriteLine($"   weather_remarks: {remarkRows.Count}");

        // ---- fertiliser_products + fertiliser_applications ---------------------------------------------------------------
        var npk = await GetOrAddProductAsync(db, "Scratch NPK 15-5-20", "Generic", "Compound", 15m, 5m, 20m);
        var compost = await GetOrAddProductAsync(db, "Scratch Organic Compost", "Generic", "Organic", 2m, 1m, 1m);

        var applications = new List<FertiliserApplication>();
        for (var i = 0; i < 4; i++)
        {
            applications.Add(new FertiliserApplication
            {
                FarmId = farm.FarmId,
                BlockId = blocks[i % blocks.Count].BlockId,
                ProductId = i % 2 == 0 ? npk.ProductId : compost.ProductId,
                ApplicationDate = today.AddDays(-14 * (i + 1)),
                ApplicationRate = 50m + 10 * i,
                RateUnit = "kg/ha",
                ApplicationMethod = "Broadcast",
                Purpose = i % 2 == 0 ? "Pre-flowering feed" : "Soil conditioning",
                Notes = "Scratch application (fake data)"
            });
        }
        db.FertiliserApplications.AddRange(applications);
        await db.SaveChangesAsync();
        Console.WriteLine($"   fertiliser_products: 2, fertiliser_applications: {applications.Count}");

        // ---- pruning_records -------------------------------------------------------------------------------------------------
        var pruning = new List<PruningRecord>();
        for (var i = 0; i < 4; i++)
        {
            var plant = plants[i * 3];
            pruning.Add(new PruningRecord
            {
                PlantId = plant.PlantId,
                BlockId = plant.BlockId,
                PruningDate = today.AddDays(-30 - i * 7),
                PruningType = i % 2 == 0 ? "Formative" : "Maintenance",
                AmountRemovedKg = 1.5m + i,
                WasteMethod = "Mulched on site",
                Reason = "Open up the canopy",
                RegrowthObservation = "Good new growth after three weeks",
                FloweringResponse = "More flower buds on pruned arms",
                Notes = "Scratch pruning record (fake data)"
            });
        }
        db.PruningRecords.AddRange(pruning);
        await db.SaveChangesAsync();
        Console.WriteLine($"   pruning_records: {pruning.Count}");

        // ---- flowering_events + fruit_results (dates in order: bud <= flower <= pick, all in the past) -----------------------------
        var flowering = new List<FloweringEvent>();
        for (var i = 0; i < 4; i++)
        {
            var plant = plants[i * 2 + 1];
            var bud = today.AddDays(-110 + i * 4);
            var flower = bud.AddDays(14);
            flowering.Add(new FloweringEvent
            {
                PlantId = plant.PlantId,
                VarietyId = plant.VarietyId,
                BlockId = plant.BlockId,
                BuddingDate = bud,
                FloweringDate = flower,
                PollinationDate = flower.AddDays(1),
                FruitPickingDate = flower.AddDays(35),
                PollinationMethod = PollinationMethod.Hand,
                PollenVarietyId = plant.VarietyId == red.VarietyId ? white.VarietyId : red.VarietyId,
                WeatherNotes = "Warm and dry (scratch)",
                Notes = "Scratch flowering event (fake data)",
                MoonPhase = "Waxing gibbous"
            });
        }
        db.FloweringEvents.AddRange(flowering);
        await db.SaveChangesAsync();

        var fruit = flowering.Select((f, i) => new FruitResult
        {
            FloweringId = f.FloweringId,
            FruitSetCount = 8,
            FruitAbortedCount = 2,
            TotalHarvested = 6,
            TotalWeightKg = 3.6m + i * 0.2m,
            AverageWeightG = 600m,
            FruitSize = "Medium",
            FleshColour = i % 2 == 0 ? "White" : "Red",
            SkinColour = "Pink",
            Brix = 14.5m,
            TasteNotes = "Sweet, mild (scratch)",
            TextureNotes = "Firm",
            ShelfLifeNotes = "About 10 days chilled"
        }).ToList();
        db.FruitResults.AddRange(fruit);
        await db.SaveChangesAsync();
        Console.WriteLine($"   flowering_events: {flowering.Count}, fruit_results: {fruit.Count}");

        // ---- test_records + test_results (tall table: one row per measurement; made-up lab and numbers) ---------------------------
        var soil = new TestRecord
        {
            FarmId = farm.FarmId,
            BlockId = blocks[0].BlockId,
            TestType = "SOIL",
            SampleLabel = "Block A soil 0-20 cm (scratch)",
            LabName = "Example Lab (fictional)",
            LabFileNo = "SCR-0001",
            AnalysisPackage = "Standard soil package",
            SampleDate = today.AddDays(-40),
            DateReceived = today.AddDays(-38),
            ResultDate = today.AddDays(-30),
            CropStage = "Vegetative",
            Notes = "Scratch soil test (fake data)"
        };
        var leaf = new TestRecord
        {
            FarmId = farm.FarmId,
            BlockId = plants[0].BlockId,
            PlantId = plants[0].PlantId,
            VarietyId = plants[0].VarietyId,
            TestType = "LEAF",
            SampleLabel = "Plant sample (scratch)",
            PlantPart = "Stem",
            LabName = "Example Lab (fictional)",
            LabFileNo = "SCR-0002",
            AnalysisPackage = "Leaf nutrient package",
            SampleDate = today.AddDays(-35),
            DateReceived = today.AddDays(-33),
            ResultDate = today.AddDays(-25),
            CropStage = "Flowering",
            Notes = "Scratch leaf test (fake data)"
        };
        db.TestRecords.AddRange(soil, leaf);
        await db.SaveChangesAsync();

        var results = new List<TestResult>
        {
            new() { TestId = soil.TestId, AnalyteCode = "PH", Value = 6.4m, Unit = "pH", RangeMin = 6.0m, RangeMax = 7.0m },
            new() { TestId = soil.TestId, AnalyteCode = "EC", Value = 0.12m, Unit = "dS/m", RangeMin = 0.10m, RangeMax = 0.40m },
            new() { TestId = soil.TestId, AnalyteCode = "ORGANIC_CARBON", Value = 2.1m, Unit = "%", RangeMin = 2.0m, RangeMax = 5.0m },
            new() { TestId = leaf.TestId, AnalyteCode = "N", Value = 2.1m, Unit = "%", RangeMin = 1.8m, RangeMax = 2.6m },
            new() { TestId = leaf.TestId, AnalyteCode = "P", Value = 0.22m, Unit = "%", RangeMin = 0.18m, RangeMax = 0.30m },
            new() { TestId = leaf.TestId, AnalyteCode = "K", Value = 2.4m, Unit = "%", RangeMin = 2.0m, RangeMax = 3.0m }
        };
        db.TestResults.AddRange(results);
        await db.SaveChangesAsync();
        Console.WriteLine($"   test_records: 2, test_results: {results.Count}");
    }

    private static async Task<Variety> GetOrAddVarietyAsync(
        PitayaProIdentityDbContext db, string name, string description, bool unidentified = false, long? canonicalId = null)
    {
        var existing = await db.Varieties.FirstOrDefaultAsync(v => v.VarietyName == name);
        if (existing is not null) return existing;

        var variety = new Variety
        {
            VarietyName = name,
            Description = description,
            IsUnidentified = unidentified,
            CanonicalVarietyId = canonicalId
        };
        db.Varieties.Add(variety);
        await db.SaveChangesAsync();
        return variety;
    }

    private static async Task<FertiliserProduct> GetOrAddProductAsync(
        PitayaProIdentityDbContext db, string name, string brand, string type, decimal n, decimal p, decimal k)
    {
        var existing = await db.FertiliserProducts.FirstOrDefaultAsync(x => x.ProductName == name);
        if (existing is not null) return existing;

        var product = new FertiliserProduct
        {
            ProductName = name,
            Brand = brand,
            FertiliserType = type,
            NutrientN = n,
            NutrientP = p,
            NutrientK = k
        };
        db.FertiliserProducts.Add(product);
        await db.SaveChangesAsync();
        return product;
    }
}
