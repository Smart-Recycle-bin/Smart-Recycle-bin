import 'package:flutter/foundation.dart';
import '../../domain/entities/notification_entity.dart';
import '../../domain/repositories/notifications_repository.dart';

class NotificationsViewModel extends ChangeNotifier {
  final NotificationsRepository notificationsRepository;

  NotificationsViewModel({required this.notificationsRepository});

  static const int _pageSize = 20;

  List<NotificationEntity> _notifications = [];
  int _unreadCount = 0;
  int _currentPage = 1;
  bool _hasMore = true;
  bool _isLoading = false;
  bool _isLoadingMore = false;
  String? _errorMessage;

  List<NotificationEntity> get notifications => _notifications;
  int get unreadCount => _unreadCount;
  bool get hasMore => _hasMore;
  bool get isLoading => _isLoading;
  bool get isLoadingMore => _isLoadingMore;
  String? get errorMessage => _errorMessage;

  Future<void> fetchUnreadCount() async {
    final result = await notificationsRepository.getUnreadCount();
    result.when(
      onSuccess: (count) {
        _unreadCount = count;
        notifyListeners();
      },
      onFailure: (_) {},
    );
  }

  Future<void> fetchNotifications({bool refresh = true}) async {
    if (refresh) {
      _isLoading = true;
      _errorMessage = null;
      _currentPage = 1;
      _hasMore = true;
      notifyListeners();
    } else {
      if (_isLoading || _isLoadingMore || !_hasMore) return;
      _isLoadingMore = true;
      notifyListeners();
    }

    final pageToFetch = refresh ? 1 : _currentPage + 1;
    final result = await notificationsRepository.getNotifications(
      page: pageToFetch,
      pageSize: _pageSize,
    );

    result.when(
      onSuccess: (items) {
        if (refresh) {
          _notifications = items;
        } else {
          _notifications = [..._notifications, ...items];
        }
        _currentPage = pageToFetch;
        _hasMore = items.length >= _pageSize;
        _errorMessage = null;
      },
      onFailure: (error) {
        if (refresh) {
          _errorMessage = error;
        }
      },
    );

    _isLoading = false;
    _isLoadingMore = false;
    notifyListeners();

    if (refresh) {
      await fetchUnreadCount();
    }
  }

  Future<void> markAsRead(int notificationId) async {
    final index = _notifications.indexWhere(
      (n) => n.notificationId == notificationId,
    );
    if (index == -1 || _notifications[index].isRead) return;

    final previous = _notifications[index];
    _notifications[index] = previous.copyWith(
      isRead: true,
      readAt: DateTime.now(),
    );
    if (_unreadCount > 0) {
      _unreadCount--;
    }
    notifyListeners();

    final result = await notificationsRepository.markAsRead(notificationId);
    result.when(
      onSuccess: (_) {},
      onFailure: (_) {
        // Revert if backend call fails
        _notifications[index] = previous;
        _unreadCount++;
        notifyListeners();
      },
    );
  }
}
