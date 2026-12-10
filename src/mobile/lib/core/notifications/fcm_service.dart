import 'dart:async';

import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';

import '../config/app_config.dart';
import '../storage/token_storage.dart';
import 'device_token_remote_data_source.dart';

class FcmService {
  final DeviceTokenRemoteDataSource remoteDataSource;
  final TokenStorage tokenStorage;
  final FirebaseMessaging? _messagingOverride;

  FirebaseMessaging get _messaging =>
      _messagingOverride ?? FirebaseMessaging.instance;

  bool _initialized = false;
  bool _isRegistering = false;
  String? _lastRegisteredToken;

  VoidCallback? onNotificationReceived;

  StreamSubscription<String>? _tokenRefreshSub;
  StreamSubscription<RemoteMessage>? _onMessageSub;
  StreamSubscription<RemoteMessage>? _onMessageOpenedAppSub;

  FcmService({
    required this.remoteDataSource,
    required this.tokenStorage,
    FirebaseMessaging? messaging,
  }) : _messagingOverride = messaging;

  Future<void> init() async {
    if (_initialized) return;
    _initialized = true;

    _tokenRefreshSub = _messaging.onTokenRefresh.listen((newToken) {
      unawaited(_registerTokenIfAuthenticated(newToken));
    });

    _onMessageSub = FirebaseMessaging.onMessage.listen(_handleForegroundMessage);

    _onMessageOpenedAppSub = FirebaseMessaging.onMessageOpenedApp.listen(
      _handleNotificationOpenedApp,
    );

    try {
      final initialMessage = await _messaging.getInitialMessage();
      if (initialMessage != null) {
        _handleInitialMessage(initialMessage);
      }
    } catch (e) {
      debugPrint('Failed to check initial notification message: $e');
    }
  }

  Future<void> registerCurrentDeviceToken() async {
    if (AppConfig.useMockData || !tokenStorage.isAuthenticated) {
      return;
    }

    try {
      final token = await _messaging.getToken();
      await _registerTokenIfAuthenticated(token);
    } catch (e) {
      debugPrint('Failed to obtain FCM token for registration: $e');
    }
  }

  Future<void> unregisterCurrentDeviceToken() async {
    if (AppConfig.useMockData || !tokenStorage.isAuthenticated) {
      _lastRegisteredToken = null;
      return;
    }

    try {
      final token = _lastRegisteredToken ?? await _messaging.getToken();
      if (token == null || token.isEmpty) {
        return;
      }

      await remoteDataSource.unregisterDeviceToken(deviceToken: token);
      debugPrint('FCM device token unregistered');
    } catch (e) {
      debugPrint('FCM device token unregistration failed: $e');
    } finally {
      _lastRegisteredToken = null;
    }
  }

  Future<void> _registerTokenIfAuthenticated(String? token) async {
    if (AppConfig.useMockData || !tokenStorage.isAuthenticated) {
      return;
    }
    if (token == null || token.isEmpty) {
      return;
    }
    if (_isRegistering || _lastRegisteredToken == token) {
      return;
    }

    final deviceType = _getDeviceType();
    if (deviceType == null) {
      debugPrint('Skipping FCM registration on unsupported platform');
      return;
    }

    _isRegistering = true;
    try {
      await remoteDataSource.registerDeviceToken(
        deviceToken: token,
        deviceType: deviceType,
      );
      _lastRegisteredToken = token;
      debugPrint('FCM device token registered');
    } catch (e) {
      debugPrint('FCM device token registration failed: $e');
    } finally {
      _isRegistering = false;
    }
  }

  String? _getDeviceType() {
    if (kIsWeb) return 'web';
    switch (defaultTargetPlatform) {
      case TargetPlatform.android:
        return 'android';
      case TargetPlatform.iOS:
        return 'ios';
      default:
        return null;
    }
  }

  void _handleForegroundMessage(RemoteMessage message) {
    debugPrint('Foreground message received: ${message.messageId}');
    debugPrint('Notification title: ${message.notification?.title}');
    onNotificationReceived?.call();
  }

  void _handleNotificationOpenedApp(RemoteMessage message) {
    debugPrint('Notification opened app from background: ${message.messageId}');
    onNotificationReceived?.call();
  }

  void _handleInitialMessage(RemoteMessage message) {
    debugPrint('Notification opened app from terminated state: ${message.messageId}');
  }

  Future<void> dispose() async {
    await _tokenRefreshSub?.cancel();
    await _onMessageSub?.cancel();
    await _onMessageOpenedAppSub?.cancel();
  }
}

