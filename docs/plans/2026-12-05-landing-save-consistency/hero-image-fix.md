# Fix — La imagen del recuadro del hero no se podía publicar

**Fecha:** 2026-12-05 · **Versión:** 0.28.2

## Síntoma reportado

> «La imagen del recuadro no funciona al subirla: solicita URL, pero debe poder seleccionarla
> desde un archivo y subirla.»

## Causa raíz

El botón **sí** abre el selector de archivos y **sí** sube el archivo (a Vercel Blob o, en dev, a
`LocalFileStorage`). El fallo estaba al **guardar el documento**:

```csharp
// IFileStorage.SaveLandingImageAsync / VercelBlobFileStorage
$"{ownerId:N}/landing/{Guid.NewGuid():N}{ext}"   // → sin barra inicial

// LandingContentValidator (antes)
if (imagePath.Length > MaxUrl || !IsAllowedNavHref(imagePath))  // exige «/», «#» o http(s)
```

`IsAllowedNavHref` es la regla de los **enlaces de navegación**. La ruta que devuelve el storage es
relativa (`abc…/landing/hero.png`) y no cumple ninguna de sus tres formas, así que la validación
fallaba **siempre** y el mensaje («…o una URL https://…») hacía creer que el editor pedía una URL.

## Causa secundaria

La vista previa pedía `GET /api/landing/hero-image`, que sirve la imagen **vigente del documento
guardado**. Como el documento todavía no se había guardado, respondía 404 y el recuadro quedaba
roto: el Admin interpretaba que la subida había fallado.

## Correcciones

1. **`IsAllowedImagePath`** en `LandingContentValidator`: admite URL `http(s)`, ruta interna `/…` y
   ruta relativa del storage con la categoría `landing` (`{32 hex}/landing/{archivo}`). Rechaza
   otras categorías (`comprobante`, `identificacion`…), `../` y subcarpetas.
2. **Vista previa inmediata** con `URL.createObjectURL(file)` (liberado al reemplazar o desmontar)
   más el aviso «Imagen subida. Pulsa Guardar cambios».
3. **Caché:** `landingHeroImageUrl(version)` y el `<img>` de la portada añaden `?v=<ruta>`, para que
   reemplazar la imagen invalide el navegador y el `[ResponseCache]` del endpoint.

## Tests

`Update_acepta_la_ruta_que_devuelve_el_storage_al_subir_la_imagen` (4 rutas) y
`Update_rechaza_una_ruta_de_imagen_que_no_es_de_la_categoria_landing` (4 rutas): fijan el contrato
entre el storage y el validador.

## Gate

`dotnet test` **413/413** · `npm run lint` 0 errores · `tsc` limpio · `npm run build` OK (26 rutas).

## Verificación manual pendiente

1. `/admin/landing` → bloque Hero → «Subir imagen» → elegir un JPEG: la vista previa aparece al
   instante y el aviso invita a guardar.
2. «Guardar cambios» → sin error → recargar `/admin/landing`: la imagen sigue ahí.
3. Abrir `/`: el recuadro muestra la imagen en lugar del degradado.
4. Reemplazar la imagen por otra: la portada muestra la nueva (no la cacheada).
