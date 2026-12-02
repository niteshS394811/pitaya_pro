import '../../../core/network/api_client.dart';
import 'models/plant_model.dart';

class PlantsRepository {
  PlantsRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<List<Plant>> getPlants(int farmId, int blockId) async {
    final json = await _apiClient.get('/api/farms/$farmId/blocks/$blockId/plants');
    return (json as List).map((e) => Plant.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Plant> createPlant(int farmId, int blockId, UpsertPlantRequest request) async {
    final json = await _apiClient.post('/api/farms/$farmId/blocks/$blockId/plants', body: request.toJson());
    return Plant.fromJson(json as Map<String, dynamic>);
  }

  Future<void> deletePlant(int farmId, int blockId, int plantId) => 
      _apiClient.delete('/api/farms/$farmId/blocks/$blockId/plants/$plantId');
}