import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';
import '../../../../core/constants/app_colors.dart';
import '../../../../core/constants/app_typography.dart';
import '../../../../core/utils/provider_helpers.dart';
import '../../../notifications/presentation/viewmodels/notifications_viewmodel.dart';
import '../../../notifications/presentation/views/notifications_view.dart';
import '../../domain/entities/collector_bin_entity.dart';
import '../viewmodels/collector_bins_viewmodel.dart';
import '../views/collector_bin_details_view.dart';

Color collectorBinAccentColor(CollectorBinEntity bin) {
  if (bin.isOverflow) return AppColors.danger;
  if (bin.isCloseToFill) return AppColors.warning;
  if (bin.isOffline) return AppColors.textSecondary;
  return AppColors.primaryGreen;
}

String formatCollectorDateTime(DateTime? dt, {String emptyLabel = 'Not recorded'}) {
  if (dt == null) return emptyLabel;
  return DateFormat('MMM d, HH:mm').format(dt.toLocal());
}

String formatPredictedEta(DateTime? predictedFullAt) {
  if (predictedFullAt == null) return 'Unknown';
  final diff = predictedFullAt.difference(DateTime.now());
  if (diff.isNegative || diff.inMinutes < 15) return 'Full soon';
  if (diff.inHours < 1) return '~${diff.inMinutes}m left';
  if (diff.inHours < 24) return '~${diff.inHours}h left';
  return '~${diff.inDays}d ${diff.inHours % 24}h left';
}

class CollectorStatusBadge extends StatelessWidget {
  final CollectorBinEntity bin;
  final bool compact;

  const CollectorStatusBadge({
    super.key,
    required this.bin,
    this.compact = false,
  });

  @override
  Widget build(BuildContext context) {
    final color = collectorBinAccentColor(bin);
    final label = bin.isOverflow
        ? 'OVERFLOW'
        : bin.isCloseToFill
            ? 'CLOSE TO FILL'
            : bin.isOffline
                ? 'OFFLINE'
                : 'NORMAL';

    return Container(
      padding: EdgeInsets.symmetric(
        horizontal: compact ? 8 : 10,
        vertical: compact ? 3 : 5,
      ),
      decoration: BoxDecoration(
        color: color.withAlpha(26),
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: color.withAlpha(90)),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(
            bin.isOverflow
                ? Icons.warning_amber_rounded
                : bin.isCloseToFill
                    ? Icons.notifications_active_rounded
                    : bin.isOffline
                        ? Icons.cloud_off_rounded
                        : Icons.check_circle_outline_rounded,
            size: compact ? 12 : 14,
            color: color,
          ),
          const SizedBox(width: 4),
          Text(
            label,
            style: AppTypography.badgeText.copyWith(
              color: color,
              fontSize: compact ? 10 : 11,
              fontWeight: FontWeight.w800,
              letterSpacing: 0.3,
            ),
          ),
        ],
      ),
    );
  }
}

class CollectorFillBar extends StatelessWidget {
  final CollectorBinEntity bin;
  final bool showLabels;

  const CollectorFillBar({
    super.key,
    required this.bin,
    this.showLabels = true,
  });

  @override
  Widget build(BuildContext context) {
    final color = collectorBinAccentColor(bin);
    final ratio = (bin.fillLevel / 100.0).clamp(0.0, 1.0);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        if (showLabels) ...[
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(
                'Fill level: ${bin.fillPercentRounded}%',
                style: AppTypography.badgeText.copyWith(
                  color: AppColors.darkSlate,
                  fontWeight: FontWeight.w700,
                  fontSize: 13,
                ),
              ),
              Text(
                bin.predictedFullAt != null
                    ? formatPredictedEta(bin.predictedFullAt)
                    : bin.statusLabel,
                style: AppTypography.badgeText.copyWith(
                  color: color,
                  fontWeight: FontWeight.w700,
                  fontSize: 12,
                ),
              ),
            ],
          ),
          const SizedBox(height: 6),
        ],
        ClipRRect(
          borderRadius: BorderRadius.circular(8),
          child: LinearProgressIndicator(
            value: ratio,
            minHeight: 8,
            backgroundColor: const Color(0xFFE2E8F0),
            valueColor: AlwaysStoppedAnimation<Color>(color),
          ),
        ),
      ],
    );
  }
}

class NotificationBellButton extends StatelessWidget {
  final Color iconColor;
  final Color backgroundColor;

  const NotificationBellButton({
    super.key,
    this.iconColor = AppColors.deepForest,
    this.backgroundColor = Colors.white,
  });

  @override
  Widget build(BuildContext context) {
    final unread = context.maybeWatch<NotificationsViewModel>()?.unreadCount ?? 0;

    return Stack(
      clipBehavior: Clip.none,
      children: [
        Container(
          width: 40,
          height: 40,
          decoration: BoxDecoration(
            color: backgroundColor,
            shape: BoxShape.circle,
            boxShadow: [
              BoxShadow(
                color: Colors.black.withAlpha(20),
                blurRadius: 8,
                offset: const Offset(0, 3),
              ),
            ],
          ),
          child: IconButton(
            icon: Icon(Icons.notifications_outlined, color: iconColor, size: 22),
            tooltip: 'Notifications',
            padding: EdgeInsets.zero,
            onPressed: () {
              Navigator.of(context).push(
                MaterialPageRoute(builder: (_) => const NotificationsView()),
              );
            },
          ),
        ),
        if (unread > 0)
          Positioned(
            right: -2,
            top: -2,
            child: IgnorePointer(
              child: Container(
                padding: const EdgeInsets.symmetric(horizontal: 5, vertical: 2),
                constraints: const BoxConstraints(minWidth: 18, minHeight: 18),
                decoration: BoxDecoration(
                  color: AppColors.danger,
                  borderRadius: BorderRadius.circular(10),
                  border: Border.all(color: Colors.white, width: 1.5),
                ),
                child: Text(
                  unread > 99 ? '99+' : '$unread',
                  textAlign: TextAlign.center,
                  style: const TextStyle(
                    color: Colors.white,
                    fontSize: 10,
                    fontWeight: FontWeight.w800,
                    height: 1.0,
                  ),
                ),
              ),
            ),
          ),
      ],
    );
  }
}

Future<bool> confirmAndServiceBin(
  BuildContext context,
  CollectorBinEntity bin,
) async {
  final confirmed = await showDialog<bool>(
    context: context,
    builder: (ctx) => AlertDialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(20)),
      title: Text('Mark ${bin.name} as serviced?', style: AppTypography.titlePlex),
      content: Text(
        'This records a service completion at ${bin.fillPercentRounded}% fill level and resets the bin to Available (0%).',
        style: AppTypography.bodyPlex,
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(ctx).pop(false),
          child: const Text('Cancel'),
        ),
        ElevatedButton(
          style: ElevatedButton.styleFrom(
            minimumSize: const Size(120, 44),
            backgroundColor: AppColors.deepForest,
          ),
          onPressed: () => Navigator.of(ctx).pop(true),
          child: const Text('Mark Serviced'),
        ),
      ],
    ),
  );

  if (confirmed != true || !context.mounted) return false;

  final vm = context.read<CollectorBinsViewModel>();
  final ok = await vm.serviceBin(bin.binId);
  if (!context.mounted) return ok;

  ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(
      SnackBar(
        content: Text(
          ok
              ? '${bin.name} marked as serviced and reset to 0%.'
              : (vm.errorMessage ?? 'Could not mark bin as serviced.'),
        ),
        backgroundColor: ok ? AppColors.primaryGreen : AppColors.danger,
      ),
    );
  return ok;
}

void showCollectorBinDataSheet(
  BuildContext context,
  CollectorBinEntity initialBin,
) {
  final vm = context.read<CollectorBinsViewModel>();
  vm.fetchBinDetails(initialBin.binId);

  showModalBottomSheet(
    context: context,
    isScrollControlled: true,
    backgroundColor: Colors.transparent,
    builder: (_) => _CollectorBinQuickDataSheet(binId: initialBin.binId),
  );
}

class _CollectorBinQuickDataSheet extends StatelessWidget {
  final String binId;

  const _CollectorBinQuickDataSheet({required this.binId});

  @override
  Widget build(BuildContext context) {
    final vm = context.watch<CollectorBinsViewModel>();
    final bin = vm.bins.where((b) => b.binId == binId).firstOrNull ?? vm.selectedBin;
    if (bin == null) return const SizedBox.shrink();

    final accent = collectorBinAccentColor(bin);
    final isServicing = vm.isServicingBin(bin.binId);

    return Container(
      constraints: BoxConstraints(
        maxHeight: MediaQuery.of(context).size.height * 0.85,
      ),
      decoration: const BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.vertical(top: Radius.circular(28)),
      ),
      padding: const EdgeInsets.fromLTRB(20, 12, 20, 24),
      child: SafeArea(
        top: false,
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Center(
                child: Container(
                  width: 44,
                  height: 4,
                  decoration: BoxDecoration(
                    color: const Color(0xFFCBD5E1),
                    borderRadius: BorderRadius.circular(4),
                  ),
                ),
              ),
              const SizedBox(height: 16),
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          bin.name,
                          style: AppTypography.headlineCairo.copyWith(
                            fontSize: 22,
                            color: AppColors.deepForest,
                          ),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          '${bin.locationLabel} • #${bin.binId}',
                          style: AppTypography.bodyMedium,
                        ),
                      ],
                    ),
                  ),
                  CollectorStatusBadge(bin: bin),
                ],
              ),
              const SizedBox(height: 16),
              Container(
                padding: const EdgeInsets.all(14),
                decoration: BoxDecoration(
                  color: accent.withAlpha(14),
                  borderRadius: BorderRadius.circular(18),
                  border: Border.all(color: accent.withAlpha(55)),
                ),
                child: Column(
                  children: [
                    CollectorFillBar(bin: bin),
                    const SizedBox(height: 12),
                    Row(
                      children: [
                        Expanded(
                          child: _QuickMetric(
                            label: 'Predicted Full',
                            value: formatCollectorDateTime(bin.predictedFullAt, emptyLabel: 'N/A'),
                          ),
                        ),
                        Expanded(
                          child: _QuickMetric(
                            label: 'Last Serviced',
                            value: formatCollectorDateTime(bin.lastServicedAt, emptyLabel: 'Never'),
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
              if (bin.compartments.isNotEmpty) ...[
                const SizedBox(height: 14),
                Text(
                  'COMPARTMENTS (ITEMS / 20)',
                  style: AppTypography.badgeText.copyWith(
                    color: AppColors.textSecondary,
                    letterSpacing: 0.8,
                    fontSize: 11,
                  ),
                ),
                const SizedBox(height: 8),
                CollectorCompartmentsSection(compartments: bin.compartments, compact: true),
              ],
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      icon: const Icon(Icons.info_outline_rounded, size: 19),
                      label: const Text('Full Details'),
                      onPressed: () {
                        Navigator.of(context).pop();
                        Navigator.of(context).push(
                          MaterialPageRoute(
                            builder: (_) => CollectorBinDetailsView(binId: bin.binId),
                          ),
                        );
                      },
                    ),
                  ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: ElevatedButton.icon(
                      style: ElevatedButton.styleFrom(
                        backgroundColor: AppColors.deepForest,
                        foregroundColor: Colors.white,
                      ),
                      icon: isServicing
                          ? const SizedBox(
                              width: 18,
                              height: 18,
                              child: CircularProgressIndicator(
                                color: Colors.white,
                                strokeWidth: 2,
                              ),
                            )
                          : const Icon(Icons.cleaning_services_rounded, size: 19),
                      label: Text(isServicing ? 'Saving...' : 'Mark Serviced'),
                      onPressed: isServicing
                          ? null
                          : () async {
                              final ok = await confirmAndServiceBin(context, bin);
                              if (ok && context.mounted) {
                                Navigator.of(context).pop();
                              }
                            },
                    ),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class CollectorCompartmentsSection extends StatelessWidget {
  final List<CollectorBinCompartment> compartments;
  final bool compact;

  const CollectorCompartmentsSection({
    super.key,
    required this.compartments,
    this.compact = false,
  });

  static Color _barColor(CollectorBinCompartment c) {
    if (c.isOverflow) return AppColors.danger;
    if (c.isCloseToFill) return AppColors.warning;
    return AppColors.primaryGreen;
  }

  static IconData _wasteIcon(String wasteType) {
    switch (wasteType.toUpperCase()) {
      case 'PLASTIC':
        return Icons.local_drink_rounded;
      case 'METAL':
        return Icons.settings_input_component_rounded;
      case 'PAPER':
        return Icons.description_rounded;
      case 'ORGANIC':
        return Icons.eco_rounded;
      case 'TRASH':
      default:
        return Icons.delete_outline_rounded;
    }
  }

  @override
  Widget build(BuildContext context) {
    if (compartments.isEmpty) {
      return Container(
        width: double.infinity,
        padding: const EdgeInsets.all(14),
        decoration: BoxDecoration(
          color: AppColors.backgroundLight,
          borderRadius: BorderRadius.circular(14),
        ),
        child: Text(
          'No dropped items recorded since the last servicing.',
          style: AppTypography.bodyMedium,
        ),
      );
    }

    return Column(
      children: [
        for (var i = 0; i < compartments.length; i++) ...[
          if (i > 0) SizedBox(height: compact ? 8 : 11),
          _CompartmentRow(compartment: compartments[i], compact: compact),
        ],
      ],
    );
  }
}

class _CompartmentRow extends StatelessWidget {
  final CollectorBinCompartment compartment;
  final bool compact;

  const _CompartmentRow({
    required this.compartment,
    required this.compact,
  });

  @override
  Widget build(BuildContext context) {
    final color = CollectorCompartmentsSection._barColor(compartment);
    final ratio = (compartment.fillLevel / 100.0).clamp(0.0, 1.0);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Icon(
              CollectorCompartmentsSection._wasteIcon(compartment.wasteType),
              size: compact ? 15 : 17,
              color: color,
            ),
            const SizedBox(width: 7),
            Expanded(
              child: Text(
                compartment.displayName,
                style: AppTypography.titlePlex.copyWith(
                  fontSize: compact ? 13 : 14,
                  fontWeight: FontWeight.w700,
                  color: AppColors.darkSlate,
                ),
              ),
            ),
            Text(
              '${compartment.itemCount}/${compartment.capacity}',
              style: AppTypography.bodyMedium.copyWith(
                fontSize: compact ? 12 : 12.5,
                color: AppColors.textSecondary,
                fontWeight: FontWeight.w600,
              ),
            ),
            const SizedBox(width: 8),
            SizedBox(
              width: 38,
              child: Text(
                '${compartment.fillPercentRounded}%',
                textAlign: TextAlign.end,
                style: AppTypography.badgeText.copyWith(
                  color: color,
                  fontWeight: FontWeight.w800,
                  fontSize: compact ? 12 : 12.5,
                ),
              ),
            ),
          ],
        ),
        const SizedBox(height: 5),
        ClipRRect(
          borderRadius: BorderRadius.circular(6),
          child: LinearProgressIndicator(
            value: ratio,
            minHeight: compact ? 5.5 : 7,
            backgroundColor: const Color(0xFFE2E8F0),
            valueColor: AlwaysStoppedAnimation<Color>(color),
          ),
        ),
      ],
    );
  }
}

class _QuickMetric extends StatelessWidget {
  final String label;
  final String value;

  const _QuickMetric({required this.label, required this.value});

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          label,
          style: AppTypography.badgeText.copyWith(
            color: AppColors.textSecondary,
            fontSize: 11,
          ),
        ),
        const SizedBox(height: 2),
        Text(
          value,
          style: AppTypography.titlePlex.copyWith(
            color: AppColors.darkSlate,
            fontSize: 13.5,
            fontWeight: FontWeight.w700,
          ),
        ),
      ],
    );
  }
}
