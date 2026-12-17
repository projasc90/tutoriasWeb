import 'package:flutter_test/flutter_test.dart';
import 'package:tuthoras_app/features/catalogs/domain/platform_catalogs.dart';
import 'package:tuthoras_app/features/tutors/domain/tutor.dart';
import 'package:tuthoras_app/features/wallet/domain/wallet.dart';

/// Respuestas reales capturadas de `api/` en desarrollo (2026-12-06).
/// Sirven de contrato: si la API cambia el shape, estos tests fallan.
void main() {
  group('Contrato · GET /api/catalogs', () {
    final json = <String, dynamic>{
      'institutions': [
        {'value': 'UCR', 'group': 'Universidad'},
        {'value': 'TEC', 'group': 'Universidad'},
        {'value': 'MEP', 'group': 'Colegio'},
      ],
      'institutionGroups': ['Universidad', 'Colegio'],
      'levels': ['Todos', 'Colegio (Secundaria)', 'Posgrado'],
      'availabilities': ['Cualquiera', 'Hoy', 'Esta semana', 'Fines de semana'],
      'ratingFilters': ['Cualquiera', '4.5+', '4.0+', '3.5+'],
      'timeZones': ['America/Costa_Rica', 'UTC'],
      'suggestedSubjects': ['Matemáticas', 'Física'],
      'priceMinCrc': 7000,
      'priceMaxCrc': 25000,
      'priceStepCrc': 1000,
      'maxBlockSessions': 4,
      'crcPerUsd': 520,
      'updatedAt': '2026-12-06T00:00:00Z',
    };

    test('deserializa todos los campos del contrato', () {
      final catalogs = PlatformCatalogs.fromJson(json);

      expect(catalogs.institutions.length, 3);
      expect(catalogs.institutionGroups, ['Universidad', 'Colegio']);
      expect(catalogs.maxBlockSessions, 4);
      expect(catalogs.crcPerUsd, 520);
      expect(catalogs.byGroup('Colegio').single.value, 'MEP');
      expect(catalogs.updatedAt.isUtc, isTrue);
    });

    test('crcToUsd replica el clamp 1..100 del web', () {
      final catalogs = PlatformCatalogs.fromJson(json);

      expect(catalogs.crcToUsd(0), 1);
      expect(catalogs.crcToUsd(520), 1);
      expect(catalogs.crcToUsd(12480), 24);
      expect(catalogs.crcToUsd(1000000), 100);
    });

    test('tolera campos ausentes devolviendo listas vacías', () {
      final catalogs = PlatformCatalogs.fromJson(const {'maxBlockSessions': 3});

      expect(catalogs.institutions, isEmpty);
      expect(catalogs.timeZones, isEmpty);
      expect(catalogs.maxBlockSessions, 3);
      expect(catalogs.priceMaxCrc, 25000);
    });
  });

  group('Contrato · GET /api/tutors', () {
    final json = <String, dynamic>{
      'items': [
        {
          'id': '3f2504e0-4f89-11d3-9a0c-0305e82c3301',
          'name': 'Dr. Carlos Solano',
          'credentials': 'PhD Matemáticas',
          'specialization': null,
          'institution': 'UCR',
          'rating': 0,
          'reviews': 0,
          'subjects': ['Cálculo I', 'Cálculo II', 'Álgebra Lineal', 'EDOs'],
          'priceCrc': 14500,
          'priceUsd': 28,
          'bio': '8 años de experiencia en tutoría universitaria.',
          'featured': true,
          'nextSlotAt': null,
          'photoUrl': null,
        },
      ],
      'page': 1,
      'pageSize': 2,
      'totalCount': 12,
    };

    test('deserializa la página y calcula hasMore', () {
      final page = TutorPage.fromJson(json);

      expect(page.items.single.name, 'Dr. Carlos Solano');
      expect(page.items.single.subjects.length, 4);
      expect(page.items.single.featured, isTrue);
      expect(page.totalCount, 12);
      expect(page.hasMore, isTrue);
    });

    test('los filtros solo envían los parámetros soportados por el API', () {
      const filters = TutorFilters(
        query: '  cálculo  ',
        institution: 'UCR',
        minRating: 4.5,
        priceMax: 20000,
        level: 'Grado',
        availability: 'Hoy',
      );

      final query = filters.toQuery(2, 12);

      expect(query['query'], 'cálculo');
      expect(query['institution'], 'UCR');
      expect(query['minRating'], 4.5);
      expect(query['priceMax'], 20000);
      expect(query['page'], 2);
      expect(query['pageSize'], 12);
      // `level` y `availability` son solo de UI: no viajan al servidor.
      expect(query.containsKey('level'), isFalse);
      expect(query.containsKey('availability'), isFalse);
    });
  });

  group('Contrato · GET /api/booking-rules', () {
    test('deserializa con plataformaCommissionPercent null', () {
      final rules = BookingRules.fromJson(const {
        'cancellationNoticeHours': 12,
        'paymentWindowMinutes': 60,
        'slotDurationMinutes': 60,
        'bookingHorizonDays': 14,
        'platformCommissionPercent': null,
        'updatedAt': '2026-10-17T00:39:49.052988Z',
      });

      expect(rules.noticeHours, 12);
      expect(rules.paymentWindow, 60);
      expect(rules.horizonDays, 14);
      expect(rules.platformCommissionPercent, isNull);
    });
  });
}
