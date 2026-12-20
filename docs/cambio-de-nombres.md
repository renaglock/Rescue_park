# Cambio de nombres (20 de diciembre)

Se trabaja de día y de noche por igual, así que los archivos y la rama dejan de llamarse "noche" o "tarde". Los archivos se nombran solo por la fecha, en formato AAAA-MM-DD para que se ordenen solos.

Hazlo después de cerrar la tarea en curso con su commit, en un commit aparte que solo cambie nombres y referencias.

## Archivos

Muévelos con `git mv` para no perder el historial.

| Antes | Después |
| --- | --- |
| `docs/noche-reglas.md` | `docs/tandas/reglas.md` |
| `docs/noche-19-dic.md` | `docs/tandas/2026-12-19-1.md` |
| `docs/noche-19-dic-2.md` | `docs/tandas/2026-12-19-2.md` |
| `docs/tarde-19-dic.md` | `docs/tandas/2026-12-19-3.md` |
| `docs/noche-20-dic.md` | `docs/tandas/2026-12-20.md` |
| `docs/reporte-noche-19-dic.md` y `docs/reporte-tarde-19-dic.md` | `docs/reportes/2026-12-19.md`, un solo reporte con las tandas 1, 2 y 3 |
| `docs/reporte-noche-20-dic.md`, si ya existe | `docs/reportes/2026-12-20.md` |

Desde ahora, cada tanda va en `docs/tandas/AAAA-MM-DD.md` (con `-2` o `-3` si hay más de una el mismo día), y su reporte en `docs/reportes/AAAA-MM-DD.md`, con una sección por tanda.

## Rama

- La rama de trabajo pasa a llamarse `desarrollo`. Junta el trabajo de varios días, así que una fecha confundiría. Se fusiona con `main` cuando el usuario lo apruebe.
- Renómbrala con `git branch -m noche-19-dic desarrollo` y súbela con `GCM_INTERACTIVE=never GIT_TERMINAL_PROMPT=0 git push -u origin desarrollo`.
- No borres la rama vieja de GitHub (`origin/noche-19-dic`): el usuario la borra cuando quiera. Anótalo en el reporte.
- Desde ahora, el respaldo de cada commit es `git push origin desarrollo`.

## Referencias

- Cambia los nombres viejos en `CLAUDE.md`, `docs/tandas/`, `docs/reportes/`, `docs/lecciones.md`, `docs/calidad.md` y `docs/plan-remoto.md`.
- Donde "noche" o "tarde" se refieren a una tanda de trabajo, usa "tanda" o la fecha: "Reglas para cualquier tanda", "Tamaño de una tanda", "la próxima tanda", "la rama de trabajo".
- No toques "noche" cuando se refiere al juego: el día y la noche, los animales nocturnos, la pista "Parque, noche", las horas de la noche o la decisión 8 de `docs/decisiones.md`. El GDD, el guion y la música no se tocan.

## Después

El objetivo en curso todavía nombra los archivos viejos. Di en la conversación qué nombre nuevo corresponde a cada uno, para que la revisión del objetivo lo sepa, y sigue con la tarea siguiente de `docs/tandas/2026-12-20.md`.
