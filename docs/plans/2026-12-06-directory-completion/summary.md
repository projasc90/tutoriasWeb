# Summary — Cierre funcional para usuarios reales

**Fecha:** 2026-12-06 · `web` 0.31.0 · `api` sin migración

## Qué se hizo

### Bugs del directorio
- **Filtro de disponibilidad real.** Nuevo `AvailabilityWindow` en
  `AuraLearn.Application/Interfaces` que traduce «Hoy», «Esta semana» y
  «Fines de semana» a una ventana UTC calculada en hora de Costa Rica. El
  `TutorRepository.SearchAsync` filtra con `EXISTS` sobre slots libres (excluye
  los bloqueados por `PendingPayment`/`Confirmed`). Se expone como
  `?availability=` en `GET /api/tutors`.
- **Filtro de nivel eliminado.** `Tutor` no tiene el dato y el filtro solo
  cambiaba un radio. Se retira de la UI, de `FilterState` y de `DEFAULT_FILTERS`.
- **Paginación real.** Estado `page` + componente `Pagination`, con reset a la
  página 1 en cualquier cambio de filtros.
- **Sitemap corregido.** Pagina de 50 en 50 (el límite real del API) en lugar de
  pedir 500 y recibir un 400.
- **Perfil sin doble fetch.** La página resuelve el tutor y lo pasa como prop;
  `TutorDetailView` ya no vuelve a pedirlo.

### Bug no previsto
`TutorSearchCriteriaValidator` estaba en DI pero nadie lo invocaba (no hay
auto-validación de FluentValidation). Ahora el controller valida y devuelve 400
con el mensaje real; sin esto, `pageSize=500` se ejecutaba sin límite.

### Legal y confianza
- Nuevas páginas `/terminos`, `/privacidad` y `/ayuda`, con metadata y
  `revalidate`. Contenido escrito contra la implementación real: ventana de pago,
  crédito al monedero (no reembolso en efectivo), verificación de documentos,
  SINPE como único método.
- Footer del directorio enlaza a las tres páginas; el seed del CMS
  (`landing-defaults.json` → `LandingContentDefaults.generated.cs`) deja de
  tener enlaces con `href: null`.
- `landing/routes.ts` añade el grupo «Legal y soporte» al editor del CMS.

### Copy honesto
- Perfil del tutor: «pizarra interactiva», «bitácora PDF» y «grabación incluida»
  → «videollamada por Google Meet», «reserva en minutos», «pago con SINPE».
- Checkout: «Grabación en la nube & Pizarra» → «Videollamada y enlace de la
  sesión»; «Garantía de Excelencia Docente / reembolsamos» → «Docentes
  verificados»; «Garantía 100% / te reintegramos el 100%» → «Cancelación con
  crédito»; «Soporte por WhatsApp 24/7» → enlace a `/ayuda`.

## Tests añadidos
`AvailabilityWindowTests` (12 casos): sin filtro, límites en hora local, cambio
de día cerca de medianoche, ventana rodante de 7 días, próximo sábado y sábado
en curso, case-insensitive.

## Deuda que sigue abierta
1. Pizarra realtime y grabación (roadmap; el copy ya no las promete).
2. Email transaccional: no hay confirmación de reserva por correo.
3. Guard server-side de rutas (requiere cookie `httpOnly`).
4. `web/` sigue sin runner de tests; `AvailabilityWindow` se probó en el backend
   porque es donde vive la lógica.
