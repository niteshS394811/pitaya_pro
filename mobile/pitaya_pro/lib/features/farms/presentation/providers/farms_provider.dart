import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../../auth/presentation/providers/auth_provider.dart';
import '../../data/farms_repository.dart';
import '../../data/models/farm_model.dart';

final farmsRepositoryProvider = Provider<FarmsRepository>((ref) => FarmsRepository(ref.watch(apiClientProvider)));

/// Loads the caller's farms and re-fetches the whole list after every write -
/// there are at most a handful of farms per user, so this is simpler than
/// patching individual list entries and can't drift from the server.
class FarmsNotifier extends StateNotifier<AsyncValue<List<Farm>>> {
  FarmsNotifier(this._ref, this._repository) : super(const AsyncValue.loading()) {
    loadFarms();
  }

  final Ref _ref;
  final FarmsRepository _repository;

  Future<void> loadFarms() async {
    state = const AsyncValue.loading();
    try {
      state = AsyncValue.data(await _repository.getFarms());
    } catch (e, stackTrace) {
      _handleError(e);
      state = AsyncValue.error(e, stackTrace);
    }
  }

  Future<Farm> createFarm(UpsertFarmRequest request) async {
    try {
      final farm = await _repository.createFarm(request);
      await loadFarms();
      return farm;
    } catch (e) {
      _handleError(e);
      rethrow;
    }
  }

  Future<Farm> updateFarm(int farmId, UpsertFarmRequest request) async {
    try {
      final farm = await _repository.updateFarm(farmId, request);
      await loadFarms();
      return farm;
    } catch (e) {
      _handleError(e);
      rethrow;
    }
  }

  Future<void> deleteFarm(int farmId) async {
    try {
      await _repository.deleteFarm(farmId);
      await loadFarms();
    } catch (e) {
      _handleError(e);
      rethrow;
    }
  }

  // A refresh-token failure deep inside ApiClient surfaces here as a thrown
  // exception, not a state change - this is what tells the router to send
  // the user back to the login screen.
  void _handleError(Object error) {
    if (error is SessionExpiredException) {
      _ref.read(authStatusProvider.notifier).markSessionExpired();
    }
  }
}

final farmsProvider = StateNotifierProvider<FarmsNotifier, AsyncValue<List<Farm>>>((ref) {
  return FarmsNotifier(ref, ref.watch(farmsRepositoryProvider));
});

/// A single farm fetched fresh from the server - used by the detail screen so
/// a deep link works without waiting on the list provider.
final farmDetailProvider = FutureProvider.family<Farm, int>((ref, farmId) {
  return ref.watch(farmsRepositoryProvider).getFarm(farmId);
});
