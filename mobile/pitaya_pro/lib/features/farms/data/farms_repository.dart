import '../../../core/network/api_client.dart';
import 'models/farm_model.dart';

class FarmsRepository {
  FarmsRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<List<Farm>> getFarms() async {
    final json = await _apiClient.get('/api/farms');
    return (json as List).map((e) => Farm.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Farm> getFarm(int farmId) async {
    final json = await _apiClient.get('/api/farms/$farmId');
    return Farm.fromJson(json as Map<String, dynamic>);
  }

  Future<Farm> createFarm(UpsertFarmRequest request) async {
    final json = await _apiClient.post('/api/farms', body: request.toJson());
    return Farm.fromJson(json as Map<String, dynamic>);
  }

  Future<Farm> updateFarm(int farmId, UpsertFarmRequest request) async {
    final json = await _apiClient.put('/api/farms/$farmId', body: request.toJson());
    return Farm.fromJson(json as Map<String, dynamic>);
  }

  Future<void> deleteFarm(int farmId) => _apiClient.delete('/api/farms/$farmId');
}
