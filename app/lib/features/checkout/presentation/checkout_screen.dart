import 'dart:async';
import 'dart:io';

import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:url_launcher/url_launcher.dart';

import '../../../core/formatters/fmt.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/network/error_copy.dart';
import '../../../core/router/app_router.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/state_views.dart';
import '../../auth/presentation/auth_controller.dart';
import '../../reservations/data/reservations_api.dart';
import '../../reservations/domain/reservation.dart';
import '../../wallet/presentation/wallet_providers.dart';

/// Checkout SINPE: instrucciones, comprobante obligatorio y polling del estado.
///
/// El pago lo confirma un Admin en el back-office; aquí solo se espera el
/// cambio de estado (`PendingPayment` → `Confirmed` | `Rejected` | `Expired`).
class CheckoutScreen extends ConsumerStatefulWidget {
  const CheckoutScreen({required this.reservation, super.key});

  final Reservation reservation;

  @override
  ConsumerState<CheckoutScreen> createState() => _CheckoutScreenState();
}

class _CheckoutScreenState extends ConsumerState<CheckoutScreen> {
  static const Duration _pollInterval = Duration(seconds: 3);
  static const int _maxFileBytes = 5 * 1024 * 1024;

  late Reservation _reservation;
  Timer? _poll;
  bool _uploading = false;
  String? _error;

  final TextEditingController _reference = TextEditingController();
  final TextEditingController _phone = TextEditingController();
  PlatformFile? _file;

  @override
  void initState() {
    super.initState();
    _reservation = widget.reservation;
    _startPolling();
  }

  @override
  void dispose() {
    _poll?.cancel();
    _reference.dispose();
    _phone.dispose();
    super.dispose();
  }

  void _startPolling() {
    _poll?.cancel();
    _poll = Timer.periodic(_pollInterval, (_) => unawaited(_pollOnce()));
  }

  void _stopPolling() {
    _poll?.cancel();
    _poll = null;
  }

  Future<void> _pollOnce() async {
    if (!mounted) return;
    if (_reservation.status != ReservationStatus.pendingPayment) {
      _stopPolling();
      return;
    }

    try {
      final api = ReservationsApi(ref.read(authenticatedApiClientProvider));
      final fresh = await api.byId(_reservation.id);
      if (!mounted) return;

      setState(() => _reservation = fresh);
      if (fresh.status != ReservationStatus.pendingPayment) {
        _stopPolling();
        ref.invalidate(walletBalanceProvider);
      }
    } on Exception {
      // Fallo transitorio de red: el siguiente tick reintenta.
    }
  }

  Future<void> _pickFile() async {
    final result = await FilePicker.platform.pickFiles(
      type: FileType.custom,
      allowedExtensions: const ['pdf', 'jpg', 'jpeg', 'png'],
      withData: true,
    );

    final picked = result?.files.single;
    if (picked == null) return;

    if ((picked.size) > _maxFileBytes) {
      setState(() => _error = 'El archivo supera los 5 MB.');
      return;
    }

    setState(() {
      _file = picked;
      _error = null;
    });
  }

  Future<void> _submit() async {
    final file = _file;
    if (file == null) {
      setState(() => _error = 'Adjunta el comprobante de SINPE Móvil.');
      return;
    }
    if (_reference.text.trim().isEmpty) {
      setState(() => _error = 'Escribe el número de comprobante.');
      return;
    }

    setState(() {
      _uploading = true;
      _error = null;
    });

    try {
      final bytes =
          file.bytes ??
          (file.path == null ? null : await File(file.path!).readAsBytes());
      if (bytes == null) {
        throw const ApiBusinessError(
          400,
          'FILE_UNREADABLE',
          'No pudimos leer el archivo seleccionado.',
        );
      }

      final api = ReservationsApi(ref.read(authenticatedApiClientProvider));

      final attachment = await api.uploadComprobanteFile(
        reservationId: _reservation.id,
        bytes: bytes,
        fileName: file.name,
        contentType: _contentType(file.name),
      );

      final updated = await api.submitComprobante(
        _reservation.id,
        SubmitComprobantePayload(
          confirmationNumber: _reference.text.trim(),
          amountCrc:
              _reservation.paymentInfo?.amountCrc ?? _reservation.priceCrc,
          phone: _phone.text.trim(),
          comprobante: attachment,
        ),
      );

      if (!mounted) return;
      setState(() {
        _reservation = updated;
        _uploading = false;
      });
      _startPolling();
    } on ApiBusinessError catch (error) {
      if (!mounted) return;
      setState(() {
        _uploading = false;
        _error = ErrorCopy.forCode(
          error.code,
          ErrorCopy.reservations,
          error.message,
        );
      });
    } on ApiException catch (error) {
      if (!mounted) return;
      setState(() {
        _uploading = false;
        _error = error.message;
      });
    }
  }

  static String _contentType(String fileName) {
    final lower = fileName.toLowerCase();
    if (lower.endsWith('.pdf')) return 'application/pdf';
    if (lower.endsWith('.png')) return 'image/png';
    return 'image/jpeg';
  }

  @override
  Widget build(BuildContext context) {
    final status = _reservation.status;

    return Dialog.fullscreen(
      child: Scaffold(
        appBar: AppBar(
          title: const Text('Confirmar pago'),
          leading: IconButton(
            icon: const Icon(Icons.close_rounded),
            onPressed: () {
              _stopPolling();
              Navigator.of(context).pop();
            },
          ),
        ),
        body: switch (status) {
          ReservationStatus.confirmed => _ConfirmedView(
            reservation: _reservation,
            onDone: () {
              Navigator.of(context).pop();
              context.go(Routes.reservations);
            },
          ),
          ReservationStatus.rejected ||
          ReservationStatus.expired ||
          ReservationStatus.cancelled => _TerminalView(
            reservation: _reservation,
            onDone: () {
              Navigator.of(context).pop();
              context.go(Routes.reservations);
            },
          ),
          _ => _PendingView(
            reservation: _reservation,
            reference: _reference,
            phone: _phone,
            file: _file,
            uploading: _uploading,
            error: _error,
            onPickFile: _pickFile,
            onSubmit: _submit,
          ),
        },
      ),
    );
  }
}

class _PendingView extends StatelessWidget {
  const _PendingView({
    required this.reservation,
    required this.reference,
    required this.phone,
    required this.file,
    required this.uploading,
    required this.error,
    required this.onPickFile,
    required this.onSubmit,
  });

  final Reservation reservation;
  final TextEditingController reference;
  final TextEditingController phone;
  final PlatformFile? file;
  final bool uploading;
  final String? error;
  final VoidCallback onPickFile;
  final VoidCallback onSubmit;

  @override
  Widget build(BuildContext context) {
    final payment = reservation.paymentInfo;
    final amount = payment?.amountCrc ?? reservation.priceCrc;

    return ListView(
      padding: const EdgeInsets.fromLTRB(20, 8, 20, 32),
      children: [
        _TimerBanner(expiresAt: reservation.expiresAt),
        const SizedBox(height: 16),
        SectionCard(
          accentColor: AppColors.primary,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Paso 1 · Transfiere por SINPE Móvil',
                style: Theme.of(context).textTheme.titleMedium,
              ),
              const SizedBox(height: 12),
              _CopyRow(
                label: 'Teléfono',
                value: payment?.receptorPhone ?? '88888888',
              ),
              const SizedBox(height: 8),
              _CopyRow(label: 'Monto exacto', value: Fmt.crc(amount)),
              const SizedBox(height: 8),
              const _CopyRow(label: 'Motivo', value: 'AURALEARN-TUTORIA'),
            ],
          ),
        ),
        const SizedBox(height: 16),
        SectionCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Paso 2 · Registra el comprobante',
                style: Theme.of(context).textTheme.titleMedium,
              ),
              const SizedBox(height: 12),
              TextField(
                controller: reference,
                textInputAction: TextInputAction.next,
                decoration: const InputDecoration(
                  labelText: 'Número de comprobante',
                  hintText: 'Ej. 00123456789',
                ),
              ),
              const SizedBox(height: 12),
              TextField(
                controller: phone,
                keyboardType: TextInputType.phone,
                decoration: const InputDecoration(
                  labelText: 'Teléfono desde el que pagaste (opcional)',
                ),
              ),
              const SizedBox(height: 14),
              InkWell(
                onTap: onPickFile,
                borderRadius: BorderRadius.circular(AppRadii.lg),
                child: Container(
                  width: double.infinity,
                  padding: const EdgeInsets.symmetric(
                    vertical: 22,
                    horizontal: 16,
                  ),
                  decoration: BoxDecoration(
                    color: AppColors.surfaceContainerLow,
                    borderRadius: BorderRadius.circular(AppRadii.lg),
                    border: Border.all(
                      color: file == null
                          ? AppColors.outlineVariant
                          : AppColors.success,
                    ),
                  ),
                  child: Column(
                    children: [
                      Icon(
                        file == null
                            ? Icons.upload_file_rounded
                            : Icons.check_circle_rounded,
                        color: file == null
                            ? AppColors.onSurfaceVariant
                            : AppColors.success,
                        size: 26,
                      ),
                      const SizedBox(height: 8),
                      Text(
                        file?.name ?? 'Adjuntar comprobante (PDF o imagen)',
                        textAlign: TextAlign.center,
                        style: const TextStyle(fontSize: 13),
                      ),
                      const SizedBox(height: 4),
                      const Text(
                        'Máximo 5 MB · obligatorio',
                        style: TextStyle(
                          fontSize: 11,
                          color: AppColors.onSurfaceVariant,
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ],
          ),
        ),
        if (error != null) ...[
          const SizedBox(height: 14),
          Text(
            error!,
            style: const TextStyle(color: AppColors.error, fontSize: 13),
          ),
        ],
        const SizedBox(height: 20),
        FilledButton(
          onPressed: uploading ? null : onSubmit,
          child: uploading
              ? const SizedBox(
                  width: 20,
                  height: 20,
                  child: CircularProgressIndicator(
                    strokeWidth: 2,
                    color: Colors.white,
                  ),
                )
              : const Text('Enviar comprobante'),
        ),
        const SizedBox(height: 12),
        Text(
          'Un administrador verificará tu pago. Esta pantalla se actualiza '
          'automáticamente cada 3 segundos.',
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.labelSmall?.copyWith(height: 1.5),
        ),
      ],
    );
  }
}

class _TimerBanner extends StatelessWidget {
  const _TimerBanner({required this.expiresAt});

  final DateTime? expiresAt;

  @override
  Widget build(BuildContext context) {
    if (expiresAt == null) return const SizedBox.shrink();

    final left = Fmt.minutesLeft(expiresAt!);
    final expired = left == 'Vencido';

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
      decoration: BoxDecoration(
        color: expired ? AppColors.errorContainer : AppColors.primaryFixed,
        borderRadius: BorderRadius.circular(AppRadii.md),
      ),
      child: Row(
        children: [
          Icon(
            expired ? Icons.timer_off_rounded : Icons.timer_outlined,
            size: 18,
            color: expired ? AppColors.error : AppColors.primary,
          ),
          const SizedBox(width: 8),
          Expanded(
            child: Text(
              expired
                  ? 'La ventana de pago venció.'
                  : 'Tiempo restante para pagar: $left',
              style: TextStyle(
                fontSize: 13,
                fontWeight: FontWeight.w600,
                color: expired ? AppColors.error : AppColors.primary,
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _CopyRow extends StatelessWidget {
  const _CopyRow({required this.label, required this.value});

  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        SizedBox(
          width: 110,
          child: Text(label, style: Theme.of(context).textTheme.bodyMedium),
        ),
        Expanded(
          child: Text(
            value,
            style: const TextStyle(
              fontFamily: AppFonts.numeric,
              fontSize: 14,
              fontWeight: FontWeight.w600,
            ),
          ),
        ),
        IconButton(
          visualDensity: VisualDensity.compact,
          icon: const Icon(Icons.copy_rounded, size: 16),
          onPressed: () async {
            await Clipboard.setData(ClipboardData(text: value));
            if (!context.mounted) return;
            ScaffoldMessenger.of(context)
                .showSnackBar(SnackBar(content: Text('$label copiado')));
          },
        ),
      ],
    );
  }
}

class _ConfirmedView extends StatelessWidget {
  const _ConfirmedView({required this.reservation, required this.onDone});

  final Reservation reservation;
  final VoidCallback onDone;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(28),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(
              Icons.check_circle_rounded,
              size: 64,
              color: AppColors.success,
            ),
            const SizedBox(height: 16),
            Text(
              '¡Pago confirmado!',
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 8),
            Text(
              'Tu sesión con ${reservation.tutorName} quedó reservada.',
              textAlign: TextAlign.center,
              style: Theme.of(context).textTheme.bodyMedium,
            ),
            const SizedBox(height: 24),
            if (reservation.canJoin)
              FilledButton.icon(
                onPressed: () => launchUrl(
                  Uri.parse(reservation.meetLink!),
                  mode: LaunchMode.externalApplication,
                ),
                icon: const Icon(Icons.video_call_rounded),
                label: const Text('Unirme a la sesión'),
              ),
            const SizedBox(height: 10),
            TextButton(
              onPressed: onDone,
              child: const Text('Ver mis tutorías'),
            ),
          ],
        ),
      ),
    );
  }
}

class _TerminalView extends StatelessWidget {
  const _TerminalView({required this.reservation, required this.onDone});

  final Reservation reservation;
  final VoidCallback onDone;

  @override
  Widget build(BuildContext context) {
    final rejected = reservation.status == ReservationStatus.rejected;
    final color = rejected ? AppColors.error : AppColors.onSurfaceVariant;

    return Center(
      child: Padding(
        padding: const EdgeInsets.all(28),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(
              rejected ? Icons.cancel_rounded : Icons.timer_off_rounded,
              size: 60,
              color: color,
            ),
            const SizedBox(height: 16),
            Text(
              reservation.status.label,
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            if (reservation.decisionReason?.isNotEmpty ?? false) ...[
              const SizedBox(height: 10),
              Text(
                reservation.decisionReason!,
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.bodyMedium,
              ),
            ],
            const SizedBox(height: 24),
            OutlinedButton(onPressed: onDone, child: const Text('Volver')),
          ],
        ),
      ),
    );
  }
}
