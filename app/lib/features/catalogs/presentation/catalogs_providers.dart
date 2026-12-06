import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/api_client.dart';
import '../data/catalogs_api.dart';
import '../domain/platform_catalogs.dart';

final catalogsApiProvider = Provider<CatalogsApi>((ref) {
  return CatalogsApi(ref.watch(apiClientProvider));
});

/// Catálogos de plataforma, cargados una vez por sesión de shell.
///
/// Se mantienen vivos (`keepAlive`) para que filtros y formularios no vuelvan a
/// pedirlos al navegar entre pestañas.
final catalogsProvider = FutureProvider<PlatformCatalogs>((ref) async {
  ref.keepAlive();
  return ref.watch(catalogsApiProvider).fetch();
});
