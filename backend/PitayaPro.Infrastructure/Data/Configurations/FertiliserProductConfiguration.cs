using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Inputs;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class FertiliserProductConfiguration : IEntityTypeConfiguration<FertiliserProduct>
{
    public void Configure(EntityTypeBuilder<FertiliserProduct> b)
    {
        b.ToTable("fertiliser_products", t =>
        {
            t.HasCheckConstraint("ck_fertiliser_products_nutrients",
                "(nutrient_n IS NULL OR nutrient_n BETWEEN 0 AND 100) AND (nutrient_p IS NULL OR nutrient_p BETWEEN 0 AND 100) AND " +
                "(nutrient_k IS NULL OR nutrient_k BETWEEN 0 AND 100) AND (nutrient_ca IS NULL OR nutrient_ca BETWEEN 0 AND 100) AND " +
                "(nutrient_mg IS NULL OR nutrient_mg BETWEEN 0 AND 100) AND (nutrient_s IS NULL OR nutrient_s BETWEEN 0 AND 100)");
        });

        b.HasKey(p => p.ProductId);

        b.Property(p => p.ProductId).HasColumnName("product_id").ValueGeneratedOnAdd();
        b.Property(p => p.ProductName).HasColumnName("product_name").HasMaxLength(200).IsRequired();
        b.Property(p => p.Brand).HasColumnName("brand").HasMaxLength(150);
        b.Property(p => p.FertiliserType).HasColumnName("fertiliser_type").HasMaxLength(100);
        b.Property(p => p.NutrientN).HasColumnName("nutrient_n").HasPrecision(6, 2);
        b.Property(p => p.NutrientP).HasColumnName("nutrient_p").HasPrecision(6, 2);
        b.Property(p => p.NutrientK).HasColumnName("nutrient_k").HasPrecision(6, 2);
        b.Property(p => p.NutrientCa).HasColumnName("nutrient_ca").HasPrecision(6, 2);
        b.Property(p => p.NutrientMg).HasColumnName("nutrient_mg").HasPrecision(6, 2);
        b.Property(p => p.NutrientS).HasColumnName("nutrient_s").HasPrecision(6, 2);
    }
}
