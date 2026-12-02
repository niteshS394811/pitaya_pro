import 'package:flutter_secure_storage/flutter_secure_storage.dart';

/// Holds the access/refresh token pair in the platform keychain/keystore
/// (Keychain on iOS, EncryptedSharedPreferences on Android) - never in plain
/// SharedPreferences, since these tokens are equivalent to a password.
class TokenStorage {
  TokenStorage({FlutterSecureStorage? storage}) : _storage = storage ?? const FlutterSecureStorage();

  final FlutterSecureStorage _storage;

  static const _accessTokenKey = 'pitaya_access_token';
  static const _refreshTokenKey = 'pitaya_refresh_token';

  Future<void> saveTokens({required String accessToken, required String refreshToken}) async {
    await _storage.write(key: _accessTokenKey, value: accessToken);
    await _storage.write(key: _refreshTokenKey, value: refreshToken);
  }

  Future<String?> readAccessToken() => _storage.read(key: _accessTokenKey);

  Future<String?> readRefreshToken() => _storage.read(key: _refreshTokenKey);

  Future<void> clear() async {
    await _storage.delete(key: _accessTokenKey);
    await _storage.delete(key: _refreshTokenKey);
  }
}
