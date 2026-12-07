import 'package:dio/dio.dart';
import '../../../../core/config/app_config.dart';
import '../../../../core/constants/api_endpoints.dart';
import '../../../../core/network/api_client.dart';
import '../../../../core/network/dio_error_helper.dart';
import '../models/notification_model.dart';

abstract class NotificationsRemoteDataSource {
  Future<List<NotificationModel>> getNotifications({
    int page = 1,
    int pageSize = 20,
  });

  Future<int> getUnreadCount();

  Future<bool> markAsRead(int notificationId);

  Future<int> markAllAsRead();
}

class NotificationsRemoteDataSourceImpl implements NotificationsRemoteDataSource {
  final ApiClient apiClient;

  NotificationsRemoteDataSourceImpl({required this.apiClient});

  @override
  Future<List<NotificationModel>> getNotifications({
    int page = 1,
    int pageSize = 20,
  }) async {
    if (AppConfig.useMockData) {
      await Future.delayed(const Duration(milliseconds: AppConfig.mockLatencyMs));
      if (page > 1) return const [];
      return [
        NotificationModel(
          notificationId: 1,
          title: 'Bin Nearly Full (85%)',
          message: 'Tahrir Main Hub has reached 85% capacity and is ready for pickup.',
          type: 'warning',
          resourceType: 'SMART_BIN',
          resourceId: '1',
          createdAt: DateTime.now().subtract(const Duration(minutes: 18)),
          isRead: false,
        ),
        NotificationModel(
          notificationId: 2,
          title: 'New Bin Assigned',
          message: 'You have been assigned to Zamalek Opera Gate in Zamalek.',
          type: 'info',
          resourceType: 'SMART_BIN',
          resourceId: '2',
          createdAt: DateTime.now().subtract(const Duration(hours: 3)),
          isRead: true,
          readAt: DateTime.now().subtract(const Duration(hours: 2)),
        ),
      ];
    }

    try {
      final response = await apiClient.dio.get(
        ApiEndpoints.notifications,
        queryParameters: {'page': page, 'pageSize': pageSize},
      );
      if (response.data is Map && response.data['success'] == true) {
        final rawList = response.data['data'] as List? ?? const [];
        return rawList
            .map((e) => NotificationModel.fromJson(Map<String, dynamic>.from(e as Map)))
            .toList();
      }
      throw Exception(
        response.data['error']?['message'] ?? 'Failed to load notifications.',
      );
    } on DioException catch (e) {
      throw Exception(extractDioErrorMessage(e, 'Failed to load notifications.'));
    }
  }

  @override
  Future<int> getUnreadCount() async {
    if (AppConfig.useMockData) {
      return 1;
    }

    try {
      final response = await apiClient.dio.get(ApiEndpoints.notificationsUnreadCount);
      if (response.data is Map && response.data['success'] == true) {
        return (response.data['data']?['unreadCount'] as num?)?.toInt() ?? 0;
      }
      throw Exception(
        response.data['error']?['message'] ?? 'Failed to load unread count.',
      );
    } on DioException catch (e) {
      throw Exception(extractDioErrorMessage(e, 'Failed to load unread count.'));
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
      if (response.data is Map && response.data['success'] == true) {
        return true;
      }
      throw Exception(
        response.data['error']?['message'] ?? 'Failed to update notification.',
      );
    } on DioException catch (e) {
      throw Exception(extractDioErrorMessage(e, 'Failed to update notification.'));
    }
  }

  @override
  Future<int> markAllAsRead() async {
    if (AppConfig.useMockData) {
      return 0;
    }

    try {
      final response = await apiClient.dio.post(ApiEndpoints.markAllNotificationsRead);
      if (response.data is Map && response.data['success'] == true) {
        return (response.data['data']?['unreadCount'] as num?)?.toInt() ?? 0;
      }
      throw Exception(
        response.data['error']?['message'] ?? 'Failed to mark notifications as read.',
      );
    } on DioException catch (e) {
      throw Exception(extractDioErrorMessage(e, 'Failed to mark notifications as read.'));
    }
  }
}
