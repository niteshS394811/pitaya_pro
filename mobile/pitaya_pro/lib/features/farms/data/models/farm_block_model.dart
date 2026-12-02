/// Mirrors FarmBlocksController's FarmBlockResponse.
class FarmBlock {
  FarmBlock({
    required this.blockId,
    required this.farmId,
    required this.blockName,
    this.area,
    this.latitude,
    this.longitude,
    this.growingSystem,
    this.trellisSystem,
    this.irrigationSystem,
    this.soilType,
    this.mulchingType,
    this.notes,
  });

  factory FarmBlock.fromJson(Map<String, dynamic> json) => FarmBlock(
        blockId: json['blockId'] as int,
        farmId: json['farmId'] as int,
        blockName: json['blockName'] as String,
        area: (json['area'] as num?)?.toDouble(),
        latitude: (json['latitude'] as num?)?.toDouble(),
        longitude: (json['longitude'] as num?)?.toDouble(),
        growingSystem: json['growingSystem'] as String?,
        trellisSystem: json['trellisSystem'] as String?,
        irrigationSystem: json['irrigationSystem'] as String?,
        soilType: json['soilType'] as String?,
        mulchingType: json['mulchingType'] as String?,
        notes: json['notes'] as String?,
      );

  final int blockId;
  final int farmId;
  final String blockName;
  final double? area;
  final double? latitude;
  final double? longitude;
  final String? growingSystem;
  final String? trellisSystem;
  final String? irrigationSystem;
  final String? soilType;
  final String? mulchingType;
  final String? notes;
}

/// Mirrors FarmBlocksController's UpsertFarmBlockRequest - used for both create and update.
class UpsertFarmBlockRequest {
  UpsertFarmBlockRequest({
    required this.blockName,
    this.area,
    this.latitude,
    this.longitude,
    this.growingSystem,
    this.trellisSystem,
    this.irrigationSystem,
    this.soilType,
    this.mulchingType,
    this.notes,
  });

  final String blockName;
  final double? area;
  final double? latitude;
  final double? longitude;
  final String? growingSystem;
  final String? trellisSystem;
  final String? irrigationSystem;
  final String? soilType;
  final String? mulchingType;
  final String? notes;

  Map<String, dynamic> toJson() => {
        'blockName': blockName,
        if (area != null) 'area': area,
        if (latitude != null) 'latitude': latitude,
        if (longitude != null) 'longitude': longitude,
        if (_present(growingSystem)) 'growingSystem': growingSystem!.trim(),
        if (_present(trellisSystem)) 'trellisSystem': trellisSystem!.trim(),
        if (_present(irrigationSystem)) 'irrigationSystem': irrigationSystem!.trim(),
        if (_present(soilType)) 'soilType': soilType!.trim(),
        if (_present(mulchingType)) 'mulchingType': mulchingType!.trim(),
        if (_present(notes)) 'notes': notes!.trim(),
      };

  static bool _present(String? value) => value != null && value.trim().isNotEmpty;
}
