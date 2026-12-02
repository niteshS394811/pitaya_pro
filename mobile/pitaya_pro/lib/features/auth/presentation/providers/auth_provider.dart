import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_client.dart';
import '../../../../core/storage/token_storage.dart';
import '../../data/auth_repository.dart';

final tokenStorageProvider = Provider<TokenStorage>((ref) => TokenStorage());

final apiClientProvider = Provider<ApiClient>((ref) {
  return ApiClient(tokenStorage: ref.watch(tokenStorageProvider));
});

final authRepositoryProvider = Provider<AuthRepository>((ref) {
  return AuthRepository(apiClient: ref.watch(apiClientProvider), tokenStorage: ref.watch(tokenStorageProvider));
});

/// [unknown] is the brief moment at app startup before we've checked whether
/// a refresh token is already stored - the router shows a splash screen for
/// it instead of flashing the login screen first.
enum AuthStatus { unknown, authenticated, unauthenticated }

class AuthStatusNotifier extends StateNotifier<AuthStatus> {
  AuthStatusNotifier(this._repository) : super(AuthStatus.unknown) {
    _loadInitialSession();
  }

  final AuthRepository _repository;

  Future<void> _loadInitialSession() async {
    final hasSession = await _repository.hasStoredSession();
    state = hasSession ? AuthStatus.authenticated : AuthStatus.unauthenticated;
  }

  Future<void> login({required String email, required String password}) async {
    await _repository.login(email: email, password: password);
    state = AuthStatus.authenticated;
  }

  Future<void> logout() async {
    await _repository.logout();
    state = AuthStatus.unauthenticated;
  }

  /// Called when a background token refresh fails (e.g. the refresh token
  /// was revoked or expired) so the router sends the user back to login.
  void markSessionExpired() {
    state = AuthStatus.unauthenticated;
  }
}

final authStatusProvider = StateNotifierProvider<AuthStatusNotifier, AuthStatus>((ref) {
  return AuthStatusNotifier(ref.watch(authRepositoryProvider));
});
