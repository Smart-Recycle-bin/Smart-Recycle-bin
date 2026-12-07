import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';
import '../../../../core/constants/app_colors.dart';
import '../../../../core/constants/app_typography.dart';
import '../../../../core/utils/provider_helpers.dart';
import '../../../auth/presentation/viewmodels/auth_viewmodel.dart';
import '../../../collector_bins/presentation/views/collector_bin_details_view.dart';
import '../../../profile/presentation/viewmodels/profile_viewmodel.dart';
import '../../domain/entities/notification_entity.dart';
import '../viewmodels/notifications_viewmodel.dart';

class NotificationsView extends StatefulWidget {
  final bool isInsideShell;

  const NotificationsView({super.key, this.isInsideShell = false});

  @override
  State<NotificationsView> createState() => _NotificationsViewState();
}

class _NotificationsViewState extends State<NotificationsView> {
  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      context.read<NotificationsViewModel>().fetchNotifications();
    });
  }

  @override
  Widget build(BuildContext context) {
    final vm = context.watch<NotificationsViewModel>();
    final authRole = context.maybeWatch<AuthViewModel>()?.currentUser?.role;
    final profileRole = context.maybeWatch<ProfileViewModel>()?.user?.role;
    final isCollector =
        (profileRole ?? authRole ?? '').toUpperCase() == 'OPS_COLLECTOR';

    return Scaffold(
      backgroundColor: AppColors.backgroundLight,
      appBar: AppBar(
        automaticallyImplyLeading: !widget.isInsideShell,
        title: Row(
          children: [
            Flexible(
              child: Text(
                'Notifications',
                overflow: TextOverflow.ellipsis,
                style: AppTypography.titlePlex.copyWith(fontSize: 19),
              ),
            ),
            if (vm.unreadCount > 0) ...[
              const SizedBox(width: 6),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 3),
                decoration: BoxDecoration(
                  color: AppColors.danger.withAlpha(26),
                  borderRadius: BorderRadius.circular(12),
                ),
                child: Text(
                  '${vm.unreadCount} unread',
                  style: AppTypography.badgeText.copyWith(
                    color: AppColors.danger,
                    fontSize: 11,
                  ),
                ),
              ),
            ],
          ],
        ),
        actions: [
          if (vm.unreadCount > 0)
            TextButton(
              style: TextButton.styleFrom(
                padding: const EdgeInsets.symmetric(horizontal: 8),
                minimumSize: Size.zero,
                tapTargetSize: MaterialTapTargetSize.shrinkWrap,
              ),
              onPressed: vm.isMarkingAll
                  ? null
                  : () async {
                      await vm.markAllAsRead();
                    },
              child: Text(
                vm.isMarkingAll ? 'Marking...' : 'Mark all read',
                style: AppTypography.badgeText.copyWith(
                  color: AppColors.deepForest,
                  fontSize: 12,
                ),
              ),
            ),
          IconButton(
            icon: const Icon(Icons.refresh_rounded, color: AppColors.deepForest),
            tooltip: 'Refresh notifications',
            onPressed: vm.isLoading ? null : vm.fetchNotifications,
          ),
        ],
      ),
      body: RefreshIndicator(
        color: AppColors.primaryGreen,
        onRefresh: vm.fetchNotifications,
        child: vm.isLoading && vm.notifications.isEmpty
            ? const Center(
                child: CircularProgressIndicator(color: AppColors.primaryGreen),
              )
            : vm.notifications.isEmpty
                ? ListView(
                    physics: const AlwaysScrollableScrollPhysics(),
                    children: [
                      const SizedBox(height: 120),
                      Icon(
                        Icons.notifications_none_rounded,
                        size: 56,
                        color: AppColors.textMuted,
                      ),
                      const SizedBox(height: 12),
                      Center(
                        child: Text(
                          vm.errorMessage ?? 'No notifications yet.',
                          style: AppTypography.bodyMedium,
                        ),
                      ),
                    ],
                  )
                : ListView.separated(
                    physics: const AlwaysScrollableScrollPhysics(),
                    padding: const EdgeInsets.fromLTRB(18, 10, 18, 28),
                    itemCount: vm.notifications.length + (vm.hasMore ? 1 : 0),
                    separatorBuilder: (_, _) => const SizedBox(height: 10),
                    itemBuilder: (context, index) {
                      if (index == vm.notifications.length) {
                        return Padding(
                          padding: const EdgeInsets.symmetric(vertical: 8),
                          child: Center(
                            child: OutlinedButton(
                              onPressed: vm.isLoadingMore ? null : vm.loadMore,
                              child: Text(
                                vm.isLoadingMore ? 'Loading...' : 'Load older',
                              ),
                            ),
                          ),
                        );
                      }

                      final item = vm.notifications[index];
                      return _NotificationCard(
                        item: item,
                        onTap: () async {
                          if (!item.isRead) {
                            await vm.markAsRead(item.notificationId);
                          }
                          if (!context.mounted) return;
                          if (isCollector &&
                              item.resourceType?.toUpperCase() == 'SMART_BIN' &&
                              item.resourceId != null &&
                              item.resourceId!.isNotEmpty) {
                            Navigator.of(context).push(
                              MaterialPageRoute(
                                builder: (_) => CollectorBinDetailsView(
                                  binId: item.resourceId!,
                                ),
                              ),
                            );
                          }
                        },
                      );
                    },
                  ),
      ),
    );
  }
}

class _NotificationCard extends StatelessWidget {
  final NotificationEntity item;
  final VoidCallback onTap;

  const _NotificationCard({required this.item, required this.onTap});

  @override
  Widget build(BuildContext context) {
    final normalizedType = item.type.toLowerCase();
    final Color iconColor;
    final IconData iconData;
    if (normalizedType.contains('alert') ||
        normalizedType.contains('danger') ||
        normalizedType.contains('overflow')) {
      iconColor = AppColors.danger;
      iconData = Icons.warning_amber_rounded;
    } else if (normalizedType.contains('warn')) {
      iconColor = AppColors.warning;
      iconData = Icons.notifications_active_rounded;
    } else {
      iconColor = AppColors.primaryGreen;
      iconData = Icons.notifications_rounded;
    }

    final timeLabel = DateFormat('MMM d, HH:mm').format(item.createdAt.toLocal());

    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(18),
      child: Container(
        padding: const EdgeInsets.all(14),
        decoration: BoxDecoration(
          color: item.isRead ? Colors.white : const Color(0xFFECFDF5),
          borderRadius: BorderRadius.circular(18),
          border: Border.all(
            color: item.isRead
                ? const Color(0xFFE2E8F0)
                : AppColors.primaryGreen.withAlpha(90),
          ),
        ),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(
              width: 40,
              height: 40,
              decoration: BoxDecoration(
                color: iconColor.withAlpha(24),
                shape: BoxShape.circle,
              ),
              child: Icon(iconData, color: iconColor, size: 20),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Expanded(
                        child: Text(
                          item.title,
                          style: AppTypography.titlePlex.copyWith(
                            fontSize: 15,
                            fontWeight: item.isRead ? FontWeight.w600 : FontWeight.w800,
                            color: AppColors.darkSlate,
                          ),
                        ),
                      ),
                      if (!item.isRead)
                        Container(
                          width: 9,
                          height: 9,
                          decoration: const BoxDecoration(
                            color: AppColors.primaryGreen,
                            shape: BoxShape.circle,
                          ),
                        ),
                    ],
                  ),
                  if (item.message.isNotEmpty) ...[
                    const SizedBox(height: 4),
                    Text(
                      item.message,
                      style: AppTypography.bodyPlex.copyWith(
                        fontSize: 13.5,
                        color: AppColors.textPrimary,
                      ),
                    ),
                  ],
                  const SizedBox(height: 6),
                  Text(
                    timeLabel,
                    style: AppTypography.badgeText.copyWith(
                      fontSize: 11,
                      color: AppColors.textSecondary,
                    ),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}
