namespace AuraLearn.Application.Dto;

/// <summary>
/// Contenido completo de la página de inicio (contrato público con web/ y
/// documento que el Admin edita en /admin/landing). Se persiste como un único
/// JSON en la fila singleton de <c>landing_settings</c>.
///
/// <para>
/// <see cref="Sections"/> define <b>qué</b> se renderiza y <b>en qué orden</b>
/// (el índice de la lista es el orden). El resto de propiedades contiene los
/// textos e ítems de cada sección, de modo que desactivar una sección nunca
/// borra su contenido: se puede volver a activar sin reescribirlo.
/// </para>
/// </summary>
public record LandingContentDto(
    LandingChromeDto Chrome,
    IReadOnlyList<LandingSectionDto> Sections,
    LandingHeroDto Hero,
    LandingTrustStripDto TrustStrip,
    LandingRigorDto Rigor,
    LandingDisciplinesDto Disciplines,
    LandingMentorsDto Mentors,
    LandingStepsDto Steps,
    LandingTestimonialsDto Testimonials,
    LandingTutorCtaDto TutorCta,
    LandingFaqDto Faq,
    LandingFinalCtaDto FinalCta,
    LandingPostularDto Postular,
    DateTime UpdatedAt);

/// <summary>Una sección de la landing con su visibilidad (el orden es el índice).</summary>
/// <param name="Key">Clave estable de sección (ver <see cref="LandingSectionKeys"/>).</param>
public record LandingSectionDto(string Key, bool Enabled);

/// <summary>Chrome compartido: navegación del header y pie de página.</summary>
public record LandingChromeDto(LandingNavDto Nav, LandingFooterDto Footer);

/// <summary>Header: marca, enlaces y etiquetas de sesión.</summary>
public record LandingNavDto(
    string BrandLetter,
    string BrandName,
    IReadOnlyList<LandingNavItemDto> Items,
    string LoginLabel,
    string PanelLabel,
    string LogoutLabel);

/// <summary>Enlace de navegación. <see cref="Href"/> null = no navegable (se pinta como texto).</summary>
/// <param name="Hidden">
/// Oculto en el sitio público pero conservado en el documento (el Admin puede
/// volver a mostrarlo sin reescribirlo). null en documentos antiguos → false.
/// </param>
public record LandingNavItemDto(string Label, string? Href, bool? Hidden = null);

/// <summary>Footer: marca, descripción, distintivos y columnas de enlaces.</summary>
public record LandingFooterDto(
    string BrandLetter,
    string BrandName,
    string Description,
    IReadOnlyList<LandingBadgeDto> Badges,
    IReadOnlyList<LandingFooterColumnDto> Columns,
    string Copyright,
    string Footnote);

/// <summary>Columna del footer con su lista de enlaces.</summary>
public record LandingFooterColumnDto(string Title, IReadOnlyList<LandingLinkDto> Links);

/// <summary>Enlace genérico del footer. <see cref="Href"/> null = sin página aún.</summary>
/// <param name="Hidden">Oculto en el pie público pero conservado en el documento.</param>
public record LandingLinkDto(string Label, string? Href, bool? Hidden = null);

/// <summary>Icono Material + texto (distintivos del hero y del footer).</summary>
public record LandingBadgeDto(string Icon, string Text);

/// <summary>Hero: titular, buscador y tarjetas decorativas.</summary>
public record LandingHeroDto(
    string Eyebrow,
    string TitleLead,
    string TitleHighlight,
    string TitleTail,
    string Subtitle,
    IReadOnlyList<LandingBadgeDto> Badges,
    LandingHeroSearchDto Search,
    LandingHeroShowcaseDto Showcase);

/// <summary>Tarjeta de búsqueda del hero (solo presentación: no filtra en la landing).</summary>
public record LandingHeroSearchDto(
    string SubjectLabel,
    string SubjectPlaceholder,
    string SubjectDefault,
    string LevelLabel,
    IReadOnlyList<string> LevelOptions,
    string AvailabilityLabel,
    IReadOnlyList<string> AvailabilityOptions,
    string FrequentLabel,
    IReadOnlyList<string> FrequentTags,
    string SubmitLabel,
    string SubmitHref);

/// <summary>Tarjetas flotantes decorativas del hero.</summary>
/// <param name="ImagePath">
/// Ruta de storage (o URL https) de la imagen del recuadro. null → se mantiene
/// el degradado de la portada como respaldo.
/// </param>
/// <param name="ShowLiveLabel">Muestra la píldora «En Vivo». null → true.</param>
/// <param name="ShowSessionCard">Muestra la tarjeta inferior de la sesión. null → true.</param>
public record LandingHeroShowcaseDto(
    string LiveLabel,
    string SessionEyebrow,
    string SessionTitle,
    string SessionInitials,
    string RatingValue,
    string RatingCaption,
    string InstantTitle,
    string InstantSubtitle,
    string? ImagePath = null,
    bool? ShowLiveLabel = null,
    bool? ShowSessionCard = null);

/// <summary>Franja de instituciones (siglas + nombre + tono + icono opcional).</summary>
public record LandingTrustStripDto(
    string Eyebrow,
    string Title,
    IReadOnlyList<LandingInstitutionDto> Institutions);

/// <summary>
/// Una institución de la franja. <see cref="Tone"/> es una clave del mapa de
/// tonos del frontend (nunca una clase Tailwind) e <see cref="Icon"/> un nombre
/// de Material Symbols de la lista permitida (null = sin icono).
/// </summary>
public record LandingInstitutionDto(string Acronym, string Name, string Tone, string? Icon);

/// <summary>Sección de pilares de excelencia.</summary>
public record LandingRigorDto(
    string Eyebrow,
    string Title,
    string Subtitle,
    IReadOnlyList<LandingPillarDto> Pillars);

/// <summary>Pilar con icono, insignia opcional y pie de tarjeta.</summary>
public record LandingPillarDto(
    string Icon,
    string Title,
    string? Badge,
    string Description,
    string FooterLabel,
    string FooterIcon);

/// <summary>Catálogo de disciplinas (tarjetas normales y una destacada opcional).</summary>
public record LandingDisciplinesDto(
    string Eyebrow,
    string Title,
    string LinkLabel,
    string LinkHref,
    IReadOnlyList<LandingDisciplineCardDto> Cards);

/// <summary>
/// Tarjeta de disciplina. <see cref="Variant"/> solo admite <c>default</c> o
/// <c>featured</c>; el pie de tarjeta es opcional.
/// </summary>
public record LandingDisciplineCardDto(
    string Icon,
    string CountLabel,
    string Title,
    string Description,
    IReadOnlyList<string> Tags,
    string Variant,
    string? FooterLabel,
    string? FooterIcon);

/// <summary>Textos de la sección de tutores destacados (los datos vienen del catálogo).</summary>
public record LandingMentorsDto(
    string Eyebrow,
    string Title,
    string CountTemplate,
    string FallbackCountLabel,
    string EmptyText,
    string ErrorText,
    string ErrorCtaLabel,
    string CardCtaLabel,
    string NextSlotLabel,
    string NextSlotFallback);

/// <summary>Sección «paso a paso».</summary>
public record LandingStepsDto(
    string Eyebrow,
    string Title,
    string Subtitle,
    IReadOnlyList<LandingStepDto> Items);

/// <summary>Un paso: el número se deriva del índice (1-based).</summary>
public record LandingStepDto(string Title, string Description, string Icon, string Footnote);

/// <summary>Testimonios de la landing (controlados por la sección y por el propio listado).</summary>
public record LandingTestimonialsDto(
    string Eyebrow,
    string Title,
    string Subtitle,
    IReadOnlyList<LandingTestimonialDto> Items);

/// <summary>Testimonio con iniciales y tono de avatar configurables.</summary>
public record LandingTestimonialDto(
    string Quote,
    string Name,
    string Context,
    string Initials,
    string Tone);

/// <summary>Bloque para captar tutores.</summary>
public record LandingTutorCtaDto(
    string Badge,
    string Title,
    string Description,
    IReadOnlyList<string> Pros,
    string PrimaryLabel,
    string PrimaryHref,
    string SecondaryLabel,
    string? SecondaryHref,
    string StatLabel,
    string StatValue,
    string StatNote,
    string ApprovalTitle,
    string ApprovalNote);

/// <summary>Preguntas frecuentes.</summary>
public record LandingFaqDto(
    string Eyebrow,
    string Title,
    IReadOnlyList<LandingFaqItemDto> Items);

/// <summary>Par pregunta/respuesta del acordeón.</summary>
public record LandingFaqItemDto(string Question, string Answer);

/// <summary>CTA de cierre.</summary>
public record LandingFinalCtaDto(
    string Title,
    string Description,
    string PrimaryLabel,
    string PrimaryHref,
    string SecondaryLabel,
    string? SecondaryHref);

/// <summary>
/// Columna de contexto de la página pública <c>/postular</c>: insignia, titular,
/// párrafo y lista de ventajas. Vive en el mismo documento que la portada para
/// reutilizar endpoint, validador y auditoría, aunque se renderiza en otra ruta.
/// </summary>
public record LandingPostularDto(
    string Badge,
    string Title,
    string Description,
    IReadOnlyList<LandingPostularPerkDto> Perks);

/// <summary>Ventaja de la postulación: icono Material de la lista permitida + texto.</summary>
public record LandingPostularPerkDto(string Icon, string Text);

/// <summary>
/// Referencia a una imagen de la landing ya subida directamente al store
/// (ADR-009). El API valida tamaño y tipo reales con <c>GetInfoAsync</c> antes
/// de aceptarla, igual que los documentos de verificación del tutor.
/// </summary>
public record ConfirmLandingImageRequest(string StoragePath, long SizeBytes, string ContentType);

/// <summary>Claves estables de las secciones (contrato con el frontend).</summary>
public static class LandingSectionKeys
{
    public const string Hero = "hero";
    public const string Trust = "trust";
    public const string Rigor = "rigor";
    public const string Disciplines = "disciplines";
    public const string Mentors = "mentors";
    public const string Steps = "steps";
    public const string Testimonials = "testimonials";
    public const string TutorCta = "tutorCta";
    public const string Faq = "faq";
    public const string FinalCta = "finalCta";

    /// <summary>Todas las claves en su orden por defecto.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Hero, Trust, Rigor, Disciplines, Mentors, Steps, Testimonials, TutorCta, Faq, FinalCta,
    ];
}
