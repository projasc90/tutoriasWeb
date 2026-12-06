import '../../../core/network/api_client.dart';
import '../domain/platform_catalogs.dart';

/// Lee los catálogos de plataforma del API.
class CatalogsApi {
  const CatalogsApi(this._client);

  final ApiClient _client;

  Future<PlatformCatalogs> fetch() {
    return _client.get(
      '/api/catalogs',
      decode: (json) => PlatformCatalogs.fromJson(json as Map<String, dynamic>),
    );
  }
}
