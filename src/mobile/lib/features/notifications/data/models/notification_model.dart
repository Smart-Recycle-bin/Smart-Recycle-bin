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
    final rawId = json['notificationId'];
    final id = rawId is int ? rawId : int.tryParse(rawId?.toString() ?? '') ?? 0;

    return NotificationModel(
      notificationId: id,
      title: json['title']?.toString() ?? '',
      message: json['message']?.toString() ?? '',
      type: json['type']?.toString() ?? 'info',
      resourceType: json['resourceType']?.toString(),
      resourceId: json['resourceId']?.toString(),
      createdAt: DateTime.tryParse(json['createdAt']?.toString() ?? '') ??
          DateTime.now(),
      expiresAt: json['expiresAt'] != null
          ? DateTime.tryParse(json['expiresAt'].toString())
          : null,
      isRead: json['isRead'] == true,
      readAt: json['readAt'] != null
          ? DateTime.tryParse(json['readAt'].toString())
          : null,
    );
  }
}
