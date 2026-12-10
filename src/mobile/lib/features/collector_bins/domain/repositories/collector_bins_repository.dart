import '../../../../core/utils/result.dart';
import '../entities/collector_bin_entity.dart';

class ServiceBinResult {
  final String binId;
  final String status;
  final double fillLevel;
  final DateTime servicedAt;

  const ServiceBinResult({
    required this.binId,
    required this.status,
    required this.fillLevel,
    required this.servicedAt,
  });
}

abstract class CollectorBinsRepository {
  Future<Result<List<CollectorBinEntity>>> getAssignedBins();
  Future<Result<CollectorBinEntity>> getBinDetails(String binId);
  Future<Result<ServiceBinResult>> serviceBin(String binId);
}
