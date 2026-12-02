class Plant {
  Plant({
    required this.plantId,
    required this.blockId,
    this.varietyId,
    this.plantingDate,
    required this.status,
    this.notes,
    this.rowId,
    this.positionInRow,
    this.source,
  });

  factory Plant.fromJson(Map<String, dynamic> json) => Plant(
        plantId: json['plantId'] as int,
        blockId: json['blockId'] as int,
        varietyId: json['varietyId'] as int?,
        plantingDate: json['plantingDate'] != null 
            ? DateTime.parse(json['plantingDate'] as String) 
            : null,
        status: json['status'] as String,
        notes: json['notes'] as String?,
        rowId: json['rowId'] as int?,
        positionInRow: json['positionInRow'] as int?,
        source: json['source'] as String?,
      );

  final int plantId;
  final int blockId;
  final int? varietyId;
  final DateTime? plantingDate;
  final String status;
  final String? notes;
  final int? rowId;
  final int? positionInRow;
  final String? source;
}

class UpsertPlantRequest {
  UpsertPlantRequest({
    this.varietyId,
    this.plantingDate,
    this.status,
    this.notes,
    this.rowId,
    this.positionInRow,
    this.source,
  });

  final int? varietyId;
  final DateTime? plantingDate;
  final String? status;
  final String? notes;
  final int? rowId;
  final int? positionInRow;
  final String? source;

  Map<String, dynamic> toJson() => {
        if (varietyId != null) 'varietyId': varietyId,
        if (plantingDate != null) 'plantingDate': plantingDate!.toIso8601String().split('T')[0], 
        if (_present(status)) 'status': status!.trim(),
        if (_present(notes)) 'notes': notes!.trim(),
        if (rowId != null) 'rowId': rowId,
        if (positionInRow != null) 'positionInRow': positionInRow,
        if (_present(source)) 'source': source!.trim(),
      };

  static bool _present(String? value) => value != null && value.trim().isNotEmpty;
}
