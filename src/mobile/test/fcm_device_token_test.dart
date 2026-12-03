import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:ecobin/core/constants/api_endpoints.dart';
import 'package:ecobin/core/network/api_client.dart';
import 'package:ecobin/core/notifications/device_token_remote_data_source.dart';
import 'package:ecobin/core/notifications/fcm_service.dart';
import 'package:ecobin/core/storage/token_storage.dart';
import 'package:ecobin/features/auth/data/datasources/auth_remote_data_source.dart';
import 'package:ecobin/features/auth/data/repositories/auth_repository_impl.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _CapturedRequest {
  final String method;
  final String path;
  final Map<String, dynamic> headers;
  final dynamic data;

  _CapturedRequest({
    required this.method,
    required this.path,
    required this.headers,
    required this.data,
  });
}

class _FakeHttpClientAdapter implements HttpClientAdapter {
  final List<_CapturedRequest> requests = [];
  bool failDeviceTokenDelete = false;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requests.add(
      _CapturedRequest(
        method: options.method,
        path: options.path,
        headers: Map<String, dynamic>.from(options.headers),
        data: options.data,
      ),
    );

    if (options.path == ApiEndpoints.login && options.method == 'POST') {
      return ResponseBody.fromString(
        jsonEncode({
          'success': true,
          'data': {
            'accessToken': 'jwt_access_abc',
            'refreshToken': 'jwt_refresh_xyz',
            'user': {
              'userId': 'user-1',
              'email': 'test@ecobin.app',
              'displayName': 'Test User',
              'role': 'USER_CITIZEN',
              'points': 100,
            },
          },
        }),
        200,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    if (options.path == ApiEndpoints.deviceTokens &&
        options.method == 'DELETE' &&
        failDeviceTokenDelete) {
      return ResponseBody.fromString(
        jsonEncode({'success': false, 'message': 'Server error'}),
        500,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    return ResponseBody.fromString(
      jsonEncode({'success': true}),
      200,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

class _TestableFcmService extends FcmService {
  String? fakeToken;

  _TestableFcmService({
    required super.remoteDataSource,
    required super.tokenStorage,
    this.fakeToken,
  });

  @override
  Future<void> registerCurrentDeviceToken() async {
    if (!tokenStorage.isAuthenticated || fakeToken == null) return;
    await remoteDataSource.registerDeviceToken(
      deviceToken: fakeToken!,
      deviceType: 'android',
    );
  }

  @override
  Future<void> unregisterCurrentDeviceToken() async {
    if (!tokenStorage.isAuthenticated || fakeToken == null) return;
    try {
      await remoteDataSource.unregisterDeviceToken(deviceToken: fakeToken!);
    } catch (_) {
      // Must not block logout
    }
  }

  Future<void> simulateTokenRefresh(String newToken) async {
    if (!tokenStorage.isAuthenticated) return;
    fakeToken = newToken;
    await remoteDataSource.registerDeviceToken(
      deviceToken: newToken,
      deviceType: 'android',
    );
  }
}

void main() {
  late TokenStorage tokenStorage;
  late ApiClient apiClient;
  late _FakeHttpClientAdapter adapter;
  late DeviceTokenRemoteDataSourceImpl deviceTokenDataSource;
  late _TestableFcmService fcmService;
  late AuthRepositoryImpl authRepository;

  setUp(() async {
    SharedPreferences.setMockInitialValues({});
    final prefs = await SharedPreferences.getInstance();
    tokenStorage = TokenStorage(prefs);
    apiClient = ApiClient(tokenStorage: tokenStorage);
    adapter = _FakeHttpClientAdapter();
    apiClient.dio.httpClientAdapter = adapter;

    deviceTokenDataSource = DeviceTokenRemoteDataSourceImpl(apiClient: apiClient);
    fcmService = _TestableFcmService(
      remoteDataSource: deviceTokenDataSource,
      tokenStorage: tokenStorage,
      fakeToken: 'fcm_token_initial',
    );

    authRepository = AuthRepositoryImpl(
      remoteDataSource: AuthRemoteDataSourceImpl(apiClient: apiClient),
      tokenStorage: tokenStorage,
      fcmService: fcmService,
    );
  });

  test('login registers device token with authenticated JWT', () async {
    final result = await authRepository.login(
      email: 'test@ecobin.app',
      password: 'password123',
    );

    expect(result.isSuccess, isTrue);
    expect(tokenStorage.isAuthenticated, isTrue);

    expect(adapter.requests.length, 2);
    expect(adapter.requests[0].method, 'POST');
    expect(adapter.requests[0].path, ApiEndpoints.login);

    final registerReq = adapter.requests[1];
    expect(registerReq.method, 'POST');
    expect(registerReq.path, ApiEndpoints.deviceTokens);
    expect(registerReq.headers['Authorization'], 'Bearer jwt_access_abc');
    expect(registerReq.data, {
      'deviceToken': 'fcm_token_initial',
      'deviceType': 'android',
    });
  });

  test('token refresh registers only when authenticated', () async {
    await fcmService.simulateTokenRefresh('fcm_token_logged_out');
    expect(adapter.requests, isEmpty);

    await tokenStorage.saveTokens(accessToken: 'jwt_access_abc');
    await fcmService.simulateTokenRefresh('fcm_token_refreshed');

    expect(adapter.requests.length, 1);
    expect(adapter.requests[0].method, 'POST');
    expect(adapter.requests[0].path, ApiEndpoints.deviceTokens);
    expect(adapter.requests[0].headers['Authorization'], 'Bearer jwt_access_abc');
    expect(adapter.requests[0].data, {
      'deviceToken': 'fcm_token_refreshed',
      'deviceType': 'android',
    });
  });

  test('logout unregisters device token before clearing tokens and calling /auth/logout', () async {
    await tokenStorage.saveTokens(
      accessToken: 'jwt_access_abc',
      refreshToken: 'jwt_refresh_xyz',
    );

    final result = await authRepository.logout();

    expect(result.isSuccess, isTrue);
    expect(tokenStorage.isAuthenticated, isFalse);

    expect(adapter.requests.length, 2);
    final deleteReq = adapter.requests[0];
    expect(deleteReq.method, 'DELETE');
    expect(deleteReq.path, ApiEndpoints.deviceTokens);
    expect(deleteReq.headers['Authorization'], 'Bearer jwt_access_abc');
    expect(deleteReq.data, {'deviceToken': 'fcm_token_initial'});

    final logoutReq = adapter.requests[1];
    expect(logoutReq.method, 'POST');
    expect(logoutReq.path, ApiEndpoints.logout);
  });

  test('logout still succeeds and clears tokens if device-token unregister fails', () async {
    await tokenStorage.saveTokens(
      accessToken: 'jwt_access_abc',
      refreshToken: 'jwt_refresh_xyz',
    );
    adapter.failDeviceTokenDelete = true;

    final result = await authRepository.logout();

    expect(result.isSuccess, isTrue);
    expect(tokenStorage.isAuthenticated, isFalse);
    expect(adapter.requests.length, 2);
    expect(adapter.requests[0].path, ApiEndpoints.deviceTokens);
    expect(adapter.requests[1].path, ApiEndpoints.logout);
  });
}

