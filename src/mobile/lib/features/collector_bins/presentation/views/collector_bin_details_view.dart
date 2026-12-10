import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../../core/constants/app_colors.dart';
import '../../../../core/constants/app_typography.dart';
import '../../domain/entities/collector_bin_entity.dart';
import '../viewmodels/collector_bins_viewmodel.dart';
import '../widgets/collector_bin_widgets.dart';

class CollectorBinDetailsView extends StatefulWidget {
  final String binId;

  const CollectorBinDetailsView({super.key, required this.binId});

  @override
  State<CollectorBinDetailsView> createState() => _CollectorBinDetailsViewState();
}

class _CollectorBinDetailsViewState extends State<CollectorBinDetailsView> {
  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      context.read<CollectorBinsViewModel>().fetchBinDetails(widget.binId);
    });
  }

  @override
  Widget build(BuildContext context) {
    final vm = context.watch<CollectorBinsViewModel>();
    final bin = vm.bins.where((b) => b.binId == widget.binId).firstOrNull;
    final isServicing = vm.isServicingBin(widget.binId);

    return Scaffold(
      backgroundColor: AppColors.backgroundLight,
      appBar: AppBar(
        title: Text(bin?.name ?? 'Bin #${widget.binId}', style: AppTypography.titlePlex),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh_rounded, color: AppColors.deepForest),
            tooltip: 'Refresh bin details',
            onPressed: vm.isRefreshingDetails
                ? null
                : () => vm.fetchBinDetails(widget.binId),
          ),
        ],
      ),
      body: bin == null
          ? Center(
              child: vm.isRefreshingDetails || vm.isLoading
                  ? const CircularProgressIndicator(color: AppColors.primaryGreen)
                  : Padding(
                      padding: const EdgeInsets.all(24),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Text(
                            vm.errorMessage ?? 'Assigned bin details could not be loaded.',
                            textAlign: TextAlign.center,
                            style: AppTypography.bodyPlex,
                          ),
                          const SizedBox(height: 12),
                          ElevatedButton(
                            onPressed: () => vm.fetchBinDetails(widget.binId),
                            child: const Text('Retry'),
                          ),
                        ],
                      ),
                    ),
            )
          : RefreshIndicator(
              color: AppColors.primaryGreen,
              onRefresh: () async {
                await vm.fetchBinDetails(widget.binId);
              },
              child: SingleChildScrollView(
                physics: const AlwaysScrollableScrollPhysics(),
                padding: const EdgeInsets.fromLTRB(20, 12, 20, 32),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    _HeroFillCard(bin: bin),
                    if (bin.needsAttention) ...[
                      const SizedBox(height: 14),
                      _AlertBanner(bin: bin),
                    ],
                    const SizedBox(height: 16),
                    Text(
                      'COMPARTMENTS (ITEMS / 20)',
                      style: AppTypography.badgeText.copyWith(
                        color: AppColors.textSecondary,
                        letterSpacing: 1.0,
                      ),
                    ),
                    const SizedBox(height: 8),
                    Container(
                      width: double.infinity,
                      padding: const EdgeInsets.all(16),
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(20),
                        boxShadow: [
                          BoxShadow(
                            color: Colors.black.withAlpha(6),
                            blurRadius: 8,
                            offset: const Offset(0, 2),
                          ),
                        ],
                      ),
                      child: CollectorCompartmentsSection(compartments: bin.compartments),
                    ),
                    const SizedBox(height: 16),
                    Text(
                      'BIN DETAILS',
                      style: AppTypography.badgeText.copyWith(
                        color: AppColors.textSecondary,
                        letterSpacing: 1.0,
                      ),
                    ),
                    const SizedBox(height: 8),
                    _MetricsCard(bin: bin),
                  ],
                ),
              ),
            ),
      bottomNavigationBar: bin == null
          ? null
          : Container(
              color: Colors.white,
              padding: const EdgeInsets.fromLTRB(18, 10, 18, 14),
              child: SafeArea(
                top: false,
                child: Row(
                  children: [
                    Expanded(
                      child: OutlinedButton.icon(
                        style: OutlinedButton.styleFrom(
                          minimumSize: const Size(0, 48),
                          padding: const EdgeInsets.symmetric(horizontal: 10),
                        ),
                        icon: const Icon(Icons.directions_rounded, size: 19),
                        label: const Text('Directions'),
                        onPressed: bin.hasCoordinates
                            ? () async {
                                vm.selectBin(bin, startNavigation: true);
                                final launched = await vm.openExternalNavigation(bin);
                                if (!launched && context.mounted) {
                                  ScaffoldMessenger.of(context).showSnackBar(
                                    const SnackBar(
                                      content: Text('Route updated on collector map.'),
                                    ),
                                  );
                                }
                              }
                            : null,
                      ),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: ElevatedButton.icon(
                        style: ElevatedButton.styleFrom(
                          backgroundColor: AppColors.deepForest,
                          foregroundColor: Colors.white,
                          minimumSize: const Size(0, 48),
                          padding: const EdgeInsets.symmetric(horizontal: 10),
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
                            : () => confirmAndServiceBin(context, bin),
                      ),
                    ),
                  ],
                ),
              ),
            ),
    );
  }
}

class _HeroFillCard extends StatelessWidget {
  final CollectorBinEntity bin;

  const _HeroFillCard({required this.bin});

  @override
  Widget build(BuildContext context) {
    final accent = collectorBinAccentColor(bin);

    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(24),
        boxShadow: [
          BoxShadow(
            color: Colors.black.withAlpha(10),
            blurRadius: 10,
            offset: const Offset(0, 3),
          ),
        ],
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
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
                      bin.locationLabel,
                      style: AppTypography.bodyMedium,
                    ),
                  ],
                ),
              ),
              CollectorStatusBadge(bin: bin),
            ],
          ),
          const SizedBox(height: 18),
          Row(
            crossAxisAlignment: CrossAxisAlignment.end,
            children: [
              Text(
                '${bin.fillPercentRounded}%',
                style: AppTypography.headlineLarge.copyWith(
                  fontSize: 40,
                  color: accent,
                  height: 1.0,
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Padding(
                  padding: const EdgeInsets.only(bottom: 4),
                  child: Text(
                    bin.statusLabel,
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                    style: AppTypography.subtitlePlex.copyWith(
                      color: AppColors.darkSlate,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          CollectorFillBar(bin: bin, showLabels: false),
          const SizedBox(height: 10),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Flexible(
                child: Text(
                  bin.distanceFormatted,
                  overflow: TextOverflow.ellipsis,
                  style: AppTypography.badgeText.copyWith(color: AppColors.primaryGreen),
                ),
              ),
              const SizedBox(width: 8),
              Flexible(
                child: Text(
                  'Predicted full: ${formatPredictedEta(bin.predictedFullAt)}',
                  overflow: TextOverflow.ellipsis,
                  textAlign: TextAlign.end,
                  style: AppTypography.badgeText.copyWith(color: AppColors.textSecondary),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _AlertBanner extends StatelessWidget {
  final CollectorBinEntity bin;

  const _AlertBanner({required this.bin});

  @override
  Widget build(BuildContext context) {
    final isOverflow = bin.isOverflow;
    final color = isOverflow ? AppColors.danger : AppColors.warning;

    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
      decoration: BoxDecoration(
        color: color.withAlpha(24),
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: color.withAlpha(110)),
      ),
      child: Row(
        children: [
          Icon(
            isOverflow ? Icons.error_outline_rounded : Icons.warning_amber_rounded,
            color: color,
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Text(
              isOverflow
                  ? 'Critical fill alert (95%+ or NEEDS_SERVICE_95). Schedule immediate collection.'
                  : 'Close to fill (80%+). Plan collection before overflow.',
              style: AppTypography.bodyPlex.copyWith(
                fontSize: 13.5,
                color: AppColors.darkSlate,
                fontWeight: FontWeight.w600,
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _MetricsCard extends StatelessWidget {
  final CollectorBinEntity bin;

  const _MetricsCard({required this.bin});

  @override
  Widget build(BuildContext context) {
    final coords = bin.hasCoordinates
        ? '${bin.latitude!.toStringAsFixed(5)}, ${bin.longitude!.toStringAsFixed(5)}'
        : 'Not set';

    final rows = <(String, String)>[
      ('Bin ID', '#${bin.binId}'),
      if (bin.serialNumber.isNotEmpty) ('Serial Number', bin.serialNumber),
      ('Area', bin.area?.isNotEmpty == true ? bin.area! : 'Not specified'),
      ('District', bin.district?.isNotEmpty == true ? bin.district! : 'Not specified'),
      ('Coordinates', coords),
      if (bin.capacityThresholdKg != null)
        ('Capacity Threshold', '${bin.capacityThresholdKg!.toStringAsFixed(0)} kg'),
      ('Predicted Full At', formatCollectorDateTime(bin.predictedFullAt, emptyLabel: 'N/A')),
      ('Last Serviced At', formatCollectorDateTime(bin.lastServicedAt, emptyLabel: 'Never')),
      ('Assigned Since', formatCollectorDateTime(bin.assignedAt, emptyLabel: 'N/A')),
    ];

    return Container(
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(20),
        boxShadow: [
          BoxShadow(
            color: Colors.black.withAlpha(6),
            blurRadius: 8,
            offset: const Offset(0, 2),
          ),
        ],
      ),
      child: Column(
        children: [
          for (var i = 0; i < rows.length; i++) ...[
            if (i > 0) const Divider(height: 1, indent: 16, endIndent: 16),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 13),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Text(rows[i].$1, style: AppTypography.bodyMedium),
                  const SizedBox(width: 12),
                  Flexible(
                    child: Text(
                      rows[i].$2,
                      textAlign: TextAlign.end,
                      style: AppTypography.titlePlex.copyWith(
                        fontSize: 14,
                        fontWeight: FontWeight.w700,
                        color: AppColors.darkSlate,
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ],
        ],
      ),
    );
  }
}
