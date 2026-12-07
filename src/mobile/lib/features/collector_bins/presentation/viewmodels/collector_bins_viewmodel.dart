import 'dart:async';
import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:geolocator/geolocator.dart';
import 'package:latlong2/latlong.dart';
import 'package:url_launcher/url_launcher.dart';
import '../../../map_bins/presentation/viewmodels/map_bins_viewmodel.dart';
import '../../domain/entities/collector_bin_entity.dart';
import '../../domain/repositories/collector_bins_repository.dart';

enum CollectorBinFilter {
  all,
  overflow,
  closeToFill,
  normal,
  offline,
}

class CollectorBinsViewModel extends ChangeNotifier {
  final CollectorBinsRepository collectorBinsRepository;

  CollectorBinsViewModel({required this.collectorBinsRepository});

  List<CollectorBinEntity> _bins = [];
  CollectorBinEntity? _selectedBin;
  CollectorBinFilter _filter = CollectorBinFilter.all;
  String _searchQuery = '';

  bool _isLoading = false;
  bool _isRefreshingDetails = false;
  String? _servicingBinId;
  String? _errorMessage;

  Position? _userPosition;
  bool _isLocating = false;
  bool _hasLocationPermission = false;
  StreamSubscription<Position>? _positionSubscription;

  bool _isNavigating = false;
  List<LatLng> _routePoints = [];

  List<CollectorBinEntity> get bins => _bins;
  CollectorBinEntity? get selectedBin => _selectedBin;
  CollectorBinFilter get filter => _filter;
  String get searchQuery => _searchQuery;

  bool get isLoading => _isLoading;
  bool get isRefreshingDetails => _isRefreshingDetails;
  bool isServicingBin(String binId) => _servicingBinId == binId;
  String? get errorMessage => _errorMessage;

  bool get isLocating => _isLocating;
  bool get hasLocationPermission => _hasLocationPermission;
  bool get isNavigating => _isNavigating;
  List<LatLng> get routePoints => _routePoints;

  double get userLatitude => _userPosition?.latitude ?? MapBinsViewModel.defaultLat;
  double get userLongitude => _userPosition?.longitude ?? MapBinsViewModel.defaultLng;
  LatLng get userLatLng => LatLng(userLatitude, userLongitude);
  bool get hasGpsFix => _userPosition != null;

  int get overflowCount => _bins.where((b) => b.isOverflow).length;
  int get closeToFillCount => _bins.where((b) => b.isCloseToFill).length;
  int get attentionCount => _bins.where((b) => b.needsAttention).length;

  CollectorBinEntity? get highlightedBin {
    if (_bins.isEmpty) return null;
    return _selectedBin ?? _bins.first;
  }

  List<CollectorBinEntity> get secondaryBins {
    final current = highlightedBin;
    if (current == null) return const [];
    return _bins.where((b) => b.binId != current.binId).toList();
  }

  List<CollectorBinEntity> get filteredBins {
    final q = _searchQuery.trim().toLowerCase();
    return _bins.where((bin) {
      final matchesFilter = switch (_filter) {
        CollectorBinFilter.all => true,
        CollectorBinFilter.overflow => bin.isOverflow,
        CollectorBinFilter.closeToFill => bin.isCloseToFill || bin.isOverflow,
        CollectorBinFilter.normal => !bin.needsAttention && !bin.isOffline,
        CollectorBinFilter.offline => bin.isOffline,
      };
      if (!matchesFilter) return false;
      if (q.isEmpty) return true;
      return bin.name.toLowerCase().contains(q) ||
          bin.binId.toLowerCase().contains(q) ||
          bin.serialNumber.toLowerCase().contains(q) ||
          (bin.area?.toLowerCase().contains(q) ?? false) ||
          (bin.district?.toLowerCase().contains(q) ?? false);
    }).toList();
  }

  Future<void> init() async {
    await determinePosition();
    await fetchAssignedBins();
  }

  Future<void> determinePosition() async {
    _isLocating = true;
    notifyListeners();

    try {
      final serviceEnabled = await Geolocator.isLocationServiceEnabled();
      if (!serviceEnabled) {
        _isLocating = false;
        notifyListeners();
        return;
      }

      LocationPermission permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) {
        permission = await Geolocator.requestPermission();
        if (permission == LocationPermission.denied) {
          _hasLocationPermission = false;
          _isLocating = false;
          notifyListeners();
          return;
        }
      }

      if (permission == LocationPermission.deniedForever) {
        _hasLocationPermission = false;
        _isLocating = false;
        notifyListeners();
        return;
      }

      _hasLocationPermission = true;
      final position = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(
          accuracy: LocationAccuracy.high,
          timeLimit: Duration(seconds: 10),
        ),
      );
      _userPosition = position;
      _updateBinsDistances();
      _startLocationStream();
    } catch (_) {
      // Fallback gracefully to default Cairo center if GPS unavailable
    } finally {
      _isLocating = false;
      notifyListeners();
    }
  }

  void _startLocationStream() {
    _positionSubscription?.cancel();
    _positionSubscription = Geolocator.getPositionStream(
      locationSettings: const LocationSettings(
        accuracy: LocationAccuracy.high,
        distanceFilter: 15,
      ),
    ).listen((pos) {
      _userPosition = pos;
      _updateBinsDistances();
      if (_isNavigating && _selectedBin != null) {
        unawaited(_generateRouteToBin(_selectedBin!));
      }
      notifyListeners();
    }, onError: (_) {});
  }

  void _updateBinsDistances() {
    _bins = _bins.map(_withDistanceMetrics).toList();
    if (_selectedBin != null) {
      final selectedId = _selectedBin!.binId;
      _selectedBin = _bins.firstWhere(
        (b) => b.binId == selectedId,
        orElse: () => _withDistanceMetrics(_selectedBin!),
      );
    }
  }

  CollectorBinEntity _withDistanceMetrics(CollectorBinEntity bin) {
    if (!bin.hasCoordinates) return bin;
    final meters = Geolocator.distanceBetween(
      userLatitude,
      userLongitude,
      bin.latitude!,
      bin.longitude!,
    ).round();
    final walkMinutes = (meters / 80).ceil();
    return bin.copyWith(
      distanceMeters: meters,
      walkingMinutes: walkMinutes > 0 ? walkMinutes : 1,
    );
  }

  Future<void> fetchAssignedBins() async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    final result = await collectorBinsRepository.getAssignedBins();
    _isLoading = false;

    result.when(
      onSuccess: (data) {
        _bins = data.map(_withDistanceMetrics).toList();
        if (_selectedBin != null) {
          final currentId = _selectedBin!.binId;
          _selectedBin = _bins.where((b) => b.binId == currentId).firstOrNull ??
              (_bins.isNotEmpty ? _bins.first : null);
        } else if (_bins.isNotEmpty) {
          _selectedBin = _bins.first;
        }
      },
      onFailure: (error) {
        _errorMessage = error;
      },
    );

    notifyListeners();
  }

  Future<CollectorBinEntity?> fetchBinDetails(String binId) async {
    _isRefreshingDetails = true;
    notifyListeners();

    final result = await collectorBinsRepository.getBinDetails(binId);
    _isRefreshingDetails = false;

    return result.when(
      onSuccess: (updated) {
        final withDist = _withDistanceMetrics(updated);
        _bins = _bins.map((b) => b.binId == binId ? withDist : b).toList();
        if (_selectedBin?.binId == binId) {
          _selectedBin = withDist;
        }
        notifyListeners();
        return withDist;
      },
      onFailure: (error) {
        _errorMessage = error;
        notifyListeners();
        return null;
      },
    );
  }

  Future<bool> serviceBin(String binId) async {
    _servicingBinId = binId;
    _errorMessage = null;
    notifyListeners();

    final result = await collectorBinsRepository.serviceBin(binId);
    _servicingBinId = null;

    return result.when(
      onSuccess: (serviced) {
        _bins = _bins.map((b) {
          if (b.binId != binId) return b;
          return b.copyWith(
            status: serviced.status,
            fillLevel: serviced.fillLevel,
            closeToFillAlert: false,
            overflowAlert: false,
            lastServicedAt: serviced.servicedAt,
            compartments: b.compartments
                .map(
                  (c) => CollectorBinCompartment(
                    wasteType: c.wasteType,
                    itemCount: 0,
                    capacity: c.capacity,
                    fillLevel: 0.0,
                  ),
                )
                .toList(),
          );
        }).toList()
          ..sort((a, b) => b.fillLevel.compareTo(a.fillLevel));

        if (_selectedBin?.binId == binId) {
          _selectedBin = _bins.where((b) => b.binId == binId).firstOrNull;
        }
        notifyListeners();
        return true;
      },
      onFailure: (error) {
        _errorMessage = error;
        notifyListeners();
        return false;
      },
    );
  }

  void selectBin(CollectorBinEntity bin, {bool startNavigation = true}) {
    _selectedBin = bin;
    if (startNavigation && bin.hasCoordinates) {
      _isNavigating = true;
      unawaited(_generateRouteToBin(bin));
    } else if (!bin.hasCoordinates) {
      _isNavigating = false;
      _routePoints = [];
    }
    notifyListeners();
  }

  Future<void> _generateRouteToBin(CollectorBinEntity bin) async {
    if (!bin.hasCoordinates) return;
    final start = userLatLng;
    final end = LatLng(bin.latitude!, bin.longitude!);

    try {
      final url = MapBinsViewModel.buildWalkingRouteUrl(start, end);
      final response = await Dio().get(
        url,
        options: Options(receiveTimeout: const Duration(seconds: 5)),
      );
      if (response.statusCode == 200 && response.data['routes'] != null) {
        final routes = response.data['routes'] as List;
        if (routes.isNotEmpty) {
          final route = routes[0];
          final coords = route['geometry']['coordinates'] as List;
          _routePoints = coords
              .map<LatLng>((c) => LatLng((c[1] as num).toDouble(), (c[0] as num).toDouble()))
              .toList();
          final distMeters = (route['distance'] as num?)?.round();
          final durationSeconds = (route['duration'] as num?)?.toDouble();
          if (distMeters != null && durationSeconds != null) {
            final walkMin = (durationSeconds / 60.0).ceil().clamp(1, 999);
            final updated = bin.copyWith(distanceMeters: distMeters, walkingMinutes: walkMin);
            _selectedBin = updated;
            _bins = _bins.map((b) => b.binId == bin.binId ? updated : b).toList();
          }
          notifyListeners();
          return;
        }
      }
    } catch (_) {
      // Fallback straight route line when offline
    }

    _routePoints = [start, end];
    notifyListeners();
  }

  Future<bool> openExternalNavigation(CollectorBinEntity bin) async {
    if (!bin.hasCoordinates) return false;
    final uris = MapBinsViewModel.buildWalkingNavigationUris(
      originLat: userLatitude,
      originLng: userLongitude,
      destLat: bin.latitude!,
      destLng: bin.longitude!,
    );
    for (final uri in uris) {
      if (await canLaunchUrl(uri)) {
        final launched = await launchUrl(uri, mode: LaunchMode.externalApplication);
        if (launched) return true;
      }
    }
    return false;
  }

  void stopNavigation() {
    _isNavigating = false;
    _routePoints = [];
    notifyListeners();
  }

  void setFilter(CollectorBinFilter next) {
    if (_filter == next) return;
    _filter = next;
    notifyListeners();
  }

  void setSearchQuery(String query) {
    if (_searchQuery == query) return;
    _searchQuery = query;
    notifyListeners();
  }

  void clear() {
    _bins = [];
    _selectedBin = null;
    _filter = CollectorBinFilter.all;
    _searchQuery = '';
    _isNavigating = false;
    _routePoints = [];
    _errorMessage = null;
    notifyListeners();
  }

  @override
  void dispose() {
    _positionSubscription?.cancel();
    super.dispose();
  }
}
