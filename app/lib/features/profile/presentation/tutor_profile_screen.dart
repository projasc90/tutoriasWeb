import 'dart:io';

import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/formatters/fmt.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/network/error_copy.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/state_views.dart';
import '../../auth/presentation/auth_controller.dart';
import '../../catalogs/presentation/catalogs_providers.dart';
import '../data/profile_api.dart';
import '../domain/tutor_profile.dart';

final profileApiProvider = Provider<ProfileApi>((ref) {
  return ProfileApi(ref.watch(authenticatedApiClientProvider));
});

final tutorProfileProvider = FutureProvider<TutorProfile?>((ref) {
  ref.keepAlive();
  return ref.watch(profileApiProvider).get();
});

/// Perfil del tutor: datos, materias, tarifa, foto y estado de verificación.
class TutorProfileScreen extends ConsumerWidget {
  const TutorProfileScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final profile = ref.watch(tutorProfileProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Mi perfil')),
      body: profile.when(
        loading: () => const LoadingView(),
        error: (error, _) => ErrorView(
          message: error is ApiException
              ? error.message
              : 'No pudimos cargar tu perfil.',
          onRetry: () => ref.invalidate(tutorProfileProvider),
        ),
        data: (data) {
          if (data == null) {
            return const EmptyView(
              icon: Icons.badge_outlined,
              title: 'Aún no eres tutor',
              description:
                  'Completa tu postulación desde el sitio web. Cuando seas '
                  'aprobado, podrás editar tu perfil aquí.',
            );
          }
          return _ProfileForm(profile: data);
        },
      ),
    );
  }
}

class _ProfileForm extends ConsumerStatefulWidget {
  const _ProfileForm({required this.profile});

  final TutorProfile profile;

  @override
  ConsumerState<_ProfileForm> createState() => _ProfileFormState();
}

class _ProfileFormState extends ConsumerState<_ProfileForm> {
  late final TextEditingController _credentials = TextEditingController(
    text: widget.profile.credentials,
  );
  late final TextEditingController _bio = TextEditingController(
    text: widget.profile.bio,
  );
  late final TextEditingController _price = TextEditingController(
    text: '${widget.profile.priceCrc}',
  );
  late String _institution = widget.profile.institution;
  late List<String> _subjects = [...widget.profile.subjects];

  bool _saving = false;
  bool _uploadingPhoto = false;
  String? _error;

  @override
  void dispose() {
    _credentials.dispose();
    _bio.dispose();
    _price.dispose();
    super.dispose();
  }

  int get _priceValue =>
      int.tryParse(_price.text.replaceAll(RegExp(r'\D'), '')) ?? 0;

  Future<void> _save() async {
    final catalogs = ref.read(catalogsProvider).valueOrNull;

    if (_subjects.isEmpty) {
      setState(() => _error = 'Agrega al menos una materia.');
      return;
    }
    if (_priceValue < 1000 || _priceValue > 500000) {
      setState(() => _error = 'La tarifa debe estar entre ₡1 000 y ₡500 000.');
      return;
    }

    setState(() {
      _saving = true;
      _error = null;
    });

    try {
      final payload = UpdateTutorProfilePayload.from(
        profile: widget.profile,
        credentials: _credentials.text.trim(),
        specialization: widget.profile.specialization,
        institution: _institution,
        bio: _bio.text.trim(),
        subjects: _subjects,
        priceCrc: _priceValue,
        crcPerUsd: catalogs?.crcPerUsd ?? 520,
      );

      await ref.read(profileApiProvider).update(payload);
      ref.invalidate(tutorProfileProvider);
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(const SnackBar(content: Text('Perfil actualizado.')));
    } on ApiBusinessError catch (error) {
      if (!mounted) return;
      setState(() {
        _error = ErrorCopy.forCode(
          error.code,
          ErrorCopy.profile,
          error.message,
        );
      });
    } on ApiException catch (error) {
      if (!mounted) return;
      setState(() => _error = error.message);
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Future<void> _changePhoto() async {
    final result = await FilePicker.platform.pickFiles(
      type: FileType.image,
      withData: true,
    );
    final picked = result?.files.single;
    if (picked == null) return;

    setState(() => _uploadingPhoto = true);
    try {
      final bytes =
          picked.bytes ??
          (picked.path == null ? null : await File(picked.path!).readAsBytes());
      if (bytes == null) {
        throw const ApiBusinessError(
          400,
          'FILE_UNREADABLE',
          'No pudimos leer la imagen.',
        );
      }

      final photoUrl = await ref
          .read(profileApiProvider)
          .uploadPhoto(
            bytes: bytes,
            fileName: picked.name,
            contentType: picked.name.toLowerCase().endsWith('.png')
                ? 'image/png'
                : 'image/jpeg',
          );

      await ref.read(authControllerProvider.notifier).updatePhotoUrl(photoUrl);
      ref.invalidate(tutorProfileProvider);
    } on ApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
    } finally {
      if (mounted) setState(() => _uploadingPhoto = false);
    }
  }

  Future<void> _addSubject(List<String> suggestions) async {
    final controller = TextEditingController();
    final value = await showDialog<String>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Agregar materia'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(
              controller: controller,
              autofocus: true,
              decoration: const InputDecoration(labelText: 'Materia'),
            ),
            const SizedBox(height: 12),
            Wrap(
              spacing: 6,
              runSpacing: 6,
              children: [
                for (final suggestion in suggestions.take(6))
                  ActionChip(
                    label: Text(suggestion),
                    onPressed: () => Navigator.of(context).pop(suggestion),
                  ),
              ],
            ),
          ],
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(),
            child: const Text('Cancelar'),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(controller.text.trim()),
            child: const Text('Agregar'),
          ),
        ],
      ),
    );

    controller.dispose();
    if (value == null || value.isEmpty) return;
    if (_subjects.length >= 12) {
      setState(() => _error = 'Máximo 12 materias.');
      return;
    }
    if (_subjects.any((s) => s.toLowerCase() == value.toLowerCase())) return;

    setState(() {
      _subjects = [..._subjects, value];
      _error = null;
    });
  }

  @override
  Widget build(BuildContext context) {
    final catalogs = ref.watch(catalogsProvider).valueOrNull;
    final institutions =
        catalogs?.institutions.map((i) => i.value).toList() ?? <String>[];

    return ListView(
      padding: const EdgeInsets.fromLTRB(20, 12, 20, 32),
      children: [
        SectionCard(
          accentColor: widget.profile.isVerified
              ? AppColors.success
              : widget.profile.isRejected
              ? AppColors.error
              : AppColors.tertiaryContainer,
          child: Row(
            children: [
              _Avatar(profile: widget.profile, uploading: _uploadingPhoto),
              const SizedBox(width: 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      widget.profile.name,
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                    const SizedBox(height: 2),
                    Text(
                      widget.profile.verificationLabel,
                      style: TextStyle(
                        fontSize: 12,
                        fontWeight: FontWeight.w600,
                        color: widget.profile.isVerified
                            ? AppColors.success
                            : widget.profile.isRejected
                            ? AppColors.error
                            : AppColors.tertiary,
                      ),
                    ),
                    if (widget.profile.rejectionReason?.isNotEmpty ??
                        false) ...[
                      const SizedBox(height: 6),
                      Text(
                        widget.profile.rejectionReason!,
                        style: Theme.of(context).textTheme.bodyMedium,
                      ),
                    ],
                  ],
                ),
              ),
              IconButton(
                tooltip: 'Cambiar foto',
                onPressed: _uploadingPhoto ? null : _changePhoto,
                icon: const Icon(Icons.photo_camera_rounded),
              ),
            ],
          ),
        ),
        const SizedBox(height: 20),
        TextField(
          controller: _credentials,
          decoration: const InputDecoration(
            labelText: 'Credenciales',
            hintText: 'Ej. M.Sc. Matemáticas',
          ),
        ),
        const SizedBox(height: 14),
        DropdownButtonFormField<String>(
          initialValue: institutions.contains(_institution)
              ? _institution
              : null,
          decoration: const InputDecoration(labelText: 'Institución'),
          items: [
            for (final institution in institutions)
              DropdownMenuItem(value: institution, child: Text(institution)),
          ],
          onChanged: (value) {
            if (value != null) setState(() => _institution = value);
          },
        ),
        const SizedBox(height: 14),
        TextField(
          controller: _bio,
          maxLines: 4,
          maxLength: 600,
          decoration: const InputDecoration(
            labelText: 'Enfoque pedagógico',
            alignLabelWithHint: true,
          ),
        ),
        const SizedBox(height: 6),
        Text('Materias', style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 8),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: [
            for (final subject in _subjects)
              InputChip(
                label: Text(subject),
                onDeleted: () =>
                    setState(() => _subjects = [..._subjects]..remove(subject)),
              ),
            ActionChip(
              avatar: const Icon(Icons.add_rounded, size: 16),
              label: const Text('Agregar'),
              onPressed: () => _addSubject(catalogs?.suggestedSubjects ?? []),
            ),
          ],
        ),
        const SizedBox(height: 20),
        TextField(
          controller: _price,
          keyboardType: TextInputType.number,
          decoration: const InputDecoration(
            labelText: 'Tarifa por hora (₡)',
            helperText: 'Entre ₡1 000 y ₡500 000',
          ),
        ),
        if (_priceValue > 0) ...[
          const SizedBox(height: 6),
          Text(
            'Se verá como ${Fmt.crc(_priceValue)} / hora',
            style: Theme.of(context).textTheme.bodyMedium,
          ),
        ],
        if (_error != null) ...[
          const SizedBox(height: 14),
          Text(
            _error!,
            style: const TextStyle(color: AppColors.error, fontSize: 13),
          ),
        ],
        const SizedBox(height: 22),
        FilledButton(
          onPressed: _saving ? null : _save,
          child: _saving
              ? const SizedBox(
                  width: 20,
                  height: 20,
                  child: CircularProgressIndicator(
                    strokeWidth: 2,
                    color: Colors.white,
                  ),
                )
              : const Text('Guardar cambios'),
        ),
      ],
    );
  }
}

class _Avatar extends StatelessWidget {
  const _Avatar({required this.profile, required this.uploading});

  final TutorProfile profile;
  final bool uploading;

  @override
  Widget build(BuildContext context) {
    final initials = profile.name.isEmpty
        ? '?'
        : profile.name.substring(0, 1).toUpperCase();

    return Stack(
      children: [
        Container(
          width: 56,
          height: 56,
          alignment: Alignment.center,
          decoration: BoxDecoration(
            color: AppColors.primaryFixed,
            borderRadius: BorderRadius.circular(AppRadii.lg),
          ),
          clipBehavior: Clip.antiAlias,
          child: profile.photoUrl == null
              ? Text(
                  initials,
                  style: const TextStyle(
                    fontSize: 22,
                    fontWeight: FontWeight.w700,
                    color: AppColors.primary,
                  ),
                )
              : Image.network(
                  profile.photoUrl!,
                  width: 56,
                  height: 56,
                  fit: BoxFit.cover,
                  errorBuilder: (_, __, ___) => Text(
                    initials,
                    style: const TextStyle(
                      fontSize: 22,
                      fontWeight: FontWeight.w700,
                      color: AppColors.primary,
                    ),
                  ),
                ),
        ),
        if (uploading)
          const Positioned.fill(
            child: DecoratedBox(
              decoration: BoxDecoration(color: Colors.black26),
              child: Center(
                child: SizedBox(
                  width: 18,
                  height: 18,
                  child: CircularProgressIndicator(
                    strokeWidth: 2,
                    color: Colors.white,
                  ),
                ),
              ),
            ),
          ),
      ],
    );
  }
}
