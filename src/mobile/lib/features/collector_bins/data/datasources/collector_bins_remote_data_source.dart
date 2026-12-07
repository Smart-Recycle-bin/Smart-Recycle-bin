import 'package:dio/dio.dart';
import '../../../../core/config/app_config.dart';
import '../../../../core/constants/api_endpoints.dart';
import '../../../../core/network/api_client.dart';
import '../../../../core/network/dio_error_helper.dart';
import '../../domain/repositories/collector_bins_repository.dart';
import '../models/collector_bin_model.dart';

abstract class CollectorBinsRemoteDataSource {
  Future<List<CollectorBinModel>> getAssignedBins();
  Future<CollectorBinModel> getBinDetails(String binId);
  Future<ServiceBinResult> serviceBin(String binId);
}

class CollectorBinsRemoteDataSourceImpl implements CollectorBinsRemoteDataSource {
  final ApiClient apiClient;

  CollectorBinsRemoteDataSourceImpl({required this.apiClient});

  List<CollectorBinModel> _mockBins() {
    final now = DateTime.now();
    return [
      CollectorBinModel(
        binId: '101',
        name: 'Tahrir Main Hub',
        serialNumber: 'BIN-E2E-101',
        area: 'Tahrir Square',
        district: 'Downtown Cairo',
        latitude: 30.0444,
        longitude: 31.2357,
        status: 'NEEDS_SERVICE_95',
        fillLevel: 96.0,
        capacityThresholdKg: 50.0,
        closeToFillAlert: true,
        overflowAlert: true,
        predictedFullAt: now.add(const Duration(hours: 2)),
        lastServicedAt: now.subtract(const Duration(days: 2)),
        assignedAt: now.subtract(const Duration(days: 15)),
      ),
      CollectorBinModel(
        binId: '210',
        name: 'Ramses Concourse Point',
        serialNumber: 'BIN-E2E-210',
        area: 'Ramses Square',
        district: 'Downtown Cairo',
        latitude: 30.0626,
        longitude: 31.2468,
        status: 'FULL_80',
        fillLevel: 84.0,
        capacityThresholdKg: 50.0,
        closeToFillAlert: true,
        overflowAlert: false,
        predictedFullAt: now.add(const Duration(hours: 12)),
        lastServicedAt: now.subtract(const Duration(days: 1)),
        assignedAt: now.subtract(const Duration(days: 12)),
      ),
      CollectorBinModel(
        binId: '420',
        name: 'AUC Campus Gate',
        serialNumber: 'BIN-E2E-420',
        area: 'Falaki Street',
        district: 'Downtown Cairo',
        latitude: 30.0428,
        longitude: 31.2370,
        status: 'AVAILABLE',
        fillLevel: 32.0,
        capacityThresholdKg: 50.0,
        closeToFillAlert: false,
        overflowAlert: false,
        predictedFullAt: now.add(const Duration(hours: 51)),
        lastServicedAt: now.subtract(const Duration(hours: 6)),
        assignedAt: now.subtract(const Duration(days: 10)),
      ),
    ];
  }

  @override
  Future<List<CollectorBinModel>> getAssignedBins() async {
    if (AppConfig.useMockData) {
      await Future.delayed(const Duration(milliseconds: AppConfig.mockLatencyMs));
      return _mockBins();
    }

    try {
      final response = await apiClient.dio.get(ApiEndpoints.collectorAssignedBins);
      if (response.data is Map && response.data['success'] == true) {
        final rawList = response.data['data'] as List? ?? const [];
        return rawList
            .map((e) => CollectorBinModel.fromJson(Map<String, dynamic>.from(e as Map)))
            .toList();
      }
      throw Exception(
        response.data['error']?['message'] ?? 'Failed to load assigned bins.',
      );
    } on DioException catch (e) {
      throw Exception(extractDioErrorMessage(e, 'Failed to load assigned bins.'));
    }
  }

  @override
  Future<CollectorBinModel> getBinDetails(String binId) async {
    if (AppConfig.useMockData) {
      await Future.delayed(const Duration(milliseconds: AppConfig.mockLatencyMs));
      final list = _mockBins();
      return list.firstWhere((b) => b.binId == binId, orElse: () => list.first);
    }

    try {
      final response = await apiClient.dio.get(ApiEndpoints.collectorBinDetails(binId));
      if (response.data is Map && response.data['success'] == true && response.data['data'] is Map) {
        return CollectorBinModel.fromJson(
          Map<String, dynamic>.from(response.data['data'] as Map),
        );
      }
      throw Exception(
        response.data['error']?['message'] ?? 'Failed to load bin details.',
      );
    } on DioException catch (e) {
      throw Exception(extractDioErrorMessage(e, 'Failed to load bin details.'));
    }
  }

  @override
  Future<ServiceBinResult> serviceBin(String binId) async {
    if (AppConfig.useMockData) {
      await Future.delayed(const Duration(milliseconds: AppConfig.mockLatencyMs));
      return ServiceBinResult(
        binId: binId,
        status: 'AVAILABLE',
        fillLevel: 0,
        servicedAt: DateTime.now(),
      );
    }

    try {
      final response = await apiClient.dio.post(ApiEndpoints.serviceBin(binId));
      if (response.data is Map && response.data['success'] == true && response.data['data'] is Map) {
        final data = Map<String, dynamic>.from(response.data['data'] as Map);
        return ServiceBinResult(
          binId: data['binId']?.toString() ?? binId,
          status: (data['status']?.toString() ?? 'AVAILABLE').toUpperCase(),
          fillLevel: (data['fillLevel'] as num?)?.toDouble() ?? 0.0,
          servicedAt: DateTime.tryParse(data['servicedAt']?.toString() ?? '')?.toLocal() ??
              DateTime.now(),
        );
      }
      throw Exception(
        response.data['error']?['message'] ?? 'Failed to mark bin as serviced.',
      );
    } on DioException catch (e) {
      throw Exception(extractDioErrorMessage(e, 'Failed to mark bin as serviced.'));
    }
  }
}
