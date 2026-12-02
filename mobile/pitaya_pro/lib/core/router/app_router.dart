import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../features/auth/presentation/providers/auth_provider.dart';
import '../../features/auth/presentation/screens/forgot_password_screen.dart';
import '../../features/auth/presentation/screens/login_screen.dart';
import '../../features/auth/presentation/screens/register_screen.dart';
import '../../features/auth/presentation/screens/reset_password_screen.dart';
import '../../features/farms/data/models/farm_block_model.dart';
import '../../features/farms/data/models/farm_model.dart';
import '../../features/farms/presentation/screens/farm_block_form_screen.dart';
import '../../features/farms/presentation/screens/farm_detail_screen.dart';
import '../../features/farms/presentation/screens/farm_form_screen.dart';
import '../../features/farms/presentation/screens/farm_list_screen.dart';

const _authRoutes = {'/login', '/register', '/forgot-password', '/reset-password'};

/// Bridges Riverpod's [authStatusProvider] to go_router's [Listenable]-based
/// refresh mechanism, so a login/logout/session-expiry re-runs `redirect`
/// immediately instead of waiting for the next unrelated navigation.
class _AuthRefreshNotifier extends ChangeNotifier {
  _AuthRefreshNotifier(Ref ref) {
    ref.listen<AuthStatus>(authStatusProvider, (_, _) => notifyListeners());
  }
}

final _authRefreshNotifierProvider = Provider<_AuthRefreshNotifier>((ref) => _AuthRefreshNotifier(ref));

final appRouterProvider = Provider<GoRouter>((ref) {
  final refreshNotifier = ref.watch(_authRefreshNotifierProvider);

  return GoRouter(
    initialLocation: '/splash',
    refreshListenable: refreshNotifier,
    redirect: (context, state) {
      final status = ref.read(authStatusProvider);
      final location = state.matchedLocation;

      if (status == AuthStatus.unknown) {
        return location == '/splash' ? null : '/splash';
      }
      if (status == AuthStatus.unauthenticated) {
        return _authRoutes.contains(location) ? null : '/login';
      }
      // authenticated
      if (location == '/splash' || _authRoutes.contains(location)) {
        return '/farms';
      }
      return null;
    },
    routes: [
      GoRoute(path: '/splash', builder: (context, state) => const _SplashScreen()),
      GoRoute(path: '/login', builder: (context, state) => const LoginScreen()),
      GoRoute(path: '/register', builder: (context, state) => const RegisterScreen()),
      GoRoute(path: '/forgot-password', builder: (context, state) => const ForgotPasswordScreen()),
      GoRoute(
        path: '/reset-password',
        builder: (context, state) => ResetPasswordScreen(email: state.extra as String? ?? ''),
      ),
      GoRoute(
        path: '/farms',
        builder: (context, state) => const FarmListScreen(),
        routes: [
          GoRoute(path: 'new', builder: (context, state) => const FarmFormScreen()),
          GoRoute(
            path: ':farmId',
            builder: (context, state) => FarmDetailScreen(farmId: int.parse(state.pathParameters['farmId']!)),
            routes: [
              GoRoute(
                path: 'edit',
                builder: (context, state) => FarmFormScreen(farm: state.extra as Farm?),
              ),
              GoRoute(
                path: 'blocks/new',
                builder: (context, state) =>
                    FarmBlockFormScreen(farmId: int.parse(state.pathParameters['farmId']!)),
              ),
              GoRoute(
                path: 'blocks/:blockId/edit',
                builder: (context, state) => FarmBlockFormScreen(
                  farmId: int.parse(state.pathParameters['farmId']!),
                  block: state.extra as FarmBlock?,
                ),
              ),
            ],
          ),
        ],
      ),
    ],
  );
});

class _SplashScreen extends StatelessWidget {
  const _SplashScreen();

  @override
  Widget build(BuildContext context) {
    return const Scaffold(body: Center(child: CircularProgressIndicator()));
  }
}
