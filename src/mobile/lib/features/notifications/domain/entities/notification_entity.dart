class NotificationEntity {
  final int notificationId;
  final String title;
  final String message;
  final String type;
  final String? resourceType;
  final String? resourceId;
  final DateTime createdAt;
  final DateTime? expiresAt;
  final bool isRead;
  final DateTime? readAt;

  const NotificationEntity({
    required this.notificationId,
    required this.title,
    required this.message,
    required this.type,
    this.resourceType,
    this.resourceId,
    required this.createdAt,
    this.expiresAt,
    required this.isRead,
    this.readAt,
  });

  NotificationEntity copyWith({
    bool? isRead,
    DateTime? readAt,
  }) {
    return NotificationEntity(
      notificationId: notificationId,
      title: title,
      message: message,
      type: type,
      resourceType: resourceType,
      resourceId: resourceId,
      createdAt: createdAt,
      expiresAt: expiresAt,
      isRead: isRead ?? this.isRead,
      readAt: readAt ?? this.readAt,
    );
  }
}
