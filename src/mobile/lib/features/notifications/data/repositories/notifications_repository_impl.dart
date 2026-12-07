import '../../../../core/utils/result.dart';
import '../../domain/entities/notification_entity.dart';
import '../../domain/repositories/notifications_repository.dart';
import '../datasources/notifications_remote_data_source.dart';

class NotificationsRepositoryImpl implements NotificationsRepository {
  final NotificationsRemoteDataSource remoteDataSource;

  NotificationsRepositoryImpl({required this.remoteDataSource});

  @override
  Future<Result<List<NotificationEntity>>> getNotifications({
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final items = await remoteDataSource.getNotifications(
        page: page,
        pageSize: pageSize,
      );
      return Result.success(items);
    } catch (e) {
      return Result.failure(e.toString().replaceFirst('Exception: ', ''));
    }
  }

  @override
  Future<Result<int>> getUnreadCount() async {
    try {
      final count = await remoteDataSource.getUnreadCount();
      return Result.success(count);
    } catch (e) {
      return Result.failure(e.toString().replaceFirst('Exception: ', ''));
    }
  }

  @override
  Future<Result<bool>> markAsRead(int notificationId) async {
    try {
      final ok = await remoteDataSource.markAsRead(notificationId);
      return Result.success(ok);
    } catch (e) {
      return Result.failure(e.toString().replaceFirst('Exception: ', ''));
    }
  }

  @override
  Future<Result<int>> markAllAsRead() async {
    try {
      final unread = await remoteDataSource.markAllAsRead();
      return Result.success(unread);
    } catch (e) {
      return Result.failure(e.toString().replaceFirst('Exception: ', ''));
    }
  }
}
