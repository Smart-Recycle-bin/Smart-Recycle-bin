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
  final _scrollController = ScrollController();

  @override
  void initState() {
    super.initState();
    _scrollController.addListener(_onScroll);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      context.read<NotificationsViewModel>().fetchNotifications(refresh: true);
    });
  }

  @override
  void dispose() {
    _scrollController.dispose();
    super.dispose();
  }

  void _onScroll() {
    if (!_scrollController.hasClients) return;
    final maxScroll = _scrollController.position.maxScrollExtent;
    final currentScroll = _scrollController.position.pixels;
    if (currentScroll >= maxScroll - 160) {
      context.read<NotificationsViewModel>().fetchNotifications(refresh: false);
    }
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
        backgroundColor: AppColors.backgroundLight,
        elevation: 0,
        automaticallyImplyLeading: !widget.isInsideShell,
        titleSpacing: widget.isInsideShell ? 16 : 0,
        leading: widget.isInsideShell
            ? null
            : IconButton(
                icon: const Icon(
                  Icons.arrow_back_ios_new_rounded,
                  color: AppColors.deepForest,
                  size: 20,
                ),
                onPressed: () => Navigator.of(context).pop(),
              ),
        centerTitle: false,
        title: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Flexible(
              child: Text(
                'Notifications',
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: AppTypography.titlePlex.copyWith(
                  fontSize: 19,
                  fontWeight: FontWeight.w700,
                  color: AppColors.deepForest,
                ),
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
            onPressed:
                vm.isLoading ? null : () => vm.fetchNotifications(refresh: true),
          ),
        ],
      ),
      body: _buildBody(context, vm, isCollector),
    );
  }

  Widget _buildBody(
    BuildContext context,
    NotificationsViewModel vm,
    bool isCollector,
  ) {
    if (vm.isLoading && vm.notifications.isEmpty) {
      return const Center(
        child: CircularProgressIndicator(color: AppColors.primaryGreen),
      );
    }

    if (vm.errorMessage != null && vm.notifications.isEmpty) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 28),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(
                Icons.error_outline_rounded,
                size: 48,
                color: AppColors.danger,
              ),
              const SizedBox(height: 12),
              Text(
                vm.errorMessage!,
                textAlign: TextAlign.center,
                style: AppTypography.bodyPlex.copyWith(
                  color: AppColors.textSecondary,
                ),
              ),
              const SizedBox(height: 16),
              ElevatedButton(
                style: ElevatedButton.styleFrom(
                  backgroundColor: AppColors.primaryGreen,
                  foregroundColor: Colors.white,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(20),
                  ),
                ),
                onPressed: () => vm.fetchNotifications(refresh: true),
                child: const Text('Retry'),
              ),
            ],
          ),
        ),
      );
    }

    return RefreshIndicator(
      color: AppColors.primaryGreen,
      onRefresh: () => vm.fetchNotifications(refresh: true),
      child: vm.notifications.isEmpty
          ? ListView(
              physics: const AlwaysScrollableScrollPhysics(),
              children: [
                const SizedBox(height: 120),
                const Icon(
                  Icons.notifications_none_rounded,
                  size: 56,
                  color: AppColors.textMuted,
                ),
                const SizedBox(height: 12),
                Center(
                  child: Text(
                    'No notifications yet.',
                    style: AppTypography.bodyMedium,
                  ),
                ),
              ],
            )
          : ListView.separated(
              controller: _scrollController,
              physics: const AlwaysScrollableScrollPhysics(),
              padding: const EdgeInsets.fromLTRB(18, 10, 18, 28),
              itemCount: vm.notifications.length + (vm.hasMore ? 1 : 0),
              separatorBuilder: (_, _) => const SizedBox(height: 10),
              itemBuilder: (context, index) {
                if (index >= vm.notifications.length) {
                  return Padding(
                    padding: const EdgeInsets.symmetric(vertical: 8),
                    child: Center(
                      child: vm.isLoadingMore
                          ? const CircularProgressIndicator(
                              color: AppColors.primaryGreen,
                              strokeWidth: 2.5,
                            )
                          : OutlinedButton(
                              onPressed: vm.loadMore,
                              child: const Text('Load older'),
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
    );
  }
}

class _NotificationCard extends StatelessWidget {
  final NotificationEntity item;
  final VoidCallback onTap;

  const _NotificationCard({required this.item, required this.onTap});

  String _formatDate(DateTime dt) {
    final local = dt.toLocal();
    final diff = DateTime.now().difference(local);

    if (diff.inMinutes < 1) return 'Just now';
    if (diff.inMinutes < 60) return '${diff.inMinutes}m ago';
    if (diff.inHours < 24) return '${diff.inHours}h ago';
    if (diff.inDays < 7) return '${diff.inDays}d ago';
    return DateFormat('MMM d, y · h:mm a').format(local);
  }

  (IconData, Color) _visualsFor(NotificationEntity notification) {
    final normalizedType = notification.type.toLowerCase();
    if (normalizedType.contains('danger') ||
        normalizedType.contains('overflow') ||
        normalizedType.contains('alert')) {
      return (Icons.warning_amber_rounded, AppColors.danger);
    }
    if (normalizedType.contains('warn')) {
      return (Icons.notifications_active_rounded, AppColors.warning);
    }
    if (normalizedType.contains('reward') || normalizedType.contains('points')) {
      return (Icons.stars_rounded, AppColors.primaryGreen);
    }
    if (normalizedType.contains('survey')) {
      return (Icons.assignment_turned_in_outlined, AppColors.primaryGreen);
    }
    return (Icons.notifications_rounded, AppColors.primaryGreen);
  }

  @override
  Widget build(BuildContext context) {
    final (iconData, iconColor) = _visualsFor(item);
    final isUnread = !item.isRead;
    final timeLabel = _formatDate(item.createdAt);

    return Material(
      color: isUnread ? const Color(0xFFECFDF5) : Colors.white,
      borderRadius: BorderRadius.circular(18),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(18),
        child: Container(
          padding: const EdgeInsets.all(14),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(18),
            border: Border.all(
              color: isUnread
                  ? AppColors.primaryGreen.withAlpha(90)
                  : const Color(0xFFE2E8F0),
            ),
            boxShadow: [
              BoxShadow(
                color: Colors.black.withAlpha(6),
                blurRadius: 8,
                offset: const Offset(0, 2),
              ),
            ],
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
                              fontWeight:
                                  isUnread ? FontWeight.w800 : FontWeight.w600,
                              color: AppColors.darkSlate,
                            ),
                          ),
                        ),
                        if (isUnread)
                          Container(
                            width: 9,
                            height: 9,
                            margin: const EdgeInsets.only(left: 6),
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
                          height: 1.35,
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
      ),
    );
  }
}
