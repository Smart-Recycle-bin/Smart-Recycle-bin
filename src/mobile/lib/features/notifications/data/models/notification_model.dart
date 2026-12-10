import '../../domain/entities/notification_entity.dart';

class NotificationModel extends NotificationEntity {
  const NotificationModel({
    required super.notificationId,
    required super.title,
    required super.message,
    required super.type,
    super.resourceType,
    super.resourceId,
    required super.createdAt,
    super.expiresAt,
    required super.isRead,
    super.readAt,
  });

  factory NotificationModel.fromJson(Map<String, dynamic> json) {
    DateTime parseDate(dynamic value, {DateTime? fallback}) {
      if (value is String && value.isNotEmpty) {
        return DateTime.tryParse(value)?.toLocal() ?? (fallback ?? DateTime.now());
      }
      return fallback ?? DateTime.now();
    }

    DateTime? parseNullableDate(dynamic value) {
      if (value is String && value.isNotEmpty) {
        return DateTime.tryParse(value)?.toLocal();
      }
      return null;
    }

    return NotificationModel(
      notificationId: (json['notificationId'] as num?)?.toInt() ?? 0,
      title: json['title']?.toString() ?? 'Notification',
      message: json['message']?.toString() ?? '',
      type: json['type']?.toString() ?? 'info',
      resourceType: json['resourceType']?.toString(),
      resourceId: json['resourceId']?.toString(),
      createdAt: parseDate(json['createdAt']),
      expiresAt: parseNullableDate(json['expiresAt']),
      isRead: json['isRead'] == true,
      readAt: parseNullableDate(json['readAt']),
    );
  }
}
