import '../../domain/entities/collector_bin_entity.dart';

class CollectorBinModel extends CollectorBinEntity {
  const CollectorBinModel({
    required super.binId,
    required super.name,
    super.serialNumber,
    super.area,
    super.district,
    super.latitude,
    super.longitude,
    required super.status,
    required super.fillLevel,
    super.capacityThresholdKg,
    super.closeToFillAlert,
    super.overflowAlert,
    super.predictedFullAt,
    super.lastServicedAt,
    super.assignedAt,
    super.distanceMeters,
    super.walkingMinutes,
    super.compartments,
  });

  factory CollectorBinModel.fromJson(Map<String, dynamic> json) {
    DateTime? parseNullableDate(dynamic value) {
      if (value is String && value.isNotEmpty) {
        return DateTime.tryParse(value)?.toLocal();
      }
      return null;
    }

    final id = json['binId']?.toString() ?? '';
    final rawName = json['name']?.toString().trim();
    final effectiveName =
        (rawName != null && rawName.isNotEmpty) ? rawName : 'Bin#$id';
    final statusStr = (json['status']?.toString() ?? 'AVAILABLE').toUpperCase();
    final fill = (json['fillLevel'] as num?)?.toDouble() ?? 0.0;
    final overflow = json['overflowAlert'] == true ||
        fill >= 95.0 ||
        statusStr == 'NEEDS_SERVICE_95';
    final closeToFill = json['closeToFillAlert'] == true ||
        overflow ||
        fill >= 80.0 ||
        statusStr == 'FULL_80';

    final rawCompartments = json['compartments'];
    final parsedCompartments = rawCompartments is List
        ? rawCompartments
            .whereType<Map>()
            .map((raw) {
              final item = Map<String, dynamic>.from(raw);
              return CollectorBinCompartment(
                wasteType: item['wasteType']?.toString() ?? '',
                itemCount: (item['itemCount'] as num?)?.toInt() ?? 0,
                capacity: (item['capacity'] as num?)?.toInt() ?? 20,
                fillLevel: (item['fillLevel'] as num?)?.toDouble() ?? 0.0,
              );
            })
            .where((c) => c.wasteType.isNotEmpty)
            .toList()
        : const <CollectorBinCompartment>[];

    return CollectorBinModel(
      binId: id,
      name: effectiveName,
      serialNumber: json['serialNumber']?.toString() ?? '',
      area: json['area']?.toString(),
      district: json['district']?.toString(),
      latitude: (json['latitude'] as num?)?.toDouble(),
      longitude: (json['longitude'] as num?)?.toDouble(),
      status: statusStr,
      fillLevel: fill,
      capacityThresholdKg: (json['capacityThresholdKg'] as num?)?.toDouble(),
      closeToFillAlert: closeToFill,
      overflowAlert: overflow,
      predictedFullAt: parseNullableDate(json['predictedFullAt']),
      lastServicedAt: parseNullableDate(json['lastServicedAt']),
      assignedAt: parseNullableDate(json['assignedAt']),
      compartments: parsedCompartments,
    );
  }
}
