import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../data/catalogs_api.dart';
import '../domain/platform_catalogs.dart';

final catalogsApiProvider = Provider<CatalogsApi>((ref) {
  return CatalogsApi(ref.watch(apiClientProvider));
});

/// Catálogos de plataforma, cargados una vez por sesión de shell.
///
/// Se mantienen vivos (`keepAlive`) para que filtros y formularios no vuelvan a
/// pedirlos al navegar entre pestañas.
///
/// Si el endpoint falla (API caída o despliegue sin `/api/catalogs`), devuelve
/// [PlatformCatalogs.fallback] en vez de propagar el error: los filtros y el
/// motor de reserva siguen operativos. Espejo del comportamiento del web.
final catalogsProvider = FutureProvider<PlatformCatalogs>((ref) async {
  ref.keepAlive();

  try {
    return await ref.watch(catalogsApiProvider).fetch();
  } on ApiException {
    return PlatformCatalogs.fallback;
  }
});
