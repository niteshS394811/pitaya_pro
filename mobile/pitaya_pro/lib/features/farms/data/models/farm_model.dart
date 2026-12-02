/// Mirrors FarmsController's FarmResponse.
class Farm {
  Farm({
    required this.farmId,
    required this.farmName,
    this.address,
    this.latitude,
    this.longitude,
    this.region,
    this.climateZone,
    required this.createdAt,
  });

  factory Farm.fromJson(Map<String, dynamic> json) => Farm(
        farmId: json['farmId'] as int,
        farmName: json['farmName'] as String,
        address: json['address'] as String?,
        latitude: (json['latitude'] as num?)?.toDouble(),
        longitude: (json['longitude'] as num?)?.toDouble(),
        region: json['region'] as String?,
        climateZone: json['climateZone'] as String?,
        createdAt: DateTime.parse(json['createdAt'] as String),
      );

  final int farmId;
  final String farmName;
  final String? address;
  final double? latitude;
  final double? longitude;
  final String? region;
  final String? climateZone;
  final DateTime createdAt;
}

/// Mirrors FarmsController's UpsertFarmRequest - used for both create and update.
class UpsertFarmRequest {
  UpsertFarmRequest({
    required this.farmName,
    this.address,
    this.latitude,
    this.longitude,
    this.region,
    this.climateZone,
  });

  final String farmName;
  final String? address;
  final double? latitude;
  final double? longitude;
  final String? region;
  final String? climateZone;

  Map<String, dynamic> toJson() => {
        'farmName': farmName,
        if (address != null && address!.trim().isNotEmpty) 'address': address!.trim(),
        if (latitude != null) 'latitude': latitude,
        if (longitude != null) 'longitude': longitude,
        if (region != null && region!.trim().isNotEmpty) 'region': region!.trim(),
        if (climateZone != null && climateZone!.trim().isNotEmpty) 'climateZone': climateZone!.trim(),
      };
}
