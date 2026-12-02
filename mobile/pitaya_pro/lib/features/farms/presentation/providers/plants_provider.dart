import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../../auth/presentation/providers/auth_provider.dart';
import '../../data/plants_repository.dart';
import '../../data/models/plant_model.dart';

final plantsRepositoryProvider =
    Provider<PlantsRepository>((ref) => PlantsRepository(ref.watch(apiClientProvider)));

class PlantsNotifier extends StateNotifier<AsyncValue<List<Plant>>> {
  PlantsNotifier(this._ref, this._repository, this.farmId, this.blockId) : super(const AsyncValue.loading()) {
    loadPlants();
  }

  final Ref _ref;
  final PlantsRepository _repository;
  final int farmId;
  final int blockId;

  Future<void> loadPlants() async {
    state = const AsyncValue.loading();
    try {
      state = AsyncValue.data(await _repository.getPlants(farmId, blockId));
    } catch (e, stackTrace) {
      _handleError(e);
      state = AsyncValue.error(e, stackTrace);
    }
  }

  Future<Plant> createPlant(UpsertPlantRequest request) async {
    try {
      final plant = await _repository.createPlant(farmId, blockId, request);
      await loadPlants();
      return plant;
    } catch (e) {
      _handleError(e);
      rethrow;
    }
  }

  Future<void> deletePlant(int plantId) async {
    try {
      await _repository.deletePlant(farmId, blockId, plantId);
      await loadPlants();
    } catch (e) {
      _handleError(e);
      rethrow;
    }
  }

  void _handleError(Object error) {
    if (error is SessionExpiredException) {
      _ref.read(authStatusProvider.notifier).markSessionExpired();
    }
  }
}

final plantsProvider =
    StateNotifierProvider.family<PlantsNotifier, AsyncValue<List<Plant>>, (int, int)>((ref, query) {
  final (farmId, blockId) = query;
  return PlantsNotifier(ref, ref.watch(plantsRepositoryProvider), farmId, blockId);
});