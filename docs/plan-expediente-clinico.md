# Plan de implementación — Expediente clínico integrado

> **Proyecto:** Odentra — Sistema de gestión odontológica  
> **Ubicación:** `C:\Users\Jose Julian Martinez\Desktop\UNI\Ingenieria de software 2\DentalClinic`  
> **Fecha del plan:** 2026-11-28  
> **Estado:** F1 completada; implementación de F2–F8 y builds verificados. La validación manual de UI sigue pendiente.  
> **Modo actual:** Ejecutar las pruebas de aceptación manual de las fases F2–F8.

---

## 0. Cómo usar este documento (para el próximo agente)

Este documento es la fuente de verdad para continuar la implementación. Está pensado para que otra IA (o una persona) pueda retomar el trabajo sin depender del historial de conversación.

### 0.1 Reglas de trabajo

1. **Leer completo** este documento antes de tocar código.
2. Trabajar **una tarea a la vez**, en el orden de las fases. No adelantar tareas de fases posteriores sin cerrar la actual.
3. Antes de empezar, revisar la tabla **“Estado de avance”** y la **“Bitácora”** al final.
4. Al terminar una tarea:
   - Ejecutar `dotnet build` y confirmar **0 errores**.
   - Probar manualmente el criterio de aceptación.
   - Marcar la tarea como `[x]` en este documento.
   - Agregar una fila a la bitácora con fecha, tarea, archivos tocados y resultado del build.
5. Si una tarea queda a medias, marcarla `[~]` y anotar exactamente en qué punto quedó y qué falta.
6. Si algo bloquea, marcarlo `[!]` y escribir el motivo. No borrar tareas.
7. **No refactorizar código ajeno a la tarea.** Mantener el estilo existente: nombres de dominio en español, comentarios explicativos en español, patrón Repository → Service → UI.
8. No eliminar archivos ni cambios existentes del usuario sin investigarlos antes.
9. Las migraciones se crean y aplican con los comandos de la sección 2.5.
10. No ejecutar la aplicación si Visual Studio la tiene abierta y bloquea DLLs. Basta con `dotnet build`; si hay error de archivo bloqueado, pedir al usuario que cierre la app.

### 0.2 Convención de estados

| Símbolo | Significado |
|---|---|
| `[ ]` | Pendiente |
| `[~]` | En curso / a medias |
| `[x]` | Completada y verificada |
| `[!]` | Bloqueada (explicar motivo) |

### 0.3 Prompt sugerido para retomar

```text
Lee el archivo:
docs/plan-expediente-clinico.md

(Si no existe en esa ruta, usa la copia de respaldo en:
C:\Users\Jose Julian Martinez\.opencode\plan\plan-expediente-clinico.md)

Trabaja únicamente en la primera tarea con estado [ ] cuya fase anterior esté completa.
Sigue las reglas de la sección 0.1. Al terminar, actualiza el estado de la tarea y la bitácora
del mismo documento. No implementes tareas de fases posteriores sin autorización.
```

---

## 1. Resumen ejecutivo

### 1.1 Problema

Los módulos de **Citas**, **Historia Clínica** y **Tratamientos** están bien conectados a nivel de base de datos, pero no a nivel de flujo de trabajo:

- La consulta clínica se crea automáticamente al atender una cita, pero puede quedarse abierta o cerrarse vacía.
- El “plan de tratamiento” es texto libre y no genera tratamientos, presupuesto ni seguimiento.
- El tratamiento realizado se registra aparte y su vínculo con la consulta es opcional.
- El odontograma vive en una isla: no genera diagnósticos ni tratamientos.
- Las alergias y antecedentes no se muestran donde se atiende al paciente.
- No existe una línea de tiempo clínica única por paciente ni una bandeja de pendientes.

### 1.2 Objetivo

Convertir la Historia Clínica en el **centro clínico del paciente**: el lugar donde se documenta el encuentro, se decide el plan, se generan los tratamientos y se consulta la evolución completa. Citas agenda; Tratamientos ejecuta y factura; Historia Clínica decide y da sentido a los otros dos.

### 1.3 Resultado esperado

Un flujo continuo:

```
Cita atendida
   → Consulta clínica (con diagnóstico y plan)
      → Plan de tratamiento (ítems concretos)
         → Tratamiento realizado (con pieza, precio y consulta)
            → Pago
               → Todo visible en una línea de tiempo del paciente
```

Con alertas clínicas visibles en cada punto de atención y una bandeja que muestra lo que queda pendiente.

---

## 2. Contexto técnico

### 2.1 Stack

| Elemento | Versión / detalle |
|---|---|
| Framework | .NET 10 (`net10.0`) |
| UI | Blazor Server interactivo (`InteractiveServer`) |
| ORM | Entity Framework Core 10 |
| Base de datos | SQL Server |
| Autenticación | ASP.NET Core Identity + claims de permisos |
| Estilos | CSS por componente (`.razor.css`) |
| Pruebas automatizadas | **No existe proyecto de pruebas** actualmente |

### 2.2 Arquitectura por capas

```
Odentra.UI (Razor)
   ↓ depende de
Odentra.Services (reglas de negocio, DTOs, auditoría)
   ↓ depende de
Odentra.Data (entidades EF, DbContext, repositorios, migraciones)
```

- **UI:** componentes Razor, modales, filtros, permisos visuales.
- **Services:** validaciones, coordinación, conversión entidad → DTO, auditoría.
- **Data:** acceso a datos con EF Core; los repositorios no contienen reglas de negocio.

### 2.3 Archivos clave actuales

| Área | Archivo |
|---|---|
| Servicio de historia | `src/Odentra.Services/HistoriasClinicas/HistoriaClinicaService.cs` |
| Interfaz de historia | `src/Odentra.Services/HistoriasClinicas/IHistoriaClinicaService.cs` |
| DTOs de historia | `src/Odentra.Services/HistoriasClinicas/DTOs/HistoriaClinicaDtos.cs` |
| Repositorio de historia | `src/Odentra.Data/Repositories/HistoriaClinicaRepository.cs` |
| Servicio de citas | `src/Odentra.Services/Citas/CitaService.cs` |
| Servicio de tratamientos | `src/Odentra.Services/Tratamientos/TratamientoService.cs` |
| Interfaz de tratamientos | `src/Odentra.Services/Tratamientos/ITratamientoService.cs` |
| DTOs de tratamientos | `src/Odentra.Services/Tratamientos/DTOs/` |
| Repositorio de tratamientos | `src/Odentra.Data/Repositories/TratamientoRepository.cs` |
| Entidades | `src/Odentra.Data/Entities/` |
| Mapeo EF | `src/Odentra.Data/ApplicationDbContext.cs` |
| Migraciones | `src/Odentra.Data/Migrations/` |
| Registro DI | `src/Odentra.Services/DependencyInjection.cs` |
| Pantalla historia | `src/Odentra.UI/Pages/HistoriaClinica/HistoriaClinica.razor` |
| Pantalla citas (detalle) | `src/Odentra.UI/Pages/Citas/CitaDetalle.razor` |
| Pantalla tratamientos | `src/Odentra.UI/Pages/Tratamiento/Tratamientos.razor` |
| Ficha del paciente | `src/Odentra.UI/Pages/Pacientes/PacienteDetalle.razor` |
| Odontograma | `src/Odentra.UI/Pages/Odontograma/Odontograma.razor` |
| Permisos | `src/Odentra.Services/Autorizacion/PermissionCatalog.cs` |
| Sidebar | `src/Odentra.UI/Layout/MainLayout.razor` |
| Componentes compartidos | `src/Odentra.UI/Components/` |

### 2.4 Convenciones

- Entidades y DTOs en español; propiedades en PascalCase.
- Servicios con constructor primario cuando el archivo ya usa ese estilo.
- Repositorios devuelven entidades; servicios devuelven DTOs.
- Auditoría obligatoria en operaciones clínicas y financieras.
- `AsNoTracking()` para lecturas; seguimiento de cambios solo cuando se va a modificar.
- Fechas: el proyecto mezcla `DateTime.UtcNow`, fechas locales y `DateOnly`. **No introducir nuevas inconsistencias**; seguir el patrón de la entidad que se esté tocando y documentar cualquier decisión.
- Comentarios de código en español, explicando el “por qué”, no solo el “qué”.

### 2.5 Comandos

```powershell
# Compilar (suficiente para validar cambios)
dotnet build src/Odentra.UI/Odentra.UI.csproj --nologo

# Crear migración
dotnet ef migrations add NombreDeLaMigracion `
  --project src/Odentra.Data `
  --startup-project src/Odentra.UI

# Aplicar migraciones
dotnet ef database update `
  --project src/Odentra.Data `
  --startup-project src/Odentra.UI
```

Notas:

- Si `dotnet ef` no está instalado: `dotnet tool install --global dotnet-ef`.
- La cadena de conexión se llama `DefaultConnection` y vive en `src/Odentra.UI/appsettings.json`.
- Si el build falla por DLL bloqueada (`MSB3027`), cerrar la aplicación/Visual Studio y reintentar.
- No hace falta ejecutar la app para cada tarea; el build y una prueba manual al cerrar la fase son suficientes.

### 2.6 Permisos existentes relevantes

| Permiso | Uso |
|---|---|
| `HistoriaClinica.Ver` | Consultar historia y consultas |
| `HistoriaClinica.Crear` | Registrar consultas y cerrarlas |
| `HistoriaClinica.Editar` | Completar/corregir consultas abiertas |
| `Odontograma.Ver` / `Odontograma.Editar` | Odontograma |
| `Tratamientos.Ver` / `Crear` / `Editar` | Catálogo y tratamientos realizados |
| `Citas.Ver` / `Crear` / `Editar` / `Cancelar` / `Atender` | Citas |
| `Pagos.Ver` / `Crear` / `Editar` | Pagos |

**Decisión:** no crear permisos nuevos para planes, addendas ni adjuntos. Reutilizar `HistoriaClinica.*` y `Tratamientos.*` según la operación. Si más adelante se necesita granularidad, se evalúa.

---

## 3. Diagnóstico del estado actual

### 3.1 Modelo de datos actual

```
Paciente ──1:1── HistoriaClinica ──1:N── ConsultaClinica
                                              │
Cita ──0..1──────────────────────────────────┘
                                              │ 0..N (opcional)
                                              ▼
                                   TratamientoRealizado ──1:N── Pago
                                              ▲
                                    Tratamiento (catálogo)

Paciente ──1:N── RegistroOdontograma   (sin vínculo clínico)
```

Detalles relevantes:

- `HistoriaClinica` es 1:1 con `Paciente` y guarda alergias, enfermedades, medicamentos, antecedentes, hábitos y observaciones.
- `ConsultaClinica` tiene `CitaId?`, `HistoriaClinicaId` obligatorio, diagnóstico, plan (texto), estado (`Abierta`, `Cerrada`, `Cancelada`) y colección de tratamientos.
- `TratamientoRealizado.ConsultaId` es **nullable**.
- `RegistroOdontograma` es único por paciente + pieza y guarda solo el estado actual; no tiene historial ni vínculo con consultas/tratamientos.
- `Pago` cuelga de `TratamientoRealizado`.

### 3.2 Flujo actual

1. Cita `Programada` → `Confirmada`.
2. “Marcar como atendida” → `CitaService.SetEstadoAsync` → `RegistrarConsultaDeCitaAsync` crea una `ConsultaClinica` `Abierta` (idempotente por `CitaId`).
3. La consulta aparece en `/historia-clinica/{pacienteId}`. Se completa con diagnóstico/plan y se cierra.
4. El tratamiento se registra aparte en `/tratamientos`, con consulta opcional.
5. El pago se registra sobre el tratamiento.
6. El odontograma se edita en `/odontograma`, sin relación con lo anterior.

### 3.3 Hallazgos priorizados

| ID | Hallazgo | Evidencia | Impacto |
|---|---|---|---|
| H1 | El plan es texto muerto | `ConsultaClinica.PlanTratamiento` es `string?`; no genera nada | La historia no produce valor operativo |
| H2 | Se puede cerrar una consulta vacía | `CerrarConsultaAsync` solo cambia el estado | Ruido clínico y pérdida de trazabilidad |
| H3 | Vínculo consulta → tratamiento opcional | `ConsultaId` nullable; UI dice “Consulta (opcional)” | No se sabe de qué diagnóstico nació un tratamiento |
| H4 | Odontograma aislado | `RegistroOdontograma` no referencia consulta ni tratamiento | Hallazgos sin seguimiento |
| H5 | Alergias no visibles en atención | Solo se ven en `/historia-clinica` | Riesgo de seguridad del paciente |
| H6 | Sin línea de tiempo única | Ficha por pestañas; cada módulo por separado | La historia no se percibe como expediente |
| H7 | Sin bandeja de pendientes | No hay lista global de consultas abiertas | Trabajo clínico invisible |
| H8 | Fricción cita → consulta | Enlace va a la historia del paciente, no a la consulta concreta | El odontólogo debe buscar la consulta |
| H9 | `EstadoConsulta.Cancelada` sin uso | Existe en el enum, no se implementa | No se puede anular una consulta mal creada |
| H10 | Posible desfase de fecha | F8-T5: fechas sin hora se muestran sin conversión; marcas UTC se convierten una vez | Mitigado; falta confirmar visualmente en navegador |
| H11 | Reprogramar sin precarga | F8-T1 precarga paciente, odontólogo, fecha y motivo; fechas pasadas proponen mañana | Mitigado; falta prueba manual |
| H12 | Pestaña Tratamientos de solo lectura | F8-T2: lista clínica independiente, acciones condicionadas por permisos | Mitigado; falta prueba manual |
| H13 | Registro DI duplicado | F8-T3: quedó un registro de `ITratamientoService` | Resuelto |
| H14 | Migración pendiente de tratamientos | `20261128041218_ActualizarEstadosTratamientoRealizado` figura en `__EFMigrationsHistory` | Aplicada; falta smoke test manual de `/tratamientos` |

---

## 4. Arquitectura objetivo

### 4.1 Principios

1. **La consulta es el centro.** Todo tratamiento debería poder rastrearse hasta una consulta (o justificar por qué no).
2. **Cerrar una consulta debe significar algo.** No se cierra sin diagnóstico y sin plan o decisión explícita de no tratar.
3. **El plan debe ser accionable.** Ítems concretos con tratamiento del catálogo, pieza, precio y estado.
4. **Una sola historia visible.** Línea de tiempo que mezcle cita, consulta, plan, tratamiento, pago y odontograma.
5. **Alertas en el punto de atención.** Alergias y antecedentes visibles donde se atiende, no escondidos en una pestaña.
6. **Trazabilidad y auditoría.** Toda mutación clínica deja rastro.
7. **Cambios incrementales y compilables.** Cada fase debe poder cerrarse y dejar la aplicación funcionando.

### 4.2 Modelo de datos objetivo

```
Paciente
 ├── HistoriaClinica (1:1)
 │     └── ConsultaClinica (1:N)
 │           ├── Cita (0..1)
 │           ├── PlanTratamiento (0..1)
 │           │     └── PlanTratamientoItem (1:N)
 │           │           └── TratamientoRealizado (0..1)
 │           ├── TratamientoRealizado (1:N, opcional)
 │           ├── ConsultaAddendum (1:N)
 │           └── ConsultaAdjunto (1:N)
 ├── Cita (1:N)
 ├── TratamientoRealizado (1:N)
 │     └── Pago (1:N)
 └── RegistroOdontograma (1:N)
       └── HistorialOdontograma (1:N)
```

### 4.3 Flujo objetivo

1. La cita se atiende y abre la consulta con deep link.
2. El odontólogo ve alertas clínicas y completa motivo, diagnóstico y plan.
3. El plan se estructura en ítems (tratamiento, pieza, precio).
4. Al aprobar/ejecutar un ítem se crea un `TratamientoRealizado` vinculado a la consulta.
5. El tratamiento se paga y aparece en la línea de tiempo.
6. El odontograma registra hallazgos y permite crear tratamientos desde la pieza.
7. La bandeja de pendientes muestra consultas abiertas, tratamientos en proceso y citas por atender.

### 4.4 Nuevos componentes previstos

| Componente | Capa | Fase |
|---|---|---|
| `AlertasClinicas.razor` | UI compartida | F1 |
| `NoRequiereTratamiento` en consulta | Data/Services/UI | F2 |
| Deep link a consulta | UI | F2 |
| Creación de tratamiento desde consulta | Services/UI | F2 |
| `ExpedienteService` + timeline | Data/Services/UI | F3 |
| `PendientesClinicosService` + página | Data/Services/UI | F4 |
| `PlanTratamiento` + `PlanTratamientoItem` | Data/Services/UI | F5 |
| `HistorialOdontograma` + vínculo | Data/Services/UI | F6 |
| `ConsultaAddendum` + `ConsultaAdjunto` | Data/Services/UI | F7 |

---

## 5. Estado de avance

> Actualizar esta tabla al cerrar cada fase.

| Fase | Estado | Última tarea completada | Notas |
|---|---|---|---|
| F0 — Preparación | ⬜ Pendiente | — | Verificar build, migración y respaldo |
| F1 — Alertas clínicas | ✅ Completada | F1-T7 | Banner compartido en cita, tratamiento, odontograma, historia y ficha |
| F2 — Cierre del ciclo clínico | [~] En curso | F2-T11 | Implementación, build y migración verificados; falta la validación manual en navegador |
| F3 — Expediente cronológico | [~] En curso | F3-T6 | Implementación y build verificados; falta la validación manual en navegador |
| F4 — Bandeja de pendientes | [~] En curso | F4-T5 | Implementación y build verificados; falta la validación manual en navegador |
| F5 — Plan estructurado | [~] En curso | F5-T10 | Implementación, migración y build verificados; falta validación manual; PDF opcional diferido |
| F6 — Odontograma integrado | [~] En curso | F6-T6 | Implementación, migración y build verificados; falta validación manual en navegador |
| F7 — Adjuntos y enmiendas | [~] En curso | F7-T6 | Implementación, migraciones y build verificados; falta validación manual en navegador |
| F8 — Pulido y correcciones | [~] En curso | F8-T7 | Implementación y build verificados; queda pendiente la validación manual de UI |

---

## 6. Fases de implementación

---

### Fase 0 — Preparación y línea base

**Objetivo:** dejar el proyecto en un estado conocido y compilable antes de empezar.

**Dependencias:** ninguna.  
**Estimación:** S (30–60 min).

#### Tareas

- [ ] **F0-T1 — Verificar build inicial.**
  - Ejecutar `dotnet build src/Odentra.UI/Odentra.UI.csproj --nologo`.
  - Anotar en la bitácora el resultado (errores/warnings).
  - Si hay errores previos, documentarlos y decidir si se corrigen antes de continuar.

- [ ] **F0-T2 — Verificar migraciones aplicadas.**
  - Revisar que `20261128041218_ActualizarEstadosTratamientoRealizado` esté aplicada en la base.
  - Si no lo está, ejecutar `dotnet ef database update --project src/Odentra.Data --startup-project src/Odentra.UI`.
  - Probar `/tratamientos` si es posible; si falla, anotar el error exacto.
  - **No** crear migraciones nuevas todavía.

- [ ] **F0-T3 — Respaldo.**
  - El proyecto **no es repositorio git**. Copiar la carpeta del proyecto o, al menos, respaldar `src/` y la base de datos antes de cambios grandes.
  - Anotar la ruta del respaldo en la bitácora.

- [ ] **F0-T4 — Leer archivos clave.**
  - Leer los archivos de la sección 2.3 antes de modificar nada.
  - Confirmar que las rutas y nombres siguen siendo válidos.

- [ ] **F0-T5 — Corregir visualización de fecha de consulta.**
  - Revisar `HistoriaClinica.razor` línea ~496: `consulta.Fecha.ToLocalTime().ToString("yyyy-MM-dd")`.
  - Si la fecha se guarda sin hora (`Fecha.Date`), `ToLocalTime()` puede restar un día en UTC-4.
  - **Cambio mínimo:** mostrar `consulta.Fecha.ToString("yyyy-MM-dd")` o crear un helper `FechaClinica.Mostrar(DateTime)` que no convierta.
  - Revisar también otros lugares donde se muestre `ConsultaClinica.Fecha` o `TratamientoRealizado.Fecha`.
  - Criterio de aceptación: una consulta registrada el 28/11/2026 se muestra como `2026-11-28`, no como `2026-11-27`.
  - Si no se puede reproducir el desfase, documentarlo y dejar el cambio solo si es seguro.

#### Criterio de cierre de F0

- Build en 0 errores.
- Migración de tratamientos verificada/aplicada.
- Respaldo anotado.
- Fecha de consulta revisada.

---

### Fase 1 — Alertas clínicas visibles

**Objetivo:** mostrar alergias, enfermedades y medicamentos en los puntos donde se atiende al paciente.

**Dependencias:** F0.  
**Estimación:** S–M (2–4 h).

#### Tareas

- [x] **F1-T1 — Crear DTO de alertas.**
  - Archivo: `src/Odentra.Services/HistoriasClinicas/DTOs/HistoriaClinicaDtos.cs`.
  - Agregar:
    ```csharp
    public sealed record AlertasClinicasDto(
        int PacienteId,
        string PacienteNombre,
        string? Alergias,
        string? Enfermedades,
        string? Medicamentos,
        bool TieneAlertas);
    ```
  - `TieneAlertas` es `true` si alergias, enfermedades o medicamentos tienen texto.

- [x] **F1-T2 — Método de servicio.**
  - Archivo: `IHistoriaClinicaService.cs` y `HistoriaClinicaService.cs`.
  - Agregar:
    ```csharp
    Task<AlertasClinicasDto?> GetAlertasClinicasAsync(
        int pacienteId,
        CancellationToken cancellationToken = default);
    ```
  - Implementación: validar paciente con `repository.GetPatientAsync`; traer historia con `repository.GetByPatientAsync`; devolver DTO. Si no hay paciente → `null`. Si no hay historia → DTO con campos vacíos y `TieneAlertas = false`.
  - No cargar consultas; esta consulta debe ser liviana.
  - Criterio: no lanza excepción si el paciente no tiene historia.

- [x] **F1-T3 — Componente compartido `AlertasClinicas`.**
  - Crear `src/Odentra.UI/Components/AlertasClinicas.razor` y `.razor.css`.
  - Parámetros:
    ```csharp
    [Parameter, EditorRequired] public int PacienteId { get; set; }
    [Parameter] public bool Compacta { get; set; }
    ```
  - Inyectar `IHistoriaClinicaService`.
  - En `OnParametersSetAsync`, cargar alertas si `PacienteId > 0`.
  - Renderizar solo si `TieneAlertas`:
    - Banner ámbar/rojo con icono de alerta.
    - Título: “Alertas clínicas”.
    - Mostrar alergias (destacadas), enfermedades y medicamentos.
    - Si `Compacta`, mostrar una línea resumida con tooltip o texto truncado.
  - Manejar error de carga sin romper la página (mostrar nada o un texto discreto).
  - Criterio: con un paciente con alergias, el banner aparece; sin alertas, no ocupa espacio.

- [x] **F1-T4 — Integrar en CitaDetalle.**
  - Archivo: `src/Odentra.UI/Pages/Citas/CitaDetalle.razor`.
  - Agregar `<AlertasClinicas PacienteId="cita.PacienteId" />` debajo del encabezado y antes de “Información de la cita”.
  - Importar `Odentra.UI.Components` si hace falta.
  - Criterio: al abrir una cita de un paciente alérgico, la alerta se ve sin entrar a la historia.

- [x] **F1-T5 — Integrar en el formulario de tratamiento.**
  - Archivo: `src/Odentra.UI/Pages/Tratamiento/Tratamientos.razor`.
  - Dentro del modal de tratamiento realizado, después del selector de paciente, mostrar el componente si `realizadoForm.PacienteId > 0`.
  - Criterio: al elegir un paciente alérgico, la alerta aparece en el modal antes de guardar.

- [x] **F1-T6 — Integrar en Odontograma.**
  - Archivo: `src/Odentra.UI/Pages/Odontograma/Odontograma.razor`.
  - Debajo del encabezado del paciente seleccionado, mostrar `<AlertasClinicas PacienteId="selectedPatientId" Compacta="true" />`.
  - Criterio: al abrir el odontograma de un paciente alérgico, se ve la alerta.

- [x] **F1-T7 — Integrar en Historia Clínica y ficha del paciente.**
  - `HistoriaClinica.razor`: banner al inicio de la pestaña de consultas (o encima de las pestañas) cuando haya paciente seleccionado.
  - `PacienteDetalle.razor`: en la pestaña “Información”, agregar el banner.
  - Criterio: la alerta es visible en ambos lugares.

#### Criterio de cierre de F1

- Build 0 errores.
- Un paciente con alergias muestra la alerta en: cita, modal de tratamiento, odontograma, historia y ficha.
- Un paciente sin alertas no muestra banners vacíos.
- No se duplican consultas costosas innecesariamente (el componente puede cargar una vez por instancia).

---

### Fase 2 — Cerrar el ciclo clínico (consulta → tratamiento)

**Objetivo:** que la consulta no se cierre vacía y que desde ella se pueda crear un tratamiento; que la cita lleve directo a la consulta concreta.

**Dependencias:** F0, F1.  
**Estimación:** M–L (1–2 días).

#### 2A — Cierre con contenido mínimo

- [x] **F2-T1 — Agregar `NoRequiereTratamiento` a la entidad.**
  - Archivo: `src/Odentra.Data/Entities/ConsultaClinica.cs`.
  - Agregar:
    ```csharp
    public bool NoRequiereTratamiento { get; set; }
    ```
  - Mapeo en `ApplicationDbContext.cs`: no requiere configuración especial (bool no nullable, default `false`).
  - Migración: `AddNoRequiereTratamientoConsulta`.
  - Aplicar migración.
  - Criterio: la columna existe y las consultas existentes quedan en `false`.

- [x] **F2-T2 — Actualizar DTOs y mapeos.**
  - `ConsultaClinicaFormDto`: agregar `bool NoRequiereTratamiento`.
  - `ConsultaClinicaItemDto`: agregar `bool NoRequiereTratamiento` al final del record.
  - `HistoriaClinicaService.GetByPatientAsync`: mapear el nuevo campo.
  - `CreateConsultaAsync`: asignar `NoRequiereTratamiento = model.NoRequiereTratamiento`.
  - `UpdateConsultaAsync`: actualizar el campo.
  - `RegistrarConsultaDeCitaAsync`: dejar `false` por defecto.
  - Criterio: el dato viaja de UI a BD y de vuelta.

- [x] **F2-T3 — Validar el cierre en el servicio.**
  - Archivo: `HistoriaClinicaService.CerrarConsultaAsync`.
  - Antes de cerrar:
    - Si `consulta.Estado == Cerrada` → no hacer nada (comportamiento actual).
    - Si `consulta.Estado == Cancelada` → lanzar `InvalidOperationException("Una consulta cancelada no se puede cerrar.")`.
    - Si `string.IsNullOrWhiteSpace(consulta.Diagnostico)` → lanzar `InvalidOperationException("No se puede cerrar una consulta sin diagnóstico.")`.
    - Si `string.IsNullOrWhiteSpace(consulta.PlanTratamiento) && !consulta.NoRequiereTratamiento` → lanzar `InvalidOperationException("Indica un plan de tratamiento o marca 'No requiere tratamiento' antes de cerrar.")`.
  - Mantener auditoría.
  - Criterio: no se puede cerrar una consulta sin diagnóstico ni decisión de tratamiento.

- [x] **F2-T4 — Implementar cancelación de consulta.**
  - `IHistoriaClinicaService`: agregar `Task CancelarConsultaAsync(int consultaId, CancellationToken cancellationToken = default);`
  - `HistoriaClinicaService`: buscar consulta; si ya está cerrada → error; si ya está cancelada → no-op; cambiar `Estado = EstadoConsulta.Cancelada`; guardar; auditar “Canceló una consulta clínica”.
  - UI en `HistoriaClinica.razor`: acción “Cancelar consulta” solo para consultas abiertas y con permiso `HistoriaClinica.Crear` o `Editar`; pedir confirmación con `IJSRuntime` (`confirm`).
  - Criterio: una consulta abierta se puede cancelar; una cerrada no.

- [x] **F2-T5 — UI del cierre y del checkbox.**
  - En el modal de consulta (`HistoriaClinica.razor`):
    - Agregar checkbox “No requiere tratamiento”.
    - Si está marcado, deshabilitar/limpiar el textarea de plan.
    - Al abrir una consulta existente, reflejar el valor.
  - En el botón “Cerrar consulta”:
    - Mostrar un resumen/confirmación: “Se cerrará la consulta. Diagnóstico: … Plan: …”.
    - Capturar `InvalidOperationException` y mostrar el mensaje en un `alert-error`.
    - Si falta diagnóstico/plan, no cerrar y enfocar el botón “Completar consulta”.
  - Criterio: el usuario entiende por qué no puede cerrar y cómo corregirlo.

#### 2B — Deep link cita → consulta

- [x] **F2-T6 — Redirigir al completar la atención.**
  - Archivo: `CitaDetalle.razor`, método `CambiarEstadoAsync`.
  - Tras `SetEstadoAsync` y recargar la cita, si `nuevoEstado == Atendida && cita.ConsultaId.HasValue`:
    - Navegar a `/historia-clinica/{cita.PacienteId}?consulta={cita.ConsultaId}`.
  - Mantener el mensaje de éxito si se decide no redirigir automáticamente; la opción recomendada es redirigir para reducir fricción.
  - Criterio: al marcar atendida, se abre la historia del paciente con esa consulta lista para completar.

- [x] **F2-T7 — Soportar `?consulta=` en Historia Clínica.**
  - Archivo: `HistoriaClinica.razor`.
  - Agregar:
    ```csharp
    [SupplyParameterFromQuery(Name = "consulta")]
    public int? ConsultaDesdeUrl { get; set; }
    ```
  - Después de cargar la historia:
    - Si `ConsultaDesdeUrl` existe y pertenece al paciente, agregarla a `consultasAbiertas` (expandir).
    - Agregar una clase CSS `is-highlighted` a esa consulta.
    - Hacer scroll con JS interop (`scrollIntoView`) si es posible.
  - Criterio: la consulta creada desde la cita aparece abierta y resaltada.

- [x] **F2-T8 — Actualizar enlaces de CitaDetalle.**
  - En el mensaje de éxito y en el detalle “Consulta clínica”, usar `/historia-clinica/{pacienteId}?consulta={cita.ConsultaId}`.
  - Criterio: ambos enlaces llevan a la consulta concreta, no solo a la historia.

#### 2C — Crear tratamiento desde la consulta

- [x] **F2-T9 — Botón en la consulta.**
  - Archivo: `HistoriaClinica.razor`.
  - En las acciones de una consulta (abierta o cerrada), si el usuario tiene `Tratamientos.Crear`:
    - Botón “Registrar tratamiento”.
    - Navegar a `/tratamientos?paciente={PacienteId}&consulta={consulta.Id}`.
  - Criterio: el botón aparece solo con permiso y lleva a tratamientos con contexto.

- [x] **F2-T10 — Prefill en Tratamientos.**
  - Archivo: `Tratamientos.razor`.
  - Agregar parámetros de query:
    ```csharp
    [SupplyParameterFromQuery(Name = "paciente")] public int? PacienteDesdeUrl { get; set; }
    [SupplyParameterFromQuery(Name = "consulta")] public int? ConsultaDesdeUrl { get; set; }
    [SupplyParameterFromQuery(Name = "pieza")] public int? PiezaDesdeUrl { get; set; }
    [SupplyParameterFromQuery(Name = "realizado")] public int? RealizadoDesdeUrl { get; set; }
    ```
  - Al inicializar:
    - Si `RealizadoDesdeUrl` tiene valor: cambiar a pestaña “realizados”, cargar y abrir el detalle.
    - Si `PacienteDesdeUrl`/`ConsultaDesdeUrl` tienen valor: cambiar a pestaña “realizados”, cargar opciones y abrir el modal de alta con:
      - `PacienteId = paciente`
      - `ConsultaId = consulta`
      - `OdontologoId` = odontólogo de la consulta (requiere extender `ConsultaOptionDto`)
      - `Fecha` = fecha de la consulta o hoy
      - `PiezaDentalId = pieza` si viene
  - Extender `ConsultaOptionDto` con `OdontologoId` y `Fecha` si no los tiene; actualizar `TratamientoService.GetConsultasPacienteAsync` y el repositorio si hace falta.
  - Criterio: el modal se abre precargado y el usuario solo elige el tratamiento/precio.

- [x] **F2-T11 — Mostrar tratamientos dentro de la consulta.**
  - `ConsultaClinicaItemDto`: agregar `IReadOnlyList<ConsultaTratamientoItemDto> Tratamientos`.
  - Nuevo DTO:
    ```csharp
    public sealed record ConsultaTratamientoItemDto(
        int Id,
        string Nombre,
        string? Pieza,
        decimal Precio,
        EstadoTratamiento Estado);
    ```
  - Repositorio `GetConsultasAsync`: incluir `TratamientosRealizados` y su `Tratamiento`/`PiezaDental`.
  - Servicio: mapear la lista.
  - UI: en el cuerpo de la consulta, sección “Tratamientos de esta consulta” con tabla/lista; si no hay, texto “Sin tratamientos registrados”.
  - Enlace “Ver” a `/tratamientos?realizado={id}` (soporte agregado en F2-T10).
  - Criterio: al registrar un tratamiento desde la consulta, aparece listado al volver.

#### Criterio de cierre de F2

- No se puede cerrar una consulta sin diagnóstico y sin plan/decisión.
- Se puede cancelar una consulta abierta.
- Al atender una cita se abre la consulta concreta resaltada.
- Desde la consulta se crea un tratamiento precargado.
- El tratamiento aparece en la consulta y en `/tratamientos`.
- Build 0 errores y migración aplicada.

---

### Fase 3 — Expediente cronológico del paciente

**Objetivo:** una línea de tiempo única que muestre citas, consultas, tratamientos, pagos y cambios de odontograma.

**Dependencias:** F2 (para enlaces a consultas).  
**Estimación:** M–L (1–2 días).

#### Tareas

- [x] **F3-T1 — DTOs del expediente.**
  - Crear `src/Odentra.Services/Expedientes/DTOs/ExpedienteDtos.cs`.
  - Propuesta:
    ```csharp
    public enum TipoEventoExpediente { Cita, Consulta, Tratamiento, Pago, Odontograma }

    public sealed record ExpedienteEventoDto(
        DateTime Fecha,
        TipoEventoExpediente Tipo,
        string Titulo,
        string? Descripcion,
        string? Estado,
        int ReferenciaId,
        int? ReferenciaSecundariaId,
        decimal? Monto);

    public sealed record ExpedienteTimelineDto(
        int PacienteId,
        string PacienteNombre,
        IReadOnlyList<ExpedienteEventoDto> Eventos);
    ```

- [x] **F3-T2 — Repositorio del expediente.**
  - Crear `IExpedienteRepository` y `ExpedienteRepository` en `src/Odentra.Data/Repositories/`.
  - Métodos sugeridos:
    ```csharp
    Task<Paciente?> GetPacienteAsync(int pacienteId, CancellationToken ct = default);
    Task<IReadOnlyList<Cita>> GetCitasAsync(int pacienteId, CancellationToken ct = default);
    Task<IReadOnlyList<ConsultaClinica>> GetConsultasAsync(int pacienteId, CancellationToken ct = default);
    Task<IReadOnlyList<TratamientoRealizado>> GetTratamientosAsync(int pacienteId, CancellationToken ct = default);
    Task<IReadOnlyList<Pago>> GetPagosAsync(int pacienteId, CancellationToken ct = default);
    Task<IReadOnlyList<RegistroOdontograma>> GetOdontogramaAsync(int pacienteId, CancellationToken ct = default);
    ```
  - Incluir relaciones necesarias (`Odontologo`, `Tratamiento`, `PiezaDental`, `Pago.Usuario`) para evitar consultas N+1.
  - Usar `AsNoTracking()`.

- [x] **F3-T3 — Servicio del expediente.**
  - Crear `IExpedienteService` y `ExpedienteService` en `src/Odentra.Services/Expedientes/`.
  - `GetTimelineAsync(int pacienteId)`:
    - Cargar paciente y listas.
    - Convertir cada registro a `ExpedienteEventoDto`.
    - Ordenar por `Fecha` descendente.
  - Reglas de títulos:
    - Cita: “Cita #X — {Estado}”, descripción con motivo y odontólogo.
    - Consulta: “Consulta clínica — {Estado}”, descripción con diagnóstico.
    - Tratamiento: “Tratamiento: {Nombre}”, descripción con pieza, odontólogo y estado.
    - Pago: “Pago RD$ {Monto}”, descripción con método y tratamiento.
    - Odontograma: “Odontograma: pieza {FDI} — {Estado}”, descripción con observaciones.
  - Fechas: usar la fecha del evento; para pagos, `Pago.Fecha`; para odontograma, `FechaModificacion`.
  - Criterio: devuelve eventos ordenados y no falla con listas vacías.

- [x] **F3-T4 — Registrar en DI.**
  - `DependencyInjection.cs`: `AddScoped<IExpedienteRepository, ExpedienteRepository>()` y `AddScoped<IExpedienteService, ExpedienteService>()`.

- [x] **F3-T5 — Pestaña “Expediente” en la ficha del paciente.**
  - `PacienteDetalle.razor`:
    - Agregar `("expediente", "Expediente")` a `Tabs`, preferiblemente después de “Información”.
    - Estado: `ExpedienteTimelineDto? expediente`, `bool expedienteCargando`, `bool expedienteCargado`.
    - Carga perezosa en `AsegurarDatosTabAsync`.
    - Reset en `OnParametersSetAsync`.
    - Markup: timeline vertical con icono/color por tipo, fecha, título, descripción, estado y enlace.
  - Enlaces:
    - Cita → `/cita/{id}`
    - Consulta → `/historia-clinica/{pacienteId}?consulta={id}`
    - Tratamiento → `/tratamientos?realizado={id}`
    - Pago → `/pagos` (o detalle si existe)
    - Odontograma → `/odontograma?paciente={pacienteId}`
  - Criterio: la pestaña muestra todos los eventos del paciente, ordenados y enlazados.

- [x] **F3-T6 — Estilos.**
  - `PacienteDetalle.razor.css`: agregar estilos de timeline (línea vertical, punto por tipo, colores suaves, responsive).
  - Mantener consistencia con el diseño actual (tarjetas, badges, tipografía).

#### Criterio de cierre de F3

- Un paciente con cita, consulta, tratamiento y pago muestra todos los eventos.
- Los eventos están ordenados del más reciente al más antiguo.
- Los enlaces llevan al módulo correcto.
- Estado vacío claro: “Este paciente todavía no tiene actividad clínica”.
- Build 0 errores.

---

### Fase 4 — Bandeja de pendientes clínicos

**Objetivo:** que el equipo vea qué consultas están abiertas, qué tratamientos siguen en proceso y qué citas requieren atención.

**Dependencias:** F2, F3 (opcional).  
**Estimación:** M (1 día).

#### Tareas

- [x] **F4-T1 — DTOs de pendientes.**
  - Crear `src/Odentra.Services/Pendientes/DTOs/PendientesDtos.cs`.
  - Propuesta:
    ```csharp
    public sealed record ConsultaPendienteDto(
        int ConsultaId,
        int PacienteId,
        string Paciente,
        DateTime Fecha,
        string Odontologo,
        string? Motivo,
        int? CitaId);

    public sealed record TratamientoPendienteDto(
        int TratamientoRealizadoId,
        int PacienteId,
        string Paciente,
        string Tratamiento,
        DateTime Fecha,
        string Odontologo,
        decimal Precio,
        decimal Pagado);

    public sealed record CitaPendienteDto(
        int CitaId,
        int PacienteId,
        string Paciente,
        DateOnly Fecha,
        TimeOnly HoraInicio,
        string Odontologo,
        string? Motivo);

    public sealed record PendientesClinicosDto(
        IReadOnlyList<ConsultaPendienteDto> ConsultasAbiertas,
        IReadOnlyList<TratamientoPendienteDto> TratamientosEnProceso,
        int CitasConfirmadasHoy,
        IReadOnlyList<CitaPendienteDto> CitasPorAtender);
    ```
  - `CitaPendienteDto` aporta los datos necesarios para listar y abrir cada cita por atender.

- [x] **F4-T2 — Servicio de pendientes.**
  - Crear `IPendientesClinicosRepository`, `PendientesClinicosRepository`, `IPendientesClinicosService` y `PendientesClinicosService`.
  - Consultas abiertas: `Estado == Abierta`, ordenadas por fecha ascendente.
  - Tratamientos en proceso: `Estado == EnProceso`, con pagos sumados.
  - Citas confirmadas de hoy o anteriores: `Estado == Confirmada && Fecha <= DateOnly.FromDateTime(DateTime.Today)`.
  - Consultas de solo lectura con relaciones incluidas; registrar en DI.
  - Criterio: devuelve listas vacías sin fallar.

- [x] **F4-T3 — Página `/pendientes`.**
  - Crear `src/Odentra.UI/Pages/Pendientes/Pendientes.razor` y `.razor.css`.
  - `@page "/pendientes"`, `[Authorize(Policy = "HistoriaClinica.Ver")]`.
  - Tres secciones: Consultas abiertas, Tratamientos en proceso, Citas por atender.
  - Cada fila con enlace a la acción correspondiente.
  - Estado vacío por sección.
  - Los importes de tratamientos solo se muestran con `Pagos.Ver`.
  - Criterio: la página carga y muestra datos reales.

- [x] **F4-T4 — Navegación.**
  - `MainLayout.razor`: agregar “Pendientes” al grupo Clínica, después de Historia clínica.
  - Icono SVG nuevo (por ejemplo, lista con check).
  - `ClaveGrupoDeRuta`: incluir `pendientes` en el grupo `clinica`.
  - `CurrentTitle`: agregar “Pendientes”.
  - Criterio: el enlace aparece con permiso y la sección se abre automáticamente.

- [x] **F4-T5 — Indicador en Dashboard (opcional).**
  - `Dashboard.razor`: tarjeta “Pendientes clínicos” con conteo de consultas abiertas y enlace a `/pendientes`.
  - Usa el mismo servicio y solo se muestra con `HistoriaClinica.Ver`.
  - Criterio: el número coincide con la página.

#### Criterio de cierre de F4

- La bandeja lista consultas abiertas, tratamientos en proceso y citas por atender.
- Los enlaces llevan a la consulta/tratamiento/cita.
- La navegación funciona en escritorio y móvil.
- El Dashboard muestra el conteo de consultas abiertas a quien tiene permiso.
- Build 0 errores.

> Implementación y build verificados; queda pendiente la validación manual de UI descrita en la sección 8.

---

### Fase 5 — Plan de tratamiento estructurado

**Objetivo:** convertir el plan de texto en ítems accionables que se puedan aprobar, ejecutar y convertir en tratamientos realizados.

**Dependencias:** F2.  
**Estimación:** L (2–4 días). Es la fase más grande; dividir en 5A, 5B, 5C.

#### 5A — Modelo de datos

- [x] **F5-T1 — Enums.**
  - Crear `EstadoPlanTratamiento.cs`:
    ```csharp
    public enum EstadoPlanTratamiento
    {
        Borrador,
        Aprobado,
        EnEjecucion,
        Completado,
        Cancelado
    }
    ```
  - Crear `EstadoPlanItem.cs`:
    ```csharp
    public enum EstadoPlanItem
    {
        Pendiente,
        EnProceso,
        Completado,
        Cancelado
    }
    ```

- [x] **F5-T2 — Entidad `PlanTratamiento`.**
  - Archivo: `src/Odentra.Data/Entities/PlanTratamiento.cs`.
  - Propuesta:
    ```csharp
    public class PlanTratamiento
    {
        public int Id { get; set; }
        public int PacienteId { get; set; }
        public int? ConsultaId { get; set; }
        public int OdontologoId { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;
        public EstadoPlanTratamiento Estado { get; set; } = EstadoPlanTratamiento.Borrador;
        public string? Observaciones { get; set; }
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
        public DateTime? FechaModificacion { get; set; }

        public Paciente Paciente { get; set; } = null!;
        public ConsultaClinica? Consulta { get; set; }
        public Odontologo Odontologo { get; set; } = null!;
        public ICollection<PlanTratamientoItem> Items { get; set; } = [];
    }
    ```

- [x] **F5-T3 — Entidad `PlanTratamientoItem`.**
  - Archivo: `src/Odentra.Data/Entities/PlanTratamientoItem.cs`.
  - Propuesta:
    ```csharp
    public class PlanTratamientoItem
    {
        public int Id { get; set; }
        public int PlanTratamientoId { get; set; }
        public int TratamientoId { get; set; }
        public int? PiezaDentalId { get; set; }
        public decimal Precio { get; set; }
        public int Sesiones { get; set; } = 1;
        public EstadoPlanItem Estado { get; set; } = EstadoPlanItem.Pendiente;
        public string? Observaciones { get; set; }
        public int? TratamientoRealizadoId { get; set; }

        public PlanTratamiento PlanTratamiento { get; set; } = null!;
        public Tratamiento Tratamiento { get; set; } = null!;
        public PiezaDental? PiezaDental { get; set; }
        public TratamientoRealizado? TratamientoRealizado { get; set; }
    }
    ```

- [x] **F5-T4 — Navegaciones en entidades existentes.**
  - `Paciente`: `ICollection<PlanTratamiento> PlanesTratamiento`.
  - `ConsultaClinica`: `ICollection<PlanTratamiento> PlanesTratamiento` (o `PlanTratamiento?` si se decide 1:1; la propuesta es 1:N para permitir varios planes en el tiempo).
  - `Odontologo`: `ICollection<PlanTratamiento> PlanesTratamiento`.
  - `Tratamiento`: `ICollection<PlanTratamientoItem> PlanesTratamientoItems`.
  - `PiezaDental`: `ICollection<PlanTratamientoItem> PlanesTratamientoItems`.
  - `TratamientoRealizado`: `ICollection<PlanTratamientoItem> PlanesTratamientoItems` o `PlanTratamientoItem?` si es 1:1. La propuesta es 1:0..1 por item ejecutado.

- [x] **F5-T5 — Mapeo EF y DbSets.**
  - `ApplicationDbContext`:
    - `DbSet<PlanTratamiento> PlanesTratamiento`
    - `DbSet<PlanTratamientoItem> PlanesTratamientoItems`
  - Configurar:
    - `Estado` como string con `HasMaxLength(20)`.
    - `Precio` con `HasPrecision(12, 2)`.
    - Índices: `(PacienteId, Fecha)`, `(ConsultaId)`, `(PlanTratamientoId)`.
    - Relaciones con `DeleteBehavior.Restrict`.
    - `PlanTratamientoItem.TratamientoRealizadoId` único filtrado si es 1:0..1.
  - Migración: `AddPlanTratamiento`.
  - Migración generada y aplicada: `20261129024953_AddPlanTratamiento`.
  - Criterio: la base crea las tablas y relaciones sin errores.

#### 5B — Repositorio y servicio

- [x] **F5-T6 — Repositorio.**
  - Crear `IPlanTratamientoRepository` y `PlanTratamientoRepository`.
  - Métodos:
    ```csharp
    Task<PlanTratamiento?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<PlanTratamiento>> GetByConsultaAsync(int consultaId, CancellationToken ct = default);
    Task<IReadOnlyList<PlanTratamiento>> GetByPacienteAsync(int pacienteId, CancellationToken ct = default);
    Task<PlanTratamiento?> GetForUpdateAsync(int id, CancellationToken ct = default);
    Task AddAsync(PlanTratamiento plan, CancellationToken ct = default);
    Task AddItemAsync(PlanTratamientoItem item, CancellationToken ct = default);
    void RemoveItem(PlanTratamientoItem item);
    Task SaveChangesAsync(CancellationToken ct = default);
    ```
  - Incluir `Items`, `Tratamiento`, `PiezaDental` y `TratamientoRealizado` en las lecturas.
  - Registrar en DI.

- [x] **F5-T7 — Servicio.**
  - Crear `IPlanTratamientoService` y `PlanTratamientoService`.
  - Operaciones:
    - `CreateAsync` (paciente, consulta, odontólogo, observaciones).
    - `AddItemAsync` (plan, tratamiento del catálogo, pieza, precio, sesiones, observaciones). Validar que el tratamiento esté activo y que la pieza exista.
    - `UpdateItemAsync`, `RemoveItemAsync` (solo en Borrador).
    - `AprobarAsync` (Borrador → Aprobado).
    - `EjecutarItemAsync` (crea `TratamientoRealizado` con paciente, tratamiento, odontólogo, pieza, precio, `ConsultaId`, observaciones; estado `EnProceso`; vincula `TratamientoRealizadoId`; item → `EnProceso`; plan → `EnEjecucion`).
    - `CompletarItemAsync` (item → `Completado`; si todos completados/cancelados → plan `Completado`).
    - `CancelarItemAsync` (item y tratamiento realizado, si existe, → `Cancelado`; no permite cancelar si ya tiene pagos).
    - `CancelarAsync` (plan → `Cancelado`; items pendientes → `Cancelado`).
  - Auditoría en cada operación.
  - Los cambios de estado desde Tratamientos también sincronizan el ítem de plan asociado.
  - Validaciones:
    - No ejecutar un item ya ejecutado.
    - No ejecutar si el plan está cancelado.
    - Precio ≥ 0.
    - Añadir, editar o eliminar ítems solo en Borrador; ejecutar, completar y cancelar siguen sus propias reglas.
  - Criterio: un plan con 2 items se aprueba, se ejecuta uno y se crea el tratamiento correcto.

- [x] **F5-T8 — DTOs.**
  - `PlanTratamientoDto`, `PlanTratamientoItemDto`, `PlanTratamientoFormDto`, `PlanItemFormDto`.
  - Incluir totales: `Total`, `TotalEjecutado`, `TotalPendiente`.
  - `Precio` se interpreta como precio por sesión; `Subtotal` es `Precio × Sesiones`.

#### 5C — UI

- [x] **F5-T9 — Panel del plan en la consulta.**
  - En `HistoriaClinica.razor`, dentro del cuerpo de una consulta, agregar sección “Plan de tratamiento”:
    - Si no hay plan: botón “Crear plan” (permiso `HistoriaClinica.Editar` o `Tratamientos.Crear`).
    - Si hay plan: estado, tabla de items (tratamiento, pieza, precio, estado), total, acciones.
    - Botón “Agregar tratamiento al plan”.
    - Botón “Aprobar plan”.
    - Por item: “Ejecutar” (crea tratamiento), “Completar”, “Cancelar”.
  - Modal para agregar/editar item: selector de tratamiento del catálogo, pieza opcional, precio (autocompletar con precio base), sesiones, observaciones.
  - Criterio: se puede crear un plan, agregar items, aprobarlo y ejecutar uno.

- [x] **F5-T10 — Mostrar el plan en la ficha del paciente.**
  - Opcional: pestaña “Planes” o incluir los planes en la pestaña “Tratamientos”.
  - Se muestran los planes en la pestaña “Tratamientos” y se enlaza a su consulta.
  - Criterio: el plan no queda escondido solo en la consulta.

- [ ] **F5-T11 — Presupuesto PDF (opcional, puede quedar para después).**
  - Generar un PDF con datos de la clínica, paciente, plan, items, totales.
  - Reutilizar `IReportePdfService` o crear `IPlanPdfService`.
  - Si se difiere, anotarlo en “Pendientes futuros”.

#### Criterio de cierre de F5

- Se crea un plan desde una consulta.
- Se agregan items con tratamiento, pieza y precio.
- Se aprueba y se ejecuta un item.
- El tratamiento realizado queda vinculado a la consulta y al item.
- El plan muestra totales y estados.
- Completar/cancelar desde el módulo de Tratamientos mantiene sincronizado el ítem del plan.
- La ficha del paciente muestra los planes asociados.
- Build 0 errores y migración aplicada.

> Implementación, migración y build verificados; falta la validación manual descrita en la sección 8. El PDF opcional queda diferido y registrado en la sección 11.

---

### Fase 6 — Odontograma integrado

**Objetivo:** que un hallazgo en una pieza pueda generar un tratamiento y que exista historial por pieza.

**Dependencias:** F2, F5 (para vincular plan/tratamiento).  
**Estimación:** M–L (1–2 días).

#### Tareas

- [x] **F6-T1 — Entidad `HistorialOdontograma`.**
  - Archivo: `src/Odentra.Data/Entities/HistorialOdontograma.cs`.
  - Propuesta:
    ```csharp
    public class HistorialOdontograma
    {
        public int Id { get; set; }
        public int PacienteId { get; set; }
        public int PiezaDentalId { get; set; }
        public EstadoOdontograma EstadoAnterior { get; set; }
        public EstadoOdontograma EstadoNuevo { get; set; }
        public string? Observaciones { get; set; }
        public int OdontologoId { get; set; }
        public int? ConsultaId { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        public Paciente Paciente { get; set; } = null!;
        public PiezaDental PiezaDental { get; set; } = null!;
        public Odontologo Odontologo { get; set; } = null!;
        public ConsultaClinica? Consulta { get; set; }
    }
    ```

- [x] **F6-T2 — Mapeo y migración.**
  - `DbSet<HistorialOdontograma>`.
  - Índices: `(PacienteId, PiezaDentalId, Fecha)`, `(ConsultaId)`.
  - `EstadoAnterior`/`EstadoNuevo` como string, `HasMaxLength(30)`.
  - Migración: `AddHistorialOdontograma`.
  - Migración `20261129031431_AddHistorialOdontograma` generada y aplicada.

- [x] **F6-T3 — Registrar historial al guardar una pieza.**
  - `OdontogramaService.SaveAsync`:
    - Obtener el registro actual (si existe) para conocer `EstadoAnterior`.
    - Actualizar/crear `RegistroOdontograma`.
    - Insertar `HistorialOdontograma` con estado anterior/nuevo, observaciones, odontólogo y fecha.
    - Si el guardado viene desde una consulta (parámetro opcional `consultaId`), guardarlo.
  - Extender la firma de `SaveAsync` con `int? consultaId = null` (o un DTO de contexto).
  - La consulta se valida contra el paciente; estado actual, historial y auditoría se guardan en una misma transacción.
  - Criterio: cada cambio de pieza genera una fila de historial.

- [x] **F6-T4 — Historial por pieza en la UI.**
  - `Odontograma.razor`: en el panel lateral de la pieza seleccionada, mostrar “Últimos cambios” (fecha, estado anterior → nuevo, odontólogo, observaciones).
  - Criterio: al cambiar una pieza, el historial se actualiza y se ve.

- [x] **F6-T5 — Crear tratamiento desde una pieza.**
  - En el panel de la pieza, si el usuario tiene `Tratamientos.Crear`, botón “Registrar tratamiento para esta pieza”.
  - Navegar a `/tratamientos?paciente={id}&pieza={piezaId}`.
  - Si se abre desde una consulta, también se conserva el parámetro `consulta`.
  - `Tratamientos.razor` ya soporta `pieza` desde F2-T10; prefill `PiezaDentalId`.
  - Criterio: el formulario abre con paciente y pieza precargados.

- [x] **F6-T6 — Mostrar cambios de odontograma en la consulta.**
  - Si `HistorialOdontograma.ConsultaId` está presente, mostrar en el cuerpo de la consulta “Cambios de odontograma” con pieza, estado y fecha.
  - Requiere incluir el historial en `GetByPatientAsync` o una consulta adicional.
  - Criterio: una consulta que registró cambios de piezas los muestra.

#### Criterio de cierre de F6

- Cada cambio de odontograma queda en historial.
- Se puede crear un tratamiento desde una pieza.
- La consulta muestra los cambios de odontograma asociados.
- Build 0 errores y migración aplicada.

---

### Fase 7 — Adjuntos y enmiendas

**Objetivo:** permitir documentar mejor la consulta (radiografías, fotos, PDFs) y corregir sin destruir el registro original.

**Dependencias:** F2.  
**Estimación:** M–L (1–2 días).

#### 7A — Enmiendas (addenda)

- [x] **F7-T1 — Entidad `ConsultaAddendum`.**
  - Propuesta:
    ```csharp
    public class ConsultaAddendum
    {
        public int Id { get; set; }
        public int ConsultaClinicaId { get; set; }
        public string Texto { get; set; } = string.Empty;
        public DateTime Fecha { get; set; } = DateTime.UtcNow;
        public string UsuarioId { get; set; } = string.Empty;

        public ConsultaClinica ConsultaClinica { get; set; } = null!;
        public Usuario Usuario { get; set; } = null!;
    }
    ```
  - Mapeo, `DbSet`, migración `AddConsultaAddendum`.

- [x] **F7-T2 — Servicio y DTO.**
  - `AgregarAddendumAsync(int consultaId, string texto)`.
  - Validar texto no vacío, máximo 2000 caracteres.
  - Auditar “Agregó una enmienda a una consulta clínica”.
  - Incluir addendas en `ConsultaClinicaItemDto` (`IReadOnlyList<ConsultaAddendumItemDto>`).
  - Criterio: una consulta cerrada puede recibir enmiendas sin cambiar su contenido original.

- [x] **F7-T3 — UI de enmiendas.**
  - En `HistoriaClinica.razor`, para consultas cerradas, botón “Agregar enmienda” (permiso `HistoriaClinica.Editar`).
  - Modal con textarea y botón guardar.
  - Listar enmiendas con fecha y usuario.
  - Criterio: la enmienda aparece después del contenido original, claramente marcada.

#### 7B — Adjuntos

- [x] **F7-T4 — Entidad `ConsultaAdjunto`.**
  - Propuesta:
    ```csharp
    public class ConsultaAdjunto
    {
        public int Id { get; set; }
        public int ConsultaClinicaId { get; set; }
        public string NombreOriginal { get; set; } = string.Empty;
        public string RutaRelativa { get; set; } = string.Empty;
        public string TipoMime { get; set; } = string.Empty;
        public long TamanoBytes { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;
        public string UsuarioId { get; set; } = string.Empty;

        public ConsultaClinica ConsultaClinica { get; set; } = null!;
        public Usuario Usuario { get; set; } = null!;
    }
    ```
  - Mapeo, `DbSet`, migración `AddConsultaAdjunto`.

- [x] **F7-T5 — Almacenamiento seguro.**
  - **Decisión recomendada:** guardar los archivos fuera de `wwwroot`, en `App_Data/consultas/{consultaId}/`, y servirlos con un endpoint autorizado.
  - Implementado bajo `src/Odentra.UI/App_Data/` y excluido de Git con `**/App_Data/`.
  - Alternativa simple (solo si el usuario lo aprueba): guardar en `wwwroot/uploads/consultas` y aceptar que son accesibles por URL. **No recomendado** por privacidad.
  - Validaciones:
    - Tamaño máximo: 10 MB.
    - Extensiones permitidas: `.jpg`, `.jpeg`, `.png`, `.webp`, `.pdf`.
    - Validar `Content-Type` y extensión.
    - Generar nombre único (`Guid`) y conservar el nombre original en BD.
    - No permitir rutas con `..` ni caracteres peligrosos.
  - Endpoint de descarga:
    - `GET /api/consultas/{consultaId}/adjuntos/{adjuntoId}` con `RequireAuthorization("HistoriaClinica.Ver")`.
    - Verificar que el adjunto pertenece a la consulta.
    - Devolver `FileStreamResult` con el `TipoMime`.
  - Criterio: solo usuarios autorizados descargan; archivos inválidos se rechazan.

- [x] **F7-T6 — Servicio y UI de adjuntos.**
  - `SubirAdjuntoAsync(int consultaId, Stream contenido, string nombre, string tipoMime, long tamano)`.
  - `EliminarAdjuntoAsync(int adjuntoId)` (permiso `HistoriaClinica.Editar`; auditar).
  - Incluir adjuntos en `ConsultaClinicaItemDto`.
  - UI: en el cuerpo de la consulta, sección “Adjuntos” con lista, botón de subida y enlaces de descarga.
  - Criterio: subir un PDF, verlo en la lista y descargarlo.

#### Criterio de cierre de F7

- Se pueden agregar enmiendas a consultas cerradas.
- Se pueden subir/descargar/eliminar adjuntos con permisos.
- Los archivos no se sirven públicamente sin autorización.
- Build 0 errores y migraciones aplicadas.

---

### Fase 8 — Pulido y correcciones

**Objetivo:** cerrar deudas técnicas y mejorar la experiencia en los puntos detectados.

**Dependencias:** fases anteriores (algunas tareas son independientes).  
**Estimación:** M (1 día).

#### Tareas

- [x] **F8-T1 — Reprogramación con precarga.**
  - `CitaDetalle.Reprogramar()`: navegar a `/cita/nuevo?paciente={id}&odontologo={id}&motivo={motivo}`.
  - `CitaForm.razor`: leer `[SupplyParameterFromQuery]` para paciente, odontólogo, fecha y motivo; precargar el formulario.
  - La cita original se conserva; si su fecha ya pasó, se ofrece mañana como fecha inicial para que la nueva cita no nazca vencida.
  - Criterio: al reprogramar, el formulario abre con los datos de la cita original.
  - **Opcional (mayor alcance):** crear una cita nueva vinculada a la original con `CitaOrigenId`, cancelando la anterior. Requiere migración y análisis; dejar para una fase futura si no es necesario.

- [x] **F8-T2 — Pestaña Tratamientos de la ficha del paciente.**
  - `PacienteDetalle.razor`: dejar de usar `PagoService.GetByPacienteAsync` para la pestaña clínica.
  - Agregar al `ITratamientoService` un método `GetRealizadosPacienteAsync(int pacienteId)` o reutilizar `SearchRealizadosAsync` con filtro por paciente.
  - Mostrar estado clínico y financiero (importes solo con `Pagos.Ver`); agregar acciones “Ver”, “Completar”, “Cancelar” según permisos.
  - Mantener la pestaña “Pagos” con `PagoService`.
  - Criterio: desde la ficha se puede actuar sobre un tratamiento sin ir a `/tratamientos`.

- [x] **F8-T3 — Limpiar registro DI duplicado.**
  - `DependencyInjection.cs`: eliminar la segunda línea `services.AddScoped<ITratamientoService, TratamientoService>();`.
  - Criterio: build 0 errores.

- [~] **F8-T4 — Revisar migración pendiente.**
  - Confirmado en `__EFMigrationsHistory` que `20261128041218_ActualizarEstadosTratamientoRealizado` está aplicada.
  - Build exitoso; el smoke test de `/tratamientos` en navegador sigue pendiente junto con la validación manual de UI.

- [x] **F8-T5 — Revisión de fechas.**
  - Buscar `ToLocalTime()` en pantallas clínicas.
  - Unificar criterio: fechas sin hora se muestran tal cual; fechas con hora se convierten una sola vez.
  - Decisión: `DateTime` usado como fecha sin hora se presenta sin conversión; marcas de tiempo UTC se convierten a hora local una sola vez. Las citas usan `DateOnly` + `TimeOnly` como horario local programado.
  - En el timeline, `ExpedienteService` convierte una vez las marcas UTC de tratamientos y odontograma; consulta y pago se presentan como fecha sin hora. `Formato.Fecha` no convierte y `Formato.FechaHora` sí.
  - Criterio: no hay desfase de un día en consultas, tratamientos ni timeline.

- [x] **F8-T6 — Responsive y accesibilidad.**
  - Revisar las nuevas pantallas en ancho móvil (≤ 900 px).
  - Revisar breakpoints, scroll horizontal de tablas, foco visible y etiquetas accesibles en piezas del odontograma y acciones con icono.
  - La comprobación visual en navegador y dispositivos sigue pendiente.

- [x] **F8-T7 — Actualizar ayuda y textos.**
  - `CentroAyuda` y textos de la UI que mencionen el flujo antiguo.
  - Agregar explicación breve de “Expediente”, “Pendientes” y “Plan de tratamiento”.
  - Criterio: la ayuda coincide con la funcionalidad real.

#### Criterio de cierre de F8

- Build 0 errores.
- Reprogramación precargada.
- Ficha del paciente permite actuar sobre tratamientos.
- Sin registro DI duplicado.
- Migración de tratamientos aplicada.
- Fechas consistentes.
- Nuevas pantallas usables en móvil.

> Implementación, build y estado de migración verificados. La fase queda en curso hasta ejecutar la validación manual de UI descrita en la sección 8.

---

## 7. Registro de avances (bitácora)

> Agregar una fila cada vez que se complete una tarea o se tome una decisión importante.

| Fecha | Fase/Tarea | Estado | Archivos tocados | Build | Notas |
|---|---|---|---|---|---|
| 2026-11-28 | Plan creado | ✅ | `plan-expediente-clinico.md` | — | Análisis aprobado por el usuario; implementación no iniciada |
| 2026-11-28 | F1-T1 | ✅ | `HistoriaClinicaDtos.cs` | 0 errores | Se agregó `AlertasClinicasDto` (resumen liviano) |
| 2026-11-28 | F1-T2 | ✅ | `IHistoriaClinicaService.cs`, `HistoriaClinicaService.cs` | 0 errores | `GetAlertasClinicasAsync` sin cargar consultas; null si el paciente no existe |
| 2026-11-28 | F1-T3 | ✅ | `Components/AlertasClinicas.razor(.css)` | 0 errores | Banner ámbar/rojo con variante compacta y aviso discreto si falla la carga |
| 2026-11-28 | F1-T4 | ✅ | `Citas/CitaDetalle.razor` | 0 errores | Alerta bajo el encabezado de la cita |
| 2026-11-28 | F1-T5 | ✅ | `Tratamiento/Tratamientos.razor` | 0 errores | Alerta en el modal tras elegir paciente (`PacienteId > 0`), variante compacta |
| 2026-11-28 | F1-T6 | ✅ | `Odontograma/Odontograma.razor` | 0 errores | Alerta compacta bajo el encabezado si hay paciente seleccionado |
| 2026-11-28 | F1-T7 | ✅ | `HistoriaClinica/HistoriaClinica.razor`, `Pacientes/PacienteDetalle.razor` | 0 errores | Alerta encima de las pestañas (con `@key` por `FechaModificacion`) y en la pestaña Información |
| 2026-11-28 | F2-T1 | ✅ | `ConsultaClinica.cs`, migración, snapshot y diseñador | 0 errores | Migración aplicada; la columna booleana queda en `false` para registros existentes |
| 2026-11-28 | F2-T2 | ✅ | `HistoriaClinicaDtos.cs`, `HistoriaClinicaService.cs` | 0 errores | El valor viaja entre formulario, servicio y DTO de consulta |
| 2026-11-28 | F2-T3 | ✅ | `HistoriaClinicaService.cs` | 0 errores | El cierre exige diagnóstico y plan o decisión explícita |
| 2026-11-28 | F2-T4 | ✅ | `IHistoriaClinicaService.cs`, `HistoriaClinicaService.cs`, `HistoriaClinica.razor` | 0 errores | Cancelación confirmada en UI y auditada en servicio |
| 2026-11-28 | F2-T5 | ✅ | `HistoriaClinica.razor`, `HistoriaClinica.razor.css` | 0 errores | Checkbox, confirmación resumen y enfoque de “Completar consulta” |
| 2026-11-28 | F2-T6 | ✅ | `CitaDetalle.razor` | 0 errores | Al atender la cita redirige a la consulta concreta |
| 2026-11-28 | F2-T7 | ✅ | `HistoriaClinica.razor`, `HistoriaClinica.razor.css` | 0 errores | Consulta de URL expandida y resaltada si pertenece al paciente |
| 2026-11-28 | F2-T8 | ✅ | `CitaDetalle.razor` | 0 errores | Enlaces de cita incluyen el id de consulta |
| 2026-11-28 | F2-T9 | ✅ | `HistoriaClinica.razor` | 0 errores | Acción de registrar tratamiento condicionada al permiso |
| 2026-11-28 | F2-T10 | ✅ | `Tratamientos.razor`, DTOs y servicio de tratamientos | 0 errores | Prefill de paciente, consulta, odontólogo, fecha y pieza; enlace a detalle soportado |
| 2026-11-28 | F2-T11 | ✅ | DTOs, `HistoriaClinicaRepository.cs`, `HistoriaClinicaService.cs`, `HistoriaClinica.razor` | 0 errores | Tratamientos asociados listados dentro de la consulta |
| 2026-11-28 | F2 — Validación | [~] | — | Build 0 errores | Migración aplicada y visible como aplicada; falta completar la prueba manual de UI de la sección 8 |
| 2026-11-28 | F3-T1 | ✅ | `Services/Expedientes/DTOs/ExpedienteDtos.cs` | 0 errores | DTOs comunes para eventos y timeline |
| 2026-11-28 | F3-T2 | ✅ | `Data/Repositories/IExpedienteRepository.cs`, `ExpedienteRepository.cs` | 0 errores | Consultas de solo lectura con relaciones incluidas para evitar N+1 |
| 2026-11-28 | F3-T3 | ✅ | `Services/Expedientes/IExpedienteService.cs`, `ExpedienteService.cs` | 0 errores | Consolida y ordena citas, consultas, tratamientos, pagos y odontograma |
| 2026-11-28 | F3-T4 | ✅ | `Services/DependencyInjection.cs` | 0 errores | Repositorio y servicio registrados como Scoped |
| 2026-11-28 | F3-T5 | ✅ | `Pages/Pacientes/PacienteDetalle.razor` | 0 errores | Pestaña perezosa, enlaces por tipo y pagos ocultos sin `Pagos.Ver` |
| 2026-11-28 | F3-T6 | ✅ | `Pages/Pacientes/PacienteDetalle.razor.css` | 0 errores | Timeline vertical con colores por tipo y adaptación responsive |
| 2026-11-28 | F3 — Validación | [~] | — | Build 0 errores | Falta completar la prueba manual de UI de la sección 8 |
| 2026-11-28 | F4-T1 | ✅ | `Services/Pendientes/DTOs/PendientesDtos.cs` | 0 errores | DTOs para consultas, tratamientos, conteo y citas enlazables |
| 2026-11-28 | F4-T2 | ✅ | `Data/Repositories/PendientesClinicosRepository.cs`, `Services/Pendientes/PendientesClinicosService.cs`, `Services/DependencyInjection.cs` | 0 errores | Consultas EF sin tracking; pagos sumados para tratamientos en proceso |
| 2026-11-28 | F4-T3 | ✅ | `Pages/Pendientes/Pendientes.razor`, `Pendientes.razor.css` | 0 errores | Tres secciones, estados vacíos, enlaces y datos financieros protegidos por permiso |
| 2026-11-28 | F4-T4 | ✅ | `Layout/MainLayout.razor` | 0 errores | Enlace en Clínica, icono, título de ruta y apertura automática del grupo |
| 2026-11-28 | F4-T5 | ✅ | `Pages/Dashboard/Dashboard.razor`, `Dashboard.razor.css` | 0 errores | Tarjeta de consultas abiertas condicionada a `HistoriaClinica.Ver` |
| 2026-11-28 | F4 — Validación | [~] | — | Build 0 errores | Falta completar la prueba manual de UI de la sección 8; NuGet no pudo consultar `api.nuget.org` |
| 2026-11-28 | F5-T1 | ✅ | `Entities/EstadoPlanTratamiento.cs`, `Entities/EstadoPlanItem.cs` | 0 errores | Estados del plan y de cada ítem |
| 2026-11-28 | F5-T2–T4 | ✅ | `Entities/PlanTratamiento.cs`, `PlanTratamientoItem.cs` y entidades relacionadas | 0 errores | Relaciones 1:N; ítem ejecutado asociado 1:0..1 al tratamiento realizado |
| 2026-11-28 | F5-T5 | ✅ | `ApplicationDbContext.cs`, migración y snapshot EF | 0 errores | `AddPlanTratamiento` aplicada a la base configurada |
| 2026-11-28 | F5-T6 | ✅ | `Data/Repositories/IPlanTratamientoRepository.cs`, `PlanTratamientoRepository.cs` | 0 errores | Lecturas con relaciones incluidas y `AsSplitQuery` |
| 2026-11-28 | F5-T7 | ✅ | `Services/PlanesTratamiento/PlanTratamientoService.cs`, `TratamientoService.cs` | 0 errores | Validaciones, auditoría, transacciones y sincronización de estados |
| 2026-11-28 | F5-T8 | ✅ | `Services/PlanesTratamiento/DTOs/PlanTratamientoDtos.cs` | 0 errores | DTOs con subtotales y totales ejecutados/pendientes |
| 2026-11-28 | F5-T9 | ✅ | `Components/PlanTratamientoPanel.razor`, `Pages/HistoriaClinica/HistoriaClinica.razor` | 0 errores | Crear, editar, aprobar, ejecutar, completar y cancelar |
| 2026-11-28 | F5-T10 | ✅ | `Pages/Pacientes/PacienteDetalle.razor` | 0 errores | Planes visibles en Tratamientos; montos condicionados por `Pagos.Ver` |
| 2026-11-28 | F5-T11 | — | — | Diferido | Presupuesto PDF opcional agregado a Pendientes futuros |
| 2026-11-28 | F5 — Validación | [~] | — | Build 0 errores; migración aplicada | Pendiente prueba manual en navegador; advertencias NU1900 por conexión a NuGet |
| 2026-11-29 | F6-T1–T6 | ✅ | `HistorialOdontograma`, `ApplicationDbContext.cs`, repositorios y servicios de odontograma/historia clínica, `Odontograma.razor`, `HistoriaClinica.razor` | Build 0 errores | Historial transaccional, contexto de consulta, link para tratamiento e historial visible en la consulta |
| 2026-11-29 | F6 — Validación | [~] | — | Build 0 errores; `AddHistorialOdontograma` aplicada | Pendiente prueba manual en navegador; NU1900 por falta de conexión a NuGet y warning preexistente CS0105 |
| 2026-11-28 | F7-T1–T6 | ✅ | `ConsultaAddendum`, `ConsultaAdjunto`, `IConsultaAdjuntoStorage`, `HistoriaClinicaService.cs`, `HistoriaClinica.razor`, `ConsultaAdjuntoStorage.cs`, endpoint privado | Build 0 errores | Addendas y adjuntos auditados; almacenamiento privado con validación de tamaño, extensión y MIME |
| 2026-11-28 | F7 — Validación | [~] | — | Build 0 errores; `AddConsultaAddendum` y `AddConsultaAdjunto` aplicadas | Pendiente prueba manual en navegador; NU1900 por falta de conexión a NuGet y warning preexistente CS0105 |
| 2026-11-28 | Guía de aceptación manual | ✅ Plan | `plan-expediente-clinico.md` | — | Se añadió preparación QA, orden end-to-end, criterios por fase y registro de resultados; ejecución manual pendiente |
| 2026-11-28 | F8-T1–T7 | ✅ Implementación | CitaDetalle/CitaForm, ficha y repositorio de tratamientos, DI, fechas, accesibilidad y guía de ayuda | Build 0 errores | Precarga de reprogramación, acciones clínicas, finanzas protegidas por permiso y criterio de fechas unificado |
| 2026-11-28 | F8 — Validación | [~] | — | Build 0 errores; `20261128041218_ActualizarEstadosTratamientoRealizado` en historial | Falta smoke test de `/tratamientos` y aceptación manual de UI; NU1900 por falta de conexión a NuGet y warning preexistente CS0105 |
| | | | | | |

---

## 8. Pruebas manuales por fase

> No hay proyecto de pruebas automatizadas. Estas pruebas son la red de seguridad mínima.

**Validaciones ya realizadas:** el build de la solución terminó con 0 errores y la migración `20261128041218_ActualizarEstadosTratamientoRealizado` figura en el historial de la base de datos. El build reportó advertencias de NuGet por falta de conexión y un `CS0105` de `using` duplicado. Esto confirma compilación y esquema, pero no sustituye la ejecución manual de los flujos de UI; todavía no hay fases marcadas como aprobadas en navegador.

### Guía rápida: qué se va a probar

El recorrido principal es:

**Paciente → cita → consulta clínica → plan de tratamiento → tratamiento realizado → expediente y pendientes.**

- **Consulta clínica:** nota del odontólogo sobre una atención; puede quedar abierta, cerrarse o cancelarse.
- **Plan de tratamiento:** propuesta de procedimientos. Al aprobarla y ejecutar un ítem, se crea un tratamiento realizado.
- **Tratamiento realizado:** procedimiento en ejecución o completado; puede tener pagos asociados.
- **Expediente:** cronología de citas, consultas, tratamientos, pagos y cambios del odontograma.
- **Pendientes:** lista de trabajo que todavía requiere atención; no reemplaza el expediente.

La prueba se hace primero con un usuario con permisos amplios y luego con usuarios limitados para comprobar que la información y las acciones se protegen.

### Preparación antes de probar

1. Usar **solo una base de desarrollo/QA**, nunca producción. Crear registros ficticios y no subir documentos clínicos reales.
2. Desde la raíz del repositorio, compilar y luego iniciar la aplicación:
   ```text
   dotnet build Odentra.slnx
   dotnet run --project src/Odentra.UI/Odentra.UI.csproj --no-build
   ```
   Iniciar sesión con una cuenta de QA y verificar que abre el Dashboard.
3. Preparar estas cuentas mediante los permisos que ya existen:
   - **QA administrador:** permisos necesarios para recorrer todos los módulos.
   - **QA clínico:** acceso a Historia clínica, tratamientos y odontograma, pero no necesariamente a pagos.
   - **QA recepción:** acceso a pacientes/citas sin permisos clínicos de edición.
   No modificar permisos de usuarios reales para ejecutar estas pruebas.
4. Crear datos ficticios reutilizables:
   - Un paciente activo con antecedentes/alergia ficticios de QA y otro paciente activo sin actividad clínica.
   - Un odontólogo activo y dos tratamientos activos del catálogo.
   - Una cita futura para probar reprogramación y otra cita confirmada para hoy para probar Pendientes.
   - Una consulta que se cerrará y otra consulta que se dejará abierta para probar Pendientes.
   - Un tratamiento que se dejará en proceso sin pagos y otro tratamiento en proceso con un pago registrado.
   - Para adjuntos: un PDF pequeño válido, un archivo con extensión no permitida y un archivo mayor de 10 MB.
5. Si un caso requiere una cita vencida, preparar ese dato en una base QA existente; el formulario normal no permite seleccionar fechas pasadas.

### Orden recomendado de ejecución

1. **Alertas (F1):** comprobar que los antecedentes aparecen donde se atiende al paciente.
2. **Cita y consulta (F2):** recorrer la atención desde una cita hasta una consulta; probar validaciones de cierre.
3. **Plan y tratamiento (F5):** crear el plan dentro de la consulta y ejecutar un ítem.
4. **Odontograma (F6):** cambiar una pieza y comprobar el historial desde el odontograma y la consulta.
5. **Expediente (F3):** revisar que los eventos anteriores aparecen ordenados y que sus enlaces funcionan.
6. **Enmiendas y adjuntos (F7):** cerrar una consulta y probar addenda, archivos permitidos y rechazos.
7. **Pendientes (F4):** dejar una consulta abierta, un tratamiento en proceso y una cita confirmada para hoy.
8. **Ficha y reprogramación (F8):** probar las acciones desde la ficha, los permisos, pagos y la precarga de citas.
9. **Móvil y accesibilidad:** repetir la inspección visual con los anchos y pasos indicados en F8.

Después de cada bloque, marcar el resultado en la tabla de seguimiento al final de esta sección. No marcar “Pasa” solo porque la página abre: comprobar también los resultados esperados y las restricciones por permisos.

### F1 — Alertas

1. Crear/editar un paciente con valores ficticios de alergia y antecedente médico.
2. Abrir una cita de ese paciente → debe verse el banner.
3. Abrir `/tratamientos` → “Nuevo realizado” → elegir ese paciente → debe verse el banner.
4. Abrir `/odontograma?paciente={id}` → debe verse el banner.
5. Abrir `/historia-clinica/{id}` → debe verse el banner.
6. Abrir la ficha del paciente → pestaña Información → debe verse el banner.
7. Probar con un paciente sin datos clínicos → no debe haber banners vacíos.

### F2 — Cierre del ciclo

1. Crear una cita, confirmarla y marcarla como atendida.
2. Verificar que se abre `/historia-clinica/{id}?consulta={id}` con la consulta resaltada.
3. Intentar cerrar sin diagnóstico → debe fallar con mensaje claro.
4. Completar diagnóstico y plan → cerrar → debe funcionar.
5. Crear otra consulta y marcar “No requiere tratamiento” → cerrar → debe funcionar.
6. Desde una consulta, pulsar “Registrar tratamiento” → el modal debe abrir con paciente, consulta y odontólogo precargados.
7. Guardar → volver a la consulta → el tratamiento debe aparecer listado.
8. Cancelar una consulta abierta → debe quedar en estado Cancelada y no permitir cerrar.

> Pendiente: ejecutar estas pruebas de aceptación manuales en la aplicación.

### F3 — Expediente

1. Abrir la ficha de un paciente con actividad.
2. Pestaña “Expediente” → deben aparecer cita, consulta, tratamiento y pago ordenados.
3. Hacer clic en cada evento → debe llevar al módulo correcto.
4. Paciente sin actividad → estado vacío.

> Pendiente: ejecutar estas pruebas de aceptación manuales en la aplicación.

### F4 — Pendientes

1. Dejar una consulta abierta y un tratamiento en proceso.
2. Abrir `/pendientes` → deben aparecer en sus secciones.
3. Crear una cita confirmada de hoy y otra vencida; ambas deben aparecer. Una futura o no confirmada no debe aparecer.
4. Verificar los enlaces a consulta, tratamiento y cita.
5. Confirmar que los importes solo aparecen con `Pagos.Ver` y que la ruta requiere `HistoriaClinica.Ver`.
6. Confirmar que la tarjeta del Dashboard muestra el mismo conteo de consultas abiertas.
7. Completar/cerrar pendientes → deben desaparecer de la bandeja; probar los estados vacíos y el ancho móvil.

> Pendiente: ejecutar estas pruebas de aceptación manuales en la aplicación.

### F5 — Plan

1. Desde una consulta, crear un plan y verificar que inicia en Borrador.
2. Agregar dos ítems (uno con pieza, otro sin pieza), revisar precio por sesión, sesiones y subtotal.
3. Aprobar el plan; intentar editarlo después de aprobarlo y confirmar que no lo permite.
4. Ejecutar un ítem → debe crear un tratamiento realizado con paciente, pieza, odontólogo, consulta y subtotal correctos.
5. Verificar que el ítem queda “En proceso”, el plan “En ejecución” y el tratamiento aparece en `/tratamientos`.
6. Completar y cancelar ítems desde el plan; verificar la sincronización de estados y totales.
7. Completar, reabrir o cancelar el tratamiento desde `/tratamientos`; verificar que el plan se sincroniza también.
8. Intentar cancelar un tratamiento con pagos → debe rechazarse; confirmar que los importes solo aparecen con `Pagos.Ver`.
9. Abrir la ficha del paciente → pestaña “Tratamientos” → los planes deben aparecer y enlazar a la consulta.
10. Probar los estados vacíos, las validaciones de precio/sesiones y el ancho móvil.

> Pendiente: ejecutar estas pruebas de aceptación manuales en la aplicación.

### F6 — Odontograma

1. Cambiar el estado de una pieza → debe registrarse en historial.
2. Ver “Últimos cambios” en el panel de la pieza.
3. Pulsar “Registrar tratamiento para esta pieza” → el formulario debe abrir con paciente y pieza.
4. Guardar → el tratamiento debe quedar vinculado a la pieza.
5. Si se registró desde una consulta, la consulta debe mostrar el cambio.

### F7 — Adjuntos y enmiendas

1. Cerrar una consulta.
2. Agregar una enmienda → debe aparecer con fecha y usuario.
3. Subir un PDF → debe aparecer en la lista.
4. Descargarlo → debe abrirse correctamente.
5. Intentar subir un `.exe` → debe rechazarse.
6. Eliminar el adjunto con `HistoriaClinica.Editar`; probar también que un rol sin ese permiso no vea ni pueda ejecutar la acción.
7. Probar un archivo mayor a 10 MB y un MIME que no corresponda con la extensión → deben rechazarse.
8. Cerrar sesión y abrir la URL de descarga → debe pedir login/denegar.

### F8 — Pulido

1. Reprogramar una cita futura → paciente, odontólogo, fecha y motivo deben precargarse; reprogramar una cita pasada debe proponer mañana. Verificar que la original no se modifica.
2. Desde la ficha del paciente, completar un tratamiento en proceso y verificar que se actualicen también los estados del plan.
3. Cancelar un tratamiento sin pagos; intentar cancelar uno con pagos y confirmar que el servicio lo rechaza.
4. Probar usuarios con y sin `Tratamientos.Ver`, `Tratamientos.Editar` y `Pagos.Ver`: ocultar las acciones/importes que no correspondan.
5. Abrir `/tratamientos` y probar la carga y los estados de tratamientos existentes.
6. Confirmar que consulta/pago y fechas de realización no cambian de día; marcas de tiempo de eventos se muestran una vez en hora local.
7. Probar Historia clínica, Pendientes, Odontograma y Plan de tratamiento a 900, 700 y 650 px; verificar scroll, foco de teclado y etiquetas accesibles.

> Pendiente: ejecutar estas pruebas de aceptación manuales en la aplicación.

### Registro de resultados

Marcar cada fase como **Pasa**, **Falla** o **Bloqueada** y anotar el rol usado y cualquier detalle reproducible. Una falla debe incluir la ruta, los pasos, el resultado esperado y el resultado real. No incluir nombres reales ni información clínica en la evidencia.

| Fase | Resultado | Rol QA | Observaciones |
|---|---|---|---|
| F1 — Alertas | Pendiente | — | |
| F2 — Cierre del ciclo | Pendiente | — | |
| F3 — Expediente | Pendiente | — | |
| F4 — Pendientes | Pendiente | — | |
| F5 — Plan de tratamiento | Pendiente | — | |
| F6 — Odontograma | Pendiente | — | |
| F7 — Adjuntos y enmiendas | Pendiente | — | |
| F8 — Pulido y permisos | Pendiente | — | |

---

## 9. Riesgos, decisiones y rollback

### 9.1 Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Migraciones fallan o dejan datos inconsistentes | Media | Alto | Respaldo de BD; aplicar en desarrollo; revisar `Up`/`Down` |
| La app está abierta en Visual Studio y bloquea DLLs | Alta | Medio | Cerrar la app antes de build; usar `dotnet build` |
| El plan estructurado (F5) crece demasiado | Alta | Alto | Implementar 5A/5B/5C por separado; no iniciar 5C sin 5A/5B cerrados |
| Duplicación de datos entre consulta y plan | Media | Medio | El plan referencia la consulta; no copiar texto clínico innecesariamente |
| Archivos adjuntos con datos sensibles | Media | Alto | Guardar fuera de `wwwroot`; endpoint autorizado; validar tipo/tamaño |
| Cambios en la UI rompen permisos | Media | Medio | Probar con Administrador, Odontólogo y Recepcionista |
| Fechas inconsistentes | Alta | Medio | F0-T5 y F8-T5; un solo criterio documentado |
| El proyecto no es git | Alta | Alto | Respaldar carpeta antes de fases grandes |

### 9.2 Decisiones tomadas

| ID | Decisión | Motivo |
|---|---|---|
| D1 | `NoRequiereTratamiento` como bool en la consulta | Permite cerrar consultas sin plan de forma explícita y auditable |
| D2 | Plan con cabecera + items | Permite presupuesto, aprobación y ejecución por partes |
| D3 | Timeline calculado en lectura, sin tabla de eventos | Menos complejidad; suficiente para el alcance actual. Si se necesita historial de cambios de estado, se evalúa event sourcing después |
| D4 | Reutilizar permisos existentes | Evita proliferación de permisos y mantiene la matriz actual |
| D5 | Enmiendas en lugar de editar consultas cerradas | Corrige sin destruir el registro original |
| D6 | Adjuntos fuera de `wwwroot` + endpoint autorizado | Privacidad de datos clínicos |
| D7 | Fases incrementales con build por tarea | El proyecto no tiene pruebas automatizadas; el build y la prueba manual son la red de seguridad |

### 9.3 Rollback

- **Código:** restaurar la carpeta respaldada en F0-T3.
- **Base de datos:** restaurar el respaldo o aplicar la migración `Down` correspondiente:
  ```powershell
  dotnet ef database update NombreMigracionAnterior `
    --project src/Odentra.Data `
    --startup-project src/Odentra.UI
  ```
- **Archivos adjuntos y enmiendas:** después de respaldar los archivos, bajar las migraciones F7 en orden inverso para quitar `ConsultasAdjuntos` y `ConsultasAddendas`; eliminar `App_Data/consultas`.

---

## 10. Anexos

### A. Entidades nuevas propuestas (resumen)

| Entidad | Fase | Propósito |
|---|---|---|
| `PlanTratamiento` | F5 | Cabecera del plan clínico |
| `PlanTratamientoItem` | F5 | Ítem concreto del plan |
| `HistorialOdontograma` | F6 | Historial de cambios por pieza |
| `ConsultaAddendum` | F7 | Enmiendas a consultas cerradas |
| `ConsultaAdjunto` | F7 | Archivos de la consulta |

### B. DTOs nuevos previstos

| DTO | Fase |
|---|---|
| `AlertasClinicasDto` | F1 |
| `ConsultaTratamientoItemDto` | F2 |
| `ExpedienteEventoDto`, `ExpedienteTimelineDto` | F3 |
| `ConsultaPendienteDto`, `TratamientoPendienteDto`, `PendientesClinicosDto` | F4 |
| `PlanTratamientoDto`, `PlanTratamientoItemDto`, `PlanTratamientoFormDto`, `PlanItemFormDto` | F5 |
| `HistorialOdontogramaDto` | F6 |
| `ConsultaAddendumItemDto`, `ConsultaAdjuntoItemDto` | F7 |

### C. Mapa de archivos a crear/modificar

| Fase | Crear | Modificar |
|---|---|---|
| F0 | — | `HistoriaClinica.razor` (fecha) |
| F1 | `Components/AlertasClinicas.razor(.css)` | `HistoriaClinicaDtos.cs`, `IHistoriaClinicaService.cs`, `HistoriaClinicaService.cs`, `CitaDetalle.razor`, `Tratamientos.razor`, `Odontograma.razor`, `HistoriaClinica.razor`, `PacienteDetalle.razor` |
| F2 | — | `ConsultaClinica.cs`, `ApplicationDbContext.cs`, migración, `HistoriaClinicaDtos.cs`, `IHistoriaClinicaService.cs`, `HistoriaClinicaService.cs`, `HistoriaClinicaRepository.cs`, `CitaDetalle.razor`, `HistoriaClinica.razor`, `Tratamientos.razor`, `ITratamientoService.cs`, `TratamientoService.cs`, `ConsultaOptionDto` |
| F3 | `Services/Expedientes/**`, `Data/Repositories/IExpedienteRepository.cs`, `ExpedienteRepository.cs` | `DependencyInjection.cs`, `PacienteDetalle.razor(.css)` |
| F4 | `Services/Pendientes/**`, `Pages/Pendientes/**` | `DependencyInjection.cs`, `MainLayout.razor`, `Dashboard.razor` (opcional) |
| F5 | `Entities/PlanTratamiento.cs`, `PlanTratamientoItem.cs`, enums, `Data/Repositories/IPlanTratamientoRepository.cs`, `PlanTratamientoRepository.cs`, `Services/Planes/**` | `Paciente.cs`, `ConsultaClinica.cs`, `Odontologo.cs`, `Tratamiento.cs`, `PiezaDental.cs`, `TratamientoRealizado.cs`, `ApplicationDbContext.cs`, migración, `DependencyInjection.cs`, `HistoriaClinica.razor`, `PacienteDetalle.razor` |
| F6 | `Entities/HistorialOdontograma.cs`, `Services/Odontograma` DTOs | `ApplicationDbContext.cs`, migración, `OdontogramaService.cs`, `IOdontogramaService.cs`, `Odontograma.razor(.css)`, `HistoriaClinica.razor` |
| F7 | `Entities/ConsultaAddendum.cs`, `ConsultaAdjunto.cs`, `Services/Consultas/**` | `ApplicationDbContext.cs`, migraciones, `DependencyInjection.cs`, `HistoriaClinica.razor`, `Program.cs` (endpoint) |
| F8 | — | `CitaDetalle.razor`, `CitaForm.razor`, `PacienteDetalle.razor`, `ITratamientoService.cs`, `TratamientoService.cs`, `ITratamientoRepository.cs`, `TratamientoRepository.cs`, `DependencyInjection.cs`, `Formato.cs`, `PlanTratamientoPanel.razor(.css)`, `Odontograma.razor`, `CentroAyudaGuia.razor` |

### D. Checklist de migraciones

| Fase | Migración | ¿Creada? | ¿Aplicada? |
|---|---|---|---|
| F2 | `AddNoRequiereTratamientoConsulta` | [x] | [x] |
| F5 | `AddPlanTratamiento` | [x] | [x] |
| F6 | `AddHistorialOdontograma` | [x] | [x] |
| F7 | `AddConsultaAddendum` | [x] | [x] |
| F7 | `AddConsultaAdjunto` | [x] | [x] |

### E. Glosario

| Término | Significado |
|---|---|
| **Consulta clínica** | Encuentro documentado entre paciente y odontólogo |
| **Plan de tratamiento** | Conjunto de ítems clínicos propuestos y aprobados |
| **Tratamiento realizado** | Ejecución concreta de un tratamiento del catálogo sobre un paciente |
| **Expediente** | Línea de tiempo completa del paciente |
| **Enmienda / addendum** | Corrección posterior a una consulta cerrada, sin borrar el original |
| **Bandeja de pendientes** | Lista de trabajo clínico sin cerrar |

---

## 11. Pendientes futuros (fuera del alcance actual)

Estas ideas no forman parte de la implementación comprometida, pero conviene registrarlas:

- Presupuesto PDF del plan de tratamiento.
- Firma digital del odontólogo en la consulta.
- Historial de cambios de estado de citas (event sourcing).
- Notificaciones/recordatorios de citas.
- Portal del paciente.
- Integración con imágenes radiográficas avanzadas (DICOM).
- Reportes clínicos por diagnóstico/tratamiento.
- Auditoría de lectura de historias (no solo de escritura).

---

**Fin del plan.**
