import 'package:dio/dio.dart';
import '../config/app_config.dart';
import '../constants/api_endpoints.dart';
import '../network/api_client.dart';

abstract class DeviceTokenRemoteDataSource {
  Future<void> registerDeviceToken({
    required String deviceToken,
    required String deviceType,
  });

  Future<void> unregisterDeviceToken({
    required String deviceToken,
  });
}

class DeviceTokenRemoteDataSourceImpl implements DeviceTokenRemoteDataSource {
  final ApiClient apiClient;

  DeviceTokenRemoteDataSourceImpl({required this.apiClient});

  String _extractErrorMessage(dynamic data, String fallback) {
    if (data is Map<String, dynamic>) {
      final errorObj = data['error'];
      if (errorObj is Map<String, dynamic>) {
        final msg = errorObj['message'];
        if (msg != null && msg.toString().isNotEmpty) {
          return msg.toString();
        }
      } else if (errorObj is String && errorObj.isNotEmpty) {
        return errorObj;
      } else if (data['message'] != null) {
        return data['message'].toString();
      }
    }
    return fallback;
  }

  @override
  Future<void> registerDeviceToken({
    required String deviceToken,
    required String deviceType,
  }) async {
    if (AppConfig.useMockData) {
      return;
    }

    try {
      final response = await apiClient.dio.post(
        ApiEndpoints.deviceTokens,
        data: {
          'deviceToken': deviceToken,
          'deviceType': deviceType,
        },
      );

      if (response.data is Map<String, dynamic> &&
          response.data['success'] == false) {
        throw Exception(
          _extractErrorMessage(
            response.data,
            'Failed to register device token',
          ),
        );
      }
    } on DioException catch (e) {
      throw Exception(
        _extractErrorMessage(
          e.response?.data,
          e.message ?? 'Failed to register device token',
        ),
      );
    }
  }

  @override
  Future<void> unregisterDeviceToken({
    required String deviceToken,
  }) async {
    if (AppConfig.useMockData) {
      return;
    }

    try {
      final response = await apiClient.dio.delete(
        ApiEndpoints.deviceTokens,
        data: {
          'deviceToken': deviceToken,
        },
      );

      if (response.data is Map<String, dynamic> &&
          response.data['success'] == false) {
        throw Exception(
          _extractErrorMessage(
            response.data,
            'Failed to unregister device token',
          ),
        );
      }
    } on DioException catch (e) {
      throw Exception(
        _extractErrorMessage(
          e.response?.data,
          e.message ?? 'Failed to unregister device token',
        ),
      );
    }
  }
}

