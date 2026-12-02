import '../../../core/network/api_client.dart';
import 'models/farm_block_model.dart';

class FarmBlocksRepository {
  FarmBlocksRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<List<FarmBlock>> getBlocks(int farmId) async {
    final json = await _apiClient.get('/api/farms/$farmId/blocks');
    return (json as List).map((e) => FarmBlock.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<FarmBlock> getBlock(int farmId, int blockId) async {
    final json = await _apiClient.get('/api/farms/$farmId/blocks/$blockId');
    return FarmBlock.fromJson(json as Map<String, dynamic>);
  }

  Future<FarmBlock> createBlock(int farmId, UpsertFarmBlockRequest request) async {
    final json = await _apiClient.post('/api/farms/$farmId/blocks', body: request.toJson());
    return FarmBlock.fromJson(json as Map<String, dynamic>);
  }

  Future<FarmBlock> updateBlock(int farmId, int blockId, UpsertFarmBlockRequest request) async {
    final json = await _apiClient.put('/api/farms/$farmId/blocks/$blockId', body: request.toJson());
    return FarmBlock.fromJson(json as Map<String, dynamic>);
  }

  Future<void> deleteBlock(int farmId, int blockId) => _apiClient.delete('/api/farms/$farmId/blocks/$blockId');
}
