enum ObservationStage { bud, flower, fruit, harvested, none }
enum GrowthLevel { min, normal, excessive }

class PlantObservation {
  PlantObservation({
    required this.observationId,
    required this.blockId,
    this.varietyId,
    this.plantId,
    required this.observationDate,
    this.stage,
    this.growth,
    this.budCount,
    this.flowerCount,
    this.fruitCount,
    this.notes,
    required this.createdAt,
  });

  factory PlantObservation.fromJson(Map<String, dynamic> json) => PlantObservation(
        observationId: json['observationId'] as int,
        blockId: json['blockId'] as int,
        varietyId: json['varietyId'] as int?,
        plantId: json['plantId'] as int?,
        observationDate: DateTime.parse(json['observationDate'] as String),
        stage: _parseStage(json['stage']),
        growth: _parseGrowth(json['growth']),
        budCount: json['budCount'] as int?,
        flowerCount: json['flowerCount'] as int?,
        fruitCount: json['fruitCount'] as int?,
        notes: json['notes'] as String?,
        createdAt: DateTime.parse(json['createdAt'] as String),
      );

  final int observationId;
  final int blockId;
  final int? varietyId;
  final int? plantId;
  final DateTime observationDate;
  final ObservationStage? stage;
  final GrowthLevel? growth;
  final int? budCount;
  final int? flowerCount;
  final int? fruitCount;
  final String? notes;
  final DateTime createdAt;

  static ObservationStage? _parseStage(dynamic value) {
    if (value == null) return null;
    if (value is int) {
      if (value >= 0 && value < ObservationStage.values.length) {
        return ObservationStage.values[value];
      }
      return null;
    }
    if (value is String) {
      switch (value.toLowerCase()) {
        case 'bud': return ObservationStage.bud;
        case 'flower': return ObservationStage.flower;
        case 'fruit': return ObservationStage.fruit;
        case 'harvested': return ObservationStage.harvested;
        case 'none': return ObservationStage.none;
        default: return null;
      }
    }
    return null;
  }

  static GrowthLevel? _parseGrowth(dynamic value) {
    if (value == null) return null;
    if (value is int) {
      if (value >= 0 && value < GrowthLevel.values.length) {
        return GrowthLevel.values[value];
      }
      return null;
    }
    if (value is String) {
      switch (value.toLowerCase()) {
        case 'min': return GrowthLevel.min;
        case 'normal': return GrowthLevel.normal;
        case 'excessive': return GrowthLevel.excessive;
        default: return null;
      }
    }
    return null;
  }
}

class CreatePlantObservationRequest {
  CreatePlantObservationRequest({
    this.varietyId,
    this.plantId,
    required this.observationDate,
    this.stage,
    this.growth,
    this.budCount,
    this.flowerCount,
    this.fruitCount,
    this.notes,
  });

  final int? varietyId;
  final int? plantId;
  final DateTime observationDate;
  final ObservationStage? stage;
  final GrowthLevel? growth;
  final int? budCount;
  final int? flowerCount;
  final int? fruitCount;
  final String? notes;

  Map<String, dynamic> toJson() {
    final map = <String, dynamic>{
      'observationDate': observationDate.toIso8601String().substring(0, 10),
    };

    if (varietyId != null) map['varietyId'] = varietyId;
    if (plantId != null) map['plantId'] = plantId;
    if (stage != null) map['stage'] = stage!.index;
    if (growth != null) map['growth'] = growth!.index;
    if (budCount != null) map['budCount'] = budCount;
    if (flowerCount != null) map['flowerCount'] = flowerCount;
    if (fruitCount != null) map['fruitCount'] = fruitCount;
    if (notes != null && notes!.trim().isNotEmpty) {
      map['notes'] = notes!.trim();
    }

    return map;
  }
}