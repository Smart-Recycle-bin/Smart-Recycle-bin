import 'package:flutter/material.dart';
import '../../../../core/utils/provider_helpers.dart';
import '../../../collector_bins/presentation/viewmodels/collector_bins_viewmodel.dart';
import '../../../collector_bins/presentation/views/collector_all_bins_view.dart';
import '../../../collector_bins/presentation/views/collector_map_view.dart';
import '../../../notifications/presentation/viewmodels/notifications_viewmodel.dart';
import '../../../notifications/presentation/views/notifications_view.dart';
import '../../../profile/presentation/viewmodels/profile_viewmodel.dart';
import '../../../profile/presentation/views/profile_view.dart';
import '../widgets/collector_bottom_nav_bar.dart';

class CollectorShellView extends StatefulWidget {
  final int initialIndex;

  const CollectorShellView({super.key, this.initialIndex = 0});

  @override
  State<CollectorShellView> createState() => _CollectorShellViewState();
}

class _CollectorShellViewState extends State<CollectorShellView> {
  late int _currentIndex;

  @override
  void initState() {
    super.initState();
    _currentIndex = widget.initialIndex;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      context.maybeRead<ProfileViewModel>()?.fetchProfile();
      context.maybeRead<NotificationsViewModel>()?.fetchUnreadCount();
    });
  }

  void _onItemTapped(int index) {
    setState(() {
      _currentIndex = index;
    });

    switch (index) {
      case 0:
      case 1:
        context.maybeRead<CollectorBinsViewModel>()?.fetchAssignedBins();
        break;
      case 2:
        context.maybeRead<NotificationsViewModel>()?.fetchNotifications();
        break;
      case 3:
        context.maybeRead<ProfileViewModel>()?.fetchProfile();
        break;
    }
  }

  @override
  Widget build(BuildContext context) {
    final pages = <Widget>[
      CollectorMapView(
        onOpenAllBins: () => _onItemTapped(1),
      ),
      CollectorAllBinsView(
        onShowOnMap: (bin) {
          final vm = context.maybeRead<CollectorBinsViewModel>();
          vm?.selectBin(bin, startNavigation: true);
          _onItemTapped(0);
        },
      ),
      const NotificationsView(isInsideShell: true),
      const ProfileView(isInsideShell: true),
    ];

    return Scaffold(
      body: IndexedStack(
        index: _currentIndex.clamp(0, pages.length - 1),
        children: pages,
      ),
      bottomNavigationBar: CollectorBottomNavBar(
        currentIndex: _currentIndex,
        onItemTapped: _onItemTapped,
      ),
    );
  }
}
