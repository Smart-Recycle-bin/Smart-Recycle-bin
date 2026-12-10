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
    int? notificationId,
    String? title,
    String? message,
    String? type,
    String? resourceType,
    String? resourceId,
    DateTime? createdAt,
    DateTime? expiresAt,
    bool? isRead,
    DateTime? readAt,
  }) {
    return NotificationEntity(
      notificationId: notificationId ?? this.notificationId,
      title: title ?? this.title,
      message: message ?? this.message,
      type: type ?? this.type,
      resourceType: resourceType ?? this.resourceType,
      resourceId: resourceId ?? this.resourceId,
      createdAt: createdAt ?? this.createdAt,
      expiresAt: expiresAt ?? this.expiresAt,
      isRead: isRead ?? this.isRead,
      readAt: readAt ?? this.readAt,
    );
  }
}
