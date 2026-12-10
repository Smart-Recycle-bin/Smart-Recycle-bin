import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:ecobin/core/constants/api_endpoints.dart';
import 'package:ecobin/core/network/api_client.dart';
import 'package:ecobin/core/storage/token_storage.dart';
import 'package:ecobin/features/notifications/data/datasources/notifications_remote_data_source.dart';
import 'package:ecobin/features/notifications/data/repositories/notifications_repository_impl.dart';
import 'package:ecobin/features/notifications/presentation/viewmodels/notifications_viewmodel.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _FakeNotificationsAdapter implements HttpClientAdapter {
  final List<RequestOptions> requests = [];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requests.add(options);

    if (options.path == ApiEndpoints.notifications && options.method == 'GET') {
      return ResponseBody.fromString(
        jsonEncode({
          'success': true,
          'data': [
            {
              'notificationId': 42,
              'title': 'Bin Reward',
              'message': 'You earned 50 points.',
              'type': 'info',
              'resourceType': 'session',
              'resourceId': '101',
              'createdAt': '2026-12-06T01:00:00Z',
              'expiresAt': null,
              'isRead': false,
              'readAt': null,
            },
          ],
        }),
        200,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    if (options.path == ApiEndpoints.notificationsUnreadCount &&
        options.method == 'GET') {
      return ResponseBody.fromString(
        jsonEncode({
          'success': true,
          'data': {'unreadCount': 1},
        }),
        200,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    if (options.path == ApiEndpoints.markNotificationRead(42) &&
        options.method == 'PATCH') {
      return ResponseBody.fromString(
        jsonEncode({
          'success': true,
          'data': {'notificationId': 42, 'isRead': true},
        }),
        200,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    return ResponseBody.fromString(
      jsonEncode({'success': false}),
      404,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

void main() {
  late TokenStorage tokenStorage;
  late ApiClient apiClient;
  late _FakeNotificationsAdapter adapter;
  late NotificationsViewModel viewModel;

  setUp(() async {
    SharedPreferences.setMockInitialValues({});
    final prefs = await SharedPreferences.getInstance();
    tokenStorage = TokenStorage(prefs);
    await tokenStorage.saveTokens(accessToken: 'jwt_test_token');

    apiClient = ApiClient(tokenStorage: tokenStorage);
    adapter = _FakeNotificationsAdapter();
    apiClient.dio.httpClientAdapter = adapter;

    final dataSource = NotificationsRemoteDataSourceImpl(apiClient: apiClient);
    final repo = NotificationsRepositoryImpl(remoteDataSource: dataSource);
    viewModel = NotificationsViewModel(notificationsRepository: repo);
  });

  test('fetchNotifications, fetchUnreadCount, and markAsRead work with backend contract', () async {
    await viewModel.fetchNotifications(refresh: true);

    expect(viewModel.errorMessage, isNull);
    expect(viewModel.notifications.length, 1);
    expect(viewModel.notifications.first.notificationId, 42);
    expect(viewModel.notifications.first.title, 'Bin Reward');
    expect(viewModel.notifications.first.isRead, isFalse);
    expect(viewModel.unreadCount, 1);

    await viewModel.markAsRead(42);
    expect(viewModel.notifications.first.isRead, isTrue);
    expect(viewModel.unreadCount, 0);

    expect(adapter.requests[0].path, ApiEndpoints.notifications);
    expect(adapter.requests[0].headers['Authorization'], 'Bearer jwt_test_token');
    expect(adapter.requests[1].path, ApiEndpoints.notificationsUnreadCount);
    expect(adapter.requests[2].path, ApiEndpoints.markNotificationRead(42));
    expect(adapter.requests[2].method, 'PATCH');
  });
}
