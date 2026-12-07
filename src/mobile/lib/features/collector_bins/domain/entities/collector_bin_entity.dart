class CollectorBinCompartment {
  final String wasteType;
  final int itemCount;
  final int capacity;
  final double fillLevel;

  const CollectorBinCompartment({
    required this.wasteType,
    this.itemCount = 0,
    this.capacity = 20,
    this.fillLevel = 0.0,
  });

  int get fillPercentRounded => fillLevel.round().clamp(0, 100);

  bool get isOverflow => fillLevel >= 95.0;

  bool get isCloseToFill => !isOverflow && fillLevel >= 80.0;

  String get displayName {
    switch (wasteType.toUpperCase()) {
      case 'PLASTIC':
        return 'Plastic';
      case 'METAL':
        return 'Metal';
      case 'PAPER':
        return 'Paper';
      case 'ORGANIC':
        return 'Organic';
      case 'TRASH':
        return 'Trash';
      default:
        return wasteType;
    }
  }
}

class CollectorBinEntity {
  final String binId;
  final String name;
  final String serialNumber;
  final String? area;
  final String? district;
  final double? latitude;
  final double? longitude;
  final String status;
  final double fillLevel;
  final double? capacityThresholdKg;
  final bool closeToFillAlert;
  final bool overflowAlert;
  final DateTime? predictedFullAt;
  final DateTime? lastServicedAt;
  final DateTime? assignedAt;
  final int distanceMeters;
  final int walkingMinutes;
  final List<CollectorBinCompartment> compartments;

  const CollectorBinEntity({
    required this.binId,
    required this.name,
    this.serialNumber = '',
    this.area,
    this.district,
    this.latitude,
    this.longitude,
    required this.status,
    required this.fillLevel,
    this.capacityThresholdKg,
    this.closeToFillAlert = false,
    this.overflowAlert = false,
    this.predictedFullAt,
    this.lastServicedAt,
    this.assignedAt,
    this.distanceMeters = 0,
    this.walkingMinutes = 1,
    this.compartments = const [],
  });

  bool get hasCoordinates => latitude != null && longitude != null;

  bool get isOffline => status.toUpperCase() == 'OFFLINE';

  bool get isOverflow =>
      overflowAlert ||
      fillLevel >= 95.0 ||
      status.toUpperCase() == 'NEEDS_SERVICE_95';

  bool get isCloseToFill =>
      !isOverflow &&
      (closeToFillAlert ||
          fillLevel >= 80.0 ||
          status.toUpperCase() == 'FULL_80');

  bool get needsAttention => isOverflow || isCloseToFill;

  int get fillPercentRounded => fillLevel.round().clamp(0, 100);

  String get locationLabel {
    final parts = <String>[
      if (area != null && area!.trim().isNotEmpty) area!.trim(),
      if (district != null && district!.trim().isNotEmpty) district!.trim(),
    ];
    return parts.isEmpty ? 'Assigned zone' : parts.join(', ');
  }

  String get statusLabel {
    switch (status.toUpperCase()) {
      case 'NEEDS_SERVICE_95':
        return 'Needs Service (95%+)';
      case 'FULL_80':
        return 'Nearly Full (80%+)';
      case 'OFFLINE':
        return 'Offline';
      case 'AVAILABLE':
      default:
        return isOverflow
            ? 'Overflow Alert'
            : isCloseToFill
                ? 'Nearly Full'
                : 'Normal';
    }
  }

  String get distanceFormatted {
    if (!hasCoordinates) return 'No GPS';
    if (distanceMeters >= 1000) {
      return '${(distanceMeters / 1000).toStringAsFixed(1)}Km away';
    }
    return '${distanceMeters}m away';
  }

  String get walkingTimeFormatted {
    if (!hasCoordinates) return 'Location N/A';
    final distLabel = distanceMeters >= 1000
        ? '${(distanceMeters / 1000).toStringAsFixed(1)}Km'
        : '${distanceMeters}m';
    return '$walkingMinutes min-$distLabel';
  }

  CollectorBinEntity copyWith({
    String? name,
    String? serialNumber,
    String? area,
    String? district,
    double? latitude,
    double? longitude,
    String? status,
    double? fillLevel,
    double? capacityThresholdKg,
    bool? closeToFillAlert,
    bool? overflowAlert,
    DateTime? predictedFullAt,
    DateTime? lastServicedAt,
    DateTime? assignedAt,
    int? distanceMeters,
    int? walkingMinutes,
    List<CollectorBinCompartment>? compartments,
  }) {
    return CollectorBinEntity(
      binId: binId,
      name: name ?? this.name,
      serialNumber: serialNumber ?? this.serialNumber,
      area: area ?? this.area,
      district: district ?? this.district,
      latitude: latitude ?? this.latitude,
      longitude: longitude ?? this.longitude,
      status: status ?? this.status,
      fillLevel: fillLevel ?? this.fillLevel,
      capacityThresholdKg: capacityThresholdKg ?? this.capacityThresholdKg,
      closeToFillAlert: closeToFillAlert ?? this.closeToFillAlert,
      overflowAlert: overflowAlert ?? this.overflowAlert,
      predictedFullAt: predictedFullAt ?? this.predictedFullAt,
      lastServicedAt: lastServicedAt ?? this.lastServicedAt,
      assignedAt: assignedAt ?? this.assignedAt,
      distanceMeters: distanceMeters ?? this.distanceMeters,
      walkingMinutes: walkingMinutes ?? this.walkingMinutes,
      compartments: compartments ?? this.compartments,
    );
  }
}
