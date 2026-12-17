using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// DbContext de AuraLearn. Configuración de entidades con nombres snake_case
/// (convención PostgreSQL) e índices para los filtros del catálogo.
/// </summary>
public class AuraLearnDbContext(DbContextOptions<AuraLearnDbContext> options) : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.ConfigureWarnings(w =>
            w.Ignore(RelationalEventId.PendingModelChangesWarning));
    public DbSet<Tutor> Tutors => Set<Tutor>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Slot> Slots => Set<Slot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<WalletEntry> WalletEntries => Set<WalletEntry>();
    public DbSet<TutorPayoutBatch> TutorPayoutBatches => Set<TutorPayoutBatch>();
    public DbSet<TutorPayoutItem> TutorPayoutItems => Set<TutorPayoutItem>();
    public DbSet<TutorAvailability> TutorAvailability => Set<TutorAvailability>();
    public DbSet<TutorAvailabilityException> TutorAvailabilityExceptions => Set<TutorAvailabilityException>();
    public DbSet<TutorDocument> TutorDocuments => Set<TutorDocument>();
    public DbSet<BookingRules> BookingRules => Set<BookingRules>();
    public DbSet<LandingSettings> LandingSettings => Set<LandingSettings>();
    public DbSet<PlatformCatalog> PlatformCatalogs => Set<PlatformCatalog>();
    public DbSet<SinpeAccount> SinpeAccount => Set<SinpeAccount>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<WhiteboardSession> WhiteboardSessions => Set<WhiteboardSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id).HasColumnName("id");
            entity.Property(u => u.Email).HasColumnName("email").HasMaxLength(320).IsRequired();
            entity.Property(u => u.PasswordHash).HasColumnName("password_hash").HasMaxLength(500);
            entity.Property(u => u.FullName).HasColumnName("full_name").HasMaxLength(200).IsRequired();
            entity.Property(u => u.Role).HasColumnName("role");
            entity.Property(u => u.ExternalProvider).HasColumnName("external_provider").HasMaxLength(32);
            entity.Property(u => u.ExternalSubject).HasColumnName("external_subject").HasMaxLength(128);
            entity.Property(u => u.PhotoUrl).HasColumnName("photo_url").HasMaxLength(500);
            entity.Property(u => u.Phone).HasColumnName("phone").HasMaxLength(20);
            entity.Property(u => u.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            entity.Property(u => u.DeactivatedAt).HasColumnName("deactivated_at");
            entity.Property(u => u.DeactivationReason).HasColumnName("deactivation_reason").HasMaxLength(300);
            entity.Property(u => u.CreatedAt).HasColumnName("created_at");

            // Invariante: email único por usuario (índice unique)
            entity.HasIndex(u => u.Email).IsUnique().HasDatabaseName("ux_users_email");

            // Índice del filtro «activos» del panel Admin y de la validación de token.
            entity.HasIndex(u => u.IsActive).HasDatabaseName("ix_users_is_active");

            // Invariante: un subject externo pertenece a una sola cuenta.
            // Índice único parcial: las cuentas locales (sin proveedor) no colisionan.
            entity.HasIndex(u => new { u.ExternalProvider, u.ExternalSubject })
                .IsUnique()
                .HasDatabaseName("ux_users_external_identity")
                .HasFilter("external_provider IS NOT NULL AND external_subject IS NOT NULL");
        });

        modelBuilder.Entity<Tutor>(entity =>
        {
            entity.ToTable("tutors");
            entity.HasKey(t => t.Id);

            entity.Property(t => t.Id).HasColumnName("id");
            entity.Property(t => t.UserId).HasColumnName("user_id");
            entity.Property(t => t.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(t => t.Credentials).HasColumnName("credentials").HasMaxLength(200).IsRequired();
            entity.Property(t => t.Specialization).HasColumnName("specialization").HasMaxLength(100);
            entity.Property(t => t.Institutions).HasColumnName("institutions");
            entity.Property(t => t.Rating).HasColumnName("rating").HasPrecision(3, 2);
            entity.Property(t => t.Reviews).HasColumnName("reviews");
            entity.Property(t => t.Subjects).HasColumnName("subjects");
            entity.Property(t => t.PriceCrc).HasColumnName("price_crc");
            entity.Property(t => t.PriceUsd).HasColumnName("price_usd");
            entity.Property(t => t.Bio).HasColumnName("bio").HasMaxLength(1000).IsRequired();
            entity.Property(t => t.Featured).HasColumnName("featured");
            entity.Property(t => t.VerificationStatus).HasColumnName("verification_status");
            entity.Property(t => t.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(500);
            entity.Property(t => t.Phone).HasColumnName("phone").HasMaxLength(20);
            entity.Property(t => t.PhotoPath).HasColumnName("photo_path").HasMaxLength(500);
            entity.Property(t => t.TimeZoneId).HasColumnName("timezone_id").HasMaxLength(64).IsRequired();
            entity.Property(t => t.ApproachTitle).HasColumnName("approach_title").HasMaxLength(120);
            entity.Property(t => t.ApproachItems).HasColumnName("approach_items");
            entity.Property(t => t.ApproachHidden).HasColumnName("approach_hidden");
            entity.Property(t => t.ReviewsHidden).HasColumnName("reviews_hidden");
            entity.Property(t => t.CreatedAt).HasColumnName("created_at");

            // Vínculo con el usuario postulante (1 tutor por usuario; nullable para el seed demo)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tutors_users_user_id");
            entity.HasIndex(t => t.UserId).IsUnique().HasDatabaseName("ix_tutors_user_id");

            // Los filtros del catálogo usan la columna `institutions` (text[]); no
            // hay índice compuesto con rating porque la tabla es pequeña.
            entity.HasIndex(t => t.VerificationStatus).HasDatabaseName("ix_tutors_verification_status");

            // Seed de datos del directorio (los 12 tutores del mock transitorio de web/)
            entity.HasData(
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301"), Name = "Dr. Carlos Solano", Credentials = "PhD Matemáticas", Institutions = ["UCR"], Rating = 0m, Reviews = 0, Subjects = ["Cálculo I", "Cálculo II", "Álgebra Lineal", "EDOs"], PriceCrc = 14500, PriceUsd = 28, Bio = "8 años de experiencia en tutoría universitaria. Metodología orientada a resultados.", Featured = true, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3302"), Name = "Ing. Sofía Hernández", Credentials = "M.Sc. Computación", Institutions = ["TEC"], Rating = 0m, Reviews = 0, Subjects = ["Python", "Algoritmos", "Estructuras de Datos", "IA"], PriceCrc = 16000, PriceUsd = 31, Bio = "Especialista en preparación técnica para entrevistas en big tech.", Featured = true, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3303"), Name = "Prof. David Morales", Credentials = "M.Sc. Física", Institutions = ["UCR"], Rating = 0m, Reviews = 0, Subjects = ["Física I", "Física II", "Termodinámica", "Mecánica"], PriceCrc = 12000, PriceUsd = 23, Bio = "Profesor agregado UCR. Enfoque práctico con más de 500 estudiantes ayudados.", Featured = false, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3304"), Name = "Dra. Marcela Vargas", Credentials = "PhD Química", Institutions = ["UNA"], Rating = 0m, Reviews = 0, Subjects = ["Química Orgánica", "Bioquímica", "Farmacología"], PriceCrc = 15000, PriceUsd = 29, Bio = "Investigadora postdoctoral. Especialista en química orgánica para carreras de salud.", Featured = false, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3305"), Name = "M.Sc. Javier Rodríguez", Credentials = "M.Sc. Economía", Institutions = ["TEC"], Rating = 0m, Reviews = 0, Subjects = ["Econometría", "Microeconomía", "Macroeconomía", "Finanzas"], PriceCrc = 13500, PriceUsd = 26, Bio = "Economista senior con experiencia en organismos internacionales.", Featured = false, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3306"), Name = "Dra. Laura Prop", Credentials = "PhD Biología", Institutions = ["UCR"], Rating = 0m, Reviews = 0, Subjects = ["Biología Celular", "Genética", "Microbiología"], PriceCrc = 14000, PriceUsd = 27, Bio = "Docente-investigadora con énfasis en biología molecular y genética.", Featured = false, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3307"), Name = "Ing. Andrés González", Credentials = "M.Sc. Ing. Eléctrica", Institutions = ["TEC"], Rating = 0m, Reviews = 0, Subjects = ["Circuitos", "Electrónica", "Señales", "Control"], PriceCrc = 13000, PriceUsd = 25, Bio = "Ingeniero electricista con Maestría en TEC. 6 años de experiencia.", Featured = false, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3308"), Name = "Dra. Carolina Morales", Credentials = "PhD Estadística", Institutions = ["UCR"], Rating = 0m, Reviews = 0, Subjects = ["Estadística", "Probabilidad", "R", "Análisis de Datos"], PriceCrc = 15500, PriceUsd = 30, Bio = "Profesora jubilada UCR. 20 años en estadística aplicada.", Featured = false, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3309"), Name = "M.Sc. Ricardo Fernández", Credentials = "M.Sc. Matemáticas", Institutions = ["UNA"], Rating = 0m, Reviews = 0, Subjects = ["Cálculo III", "Variable Compleja", "Topología"], PriceCrc = 12500, PriceUsd = 24, Bio = "Matemático puro. Doctorado en vías. Dominio completo del cálculo avanzado.", Featured = true, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3310"), Name = "M.Sc. María Pérez", Credentials = "M.Sc. Lingüística", Institutions = ["UCR"], Rating = 0m, Reviews = 0, Subjects = ["Inglés Académico", "TOEFL", "Redacción", "Español"], PriceCrc = 11000, PriceUsd = 21, Bio = "Preparadora certificada TOEFL. Metodología inmersiva con materiales auténticos.", Featured = false, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3311"), Name = "Dr. Jorge Torres", Credentials = "PhD Física Médica", Institutions = ["TEC"], Rating = 0m, Reviews = 0, Subjects = ["Física Médica", "Radiología", "Protección Radiológica"], PriceCrc = 17000, PriceUsd = 33, Bio = "Físico médico hospitalario. Prepara para exámenes de boards profesionales.", Featured = false, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Tutor { Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3312"), Name = "Ing. Ana Salas", Credentials = "Ing. Civil", Institutions = ["TEC"], Rating = 0m, Reviews = 0, Subjects = ["Estática", "Resistencia", "Hormigón", "Diseño Estructural"], PriceCrc = 14000, PriceUsd = 27, Bio = "Ingeniera civil con maestría en estructuras. Experiencia en proyecto y supervisión.", Featured = false, VerificationStatus = VerificationStatus.Verified, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) }
            );
        });

        modelBuilder.Entity<Slot>(entity =>
        {
            entity.ToTable("slots");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnName("id");
            entity.Property(s => s.TutorId).HasColumnName("tutor_id");
            entity.Property(s => s.StartAt).HasColumnName("start_at");
            entity.Property(s => s.EndAt).HasColumnName("end_at");

            // Un tutor no puede tener dos slots que empiezan a la misma hora.
            // El índice único (tutor_id, start_at) también sirve las consultas de
            // disponibilidad por prefijo izquierdo: no se duplica un índice no-único.
            entity.HasIndex(s => new { s.TutorId, s.StartAt }).IsUnique().HasDatabaseName("ux_slots_tutor_start");

            entity.HasOne(t => t.Tutor)
                .WithMany()
                .HasForeignKey(s => s.TutorId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_slots_tutors_tutor_id");
        });

        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.ToTable("reservations");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.SlotId).HasColumnName("slot_id");
            entity.Property(r => r.StudentId).HasColumnName("student_id");
            entity.Property(r => r.Status).HasColumnName("status");
            entity.Property(r => r.PriceCrc).HasColumnName("price_crc");

            // Comisión fija de servicio congelada al reservar (0 = sin cargo).
            // NOT NULL con default 0: las reservas previas al cargo no lo pagaron.
            entity.Property(r => r.PlatformFeeCrc)
                .HasColumnName("platform_fee_crc")
                .HasDefaultValue(0);

            entity.Property(r => r.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(100).IsRequired();
            entity.Property(r => r.ExpiresAt).HasColumnName("expires_at");
            entity.Property(r => r.ConfirmationNumber).HasColumnName("confirmation_number").HasMaxLength(100);
            entity.Property(r => r.BookingGroupId).HasColumnName("booking_group_id");
            entity.Property(r => r.Subject).HasColumnName("subject").HasMaxLength(100);
            entity.Property(r => r.Topics).HasColumnName("topics").HasMaxLength(300);
            entity.Property(r => r.ComprobanteStoragePath).HasColumnName("comprobante_storage_path")
                .HasMaxLength(500);
            entity.Property(r => r.ComprobanteFileName).HasColumnName("comprobante_file_name")
                .HasMaxLength(255);
            entity.Property(r => r.ComprobanteContentType).HasColumnName("comprobante_content_type")
                .HasMaxLength(100);
            entity.Property(r => r.ComprobanteSizeBytes).HasColumnName("comprobante_size_bytes");
            entity.Property(r => r.ComprobanteAmountCrc).HasColumnName("comprobante_amount_crc");
            entity.Property(r => r.ComprobantePhone).HasColumnName("comprobante_phone").HasMaxLength(20);
            entity.Property(r => r.ComprobanteSubmittedAt).HasColumnName("comprobante_submitted_at");
            entity.Property(r => r.DecisionReason).HasColumnName("decision_reason").HasMaxLength(500);

            // Justificación del tutor al cancelar: null = canceló el estudiante.
            // Es texto libre, así que se acota igual que el motivo del rechazo.
            entity.Property(r => r.CancellationReason)
                .HasColumnName("cancellation_reason").HasMaxLength(500);

            entity.Property(r => r.ConfirmedAt).HasColumnName("confirmed_at");
            entity.Property(r => r.CancelledAt).HasColumnName("cancelled_at");
            entity.Property(r => r.CreatedAt).HasColumnName("created_at");

            // Canal de sesión: enlace de Google Meet creado al confirmar el pago.
            // Todas nullable para no romper las reservas previas a la integración.
            entity.Property(r => r.MeetLink).HasColumnName("meet_link").HasMaxLength(500);
            entity.Property(r => r.MeetEventId).HasColumnName("meet_event_id").HasMaxLength(200);
            entity.Property(r => r.MeetCreatedAt).HasColumnName("meet_created_at");
            entity.Property(r => r.MeetSyncError).HasColumnName("meet_sync_error").HasMaxLength(500);

            // Invariante: un nº de confirmación SINPE es irrepetible **por pago**.
            // Una reserva suelta sigue teniendo el nº único de siempre; un bloque de
            // sesiones continuas comparte un único comprobante entre sus N reservas,
            // así que el nº solo es único dentro del grupo (ver índice por grupo).
            entity.HasIndex(r => r.ConfirmationNumber)
                .IsUnique()
                .HasDatabaseName("ux_reservations_confirmation_number")
                .HasFilter("booking_group_id IS NULL");

            // Un bloque = un comprobante, y ese comprobante se escribe en **todas**
            // sus reservas (el estudiante ve la misma referencia en cada sesión).
            // Por eso aquí NO va un índice único sobre booking_group_id: sería único
            // por fila y rechazaría la segunda reserva del bloque (era el 500 del
            // 2026-12-04). La unicidad del nº de confirmación entre pagos distintos
            // la garantiza `SubmitComprobanteAsync` (busca el nº en cualquier
            // reserva antes de escribir) más el único parcial de las sueltas.

            // Invariante: idempotencia de creación por request del cliente.
            // Parcial: las N reservas de un bloque comparten la misma clave (un
            // bloque = una compra), así que la unicidad solo aplica a las reservas
            // sueltas. El guardián real contra el doble booking sigue siendo
            // `ux_reservations_active_slot`.
            entity.HasIndex(r => r.IdempotencyKey)
                .IsUnique()
                .HasDatabaseName("ux_reservations_idempotency_key")
                .HasFilter("booking_group_id IS NULL");

            // GUARDIÁN DE EXCLUSIVIDAD: un slot solo puede tener UNA reserva activa.
            // Índice único parcial (PostgreSQL) filtrado por los estados que bloquean el slot.
            entity.HasIndex(r => r.SlotId)
                .IsUnique()
                .HasDatabaseName("ux_reservations_active_slot")
                .HasFilter("status IN (1, 2)");

            // Índice de consultas por estudiante (panel /mis-tutorias)
            entity.HasIndex(r => new { r.StudentId, r.CreatedAt }).HasDatabaseName("ix_reservations_student_created");

            entity.HasOne(r => r.Slot)
                .WithMany()
                .HasForeignKey(r => r.SlotId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_reservations_slots_slot_id");

            entity.HasOne(r => r.Student)
                .WithMany()
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_reservations_users_student_id");
        });

        modelBuilder.Entity<WalletEntry>(entity =>
        {
            entity.ToTable("wallet_entries");
            entity.HasKey(w => w.Id);

            entity.Property(w => w.Id).HasColumnName("id");
            entity.Property(w => w.UserId).HasColumnName("user_id");
            entity.Property(w => w.AmountCrc).HasColumnName("amount_crc");
            entity.Property(w => w.Reason).HasColumnName("reason");
            entity.Property(w => w.ReservationId).HasColumnName("reservation_id");
            entity.Property(w => w.PayoutBatchId).HasColumnName("payout_batch_id");
            entity.Property(w => w.CreatedAt).HasColumnName("created_at");

            entity.HasOne(w => w.User)
                .WithMany()
                .HasForeignKey(w => w.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_wallet_entries_users_user_id");

            entity.HasOne<Reservation>()
                .WithMany()
                .HasForeignKey(w => w.ReservationId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_wallet_entries_reservations_reservation_id");

            entity.HasOne<TutorPayoutBatch>()
                .WithMany()
                .HasForeignKey(w => w.PayoutBatchId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_wallet_entries_payout_batches_payout_batch_id");

            // Índice de consulta de saldo por usuario
            entity.HasIndex(w => new { w.UserId, w.CreatedAt }).HasDatabaseName("ix_wallet_entries_user_created");

            // Índice del cálculo «pendiente de girar» del panel Admin.
            entity.HasIndex(w => new { w.UserId, w.Reason, w.PayoutBatchId })
                .HasDatabaseName("ix_wallet_entries_pending_payout");

            // Invariante: un crédito TutorPayout por reserva (un doble clic en
            // «Completar sesión» no puede pagar dos veces). Índice parcial para
            // no afectar a créditos de cancelación ni a débitos.
            entity.HasIndex(w => w.ReservationId)
                .IsUnique()
                .HasDatabaseName("ux_wallet_entries_tutor_payout_reservation")
                .HasFilter("reason = 3");
        });

        modelBuilder.Entity<TutorPayoutBatch>(entity =>
        {
            entity.ToTable("tutor_payout_batches");
            entity.HasKey(b => b.Id);

            entity.Property(b => b.Id).HasColumnName("id");
            entity.Property(b => b.TutorId).HasColumnName("tutor_id");
            entity.Property(b => b.TutorUserId).HasColumnName("tutor_user_id");
            entity.Property(b => b.TotalCrc).HasColumnName("total_crc");
            entity.Property(b => b.ConfirmationNumber).HasColumnName("confirmation_number")
                .HasMaxLength(64).IsRequired();
            entity.Property(b => b.AmountCrc).HasColumnName("amount_crc");
            entity.Property(b => b.Phone).HasColumnName("phone").HasMaxLength(20);
            entity.Property(b => b.ComprobanteStoragePath).HasColumnName("comprobante_storage_path")
                .HasMaxLength(500);
            entity.Property(b => b.ComprobanteFileName).HasColumnName("comprobante_file_name")
                .HasMaxLength(255);
            entity.Property(b => b.ComprobanteContentType).HasColumnName("comprobante_content_type")
                .HasMaxLength(100);
            entity.Property(b => b.ComprobanteSizeBytes).HasColumnName("comprobante_size_bytes");
            entity.Property(b => b.Notes).HasColumnName("notes").HasMaxLength(500);
            entity.Property(b => b.CreatedByUserId).HasColumnName("created_by_user_id");
            entity.Property(b => b.CreatedAt).HasColumnName("created_at");

            entity.HasOne<Tutor>()
                .WithMany()
                .HasForeignKey(b => b.TutorId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_tutor_payout_batches_tutors_tutor_id");

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(b => b.TutorUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_tutor_payout_batches_users_tutor_user_id");

            // Idempotencia del giro: el mismo nº de confirmación no se registra dos veces.
            entity.HasIndex(b => b.ConfirmationNumber).IsUnique()
                .HasDatabaseName("ux_tutor_payout_batches_confirmation_number");

            entity.HasIndex(b => new { b.TutorId, b.CreatedAt })
                .HasDatabaseName("ix_tutor_payout_batches_tutor_created");
        });

        modelBuilder.Entity<TutorPayoutItem>(entity =>
        {
            entity.ToTable("tutor_payout_items");
            entity.HasKey(i => i.Id);

            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.BatchId).HasColumnName("batch_id");
            entity.Property(i => i.ReservationId).HasColumnName("reservation_id");
            entity.Property(i => i.AmountCrc).HasColumnName("amount_crc");

            entity.HasOne(i => i.Batch)
                .WithMany()
                .HasForeignKey(i => i.BatchId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tutor_payout_items_batches_batch_id");

            entity.HasOne<Reservation>()
                .WithMany()
                .HasForeignKey(i => i.ReservationId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_tutor_payout_items_reservations_reservation_id");

            // Invariante: una sesión solo se liquida una vez.
            entity.HasIndex(i => i.ReservationId).IsUnique()
                .HasDatabaseName("ux_tutor_payout_items_reservation");
        });

        modelBuilder.Entity<TutorAvailability>(entity =>
        {
            entity.ToTable("tutor_availability");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.TutorId).HasColumnName("tutor_id");
            entity.Property(a => a.Weekday).HasColumnName("weekday");
            entity.Property(a => a.StartLocal).HasColumnName("start_local").HasColumnType("time without time zone");
            entity.Property(a => a.EndLocal).HasColumnName("end_local").HasColumnType("time without time zone");
            entity.Property(a => a.IsRecurring).HasColumnName("is_recurring").HasDefaultValue(true);
            entity.Property(a => a.AnchorDate).HasColumnName("anchor_date");
            entity.Property(a => a.WeeklyEnabled).HasColumnName("weekly_enabled").HasDefaultValue(true);

            // Invariante: la misma franja no se duplica para el mismo tutor y día
            entity.HasIndex(a => new { a.TutorId, a.Weekday, a.StartLocal })
                .IsUnique()
                .HasDatabaseName("ux_tutor_availability_tutor_weekday_start");

            entity.HasOne(a => a.Tutor)
                .WithMany()
                .HasForeignKey(a => a.TutorId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tutor_availability_tutors_tutor_id");
        });

        modelBuilder.Entity<TutorAvailabilityException>(entity =>
        {
            entity.ToTable("tutor_availability_exceptions");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.TutorId).HasColumnName("tutor_id");
            entity.Property(e => e.Date).HasColumnName("date");
            entity.Property(e => e.Reason).HasColumnName("reason").HasMaxLength(200);

            entity.HasOne(e => e.Tutor)
                .WithMany()
                .HasForeignKey(e => e.TutorId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tutor_availability_exceptions_tutors_tutor_id");

            // Invariante: la misma fecha no se duplica para el mismo tutor
            entity.HasIndex(e => new { e.TutorId, e.Date })
                .IsUnique()
                .HasDatabaseName("ux_tutor_availability_exceptions_tutor_date");
        });

        modelBuilder.Entity<TutorDocument>(entity =>
        {
            entity.ToTable("tutor_documents");
            entity.HasKey(d => d.Id);

            entity.Property(d => d.Id).HasColumnName("id");
            entity.Property(d => d.TutorId).HasColumnName("tutor_id");
            entity.Property(d => d.Kind).HasColumnName("kind");
            entity.Property(d => d.FileName).HasColumnName("file_name").HasMaxLength(255).IsRequired();
            entity.Property(d => d.ContentType).HasColumnName("content_type").HasMaxLength(100).IsRequired();
            entity.Property(d => d.SizeBytes).HasColumnName("size_bytes");
            entity.Property(d => d.StoragePath).HasColumnName("storage_path").HasMaxLength(500).IsRequired();
            entity.Property(d => d.UploadedAt).HasColumnName("uploaded_at");

            // El documento pertenece a la postulación; se elimina con ella (cascade)
            entity.HasOne<Tutor>()
                .WithMany()
                .HasForeignKey(d => d.TutorId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tutor_documents_tutors_tutor_id");

            // Índice de consulta por tutor (listado del tutor y cola del admin)
            entity.HasIndex(d => d.TutorId).HasDatabaseName("ix_tutor_documents_tutor_id");

            // Invariante: Identificacion (3) es única por tutor (upsert en el
            // servicio); Titulo (1) y Certificacion (2) acumulan (máx 5 c/u).
            entity.HasIndex(d => new { d.TutorId, d.Kind })
                .IsUnique()
                .HasDatabaseName("ux_tutor_documents_tutor_kind")
                .HasFilter("kind = 3");
        });

        modelBuilder.Entity<Review>(entity =>
        {
            // Invariante de dominio replicada en BD: estrellas entre 1 y 5
            entity.ToTable("reviews", t => t.HasCheckConstraint("ck_reviews_stars_range", "stars BETWEEN 1 AND 5"));
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.ReservationId).HasColumnName("reservation_id");
            entity.Property(r => r.TutorId).HasColumnName("tutor_id");
            entity.Property(r => r.StudentId).HasColumnName("student_id");
            entity.Property(r => r.Stars).HasColumnName("stars");
            entity.Property(r => r.Comment).HasColumnName("comment").HasMaxLength(1000);
            entity.Property(r => r.CreatedAt).HasColumnName("created_at");
            entity.Property(r => r.UpdatedAt).HasColumnName("updated_at");

            // Invariante: una sola reseña por sesión (reserva)
            entity.HasIndex(r => r.ReservationId).IsUnique().HasDatabaseName("ux_reviews_reservation_id");

            // Listado paginado del perfil público por fecha descendente
            entity.HasIndex(r => new { r.TutorId, r.CreatedAt }).HasDatabaseName("ix_reviews_tutor_created");

            // Reseñas del estudiante (panel /estudiante/reservas)
            entity.HasIndex(r => new { r.StudentId, r.CreatedAt }).HasDatabaseName("ix_reviews_student_created");

            entity.HasOne(r => r.Reservation)
                .WithMany()
                .HasForeignKey(r => r.ReservationId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_reviews_reservations_reservation_id");

            entity.HasOne(r => r.Tutor)
                .WithMany()
                .HasForeignKey(r => r.TutorId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_reviews_tutors_tutor_id");

            entity.HasOne(r => r.Student)
                .WithMany()
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_reviews_users_student_id");
        });

        modelBuilder.Entity<BookingRules>(entity =>
        {
            // Fila única de configuración de plataforma (definida por el Admin)
            entity.ToTable("booking_rules");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.CancellationNoticeHours).HasColumnName("cancellation_notice_hours");
            entity.Property(r => r.PaymentWindowMinutes).HasColumnName("payment_window_minutes");
            entity.Property(r => r.SlotDurationMinutes).HasColumnName("slot_duration_minutes");
            entity.Property(r => r.BookingHorizonDays).HasColumnName("booking_horizon_days");
            entity.Property(r => r.PlatformCommissionPercent).HasColumnName("platform_commission_percent");
            entity.Property(r => r.PlatformFeeCrc).HasColumnName("platform_fee_crc");
            entity.Property(r => r.PlatformFeeDescription)
                .HasColumnName("platform_fee_description").HasMaxLength(120);
            entity.Property(r => r.UpdatedAt).HasColumnName("updated_at");
            entity.Property(r => r.UpdatedByUserId).HasColumnName("updated_by_user_id");

            // Sin FK a users: auditoría informativa (el admin puede eliminarse
            // sin romper el historial de reglas).

            // Seed con los valores vigentes del código (12 h / 60 min / 60 min / 14 días / 10 %)
            // para que el Admin los vea precargados y pueda modificarlos o vaciarlos.
            entity.HasData(new BookingRules
            {
                // Nombre cualificado: el DbSet "BookingRules" oculta el tipo en este scope
                Id = AuraLearn.Domain.Entities.BookingRules.SingletonId,
                CancellationNoticeHours = 12,
                PaymentWindowMinutes = 60,
                SlotDurationMinutes = 60,
                BookingHorizonDays = 14,
                PlatformCommissionPercent = 10,
                // Sin cargo fijo: el checkout del estudiante no muestra la fila
                // hasta que el Admin defina un monto y su descripción.
                PlatformFeeCrc = null,
                PlatformFeeDescription = null,
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedByUserId = null,
            });
        });

        modelBuilder.Entity<LandingSettings>(entity =>
        {
            // Fila única de contenido de la landing (definida por el Admin).
            entity.ToTable("landing_settings");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnName("id");

            // `text` y no `jsonb`: el documento nunca se consulta por dentro, y
            // Npgsql mapea `string` a text de forma nativa (jsonb exigiría un
            // mapeo tipado extra sin beneficio aquí).
            entity.Property(s => s.Content)
                .HasColumnName("content")
                .IsRequired();

            entity.Property(s => s.UpdatedAt).HasColumnName("updated_at");
            entity.Property(s => s.UpdatedByUserId).HasColumnName("updated_by_user_id");

            // Sin FK a users: auditoría informativa (igual que booking_rules).
            // Sin HasData: el contenido por defecto vive en
            // LandingContentDefaults.SeedJson y el servicio lo sirve mientras la
            // fila no exista; así la migración no arrastra un JSON enorme.
        });

        modelBuilder.Entity<SinpeAccount>(entity =>
        {
            // Fila única con la cuenta SINPE que se publica al estudiante en el
            // checkout. Antes vivía en appsettings (solo el número) y el titular y
            // el motivo estaban escritos a mano en el JSX, así que el Admin no
            // podía cambiarlos. El arranque sigue validando `Sinpe__ReceptorPhone`
            // como red de seguridad/seed.
            entity.ToTable("sinpe_account");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.ReceptorPhone).HasColumnName("receptor_phone")
                .HasMaxLength(8).IsRequired();
            entity.Property(a => a.ReceptorName).HasColumnName("receptor_name")
                .HasMaxLength(120).IsRequired();
            entity.Property(a => a.PaymentReason).HasColumnName("payment_reason")
                .HasMaxLength(40).IsRequired();
            entity.Property(a => a.UpdatedAt).HasColumnName("updated_at");
            entity.Property(a => a.UpdatedByUserId).HasColumnName("updated_by_user_id");

            // Sin FK a users: auditoría informativa (igual que booking_rules).
            // Seed con los valores que estaban vigentes en el código para que el
            // Admin los vea precargados y pueda editarlos.
            entity.HasData(new SinpeAccount
            {
                // Nombre cualificado: el DbSet "SinpeAccount" oculta el tipo en este scope
                Id = AuraLearn.Domain.Entities.SinpeAccount.SingletonId,
                ReceptorPhone = "88888888",
                ReceptorName = "TutHoras Centroamérica S.A.",
                PaymentReason = "AURALEARN-TUTORIA",
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedByUserId = null,
            });
        });

        modelBuilder.Entity<PlatformCatalog>(entity =>
        {
            // Fila única con los catálogos de plataforma (instituciones, niveles,
            // disponibilidades, zonas horarias, materias y límites de negocio).
            // Mismo patrón que landing_settings: documento JSON en `text`.
            entity.ToTable("platform_catalogs");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Id).HasColumnName("id");

            entity.Property(c => c.Content)
                .HasColumnName("content")
                .IsRequired();

            entity.Property(c => c.UpdatedAt).HasColumnName("updated_at");
            entity.Property(c => c.UpdatedByUserId).HasColumnName("updated_by_user_id");

            // Sin FK a users: auditoría informativa (igual que booking_rules y
            // landing_settings).
            // Sin HasData: el contenido por defecto vive en CatalogsJson.Defaults y
            // el servicio lo sirve mientras la fila no exista.
        });

        modelBuilder.Entity<WhiteboardSession>(entity =>
        {
            entity.ToTable("whiteboard_sessions");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnName("id");
            entity.Property(s => s.ReservationId).HasColumnName("reservation_id");
            entity.Property(s => s.RoomId).HasColumnName("room_id").HasMaxLength(64).IsRequired();
            entity.Property(s => s.ClosedAt).HasColumnName("closed_at");
            entity.Property(s => s.StrokeCount).HasColumnName("stroke_count");
            entity.Property(s => s.EventCount).HasColumnName("event_count");
            // jsonb (no text): es un documento JSON y Postgres lo valida al escribir.
            entity.Property(s => s.EventsJson).HasColumnName("events").HasColumnType("jsonb").IsRequired();
            entity.Property(s => s.ClosedByUserId).HasColumnName("closed_by_user_id");
            entity.Property(s => s.CreatedAt).HasColumnName("created_at");

            // Una sola fila por sala: es la clave de idempotencia de `finalize`. Sin
            // este índice, un reintento del cliente duplicaría la sesión.
            entity.HasIndex(s => s.RoomId)
                .IsUnique()
                .HasDatabaseName("ux_whiteboard_sessions_room_id");

            entity.HasIndex(s => s.ReservationId)
                .HasDatabaseName("ix_whiteboard_sessions_reservation");

            entity.HasOne(s => s.Reservation)
                .WithMany()
                .HasForeignKey(s => s.ReservationId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_whiteboard_sessions_reservations_reservation_id");

            // Sin FK a users para `closed_by_user_id`: el cierre puede llegar de la
            // Cloud Function de barrido, que no es un usuario. La autoría real de
            // cada trazo está dentro del JSON (`authorUid`).
        });
    }
}
