import '../../../../core/utils/result.dart';
import '../../domain/entities/collector_bin_entity.dart';
import '../../domain/repositories/collector_bins_repository.dart';
import '../datasources/collector_bins_remote_data_source.dart';

class CollectorBinsRepositoryImpl implements CollectorBinsRepository {
  final CollectorBinsRemoteDataSource remoteDataSource;

  CollectorBinsRepositoryImpl({required this.remoteDataSource});

  @override
  Future<Result<List<CollectorBinEntity>>> getAssignedBins() async {
    try {
      final bins = await remoteDataSource.getAssignedBins();
      return Result.success(bins);
    } catch (e) {
      return Result.failure(e.toString().replaceFirst('Exception: ', ''));
    }
  }

  @override
  Future<Result<CollectorBinEntity>> getBinDetails(String binId) async {
    try {
      final bin = await remoteDataSource.getBinDetails(binId);
      return Result.success(bin);
    } catch (e) {
      return Result.failure(e.toString().replaceFirst('Exception: ', ''));
    }
  }

  @override
  Future<Result<ServiceBinResult>> serviceBin(String binId) async {
    try {
      final result = await remoteDataSource.serviceBin(binId);
      return Result.success(result);
    } catch (e) {
      return Result.failure(e.toString().replaceFirst('Exception: ', ''));
    }
  }
}
