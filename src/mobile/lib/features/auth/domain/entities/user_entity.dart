class UserEntity {
  final String userId;
  final String email;
  final String displayName;
  final String role;
  final String? phoneNumber;
  final String? profilePhotoUrl;
  final String? district;
  final int points;

  const UserEntity({
    required this.userId,
    required this.email,
    required this.displayName,
    required this.role,
    this.phoneNumber,
    this.profilePhotoUrl,
    this.district,
    this.points = 1420,
  });

  bool get isCollector => role.toUpperCase() == 'OPS_COLLECTOR';
}
