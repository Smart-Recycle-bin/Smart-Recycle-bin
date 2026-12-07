import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../../core/constants/app_colors.dart';
import '../../../../core/constants/app_typography.dart';
import '../../domain/entities/collector_bin_entity.dart';
import '../viewmodels/collector_bins_viewmodel.dart';
import '../widgets/collector_bin_widgets.dart';
import 'collector_bin_details_view.dart';

class CollectorAllBinsView extends StatefulWidget {
  final ValueChanged<CollectorBinEntity>? onShowOnMap;

  const CollectorAllBinsView({super.key, this.onShowOnMap});

  @override
  State<CollectorAllBinsView> createState() => _CollectorAllBinsViewState();
}

class _CollectorAllBinsViewState extends State<CollectorAllBinsView> {
  final _searchController = TextEditingController();

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      final vm = context.read<CollectorBinsViewModel>();
      if (vm.bins.isEmpty && !vm.isLoading) {
        vm.fetchAssignedBins();
      }
    });
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final vm = context.watch<CollectorBinsViewModel>();
    final items = vm.filteredBins;

    return Scaffold(
      backgroundColor: AppColors.backgroundLight,
      body: SafeArea(
        child: RefreshIndicator(
          color: AppColors.primaryGreen,
          onRefresh: vm.fetchAssignedBins,
          child: CustomScrollView(
            physics: const AlwaysScrollableScrollPhysics(),
            slivers: [
              SliverToBoxAdapter(
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(18, 12, 18, 10),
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
                                  'Assigned Bins',
                                  style: AppTypography.headlineCairo.copyWith(
                                    fontSize: 24,
                                    color: AppColors.deepForest,
                                  ),
                                ),
                                const SizedBox(height: 2),
                                Text(
                                  'All smart bins assigned to your route',
                                  style: AppTypography.subtitlePlex,
                                ),
                              ],
                            ),
                          ),
                          const NotificationBellButton(),
                        ],
                      ),
                      const SizedBox(height: 14),
                      Row(
                        children: [
                          _SummaryTile(
                            label: 'Assigned',
                            value: '${vm.bins.length}',
                            color: AppColors.deepForest,
                          ),
                          const SizedBox(width: 8),
                          _SummaryTile(
                            label: 'Close (80%+)',
                            value: '${vm.closeToFillCount}',
                            color: AppColors.warning,
                          ),
                          const SizedBox(width: 8),
                          _SummaryTile(
                            label: 'Overflow (95%+)',
                            value: '${vm.overflowCount}',
                            color: AppColors.danger,
                          ),
                        ],
                      ),
                      const SizedBox(height: 14),
                      Container(
                        height: 46,
                        padding: const EdgeInsets.symmetric(horizontal: 14),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(24),
                          border: Border.all(color: const Color(0xFFE2E8F0)),
                        ),
                        child: Row(
                          children: [
                            const Icon(Icons.search_rounded, color: AppColors.primaryGreen),
                            const SizedBox(width: 8),
                            Expanded(
                              child: TextField(
                                controller: _searchController,
                                onChanged: vm.setSearchQuery,
                                decoration: const InputDecoration(
                                  hintText: 'Search by bin name, ID, area, or district',
                                  border: InputBorder.none,
                                  enabledBorder: InputBorder.none,
                                  focusedBorder: InputBorder.none,
                                  isDense: true,
                                  contentPadding: EdgeInsets.zero,
                                ),
                              ),
                            ),
                            if (_searchController.text.isNotEmpty)
                              GestureDetector(
                                onTap: () {
                                  _searchController.clear();
                                  vm.setSearchQuery('');
                                },
                                child: const Icon(
                                  Icons.close_rounded,
                                  size: 18,
                                  color: AppColors.textSecondary,
                                ),
                              ),
                          ],
                        ),
                      ),
                      const SizedBox(height: 12),
                      SingleChildScrollView(
                        scrollDirection: Axis.horizontal,
                        child: Row(
                          children: [
                            _FilterChip(
                              label: 'All',
                              selected: vm.filter == CollectorBinFilter.all,
                              onTap: () => vm.setFilter(CollectorBinFilter.all),
                            ),
                            _FilterChip(
                              label: 'Overflow 95%+',
                              selected: vm.filter == CollectorBinFilter.overflow,
                              onTap: () => vm.setFilter(CollectorBinFilter.overflow),
                            ),
                            _FilterChip(
                              label: 'Close to Fill 80%+',
                              selected: vm.filter == CollectorBinFilter.closeToFill,
                              onTap: () => vm.setFilter(CollectorBinFilter.closeToFill),
                            ),
                            _FilterChip(
                              label: 'Normal',
                              selected: vm.filter == CollectorBinFilter.normal,
                              onTap: () => vm.setFilter(CollectorBinFilter.normal),
                            ),
                            _FilterChip(
                              label: 'Offline',
                              selected: vm.filter == CollectorBinFilter.offline,
                              onTap: () => vm.setFilter(CollectorBinFilter.offline),
                            ),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ),
              if (vm.isLoading && vm.bins.isEmpty)
                const SliverFillRemaining(
                  child: Center(
                    child: CircularProgressIndicator(color: AppColors.primaryGreen),
                  ),
                )
              else if (items.isEmpty)
                SliverFillRemaining(
                  hasScrollBody: false,
                  child: Padding(
                    padding: const EdgeInsets.all(24),
                    child: Center(
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          const Icon(
                            Icons.delete_sweep_outlined,
                            size: 48,
                            color: AppColors.textMuted,
                          ),
                          const SizedBox(height: 10),
                          Text(
                            vm.errorMessage ?? 'No assigned bins match your filter.',
                            textAlign: TextAlign.center,
                            style: AppTypography.bodyMedium,
                          ),
                          const SizedBox(height: 10),
                          TextButton.icon(
                            onPressed: vm.fetchAssignedBins,
                            icon: const Icon(Icons.refresh_rounded),
                            label: const Text('Reload'),
                          ),
                        ],
                      ),
                    ),
                  ),
                )
              else
                SliverPadding(
                  padding: const EdgeInsets.fromLTRB(18, 4, 18, 24),
                  sliver: SliverList.separated(
                    itemCount: items.length,
                    separatorBuilder: (_, _) => const SizedBox(height: 12),
                    itemBuilder: (context, index) {
                      final bin = items[index];
                      return _AssignedBinListCard(
                        bin: bin,
                        onOpenDetails: () {
                          Navigator.of(context).push(
                            MaterialPageRoute(
                              builder: (_) => CollectorBinDetailsView(binId: bin.binId),
                            ),
                          );
                        },
                        onDirections: () {
                          if (widget.onShowOnMap != null) {
                            widget.onShowOnMap!(bin);
                          } else {
                            vm.openExternalNavigation(bin);
                          }
                        },
                      );
                    },
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }
}

class _SummaryTile extends StatelessWidget {
  final String label;
  final String value;
  final Color color;

  const _SummaryTile({
    required this.label,
    required this.value,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    return Expanded(
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 10),
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(16),
          border: Border.all(color: color.withAlpha(55)),
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              value,
              style: AppTypography.titlePlex.copyWith(
                fontSize: 20,
                color: color,
                fontWeight: FontWeight.w800,
              ),
            ),
            const SizedBox(height: 2),
            Text(
              label,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: AppTypography.badgeText.copyWith(
                fontSize: 11,
                color: AppColors.textSecondary,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _FilterChip extends StatelessWidget {
  final String label;
  final bool selected;
  final VoidCallback onTap;

  const _FilterChip({
    required this.label,
    required this.selected,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(right: 8),
      child: ChoiceChip(
        label: Text(label),
        selected: selected,
        onSelected: (_) => onTap(),
        selectedColor: AppColors.deepForest,
        backgroundColor: Colors.white,
        labelStyle: AppTypography.badgeText.copyWith(
          color: selected ? Colors.white : AppColors.darkSlate,
          fontSize: 12,
        ),
      ),
    );
  }
}

class _AssignedBinListCard extends StatelessWidget {
  final CollectorBinEntity bin;
  final VoidCallback onOpenDetails;
  final VoidCallback onDirections;

  const _AssignedBinListCard({
    required this.bin,
    required this.onOpenDetails,
    required this.onDirections,
  });

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onOpenDetails,
      borderRadius: BorderRadius.circular(20),
      child: Container(
        padding: const EdgeInsets.all(16),
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(20),
          boxShadow: [
            BoxShadow(
              color: Colors.black.withAlpha(7),
              blurRadius: 8,
              offset: const Offset(0, 2),
            ),
          ],
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        bin.name,
                        style: AppTypography.titlePlex.copyWith(
                          fontSize: 17,
                          color: AppColors.deepForest,
                        ),
                      ),
                      const SizedBox(height: 2),
                      Text(
                        '${bin.locationLabel} • #${bin.binId}',
                        style: AppTypography.bodyMedium.copyWith(fontSize: 12.5),
                      ),
                    ],
                  ),
                ),
                CollectorStatusBadge(bin: bin, compact: true),
              ],
            ),
            const SizedBox(height: 12),
            CollectorFillBar(bin: bin),
            const SizedBox(height: 12),
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Expanded(
                  child: Text(
                    'Last serviced: ${formatCollectorDateTime(bin.lastServicedAt, emptyLabel: 'Never')}',
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: AppTypography.badgeText.copyWith(
                      fontSize: 11.5,
                      color: AppColors.textSecondary,
                    ),
                  ),
                ),
                const SizedBox(width: 6),
                Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    if (bin.hasCoordinates)
                      TextButton.icon(
                        onPressed: onDirections,
                        icon: const Icon(Icons.directions_rounded, size: 16),
                        label: const Text('Directions'),
                        style: TextButton.styleFrom(
                          foregroundColor: AppColors.primaryGreen,
                          padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 4),
                          minimumSize: Size.zero,
                          tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                        ),
                      ),
                    TextButton.icon(
                      onPressed: onOpenDetails,
                      icon: const Icon(Icons.info_outline_rounded, size: 16),
                      label: const Text('Details'),
                      style: TextButton.styleFrom(
                        foregroundColor: AppColors.deepForest,
                        padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 4),
                        minimumSize: Size.zero,
                        tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                      ),
                    ),
                  ],
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}
