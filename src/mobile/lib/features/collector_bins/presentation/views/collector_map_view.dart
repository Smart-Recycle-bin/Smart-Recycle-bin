import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:latlong2/latlong.dart' hide Path;
import 'package:provider/provider.dart';
import '../../../../core/constants/app_colors.dart';
import '../../../../core/constants/app_typography.dart';
import '../../../../core/utils/provider_helpers.dart';
import '../../../../core/widgets/profile_avatar.dart';
import '../../../profile/presentation/viewmodels/profile_viewmodel.dart';
import '../../../profile/presentation/views/profile_view.dart';
import '../../domain/entities/collector_bin_entity.dart';
import '../viewmodels/collector_bins_viewmodel.dart';
import '../widgets/collector_bin_widgets.dart';
import 'collector_bin_details_view.dart';

class CollectorMapView extends StatefulWidget {
  final VoidCallback? onOpenAllBins;

  const CollectorMapView({super.key, this.onOpenAllBins});

  @override
  State<CollectorMapView> createState() => _CollectorMapViewState();
}

class _CollectorMapViewState extends State<CollectorMapView> {
  final _searchController = TextEditingController();
  final _mapController = MapController();

  static const _defaultZoom = 14.8;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      final vm = context.read<CollectorBinsViewModel>();
      vm.init().then((_) {
        if (!mounted) return;
        final focusBin = vm.bins.where((b) => b.hasCoordinates).firstOrNull;
        if (focusBin != null) {
          _mapController.move(
            LatLng(focusBin.latitude!, focusBin.longitude!),
            _defaultZoom,
          );
        } else {
          _mapController.move(vm.userLatLng, _defaultZoom);
        }
      });
    });
  }

  @override
  void dispose() {
    _searchController.dispose();
    _mapController.dispose();
    super.dispose();
  }

  Future<void> _centerOnUser() async {
    final vm = context.read<CollectorBinsViewModel>();
    await vm.determinePosition();
    if (mounted) {
      _mapController.move(vm.userLatLng, _defaultZoom);
    }
  }

  void _focusOnBin(LatLng userLoc, CollectorBinEntity bin) {
    if (!bin.hasCoordinates) return;
    final binLoc = LatLng(bin.latitude!, bin.longitude!);
    try {
      final bounds = LatLngBounds.fromPoints([userLoc, binLoc]);
      _mapController.fitCamera(
        CameraFit.bounds(
          bounds: bounds,
          padding: const EdgeInsets.only(
            top: 230,
            bottom: 310,
            left: 60,
            right: 60,
          ),
        ),
      );
    } catch (_) {
      _mapController.move(binLoc, _defaultZoom);
    }
  }

  @override
  Widget build(BuildContext context) {
    final vm = context.watch<CollectorBinsViewModel>();
    final profilePhoto =
        context.maybeWatch<ProfileViewModel>()?.user?.profilePhotoUrl;
    final visibleBins = vm.filteredBins;
    final highlighted = vm.highlightedBin;
    final secondaryBins = highlighted == null
        ? visibleBins
        : visibleBins.where((b) => b.binId != highlighted.binId).toList();

    final markers = <Marker>[
      Marker(
        point: vm.userLatLng,
        width: 34,
        height: 34,
        child: _CollectorLocationMarker(
          isLocating: vm.isLocating,
          hasGps: vm.hasGpsFix,
        ),
      ),
      for (final bin in visibleBins)
        if (bin.hasCoordinates)
          Marker(
            point: LatLng(bin.latitude!, bin.longitude!),
            width: 78,
            height: 62,
            alignment: Alignment.topCenter,
            child: GestureDetector(
              onTap: () {
                vm.selectBin(bin, startNavigation: true);
                _focusOnBin(vm.userLatLng, bin);
              },
              child: _CollectorMapPin(
                bin: bin,
                isSelected: highlighted?.binId == bin.binId,
              ),
            ),
          ),
    ];

    return Scaffold(
      body: Stack(
        children: [
          FlutterMap(
            mapController: _mapController,
            options: MapOptions(
              initialCenter: vm.userLatLng,
              initialZoom: _defaultZoom,
              minZoom: 4.0,
              maxZoom: 19.0,
              onTap: (_, _) {
                if (vm.isNavigating) {
                  vm.stopNavigation();
                }
              },
            ),
            children: [
              TileLayer(
                urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
                userAgentPackageName: 'com.example.ecobin',
              ),
              if (vm.routePoints.isNotEmpty)
                PolylineLayer(
                  polylines: [
                    Polyline(
                      points: vm.routePoints,
                      color: AppColors.deepForest,
                      strokeWidth: 4.5,
                    ),
                  ],
                ),
              MarkerLayer(markers: markers),
            ],
          ),

          // Top Forest Gradient Fade matching Citizen Map
          Positioned(
            top: 0,
            left: 0,
            right: 0,
            height: 190,
            child: IgnorePointer(
              child: Container(
                decoration: BoxDecoration(
                  gradient: LinearGradient(
                    begin: Alignment.topCenter,
                    end: Alignment.bottomCenter,
                    colors: [
                      AppColors.deepForest.withAlpha(200),
                      const Color(0xFF0D5C46).withAlpha(120),
                      AppColors.primaryGreen.withAlpha(40),
                      Colors.transparent,
                    ],
                    stops: const [0.0, 0.15, 0.25, 0.35],
                  ),
                ),
              ),
            ),
          ),

          // Top Header Overlay
          Positioned(
            top: 0,
            left: 0,
            right: 0,
            child: SafeArea(
              bottom: false,
              child: Padding(
                padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 6),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Expanded(
                          child: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              Image.asset(
                                'assets/images/app_logo.png',
                                width: 30,
                                height: 30,
                              ),
                              const SizedBox(width: 6),
                              Flexible(
                                child: Text(
                                  'EcoBin',
                                  overflow: TextOverflow.ellipsis,
                                  style: AppTypography.titlePlex.copyWith(
                                    fontSize: 19,
                                    fontWeight: FontWeight.w800,
                                    color: AppColors.deepForest,
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(width: 8),
                        Row(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            Container(
                              padding: const EdgeInsets.symmetric(
                                horizontal: 9,
                                vertical: 5,
                              ),
                              decoration: BoxDecoration(
                                color: vm.attentionCount > 0
                                    ? AppColors.warning
                                    : AppColors.deepForest,
                                borderRadius: BorderRadius.circular(20),
                              ),
                              child: Text(
                                vm.attentionCount > 0
                                    ? '${vm.attentionCount} Alert • ${vm.bins.length}'
                                    : '${vm.bins.length} Assigned',
                                style: AppTypography.badgeText.copyWith(
                                  color: Colors.white,
                                  fontWeight: FontWeight.bold,
                                  fontSize: 11.5,
                                ),
                              ),
                            ),
                            const SizedBox(width: 6),
                            const NotificationBellButton(),
                            const SizedBox(width: 6),
                            GestureDetector(
                              onTap: () {
                                Navigator.of(context).push(
                                  MaterialPageRoute(
                                    builder: (_) => const ProfileView(),
                                  ),
                                );
                              },
                              child: ProfileAvatar(
                                imageUrl: profilePhoto,
                                size: 34,
                                borderColor: Colors.white,
                                borderWidth: 2,
                              ),
                            ),
                          ],
                        ),
                      ],
                    ),
                    const SizedBox(height: 12),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                'COLLECTOR ROUTE',
                                style: AppTypography.badgeText.copyWith(
                                  color: AppColors.deepForest,
                                  letterSpacing: 1.1,
                                  fontSize: 11,
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                              Text(
                                'Your Assigned Smart Bins',
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: AppTypography.titlePlex.copyWith(
                                  fontSize: 18,
                                  fontWeight: FontWeight.bold,
                                  color: AppColors.darkSlate,
                                ),
                              ),
                            ],
                          ),
                        ),
                        Row(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            _CircleMapAction(
                              backgroundColor: Colors.white,
                              tooltip: 'Refresh assigned bins',
                              onPressed: vm.fetchAssignedBins,
                              child: vm.isLoading
                                  ? const SizedBox(
                                      width: 16,
                                      height: 16,
                                      child: CircularProgressIndicator(
                                        color: AppColors.deepForest,
                                        strokeWidth: 2,
                                      ),
                                    )
                                  : const Icon(
                                      Icons.refresh_rounded,
                                      color: AppColors.deepForest,
                                      size: 20,
                                    ),
                            ),
                            const SizedBox(width: 8),
                            _CircleMapAction(
                              backgroundColor: AppColors.mintGreen,
                              tooltip: 'Center on my GPS',
                              onPressed: _centerOnUser,
                              child: vm.isLocating
                                  ? const SizedBox(
                                      width: 18,
                                      height: 18,
                                      child: CircularProgressIndicator(
                                        color: Colors.white,
                                        strokeWidth: 2,
                                      ),
                                    )
                                  : const Icon(
                                      Icons.gps_fixed_rounded,
                                      color: Colors.white,
                                      size: 22,
                                    ),
                            ),
                          ],
                        ),
                      ],
                    ),
                    const SizedBox(height: 10),
                    Container(
                      height: 46,
                      padding: const EdgeInsets.symmetric(horizontal: 14),
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(26),
                        boxShadow: [
                          BoxShadow(
                            color: Colors.black.withAlpha(18),
                            blurRadius: 10,
                            offset: const Offset(0, 3),
                          ),
                        ],
                      ),
                      child: Row(
                        children: [
                          const Icon(
                            Icons.search_rounded,
                            color: AppColors.primaryGreen,
                            size: 22,
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: TextField(
                              controller: _searchController,
                              onChanged: vm.setSearchQuery,
                              decoration: const InputDecoration(
                                border: InputBorder.none,
                                enabledBorder: InputBorder.none,
                                focusedBorder: InputBorder.none,
                                isDense: true,
                                contentPadding: EdgeInsets.zero,
                                hintText: 'Filter assigned bins or district...',
                              ),
                            ),
                          ),
                          if (vm.bins.any((b) => b.needsAttention))
                            GestureDetector(
                              onTap: () {
                                final next = vm.filter == CollectorBinFilter.closeToFill
                                    ? CollectorBinFilter.all
                                    : CollectorBinFilter.closeToFill;
                                vm.setFilter(next);
                              },
                              child: Container(
                                padding: const EdgeInsets.symmetric(
                                  horizontal: 10,
                                  vertical: 5,
                                ),
                                decoration: BoxDecoration(
                                  color: vm.filter == CollectorBinFilter.closeToFill
                                      ? AppColors.warning
                                      : AppColors.warning.withAlpha(28),
                                  borderRadius: BorderRadius.circular(16),
                                ),
                                child: Text(
                                  '80%+ Only',
                                  style: AppTypography.badgeText.copyWith(
                                    color: vm.filter == CollectorBinFilter.closeToFill
                                        ? Colors.white
                                        : AppColors.darkSlate,
                                    fontSize: 11,
                                    fontWeight: FontWeight.w700,
                                  ),
                                ),
                              ),
                            ),
                        ],
                      ),
                    ),
                    if (vm.isNavigating && highlighted != null) ...[
                      const SizedBox(height: 8),
                      Container(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 14,
                          vertical: 7,
                        ),
                        decoration: BoxDecoration(
                          color: AppColors.deepForest,
                          borderRadius: BorderRadius.circular(20),
                        ),
                        child: Row(
                          children: [
                            const Icon(
                              Icons.directions_rounded,
                              color: AppColors.mintGreen,
                              size: 18,
                            ),
                            const SizedBox(width: 8),
                            Expanded(
                              child: Text(
                                'Route to ${highlighted.name} • ${highlighted.distanceFormatted}',
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: AppTypography.badgeText.copyWith(
                                  color: Colors.white,
                                  fontSize: 12,
                                ),
                              ),
                            ),
                            IconButton(
                              icon: const Icon(
                                Icons.open_in_new,
                                color: Colors.white,
                                size: 16,
                              ),
                              tooltip: 'Open in Maps',
                              padding: EdgeInsets.zero,
                              constraints: const BoxConstraints(),
                              onPressed: () =>
                                  vm.openExternalNavigation(highlighted),
                            ),
                            const SizedBox(width: 8),
                            GestureDetector(
                              onTap: vm.stopNavigation,
                              child: const Icon(
                                Icons.close,
                                color: Colors.white70,
                                size: 16,
                              ),
                            ),
                          ],
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            ),
          ),

          // Bottom Sheet
          DraggableScrollableSheet(
            initialChildSize: 0.43,
            minChildSize: 0.28,
            maxChildSize: 0.76,
            builder: (context, scrollController) {
              return Container(
                decoration: BoxDecoration(
                  gradient: LinearGradient(
                    begin: Alignment.topCenter,
                    end: const Alignment(0, -0.85),
                    colors: [
                      Colors.white.withAlpha(0),
                      Colors.white.withAlpha(170),
                      const Color(0xFFF1F5F9),
                    ],
                    stops: const [0.0, 0.35, 0.85],
                  ),
                ),
                child: ListView(
                  controller: scrollController,
                  padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 8),
                  children: [
                    const SizedBox(height: 8),
                    if (highlighted != null) ...[
                      _HighlightedCollectorCard(
                        bin: highlighted,
                        onDirections: () async {
                          vm.selectBin(highlighted, startNavigation: true);
                          _focusOnBin(vm.userLatLng, highlighted);
                          await vm.openExternalNavigation(highlighted);
                        },
                        onShowCollectorData: () =>
                            showCollectorBinDataSheet(context, highlighted),
                        onOpenDetails: () {
                          Navigator.of(context).push(
                            MaterialPageRoute(
                              builder: (_) => CollectorBinDetailsView(
                                binId: highlighted.binId,
                              ),
                            ),
                          );
                        },
                      ),
                      const SizedBox(height: 18),
                    ],
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Expanded(
                          child: Text(
                            'OTHER ASSIGNED BINS (${secondaryBins.length})',
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: AppTypography.badgeText.copyWith(
                              color: AppColors.textSecondary,
                              letterSpacing: 0.8,
                              fontSize: 12,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                        ),
                        if (widget.onOpenAllBins != null)
                          TextButton(
                            style: TextButton.styleFrom(
                              padding: const EdgeInsets.symmetric(horizontal: 8),
                              minimumSize: Size.zero,
                              tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                            ),
                            onPressed: widget.onOpenAllBins,
                            child: Text(
                              'See All',
                              style: AppTypography.badgeText.copyWith(
                                color: AppColors.deepForest,
                                fontWeight: FontWeight.w700,
                              ),
                            ),
                          ),
                      ],
                    ),
                    const SizedBox(height: 6),
                    if (vm.isLoading && vm.bins.isEmpty)
                      const Padding(
                        padding: EdgeInsets.all(24),
                        child: Center(
                          child: CircularProgressIndicator(
                            color: AppColors.primaryGreen,
                          ),
                        ),
                      )
                    else if (visibleBins.isEmpty)
                      Container(
                        padding: const EdgeInsets.all(18),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(20),
                        ),
                        child: Column(
                          children: [
                            Text(
                              vm.errorMessage ?? 'No assigned bins found.',
                              textAlign: TextAlign.center,
                              style: AppTypography.bodyPlex.copyWith(
                                color: vm.errorMessage != null
                                    ? AppColors.danger
                                    : AppColors.textSecondary,
                              ),
                            ),
                            const SizedBox(height: 10),
                            TextButton.icon(
                              onPressed: vm.fetchAssignedBins,
                              icon: const Icon(Icons.refresh_rounded),
                              label: const Text('Reload Assigned Bins'),
                            ),
                          ],
                        ),
                      )
                    else
                      ...secondaryBins.map(
                        (bin) => GestureDetector(
                          onTap: () {
                            vm.selectBin(bin, startNavigation: true);
                            _focusOnBin(vm.userLatLng, bin);
                          },
                          child: Container(
                            margin: const EdgeInsets.only(bottom: 10),
                            padding: const EdgeInsets.symmetric(
                              horizontal: 14,
                              vertical: 12,
                            ),
                            decoration: BoxDecoration(
                              color: Colors.white,
                              borderRadius: BorderRadius.circular(22),
                              boxShadow: [
                                BoxShadow(
                                  color: Colors.black.withAlpha(8),
                                  blurRadius: 6,
                                  offset: const Offset(0, 2),
                                ),
                              ],
                            ),
                            child: Row(
                              children: [
                                Container(
                                  width: 44,
                                  height: 44,
                                  decoration: BoxDecoration(
                                    color: collectorBinAccentColor(bin)
                                        .withAlpha(24),
                                    shape: BoxShape.circle,
                                  ),
                                  alignment: Alignment.center,
                                  child: Text(
                                    '${bin.fillPercentRounded}%',
                                    style: AppTypography.badgeText.copyWith(
                                      color: collectorBinAccentColor(bin),
                                      fontWeight: FontWeight.w800,
                                      fontSize: 12,
                                    ),
                                  ),
                                ),
                                const SizedBox(width: 10),
                                Expanded(
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      Text(
                                        bin.name,
                                        maxLines: 1,
                                        overflow: TextOverflow.ellipsis,
                                        style: AppTypography.titlePlex.copyWith(
                                          fontSize: 15,
                                          color: AppColors.darkSlate,
                                        ),
                                      ),
                                      const SizedBox(height: 2),
                                      Text(
                                        '${bin.locationLabel} • ${bin.distanceFormatted}',
                                        maxLines: 1,
                                        overflow: TextOverflow.ellipsis,
                                        style: AppTypography.bodyMedium
                                            .copyWith(fontSize: 12),
                                      ),
                                    ],
                                  ),
                                ),
                                IconButton(
                                  icon: const Icon(
                                    Icons.analytics_outlined,
                                    color: AppColors.deepForest,
                                  ),
                                  tooltip: 'Collector bin data',
                                  onPressed: () =>
                                      showCollectorBinDataSheet(context, bin),
                                ),
                                GestureDetector(
                                  onTap: () async {
                                    vm.selectBin(bin, startNavigation: true);
                                    _focusOnBin(vm.userLatLng, bin);
                                    await vm.openExternalNavigation(bin);
                                  },
                                  child: Container(
                                    width: 34,
                                    height: 34,
                                    decoration: const BoxDecoration(
                                      color: AppColors.primaryGreen,
                                      shape: BoxShape.circle,
                                    ),
                                    child: const Icon(
                                      Icons.directions_rounded,
                                      color: Colors.white,
                                      size: 18,
                                    ),
                                  ),
                                ),
                              ],
                            ),
                          ),
                        ),
                      ),
                  ],
                ),
              );
            },
          ),
        ],
      ),
    );
  }
}

class _HighlightedCollectorCard extends StatelessWidget {
  final CollectorBinEntity bin;
  final VoidCallback onDirections;
  final VoidCallback onShowCollectorData;
  final VoidCallback onOpenDetails;

  const _HighlightedCollectorCard({
    required this.bin,
    required this.onDirections,
    required this.onShowCollectorData,
    required this.onOpenDetails,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(18),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(24),
        boxShadow: [
          BoxShadow(
            color: Colors.black.withAlpha(10),
            blurRadius: 8,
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
                      style: AppTypography.titlePlex.copyWith(
                        fontSize: 19,
                        color: AppColors.deepForest,
                        fontWeight: FontWeight.w800,
                      ),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      '${bin.locationLabel} • ${bin.distanceFormatted}',
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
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
          const SizedBox(height: 14),
          Row(
            children: [
              Expanded(
                child: OutlinedButton.icon(
                  style: OutlinedButton.styleFrom(
                    minimumSize: const Size(0, 46),
                    padding: const EdgeInsets.symmetric(horizontal: 10),
                  ),
                  icon: const Icon(Icons.directions_rounded, size: 19),
                  label: const Text('Direction'),
                  onPressed: bin.hasCoordinates ? onDirections : null,
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: ElevatedButton.icon(
                  style: ElevatedButton.styleFrom(
                    backgroundColor: AppColors.deepForest,
                    foregroundColor: Colors.white,
                    minimumSize: const Size(0, 46),
                    padding: const EdgeInsets.symmetric(horizontal: 10),
                  ),
                  icon: const Icon(Icons.analytics_outlined, size: 19),
                  label: const Text('Bin Data'),
                  onPressed: onShowCollectorData,
                ),
              ),
            ],
          ),
          const SizedBox(height: 6),
          Align(
            alignment: Alignment.centerRight,
            child: TextButton.icon(
              onPressed: onOpenDetails,
              icon: const Icon(Icons.open_in_new_rounded, size: 15),
              label: const Text('Open Full Bin Details'),
              style: TextButton.styleFrom(
                foregroundColor: AppColors.primaryGreen,
                visualDensity: VisualDensity.compact,
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _CollectorMapPin extends StatelessWidget {
  final CollectorBinEntity bin;
  final bool isSelected;

  const _CollectorMapPin({required this.bin, required this.isSelected});

  @override
  Widget build(BuildContext context) {
    final pinColor = collectorBinAccentColor(bin);
    final fillLabel = '${bin.fillPercentRounded}%';

    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(
          padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 2),
          decoration: BoxDecoration(
            color: bin.needsAttention ? pinColor : Colors.white,
            borderRadius: BorderRadius.circular(10),
            border: Border.all(
              color: bin.needsAttention ? Colors.white : pinColor,
              width: 1.4,
            ),
            boxShadow: [
              BoxShadow(
                color: Colors.black.withAlpha(35),
                blurRadius: 4,
                offset: const Offset(0, 2),
              ),
            ],
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              if (bin.needsAttention) ...[
                Icon(
                  bin.isOverflow
                      ? Icons.warning_amber_rounded
                      : Icons.trending_up_rounded,
                  size: 11,
                  color: Colors.white,
                ),
                const SizedBox(width: 2),
              ],
              Text(
                fillLabel,
                style: AppTypography.badgeText.copyWith(
                  fontSize: 10.5,
                  fontWeight: FontWeight.w800,
                  color: bin.needsAttention ? Colors.white : pinColor,
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 2),
        Container(
          width: isSelected ? 34 : 28,
          height: isSelected ? 34 : 28,
          decoration: BoxDecoration(
            color: pinColor,
            shape: BoxShape.circle,
            border: Border.all(
              color: isSelected ? AppColors.deepForest : Colors.white,
              width: isSelected ? 2.8 : 2.0,
            ),
            boxShadow: [
              BoxShadow(
                color: pinColor.withAlpha(110),
                blurRadius: 6,
                offset: const Offset(0, 2),
              ),
            ],
          ),
          child: Icon(
            bin.isOverflow
                ? Icons.priority_high_rounded
                : Icons.delete_outline_rounded,
            color: Colors.white,
            size: isSelected ? 18 : 15,
          ),
        ),
      ],
    );
  }
}

class _CollectorLocationMarker extends StatelessWidget {
  final bool isLocating;
  final bool hasGps;

  const _CollectorLocationMarker({required this.isLocating, required this.hasGps});

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 22,
      height: 22,
      decoration: BoxDecoration(
        color: Colors.white,
        shape: BoxShape.circle,
        boxShadow: [
          BoxShadow(
            color: Colors.black.withAlpha(45),
            blurRadius: 6,
            offset: const Offset(0, 2),
          ),
        ],
      ),
      child: Center(
        child: Container(
          width: 14,
          height: 14,
          decoration: BoxDecoration(
            color: hasGps ? AppColors.deepForest : AppColors.textSecondary,
            shape: BoxShape.circle,
          ),
        ),
      ),
    );
  }
}

class _CircleMapAction extends StatelessWidget {
  final Color backgroundColor;
  final String tooltip;
  final VoidCallback onPressed;
  final Widget child;

  const _CircleMapAction({
    required this.backgroundColor,
    required this.tooltip,
    required this.onPressed,
    required this.child,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 40,
      height: 40,
      decoration: BoxDecoration(
        color: backgroundColor,
        shape: BoxShape.circle,
        boxShadow: [
          BoxShadow(
            color: Colors.black.withAlpha(22),
            blurRadius: 8,
            offset: const Offset(0, 3),
          ),
        ],
      ),
      child: IconButton(
        tooltip: tooltip,
        padding: EdgeInsets.zero,
        onPressed: onPressed,
        icon: child,
      ),
    );
  }
}
