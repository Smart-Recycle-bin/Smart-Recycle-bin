import 'package:dio/dio.dart';
import 'package:ecobin/core/config/app_config.dart';
import 'package:ecobin/core/constants/api_endpoints.dart';
import 'package:ecobin/core/network/api_client.dart';
import '../models/notification_model.dart';

abstract class NotificationsRemoteDataSource {
  Future<List<NotificationModel>> getNotifications({
    int page = 1,
    int pageSize = 20,
  });

  Future<int> getUnreadCount();

  Future<bool> markAsRead(int notificationId);
}

class NotificationsRemoteDataSourceImpl implements NotificationsRemoteDataSource {
  final ApiClient apiClient;

  NotificationsRemoteDataSourceImpl({required this.apiClient});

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
  Future<List<NotificationModel>> getNotifications({
    int page = 1,
    int pageSize = 20,
  }) async {
    if (AppConfig.useMockData) {
      await Future.delayed(const Duration(milliseconds: AppConfig.mockLatencyMs));
      if (page > 1) return [];
      return [
        NotificationModel(
          notificationId: 1,
          title: 'Points Credited',
          message: 'You earned 45 pts for your recent recycling session!',
          type: 'info',
          createdAt: DateTime.now().subtract(const Duration(minutes: 15)),
          isRead: false,
        ),
        NotificationModel(
          notificationId: 2,
          title: 'Survey Available',
          message: 'Please confirm your disposal validation survey.',
          type: 'info',
          createdAt: DateTime.now().subtract(const Duration(hours: 3)),
          isRead: true,
        ),
      ];
    }

    try {
      final response = await apiClient.dio.get(
        ApiEndpoints.notifications,
        queryParameters: {'page': page, 'pageSize': pageSize},
      );

      if (response.data is Map<String, dynamic> &&
          response.data['success'] == true) {
        final list = response.data['data'] as List? ?? [];
        return list
            .whereType<Map<String, dynamic>>()
            .map(NotificationModel.fromJson)
            .toList();
      }
      throw Exception(
        _extractErrorMessage(response.data, 'Failed to load notifications'),
      );
    } on DioException catch (e) {
      throw Exception(
        _extractErrorMessage(
          e.response?.data,
          e.message ?? 'Failed to load notifications',
        ),
      );
    }
  }

  @override
  Future<int> getUnreadCount() async {
    if (AppConfig.useMockData) {
      return 1;
    }

    try {
      final response = await apiClient.dio.get(
        ApiEndpoints.notificationsUnreadCount,
      );

      if (response.data is Map<String, dynamic> &&
          response.data['success'] == true) {
        final data = response.data['data'] as Map<String, dynamic>?;
        final count = data?['unreadCount'];
        return count is int ? count : int.tryParse(count?.toString() ?? '') ?? 0;
      }
      throw Exception(
        _extractErrorMessage(response.data, 'Failed to load unread count'),
      );
    } on DioException catch (e) {
      throw Exception(
        _extractErrorMessage(
          e.response?.data,
          e.message ?? 'Failed to load unread count',
        ),
      );
    }
  }

  @override
  Future<bool> markAsRead(int notificationId) async {
    if (AppConfig.useMockData) {
      return true;
    }

    try {
      final response = await apiClient.dio.patch(
        ApiEndpoints.markNotificationRead(notificationId),
      );

      if (response.data is Map<String, dynamic> &&
          response.data['success'] == true) {
        return true;
      }
      throw Exception(
        _extractErrorMessage(
          response.data,
          'Failed to mark notification as read',
        ),
      );
    } on DioException catch (e) {
      throw Exception(
        _extractErrorMessage(
          e.response?.data,
          e.message ?? 'Failed to mark notification as read',
        ),
      );
    }
  }
}
