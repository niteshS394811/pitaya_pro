import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../../auth/presentation/providers/auth_provider.dart';
import '../../data/farm_blocks_repository.dart';
import '../../data/models/farm_block_model.dart';

final farmBlocksRepositoryProvider =
    Provider<FarmBlocksRepository>((ref) => FarmBlocksRepository(ref.watch(apiClientProvider)));

class FarmBlocksNotifier extends StateNotifier<AsyncValue<List<FarmBlock>>> {
  FarmBlocksNotifier(this._ref, this._repository, this.farmId) : super(const AsyncValue.loading()) {
    loadBlocks();
  }

  final Ref _ref;
  final FarmBlocksRepository _repository;
  final int farmId;

  Future<void> loadBlocks() async {
    state = const AsyncValue.loading();
    try {
      state = AsyncValue.data(await _repository.getBlocks(farmId));
    } catch (e, stackTrace) {
      _handleError(e);
      state = AsyncValue.error(e, stackTrace);
    }
  }

  Future<FarmBlock> createBlock(UpsertFarmBlockRequest request) async {
    try {
      final block = await _repository.createBlock(farmId, request);
      await loadBlocks();
      return block;
    } catch (e) {
      _handleError(e);
      rethrow;
    }
  }

  Future<FarmBlock> updateBlock(int blockId, UpsertFarmBlockRequest request) async {
    try {
      final block = await _repository.updateBlock(farmId, blockId, request);
      await loadBlocks();
      return block;
    } catch (e) {
      _handleError(e);
      rethrow;
    }
  }

  Future<void> deleteBlock(int blockId) async {
    try {
      await _repository.deleteBlock(farmId, blockId);
      await loadBlocks();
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

final farmBlocksProvider =
    StateNotifierProvider.family<FarmBlocksNotifier, AsyncValue<List<FarmBlock>>, int>((ref, farmId) {
  return FarmBlocksNotifier(ref, ref.watch(farmBlocksRepositoryProvider), farmId);
});
