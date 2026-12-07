import 'package:flutter/foundation.dart';
import '../../../../core/utils/result.dart';
import '../../domain/entities/notification_entity.dart';
import '../../domain/repositories/notifications_repository.dart';

class NotificationsViewModel extends ChangeNotifier {
  static const int _pageSize = 20;

  final NotificationsRepository notificationsRepository;

  NotificationsViewModel({required this.notificationsRepository});

  List<NotificationEntity> _notifications = [];
  int _unreadCount = 0;
  int _currentPage = 1;
  bool _hasMore = true;
  bool _isLoading = false;
  bool _isLoadingMore = false;
  bool _isMarkingAll = false;
  String? _errorMessage;

  List<NotificationEntity> get notifications => _notifications;
  int get unreadCount => _unreadCount;
  bool get hasMore => _hasMore;
  bool get isLoading => _isLoading;
  bool get isLoadingMore => _isLoadingMore;
  bool get isMarkingAll => _isMarkingAll;
  String? get errorMessage => _errorMessage;

  Future<void> fetchUnreadCount() async {
    final Result<int> result = await notificationsRepository.getUnreadCount();
    result.when(
      onSuccess: (count) {
        _unreadCount = count;
        notifyListeners();
      },
      onFailure: (_) {},
    );
  }

  Future<void> fetchNotifications() async {
    _isLoading = true;
    _errorMessage = null;
    _currentPage = 1;
    notifyListeners();

    final results = await Future.wait([
      notificationsRepository.getNotifications(page: 1, pageSize: _pageSize),
      notificationsRepository.getUnreadCount(),
    ]);

    _isLoading = false;
    final listResult = results[0] as Result<List<NotificationEntity>>;
    final countResult = results[1] as Result<int>;

    listResult.when(
      onSuccess: (items) {
        _notifications = items;
        _hasMore = items.length >= _pageSize;
      },
      onFailure: (error) {
        _errorMessage = error;
      },
    );

    countResult.when(
      onSuccess: (count) => _unreadCount = count,
      onFailure: (_) {
        _unreadCount = _notifications.where((n) => !n.isRead).length;
      },
    );

    notifyListeners();
  }

  Future<void> loadMore() async {
    if (_isLoadingMore || _isLoading || !_hasMore) return;

    _isLoadingMore = true;
    notifyListeners();

    final nextPage = _currentPage + 1;
    final result = await notificationsRepository.getNotifications(
      page: nextPage,
      pageSize: _pageSize,
    );

    _isLoadingMore = false;
    result.when(
      onSuccess: (items) {
        _currentPage = nextPage;
        _notifications = [..._notifications, ...items];
        _hasMore = items.length >= _pageSize;
      },
      onFailure: (error) {
        _errorMessage = error;
      },
    );
    notifyListeners();
  }

  Future<bool> markAsRead(int notificationId) async {
    final index = _notifications.indexWhere((n) => n.notificationId == notificationId);
    if (index == -1) return false;
    final target = _notifications[index];
    if (target.isRead) return true;

    final result = await notificationsRepository.markAsRead(notificationId);
    return result.when(
      onSuccess: (_) {
        final updated = List<NotificationEntity>.from(_notifications);
        updated[index] = target.copyWith(isRead: true, readAt: DateTime.now());
        _notifications = updated;
        if (_unreadCount > 0) _unreadCount -= 1;
        notifyListeners();
        return true;
      },
      onFailure: (error) {
        _errorMessage = error;
        notifyListeners();
        return false;
      },
    );
  }

  Future<bool> markAllAsRead() async {
    if (_isMarkingAll) return false;
    _isMarkingAll = true;
    notifyListeners();

    final result = await notificationsRepository.markAllAsRead();
    _isMarkingAll = false;

    return result.when(
      onSuccess: (remainingUnread) {
        final now = DateTime.now();
        _notifications = _notifications
            .map((n) => n.isRead ? n : n.copyWith(isRead: true, readAt: now))
            .toList();
        _unreadCount = remainingUnread;
        notifyListeners();
        return true;
      },
      onFailure: (error) {
        _errorMessage = error;
        notifyListeners();
        return false;
      },
    );
  }

  void clear() {
    _notifications = [];
    _unreadCount = 0;
    _currentPage = 1;
    _hasMore = true;
    _errorMessage = null;
    notifyListeners();
  }
}
