import '../../../../core/utils/result.dart';
import '../entities/notification_entity.dart';

abstract class NotificationsRepository {
  Future<Result<List<NotificationEntity>>> getNotifications({
    int page = 1,
    int pageSize = 20,
  });

  Future<Result<int>> getUnreadCount();

  Future<Result<bool>> markAsRead(int notificationId);

  Future<Result<int>> markAllAsRead();
}
