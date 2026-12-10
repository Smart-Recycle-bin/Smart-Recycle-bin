import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';
import 'package:dio/dio.dart';
import 'package:ecobin/core/constants/api_endpoints.dart';
import 'package:ecobin/core/network/api_client.dart';
import 'package:ecobin/core/storage/token_storage.dart';
import 'package:ecobin/features/auth/data/datasources/auth_remote_data_source.dart';
import 'package:ecobin/features/auth/data/repositories/auth_repository_impl.dart';
import 'package:ecobin/features/auth/presentation/viewmodels/auth_viewmodel.dart';
import 'package:ecobin/features/auth/presentation/views/forgot_password_view.dart';
import 'package:ecobin/features/auth/presentation/views/login_view.dart';
import 'package:ecobin/features/auth/presentation/views/reset_password_view.dart';
import 'package:ecobin/features/auth/presentation/views/verify_email_view.dart';
import 'package:ecobin/features/map_bins/data/datasources/bins_remote_data_source.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _MapSecureStore implements SecureKeyValueStore {
  final Map<String, String> data = <String, String>{};

  @override
  Future<String?> read({required String key}) async => data[key];

  @override
  Future<void> write({required String key, required String value}) async {
    data[key] = value;
  }

  @override
  Future<void> delete({required String key}) async {
    data.remove(key);
  }
}

class _Adapter implements HttpClientAdapter {
  final Future<ResponseBody> Function(RequestOptions options) handler;

  _Adapter(this.handler);

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) =>
      handler(options);

  @override
  void close({bool force = false}) {}
}

ResponseBody _jsonBody(Map<String, dynamic> body, int statusCode) {
  return ResponseBody.fromString(
    jsonEncode(body),
    statusCode,
    headers: {
      Headers.contentTypeHeader: [Headers.jsonContentType],
    },
  );
}

void main() {
  test(
    'TokenStorage.init migrates plaintext SharedPreferences tokens into secure storage and purges prefs',
    () async {
      SharedPreferences.setMockInitialValues({
        'ecobin_access_token': 'legacy-jwt',
        'ecobin_refresh_token': 'legacy-refresh',
        'ecobin_user_data': jsonEncode({
          'userId': '7',
          'email': 'citizen@ecobin.com',
          'displayName': 'Youssef',
          'role': 'USER_CITIZEN',
        }),
      });
      final prefs = await SharedPreferences.getInstance();
      final secureStore = _MapSecureStore();

      final storage = await TokenStorage.init(
        secureStore: secureStore,
        legacyPrefs: prefs,
      );

      expect(storage.isAuthenticated, isTrue);
      expect(storage.getAccessToken(), 'legacy-jwt');
      expect(storage.getRefreshToken(), 'legacy-refresh');
      expect(storage.getUserData()?['email'], 'citizen@ecobin.com');

      expect(secureStore.data['ecobin_access_token'], 'legacy-jwt');
      expect(secureStore.data['ecobin_refresh_token'], 'legacy-refresh');
      expect(prefs.getString('ecobin_access_token'), isNull);
      expect(prefs.getString('ecobin_refresh_token'), isNull);
      expect(prefs.getString('ecobin_user_data'), isNull);

      await storage.clear();
      expect(storage.isAuthenticated, isFalse);
      expect(secureStore.data, isEmpty);
    },
  );

  test(
    'AuthRepositoryImpl.logout sends stored refreshToken to /auth/logout and clears tokens',
    () async {
      final secureStore = _MapSecureStore();
      SharedPreferences.setMockInitialValues({});
      final prefs = await SharedPreferences.getInstance();
      final storage = await TokenStorage.init(
        secureStore: secureStore,
        legacyPrefs: prefs,
      );
      await storage.saveTokens(
        accessToken: 'jwt-1',
        refreshToken: 'refresh-xyz',
      );

      final recorded = <RequestOptions>[];
      final apiClient = ApiClient(tokenStorage: storage);
      apiClient.dio.httpClientAdapter = _Adapter((options) async {
        recorded.add(options);
        return _jsonBody({'success': true, 'data': {'message': 'ok'}}, 200);
      });

      final repo = AuthRepositoryImpl(
        remoteDataSource: AuthRemoteDataSourceImpl(apiClient: apiClient),
        tokenStorage: storage,
      );

      await repo.logout();

      expect(recorded.length, 1);
      expect(recorded.single.path, ApiEndpoints.logout);
      expect(recorded.single.data, {'refreshToken': 'refresh-xyz'});
      expect(storage.isAuthenticated, isFalse);
      expect(storage.getRefreshToken(), isNull);
    },
  );

  test(
    'ApiClient skips refresh loop on /auth/resend-verification-otp 401 responses',
    () async {
      final storage = TokenStorage();
      await storage.saveTokens(
        accessToken: 'jwt-1',
        refreshToken: 'refresh-1',
      );

      final paths = <String>[];
      var sessionExpiredCalled = false;
      final apiClient = ApiClient(
        tokenStorage: storage,
        onSessionExpired: () => sessionExpiredCalled = true,
      );
      apiClient.dio.httpClientAdapter = _Adapter((options) async {
        paths.add(options.path);
        return _jsonBody({'success': false}, 401);
      });

      await expectLater(
        () => apiClient.dio.post(
          ApiEndpoints.resendVerificationOtp,
          data: {'email': 'citizen@ecobin.com'},
        ),
        throwsA(isA<DioException>()),
      );

      expect(paths, [ApiEndpoints.resendVerificationOtp]);
      expect(sessionExpiredCalled, isFalse);
      expect(storage.getAccessToken(), 'jwt-1');
    },
  );

  test(
    'BinsRemoteDataSourceImpl.getBinDetails calls real /bins/{binId} endpoint instead of mock data',
    () async {
      final storage = TokenStorage();
      await storage.saveTokens(accessToken: 'jwt-1');

      final apiClient = ApiClient(tokenStorage: storage);
      final recordedPaths = <String>[];
      apiClient.dio.httpClientAdapter = _Adapter((options) async {
        recordedPaths.add(options.path);
        return _jsonBody({
          'success': true,
          'data': {
            'binId': 17,
            'name': 'Bin#017',
            'latitude': 30.0555,
            'longitude': 31.2222,
            'district': 'Zamalek',
            'status': 'FULL_80',
            'fillLevel': 80.0,
          },
        }, 200);
      });

      final ds = BinsRemoteDataSourceImpl(apiClient: apiClient);
      final bin = await ds.getBinDetails('17');

      expect(recordedPaths, ['/bins/17']);
      expect(bin.binId, '17');
      expect(bin.name, 'Bin#017');
      expect(bin.district, 'Zamalek');
      expect(bin.status, 'FULL_80');
      expect(bin.fillLevel, 80);
    },
  );

  testWidgets(
    'ForgotPasswordView -> VerifyEmailView(passwordReset) -> ResetPasswordView -> LoginView completes full flow',
    (tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 2.75;
      addTearDown(() => tester.view.resetPhysicalSize());

      final storage = TokenStorage();
      final apiClient = ApiClient(tokenStorage: storage);
      final calls = <(String, dynamic)>[];
      apiClient.dio.httpClientAdapter = _Adapter((options) async {
        calls.add((options.path, options.data));
        return _jsonBody({'success': true, 'data': {'verified': true, 'message': 'ok'}}, 200);
      });

      final authVm = AuthViewModel(
        authRepository: AuthRepositoryImpl(
          remoteDataSource: AuthRemoteDataSourceImpl(apiClient: apiClient),
          tokenStorage: storage,
        ),
      );

      await tester.pumpWidget(
        ChangeNotifierProvider<AuthViewModel>.value(
          value: authVm,
          child: const MaterialApp(home: ForgotPasswordView()),
        ),
      );

      await tester.enterText(find.byType(TextField), 'citizen@ecobin.com');
      await tester.tap(find.text('Send OTP'));
      await tester.pumpAndSettle();

      expect(find.text('Verify Reset Code'), findsOneWidget);
      expect(calls.length, 1);
      expect(calls[0].$1, ApiEndpoints.forgotPassword);
      expect(calls[0].$2, {'email': 'citizen@ecobin.com'});

      final otpFields = find.byType(TextField);
      expect(otpFields, findsNWidgets(5));
      for (var i = 0; i < 5; i++) {
        await tester.enterText(otpFields.at(i), '${i + 1}');
      }
      await tester.tap(find.text('Verify'));
      await tester.pumpAndSettle();

      expect(find.byType(ResetPasswordView), findsOneWidget);
      expect(calls.length, 2);
      expect(calls[1].$1, ApiEndpoints.verifyResetOtp);
      expect(calls[1].$2, {'email': 'citizen@ecobin.com', 'otp': '12345'});

      final pwdFields = find.byType(TextField);
      expect(pwdFields, findsNWidgets(2));
      await tester.enterText(pwdFields.at(0), 'NewPass@2026');
      await tester.enterText(pwdFields.at(1), 'NewPass@2026');
      await tester.tap(find.text('Update Password'));
      await tester.pumpAndSettle();

      expect(find.byType(LoginView), findsOneWidget);
      expect(calls.length, 3);
      expect(calls[2].$1, ApiEndpoints.resetPassword);
      expect(calls[2].$2, {
        'email': 'citizen@ecobin.com',
        'otp': '12345',
        'newPassword': 'NewPass@2026',
      });
    },
  );

  testWidgets(
    'VerifyEmailView supports Resend Code cooldown and verifyEmail endpoint',
    (tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 2.75;
      addTearDown(() => tester.view.resetPhysicalSize());

      final storage = TokenStorage();
      final apiClient = ApiClient(tokenStorage: storage);
      final calls = <(String, dynamic)>[];
      apiClient.dio.httpClientAdapter = _Adapter((options) async {
        calls.add((options.path, options.data));
        return _jsonBody({'success': true, 'data': {'message': 'ok'}}, 200);
      });

      final authVm = AuthViewModel(
        authRepository: AuthRepositoryImpl(
          remoteDataSource: AuthRemoteDataSourceImpl(apiClient: apiClient),
          tokenStorage: storage,
        ),
      );

      await tester.pumpWidget(
        ChangeNotifierProvider<AuthViewModel>.value(
          value: authVm,
          child: const MaterialApp(
            home: VerifyEmailView(email: 'newuser@ecobin.com'),
          ),
        ),
      );

      await tester.tap(find.text('Resend Code'));
      await tester.pumpAndSettle();
      expect(calls.length, 1);
      expect(calls[0].$1, ApiEndpoints.resendVerificationOtp);
      expect(calls[0].$2, {'email': 'newuser@ecobin.com'});
      expect(find.text('Resend in 60s'), findsOneWidget);

      final otpFields = find.byType(TextField);
      for (var i = 0; i < 5; i++) {
        await tester.enterText(otpFields.at(i), '5');
      }
      await tester.tap(find.text('Verify'));
      await tester.pumpAndSettle();

      expect(find.byType(LoginView), findsOneWidget);
      expect(calls.length, 2);
      expect(calls[1].$1, ApiEndpoints.verifyEmail);
      expect(calls[1].$2, {'email': 'newuser@ecobin.com', 'otp': '55555'});
    },
  );
}
