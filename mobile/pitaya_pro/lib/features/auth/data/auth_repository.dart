import '../../../core/network/api_client.dart';
import '../../../core/storage/token_storage.dart';
import 'models/auth_tokens.dart';

/// Calls PitayaPro.Api's /api/auth/* endpoints and keeps the token pair in
/// [TokenStorage] in sync with whatever the backend just issued.
class AuthRepository {
  AuthRepository({required ApiClient apiClient, required TokenStorage tokenStorage})
      : _apiClient = apiClient,
        _tokenStorage = tokenStorage {
    // ApiClient can't depend on AuthRepository directly (that would be
    // circular, since this class depends on ApiClient) - so it calls back
    // into refreshAccessToken() the first time any authenticated request
    // gets a 401, instead of knowing how to refresh itself.
    _apiClient.refreshTokenHandler = refreshAccessToken;
  }

  final ApiClient _apiClient;
  final TokenStorage _tokenStorage;

  Future<void> register({
    required String email,
    required String password,
    required String confirmPassword,
    required String firstName,
    required String lastName,
    String? phoneNumber,
  }) async {
    await _apiClient.post(
      '/api/auth/register',
      requiresAuth: false,
      body: {
        'email': email,
        'password': password,
        'confirmPassword': confirmPassword,
        'firstName': firstName,
        'lastName': lastName,
        if (phoneNumber != null && phoneNumber.isNotEmpty) 'phoneNumber': phoneNumber,
      },
    );
  }

  Future<AuthTokens> login({required String email, required String password}) async {
    final json = await _apiClient.post(
      '/api/auth/login',
      requiresAuth: false,
      body: {'email': email, 'password': password},
    );
    final tokens = AuthTokens.fromJson(json as Map<String, dynamic>);
    await _tokenStorage.saveTokens(accessToken: tokens.accessToken, refreshToken: tokens.refreshToken);
    return tokens;
  }

  /// Logs out on the server (revokes the refresh token) and always clears
  /// local storage, even if the server call fails - the device should end up
  /// logged out regardless of whether the backend was reachable.
  Future<void> logout() async {
    final refreshToken = await _tokenStorage.readRefreshToken();
    try {
      if (refreshToken != null) {
        await _apiClient.post('/api/auth/logout', requiresAuth: false, body: {'refreshToken': refreshToken});
      }
    } catch (_) {
      // Best-effort - the token will simply sit revoked-or-not on the server,
      // but the user is logged out locally either way.
    } finally {
      await _tokenStorage.clear();
    }
  }

  Future<void> forgotPassword(String email) async {
    await _apiClient.post('/api/auth/forgot-password', requiresAuth: false, body: {'email': email});
  }

  Future<void> resetPassword({
    required String email,
    required String code,
    required String newPassword,
    required String confirmNewPassword,
  }) async {
    await _apiClient.post(
      '/api/auth/reset-password',
      requiresAuth: false,
      body: {
        'email': email,
        'code': code,
        'newPassword': newPassword,
        'confirmNewPassword': confirmNewPassword,
      },
    );
  }

  /// Used both directly (e.g. app startup) and as [ApiClient.refreshTokenHandler].
  /// Returns false (and clears storage) if the refresh token is missing, expired or revoked.
  Future<bool> refreshAccessToken() async {
    final refreshToken = await _tokenStorage.readRefreshToken();
    if (refreshToken == null) {
      return false;
    }

    try {
      final json = await _apiClient.post('/api/auth/refresh', requiresAuth: false, body: {'refreshToken': refreshToken});
      final tokens = AuthTokens.fromJson(json as Map<String, dynamic>);
      await _tokenStorage.saveTokens(accessToken: tokens.accessToken, refreshToken: tokens.refreshToken);
      return true;
    } catch (_) {
      await _tokenStorage.clear();
      return false;
    }
  }

  Future<bool> hasStoredSession() async => await _tokenStorage.readRefreshToken() != null;
}
