import '../../../core/network/api_client.dart';
import 'models/plant_observation_model.dart';

class PlantObservationsRepository {
  PlantObservationsRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<List<PlantObservation>> getObservations(int farmId, int blockId, {int? plantId, int? varietyId}) async {
    String url = '/api/farms/$farmId/blocks/$blockId/observations';
    
    final queryParams = <String, String>{};
    if (plantId != null) queryParams['plantId'] = plantId.toString();
    if (varietyId != null) queryParams['varietyId'] = varietyId.toString();

    if (queryParams.isNotEmpty) {
      final query = queryParams.entries.map((e) => '${e.key}=${e.value}').join('&');
      url += '?$query';
    }

    final json = await _apiClient.get(url);
    return (json as List).map((e) => PlantObservation.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<PlantObservation> createObservation(int farmId, int blockId, CreatePlantObservationRequest request) async {
    final json = await _apiClient.post('/api/farms/$farmId/blocks/$blockId/observations', body: request.toJson());
    return PlantObservation.fromJson(json as Map<String, dynamic>);
  }
}