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
      priceMinCrc: number('priceMinCrc', 0),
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
