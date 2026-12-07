import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';
import 'package:ecobin/core/utils/result.dart';
import 'package:ecobin/features/auth/domain/entities/user_entity.dart';
import 'package:ecobin/features/auth/domain/repositories/auth_repository.dart';
import 'package:ecobin/features/auth/presentation/viewmodels/auth_viewmodel.dart';
import 'package:ecobin/features/collector_bins/data/models/collector_bin_model.dart';
import 'package:ecobin/features/collector_bins/domain/entities/collector_bin_entity.dart';
import 'package:ecobin/features/collector_bins/domain/repositories/collector_bins_repository.dart';
import 'package:ecobin/features/collector_bins/presentation/viewmodels/collector_bins_viewmodel.dart';
import 'package:ecobin/features/collector_bins/presentation/views/collector_all_bins_view.dart';
import 'package:ecobin/features/collector_bins/presentation/views/collector_bin_details_view.dart';
import 'package:ecobin/features/notifications/domain/entities/notification_entity.dart';
import 'package:ecobin/features/notifications/domain/repositories/notifications_repository.dart';
import 'package:ecobin/features/notifications/presentation/viewmodels/notifications_viewmodel.dart';
import 'package:ecobin/features/notifications/presentation/views/notifications_view.dart';
import 'package:ecobin/features/profile/domain/entities/support_ticket_entity.dart';
import 'package:ecobin/features/profile/domain/repositories/profile_repository.dart';
import 'package:ecobin/features/profile/presentation/viewmodels/profile_viewmodel.dart';
import 'package:ecobin/features/profile/presentation/views/profile_view.dart';
import 'package:ecobin/features/shell/presentation/views/collector_shell_view.dart';

class _FakeCollectorBinsRepo implements CollectorBinsRepository {
  List<CollectorBinEntity> items = [
    CollectorBinEntity(
      binId: '101',
      name: 'Tahrir Main Hub',
      serialNumber: 'BIN-101',
      area: 'Tahrir Square',
      district: 'Downtown Cairo',
      latitude: 30.0444,
      longitude: 31.2357,
      status: 'NEEDS_SERVICE_95',
      fillLevel: 96,
      closeToFillAlert: true,
      overflowAlert: true,
      predictedFullAt: DateTime.now().add(const Duration(hours: 2)),
      lastServicedAt: DateTime.now().subtract(const Duration(days: 2)),
      compartments: [
        CollectorBinCompartment(wasteType: 'PLASTIC', itemCount: 19, capacity: 20, fillLevel: 95),
        CollectorBinCompartment(wasteType: 'METAL', itemCount: 4, capacity: 20, fillLevel: 20),
        CollectorBinCompartment(wasteType: 'PAPER', itemCount: 2, capacity: 20, fillLevel: 10),
        CollectorBinCompartment(wasteType: 'ORGANIC', itemCount: 0, capacity: 20, fillLevel: 0),
        CollectorBinCompartment(wasteType: 'TRASH', itemCount: 1, capacity: 20, fillLevel: 5),
      ],
    ),
    CollectorBinEntity(
      binId: '210',
      name: 'Ramses Point',
      serialNumber: 'BIN-210',
      area: 'Ramses Square',
      district: 'Downtown Cairo',
      latitude: 30.0626,
      longitude: 31.2468,
      status: 'FULL_80',
      fillLevel: 84,
      closeToFillAlert: true,
      overflowAlert: false,
      predictedFullAt: DateTime.now().add(const Duration(hours: 10)),
      lastServicedAt: DateTime.now().subtract(const Duration(days: 1)),
      compartments: [
        CollectorBinCompartment(wasteType: 'PLASTIC', itemCount: 14, capacity: 20, fillLevel: 70),
        CollectorBinCompartment(wasteType: 'METAL', itemCount: 17, capacity: 20, fillLevel: 85),
      ],
    ),
  ];

  bool servicedCalled = false;

  @override
  Future<Result<List<CollectorBinEntity>>> getAssignedBins() async =>
      Result.success(List.of(items));

  @override
  Future<Result<CollectorBinEntity>> getBinDetails(String binId) async =>
      Result.success(items.firstWhere((b) => b.binId == binId));

  @override
  Future<Result<ServiceBinResult>> serviceBin(String binId) async {
    servicedCalled = true;
    final now = DateTime.now();
    items = items
        .map((b) => b.binId == binId
            ? b.copyWith(
                status: 'AVAILABLE',
                fillLevel: 0,
                closeToFillAlert: false,
                overflowAlert: false,
                lastServicedAt: now,
                compartments: b.compartments
                    .map(
                      (c) => CollectorBinCompartment(
                        wasteType: c.wasteType,
                        itemCount: 0,
                        capacity: c.capacity,
                        fillLevel: 0,
                      ),
                    )
                    .toList(),
              )
            : b)
        .toList();
    return Result.success(
      ServiceBinResult(
        binId: binId,
        status: 'AVAILABLE',
        fillLevel: 0,
        servicedAt: now,
      ),
    );
  }
}

class _FakeNotificationsRepo implements NotificationsRepository {
  List<NotificationEntity> items = [
    NotificationEntity(
      notificationId: 10,
      title: 'New Bin Assigned',
      message: 'You have been assigned to Tahrir Main Hub.',
      type: 'info',
      resourceType: 'SMART_BIN',
      resourceId: '101',
      createdAt: DateTime.now().subtract(const Duration(minutes: 5)),
      isRead: false,
    ),
  ];

  @override
  Future<Result<List<NotificationEntity>>> getNotifications({
    int page = 1,
    int pageSize = 20,
  }) async =>
      Result.success(page == 1 ? List.of(items) : const []);

  @override
  Future<Result<int>> getUnreadCount() async =>
      Result.success(items.where((n) => !n.isRead).length);

  @override
  Future<Result<bool>> markAsRead(int notificationId) async {
    items = items
        .map((n) => n.notificationId == notificationId
            ? n.copyWith(isRead: true, readAt: DateTime.now())
            : n)
        .toList();
    return const Result.success(true);
  }

  @override
  Future<Result<int>> markAllAsRead() async {
    items = items
        .map((n) => n.copyWith(isRead: true, readAt: DateTime.now()))
        .toList();
    return const Result.success(0);
  }
}

class _FakeCollectorProfileRepo implements ProfileRepository {
  @override
  Future<Result<UserEntity>> getProfile() async => const Result.success(
        UserEntity(
          userId: '12',
          email: 'collector@ecobin.com',
          displayName: 'Tarek Mansour',
          role: 'OPS_COLLECTOR',
          phoneNumber: '+201123456789',
          district: 'Downtown Cairo',
          points: 0,
        ),
      );

  @override
  Future<Result<List<SupportTicketEntity>>> getSupportTickets() async =>
      const Result.success([]);

  @override
  Future<Result<SupportTicketEntity>> submitSupportTicket({
    required String category,
    required String description,
    String? sessionId,
  }) =>
      throw UnimplementedError();

  @override
  Future<Result<UserEntity>> updateProfile({
    String? displayName,
    String? phoneNumber,
    String? profilePhotoUrl,
    List<int>? photoBytes,
    String? photoFileName,
    bool removePhoto = false,
  }) =>
      throw UnimplementedError();
}

class _FakeAuthRepo implements AuthRepository {
  @override
  Future<Result<void>> logout() async => const Result.success(null);

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

void main() {
  test('CollectorBinModel parses extended assigned bin payload', () {
    final model = CollectorBinModel.fromJson({
      'binId': 101,
      'name': 'Tahrir Main Hub',
      'serialNumber': 'BIN-101',
      'area': 'Tahrir Square',
      'district': 'Downtown Cairo',
      'latitude': 30.0444,
      'longitude': 31.2357,
      'status': 'FULL_80',
      'fillLevel': 84.0,
      'closeToFillAlert': true,
      'overflowAlert': false,
      'predictedFullAt': '2026-12-07T18:00:00Z',
      'lastServicedAt': '2026-12-06T12:00:00Z',
      'compartments': [
        {'wasteType': 'PLASTIC', 'itemCount': 7, 'capacity': 20, 'fillLevel': 35.0},
        {'wasteType': 'METAL', 'itemCount': 4, 'capacity': 20, 'fillLevel': 20.0},
      ],
    });

    expect(model.binId, '101');
    expect(model.name, 'Tahrir Main Hub');
    expect(model.isCloseToFill, true);
    expect(model.isOverflow, false);
    expect(model.locationLabel, 'Tahrir Square, Downtown Cairo');
    expect(model.lastServicedAt, isNotNull);
    expect(model.compartments.length, 2);
    expect(model.compartments.first.wasteType, 'PLASTIC');
    expect(model.compartments.first.itemCount, 7);
    expect(model.compartments.first.fillPercentRounded, 35);
  });

  testWidgets('CollectorShellView hides Wallet/Marketplace and shows Collector tabs', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 2.75;
    addTearDown(() => tester.view.resetPhysicalSize());

    final binsVm = CollectorBinsViewModel(collectorBinsRepository: _FakeCollectorBinsRepo());
    final notifVm = NotificationsViewModel(notificationsRepository: _FakeNotificationsRepo());
    final profileVm = ProfileViewModel(profileRepository: _FakeCollectorProfileRepo());
    final authVm = AuthViewModel(authRepository: _FakeAuthRepo());

    await tester.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider.value(value: binsVm),
          ChangeNotifierProvider.value(value: notifVm),
          ChangeNotifierProvider.value(value: profileVm),
          ChangeNotifierProvider.value(value: authVm),
        ],
        child: const MaterialApp(home: CollectorShellView()),
      ),
    );
    await tester.pump(const Duration(milliseconds: 200));

    expect(find.text('Map'), findsOneWidget);
    expect(find.text('My Bins'), findsOneWidget);
    expect(find.text('Alerts'), findsOneWidget);
    expect(find.text('Profile'), findsOneWidget);
    expect(find.text('Wallet'), findsNothing);
    expect(find.text('Market'), findsNothing);
    expect(find.text('Direction'), findsOneWidget);
    expect(find.text('Bin Data'), findsOneWidget);

    // Open Collector Bin Data quick modal via the second button
    await tester.tap(find.text('Bin Data'));
    await tester.pump(const Duration(milliseconds: 300));
    expect(find.text('Mark Serviced'), findsOneWidget);
    expect(find.text('Full Details'), findsOneWidget);
  });

  testWidgets('CollectorAllBinsView filters bins and CollectorBinDetailsView services bin', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 2.75;
    addTearDown(() => tester.view.resetPhysicalSize());

    final repo = _FakeCollectorBinsRepo();
    final binsVm = CollectorBinsViewModel(collectorBinsRepository: repo);
    final notifVm = NotificationsViewModel(notificationsRepository: _FakeNotificationsRepo());
    await binsVm.fetchAssignedBins();

    await tester.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider.value(value: binsVm),
          ChangeNotifierProvider.value(value: notifVm),
        ],
        child: const MaterialApp(home: CollectorAllBinsView()),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Tahrir Main Hub'), findsOneWidget);
    expect(find.text('Ramses Point'), findsOneWidget);

    await tester.tap(find.text('Overflow 95%+'));
    await tester.pumpAndSettle();
    expect(find.text('Tahrir Main Hub'), findsOneWidget);
    expect(find.text('Ramses Point'), findsNothing);

    await tester.tap(find.text('Details'));
    await tester.pumpAndSettle();
    expect(find.byType(CollectorBinDetailsView), findsOneWidget);
    expect(find.text('COMPARTMENTS (ITEMS / 20)'), findsOneWidget);
    expect(find.text('19/20'), findsOneWidget);

    await tester.tap(find.text('Mark Serviced'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Mark Serviced').last);
    await tester.pumpAndSettle();

    expect(repo.servicedCalled, true);
    expect(binsVm.bins.firstWhere((b) => b.binId == '101').fillPercentRounded, 0);
  });

  testWidgets('Collector ProfileView hides My Vouchers and shows district', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 2.75;
    addTearDown(() => tester.view.resetPhysicalSize());

    final profileVm = ProfileViewModel(profileRepository: _FakeCollectorProfileRepo());
    final authVm = AuthViewModel(authRepository: _FakeAuthRepo());

    await tester.pumpWidget(
      MultiProvider(
        providers: [
          ChangeNotifierProvider.value(value: profileVm),
          ChangeNotifierProvider.value(value: authVm),
        ],
        child: const MaterialApp(home: ProfileView(isInsideShell: true)),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Tarek Mansour'), findsOneWidget);
    expect(find.text('Collector • Downtown Cairo'), findsOneWidget);
    expect(find.text('My Vouchers'), findsNothing);
    expect(find.text('Edit info'), findsOneWidget);
    expect(find.text('Support'), findsOneWidget);
  });

  testWidgets('NotificationsView marks all notifications as read', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 2.75;
    addTearDown(() => tester.view.resetPhysicalSize());

    final notifVm = NotificationsViewModel(notificationsRepository: _FakeNotificationsRepo());

    await tester.pumpWidget(
      MultiProvider(
        providers: [ChangeNotifierProvider.value(value: notifVm)],
        child: const MaterialApp(home: NotificationsView()),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('New Bin Assigned'), findsOneWidget);
    expect(find.text('1 unread'), findsOneWidget);

    await tester.tap(find.text('Mark all read'));
    await tester.pumpAndSettle();

    expect(notifVm.unreadCount, 0);
    expect(find.text('1 unread'), findsNothing);
  });
}
