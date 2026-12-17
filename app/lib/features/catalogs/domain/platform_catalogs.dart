/// Catálogos de plataforma (`GET /api/catalogs`).
///
/// Son la **única** fuente de estas listas en la app: si falta un valor, se
/// añade en la API (tabla `platform_catalogs`), nunca aquí.
class PlatformCatalogs {
  const PlatformCatalogs({
    required this.institutions,
    required this.institutionGroups,
    required this.levels,
    required this.availabilities,
    required this.ratingFilters,
    required this.timeZones,
    required this.suggestedSubjects,
    required this.priceMinCrc,
    required this.priceMaxCrc,
    required this.priceStepCrc,
    required this.maxBlockSessions,
    required this.crcPerUsd,
    required this.updatedAt,
  });

  final List<InstitutionOption> institutions;
  final List<String> institutionGroups;
  final List<String> levels;
  final List<String> availabilities;
  final List<String> ratingFilters;
  final List<String> timeZones;
  final List<String> suggestedSubjects;
  final int priceMinCrc;
  final int priceMaxCrc;
  final int priceStepCrc;
  final int maxBlockSessions;
  final int crcPerUsd;
  final DateTime updatedAt;

  /// Instituciones de un grupo, para listas agrupadas.
  List<InstitutionOption> byGroup(String group) =>
      institutions.where((i) => i.group == group).toList(growable: false);

  /// Convierte CRC a USD de referencia (el contrato exige `priceUsd` pero la UI
  /// nunca lo muestra). Espejo del web: `clamp(1..100)`.
  int crcToUsd(int crc) {
    if (crcPerUsd <= 0) return 1;
    return (crc / crcPerUsd).round().clamp(1, 100);
  }

  /// Copia local de los defaults del backend (`CatalogsJson.Defaults`).
  ///
  /// Se usa **solo** cuando `GET /api/catalogs` falla (API caída o despliegue
  /// antiguo sin el endpoint), para no dejar los filtros y el motor de reserva
  /// inservibles. Espejo de `web/lib/catalogs.ts` → `CATALOGS_FALLBACK`.
  ///
  /// ⚠️ No es la fuente de verdad: si falta un valor, se añade en `api/`.
  static final PlatformCatalogs fallback = PlatformCatalogs(
    institutions: const [
      InstitutionOption(value: 'UCR', group: 'Universidad'),
      InstitutionOption(value: 'TEC', group: 'Universidad'),
      InstitutionOption(value: 'UNA', group: 'Universidad'),
      InstitutionOption(value: 'LEAD University', group: 'Universidad'),
      InstitutionOption(value: 'ULACIT', group: 'Universidad'),
      InstitutionOption(value: 'U Latina', group: 'Universidad'),
      InstitutionOption(value: 'MEP', group: 'Colegio'),
      InstitutionOption(value: 'Colegio Científico', group: 'Colegio'),
      InstitutionOption(value: 'Colegio del Mundo Unido', group: 'Colegio'),
      InstitutionOption(value: 'Escuela Americana', group: 'Colegio'),
      InstitutionOption(value: 'Otro', group: 'Colegio'),
    ],
    institutionGroups: const ['Universidad', 'Colegio'],
    levels: const [
      'Todos',
      'Colegio (Secundaria)',
      'Bachillerato Internacional',
      'Examen de Admisión',
      'Grado',
      'Posgrado',
    ],
    availabilities: const [
      'Cualquiera',
      'Hoy',
      'Esta semana',
      'Fines de semana',
    ],
    ratingFilters: const ['Cualquiera', '4.5+', '4.0+', '3.5+'],
    timeZones: const [
      'America/Costa_Rica',
      'America/Mexico_City',
      'America/Bogota',
      'America/Lima',
      'America/Guatemala',
      'America/New_York',
      'America/Chicago',
      'America/Los_Angeles',
      'Europe/Madrid',
      'UTC',
    ],
    suggestedSubjects: const [
      'Matemáticas',
      'Física',
      'Química',
      'Biología',
      'Español',
      'Inglés',
      'Estudios Sociales',
      'Cálculo',
      'Programación',
      'Estadística',
    ],
    priceMinCrc: 7000,
    priceMaxCrc: 25000,
    priceStepCrc: 1000,
    maxBlockSessions: 4,
    crcPerUsd: 520,
    updatedAt: DateTime.utc(2026, 1, 1),
  );

  factory PlatformCatalogs.fromJson(Map<String, dynamic> json) {
    List<T> list<T>(String key, T Function(Object? value) map) {
      final raw = json[key];
      if (raw is! List) return <T>[];
      return raw.map(map).toList(growable: false);
    }

    int number(String key, int fallback) {
      final raw = json[key];
      return raw is num ? raw.toInt() : fallback;
    }

    return PlatformCatalogs(
      institutions: list(
        'institutions',
        (value) => InstitutionOption.fromJson(value as Map<String, dynamic>),
      ),
      institutionGroups: list('institutionGroups', (value) => '$value'),
      levels: list('levels', (value) => '$value'),
      availabilities: list('availabilities', (value) => '$value'),
      ratingFilters: list('ratingFilters', (value) => '$value'),
      timeZones: list('timeZones', (value) => '$value'),
      suggestedSubjects: list('suggestedSubjects', (value) => '$value'),
      priceMinCrc: number('priceMinCrc', 7000),
      priceMaxCrc: number('priceMaxCrc', 25000),
      priceStepCrc: number('priceStepCrc', 1000),
      maxBlockSessions: number('maxBlockSessions', 4),
      crcPerUsd: number('crcPerUsd', 520),
      updatedAt:
          DateTime.tryParse('${json['updatedAt']}')?.toUtc() ??
          DateTime.now().toUtc(),
    );
  }
}

/// Institución de procedencia de un tutor.
class InstitutionOption {
  const InstitutionOption({required this.value, required this.group});

  final String value;

  /// `Universidad` | `Colegio`.
  final String group;

  factory InstitutionOption.fromJson(Map<String, dynamic> json) =>
      InstitutionOption(value: '${json['value']}', group: '${json['group']}');
}
