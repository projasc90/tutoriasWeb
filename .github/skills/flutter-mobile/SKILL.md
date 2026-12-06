---
name: flutter-mobile
description: Cliente Flutter nativo de TutHoras (estudiantes y tutores) — arquitectura, contrato con la API .NET, auth Google, reservas SINPE y design system MD3
---

# Skill — App Flutter TutHoras

## Cuándo usarla

Cualquier tarea dentro de `app/`: añadir una pantalla, un endpoint al cliente HTTP, un modelo, un provider de Riverpod, navegación, tema, tests de widget, o depurar comportamiento del cliente móvil.

## Arquitectura

```
app/lib/
├── main.dart              # runApp + ProviderScope
├── app.dart               # MaterialApp.router + tema + locale
├── core/
│   ├── config/            # AppConfig (--dart-define)
│   ├── network/           # Dio, interceptores, ApiException, mapeo de errores
│   ├── storage/           # SessionStore (flutter_secure_storage)
│   ├── router/            # go_router + guard por rol
│   ├── theme/             # MD3 desde tokens del web
│   ├── formatters/        # CRC, fecha/hora Costa Rica
│   └── widgets/           # compartidos: estados, cards, botones
└── features/<feature>/
    ├── data/              # *_api.dart (dio), *_dto.dart (freezed)
    ├── domain/            # entidades y lógica pura (testeable sin Flutter)
    └── presentation/      # screens/, widgets/, *_controller.dart (Riverpod)
```

## Patrón de estado

Espejo conceptual de los hooks del web (`idle | loading | error | success`):

```dart
@riverpod
class TutorSearch extends _$TutorSearch {
  @override
  Future<PagedTutors> build(TutorFilters filters) async { … }
}
```

Reglas:
- **Un provider por caso de uso**, no por pantalla.
- Los repositorios se inyectan por `Provider` y devuelven modelos de dominio, nunca `Response` de dio.
- Los errores de red se convierten en `ApiException` **antes** de salir de `data/`.
- El polling del checkout vive en el controller y se **cancela** en `dispose`/`onDispose`.

## Mapeo de errores de la API

```dart
sealed class ApiException implements Exception {
  const ApiException(this.statusCode);
  final int statusCode;
}
final class ApiBusinessError extends ApiException {   // 400/409/422 con { error }
  const ApiBusinessError(super.statusCode, this.code, this.detail);
  final String code;
  final String? detail;
}
final class UnauthorizedException extends ApiException { … }   // 401
final class ForbiddenException extends ApiException { … }      // 403 (body puede ser vacío)
final class NotFoundException extends ApiException { … }       // 404
final class ServerException extends ApiException { … }         // 5xx / red
```

Reglas:
1. **Nunca** leer el body para decidir 401/403: el body puede faltar.
2. `{ error }` se traduce a copy en español con un `Map<String, String>` central por dominio.
3. Un `code` desconocido cae en un mensaje genérico, nunca en un `throw` sin capturar.

## Auth

1. `GoogleSignIn.instance.authenticate()` → `idToken`.
2. `FirebaseAuth.signInWithCredential(GoogleAuthProvider.credential(idToken: …))` → `getIdToken()`.
3. `POST /api/auth/google { idToken }` → `{ id, email, fullName, role, token, photoUrl }`.
4. Guardar en `SessionStore` (`flutter_secure_storage`), incluida `tokenExpiresAt`.
5. `Semaphore` de un solo refresco en vuelo para evitar carreras cuando varias peticiones reciben 401.
6. Si la re-emisión falla → limpiar sesión y volver a `/login`.

**No hay refresh token en la API.** No inventar uno.

## Reservas — reglas que el cliente no puede romper

- `idempotencyKey` **fija** por intento: `block-${Uuid.v4()}`; se **reutiliza** al reintentar el mismo bloque, se **regenera** al cambiar la selección.
- `subject` obligatorio, elegido entre `tutor.subjects`.
- Máximo 4 slots y **contiguos** (`endAt[i] == startAt[i+1]`); el selector deshabilita huecos.
- El slot se bloquea al **crear**, no al pagar. La ventana es `bookingRules.paymentWindowMinutes`.
- Cancelar con ≥ `cancellationNoticeHours` acredita monedero; con menos, no. `PendingPayment` nunca acredita.

## Anti-patrones

| ❌ | ✅ |
|---|---|
| Hardcodear instituciones o zonas horarias en Dart | `GET /api/catalogs` |
| `DateTime.now()` para mostrar horas | Convertir desde UTC a `America/Costa_Rica` |
| `double` para dinero | `int` CRC |
| `Navigator.push` suelto | `context.push` de `go_router` |
| Guardar el JWT en `SharedPreferences` | `flutter_secure_storage` |
| Descargar comprobantes con `url_launcher` | dio con Bearer → archivo temporal → visor |
| `Timer.periodic` sin `cancel()` | `ref.onDispose(timer.cancel)` |
| Estado global mutable para filtros | `family` provider con un `record` inmutable |

## Checklist final

- [ ] `dart format --set-exit-if-changed lib test`
- [ ] `flutter analyze` sin issues
- [ ] `flutter test` en verde
- [ ] Ninguna constante de negocio duplicada que ya sirva `/api/catalogs`
- [ ] Errores de API mapeados (incluido 403 vacío)
- [ ] Timers y subscripciones liberados
- [ ] Textos en `es_CR`, identificadores en inglés
- [ ] Sin secretos ni `google-services.json` versionados
