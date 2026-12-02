import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../../auth/presentation/providers/auth_provider.dart';
import '../../data/plant_observations_repository.dart';
import '../../data/models/plant_observation_model.dart';

final plantObservationsRepositoryProvider =
    Provider<PlantObservationsRepository>((ref) => PlantObservationsRepository(ref.watch(apiClientProvider)));

class PlantObservationsNotifier extends StateNotifier<AsyncValue<List<PlantObservation>>> {
  PlantObservationsNotifier(this._ref, this._repository, this.farmId, this.blockId) : super(const AsyncValue.loading()) {
    loadObservations();
  }

  final Ref _ref;
  final PlantObservationsRepository _repository;
  final int farmId;
  final int blockId;

  Future<void> loadObservations() async {
    state = const AsyncValue.loading();
    try {
      state = AsyncValue.data(await _repository.getObservations(farmId, blockId));
    } catch (e, stackTrace) {
      _handleError(e);
      state = AsyncValue.error(e, stackTrace);
    }
  }

  Future<PlantObservation> createObservation(CreatePlantObservationRequest request) async {
    try {
      final observation = await _repository.createObservation(farmId, blockId, request);
      await loadObservations();
      return observation;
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

final plantObservationsProvider =
    StateNotifierProvider.family<PlantObservationsNotifier, AsyncValue<List<PlantObservation>>, (int, int)>((ref, query) {
  final (farmId, blockId) = query;
  return PlantObservationsNotifier(ref, ref.watch(plantObservationsRepositoryProvider), farmId, blockId);
});