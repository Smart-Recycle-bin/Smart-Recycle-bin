import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';

abstract class SecureKeyValueStore {
  Future<String?> read({required String key});
  Future<void> write({required String key, required String value});
  Future<void> delete({required String key});
}

class _FlutterSecureKeyValueStore implements SecureKeyValueStore {
  final FlutterSecureStorage _storage;

  _FlutterSecureKeyValueStore([FlutterSecureStorage? storage])
      : _storage = storage ?? const FlutterSecureStorage();

  @override
  Future<String?> read({required String key}) => _storage.read(key: key);

  @override
  Future<void> write({required String key, required String value}) =>
      _storage.write(key: key, value: value);

  @override
  Future<void> delete({required String key}) => _storage.delete(key: key);
}

class _InMemoryKeyValueStore implements SecureKeyValueStore {
  final Map<String, String> _entries = <String, String>{};

  @override
  Future<String?> read({required String key}) async => _entries[key];

  @override
  Future<void> write({required String key, required String value}) async {
    _entries[key] = value;
  }

  @override
  Future<void> delete({required String key}) async {
    _entries.remove(key);
  }
}

class TokenStorage {
  static const _keyAccessToken = 'ecobin_access_token';
  static const _keyRefreshToken = 'ecobin_refresh_token';
  static const _keyUserData = 'ecobin_user_data';

  final SecureKeyValueStore _store;
  String? _accessToken;
  String? _refreshToken;
  String? _userDataJson;

  /// Test-friendly constructor backed by an isolated in-memory store (plus
  /// optional legacy [prefs] read fallback during tests). Production code must
  /// use [TokenStorage.init].
  TokenStorage([SharedPreferences? prefs]) : _store = _InMemoryKeyValueStore() {
    if (prefs != null) {
      _accessToken = prefs.getString(_keyAccessToken);
      _refreshToken = prefs.getString(_keyRefreshToken);
      _userDataJson = prefs.getString(_keyUserData);
    }
  }

  @visibleForTesting
  TokenStorage.withStore(this._store);

  /// Initializes encrypted storage (Keystore / Keychain) and migrates any
  /// legacy plaintext tokens out of [SharedPreferences].
  static Future<TokenStorage> init({
    SecureKeyValueStore? secureStore,
    SharedPreferences? legacyPrefs,
  }) async {
    final store = secureStore ?? _FlutterSecureKeyValueStore();
    final tokenStorage = TokenStorage.withStore(store);

    final prefs = legacyPrefs ?? await SharedPreferences.getInstance();
    await tokenStorage._loadAndMigrateLegacyPrefs(prefs);
    return tokenStorage;
  }

  Future<void> _loadAndMigrateLegacyPrefs(SharedPreferences prefs) async {
    try {
      _accessToken = await _store.read(key: _keyAccessToken);
      _refreshToken = await _store.read(key: _keyRefreshToken);
      _userDataJson = await _store.read(key: _keyUserData);
    } catch (_) {
      // Fall back to empty cache if platform keystore cannot decrypt stale state.
    }

    final legacyAccess = prefs.getString(_keyAccessToken);
    final legacyRefresh = prefs.getString(_keyRefreshToken);
    final legacyUser = prefs.getString(_keyUserData);

    if (_accessToken == null && legacyAccess != null && legacyAccess.isNotEmpty) {
      _accessToken = legacyAccess;
      await _safeWrite(_keyAccessToken, legacyAccess);
    }
    if (_refreshToken == null &&
        legacyRefresh != null &&
        legacyRefresh.isNotEmpty) {
      _refreshToken = legacyRefresh;
      await _safeWrite(_keyRefreshToken, legacyRefresh);
    }
    if (_userDataJson == null && legacyUser != null && legacyUser.isNotEmpty) {
      _userDataJson = legacyUser;
      await _safeWrite(_keyUserData, legacyUser);
    }

    if (legacyAccess != null) await prefs.remove(_keyAccessToken);
    if (legacyRefresh != null) await prefs.remove(_keyRefreshToken);
    if (legacyUser != null) await prefs.remove(_keyUserData);
  }

  Future<void> _safeWrite(String key, String value) async {
    try {
      await _store.write(key: key, value: value);
    } catch (_) {}
  }

  Future<void> _safeDelete(String key) async {
    try {
      await _store.delete(key: key);
    } catch (_) {}
  }

  String? getAccessToken() => _accessToken;

  String? getRefreshToken() => _refreshToken;

  Future<void> saveTokens({
    required String accessToken,
    String? refreshToken,
  }) async {
    _accessToken = accessToken;
    await _safeWrite(_keyAccessToken, accessToken);
    if (refreshToken != null) {
      _refreshToken = refreshToken;
      await _safeWrite(_keyRefreshToken, refreshToken);
    }
  }

  Future<void> saveUserData(Map<String, dynamic> userData) async {
    final encoded = jsonEncode(userData);
    _userDataJson = encoded;
    await _safeWrite(_keyUserData, encoded);
  }

  Map<String, dynamic>? getUserData() {
    final raw = _userDataJson;
    if (raw == null) return null;
    try {
      return jsonDecode(raw) as Map<String, dynamic>;
    } catch (_) {
      return null;
    }
  }

  bool get isAuthenticated =>
      _accessToken != null && _accessToken!.isNotEmpty;

  Future<void> clear() async {
    _accessToken = null;
    _refreshToken = null;
    _userDataJson = null;
    await _safeDelete(_keyAccessToken);
    await _safeDelete(_keyRefreshToken);
    await _safeDelete(_keyUserData);
  }
}
