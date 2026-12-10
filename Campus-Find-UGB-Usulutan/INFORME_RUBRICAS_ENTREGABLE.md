# Informe de Cumplimiento de Rúbricas — Campus Find (UGB Usulután)

**Proyecto:** Campus Find — Sistema de Gestión de Objetos Perdidos y Encontrados  
**Institución objetivo (MVP):** Universidad Gerardo Barrios (UGB) — Centro Regional Usulután  
**Arquitectura:** Backend RESTful en **C# (ASP.NET Core 10 + Entity Framework Core)**, Base de Datos en **Microsoft SQL Server (3FN)** y Frontend Modular (HTML5, CSS3/Tailwind, JavaScript, Leaflet y Chart.js).

---

## 1. Matriz Resumen de Cumplimiento de Rúbricas

| # | Criterio de Evaluación (Rúbrica) | Ponderación | Estado | Evidencia Principal en el Sistema |
|---|---|---:|:---:|---|
| 1 | **Base de Datos - SQL Server - Normalizada (3FN)** | 1.00 | ✅ Cumplido | Base de datos `CampusFindDB` en SQL Server con 9 tablas normalizadas a 3FN, llaves foráneas, restricciones `UNIQUE`, índices y 10 vistas SQL (`database/sqlserver_schema.sql`). |
| 2 | **5 Formularios Básicos (CRUD completos)** | 1.00 | ✅ Cumplido | 5 mantenimientos CRUD completos (Crear, Consultar, Buscar, Actualizar, Eliminar) con validaciones en C# para catálogos de 1 tabla en `pages/crud/index.html`. |
| 3 | **3 Formularios Intermedios (2 a 3 tablas anidadas)** | 1.00 | ✅ Cumplido | Formularios relacionales de Usuarios (`usuarios` + `tipos_usuario`), Mis Reportes (`objetos` + `categorias` + `ubicaciones`) y Mis Reclamaciones (`reclamaciones` + `objetos` + `estados_reclamacion`). |
| 4 | **3 Formularios Avanzados (4 o más tablas anidadas)** | 2.00 | ✅ Cumplido | Gestión integral de **Objetos** (5 tablas), **Reclamaciones** (5+ tablas) y **Entregas Oficiales** (6 tablas con relación 1:1 y acta imprimible). |
| 5 | **10 Reportes (básicos y avanzados)** | 1.50 | ✅ Cumplido | Módulo dedicado (`pages/reportes/index.html` + `ReportesController.cs`) con **5 reportes básicos y 5 avanzados**, gráficas interactivas Chart.js, filtros en vivo, CSV, PNG e impresión PDF. |
| 6 | **UI/UX (interfaz bonita, amigable e intuitiva)** | 1.50 | ✅ Cumplido | Diseño institucional moderno y responsivo, retroalimentación instantánea (toasts), validaciones visuales y navegación por roles. |
| 7 | **Innovación (elementos únicos y diferenciadores)** | 1.00 | ✅ Cumplido | Mapa interactivo geolocalizado del Campus UGB Usulután (Leaflet), motor de coincidencias probables entre perdidos/encontrados y gráficas dinámicas exportables en PDF/PNG. |
| 8 | **Usabilidad (MVP implementable en institución)** | 1.00 | ✅ Cumplido | Producto Mínimo Viable funcional de principio a fin: roles universitarios, autenticación JWT + BCrypt, flujo de reclamación/dictamen y Actas Oficiales de Entrega imprimibles. |
| | **TOTAL** | **10.00** | **100%** | **Todas las rúbricas validadas y funcionales en C# + SQL Server** |

---

## 2. Detalle Técnico por Rúbrica

### 2.1 Base de Datos en Microsoft SQL Server Normalizada a 3FN (1.00 pt)
La base de datos `CampusFindDB` está estructurada en **9 tablas** cumpliendo 1FN, 2FN y 3FN (sin redundancia de datos ni dependencias transitivas), respaldada por los scripts `database/sqlserver_schema.sql` y `database/sqlserver_seed.sql` y mapeada mediante **Entity Framework Core** (`backend-csharp/Data/CampusFindDbContext.cs`):

1. `tipos_usuario` — Catálogo de roles (`estudiante`, `docente`, `personal`, `administrador`).
2. `usuarios` — Miembros de la comunidad universitaria (FK `tipo_usuario_id`, correo `UNIQUE`, contraseña cifrada con BCrypt).
3. `categorias` — Catálogo de categorías de objetos (`UNIQUE`).
4. `ubicaciones` — Espacios físicos del Campus Regional UGB Usulután con edificio y coordenadas GPS (`latitud`, `longitud`).
5. `estados` — Ciclo de vida del objeto (`perdido`, `encontrado`, `recuperado`).
6. `estados_reclamacion` — Dictamen de solicitudes (`pendiente`, `aprobada`, `rechazada`).
7. `objetos` — Entidad central con 4 llaves foráneas (`usuario_id`, `categoria_id`, `ubicacion_id`, `estado_id`) e índices de búsqueda.
8. `reclamaciones` — Solicitudes de propiedad con evidencias (FKs `objeto_id`, `usuario_id`, `estado_reclamacion_id`).
9. `entregas` — Acta oficial de devolución en relación **1:1** (`reclamacion_id UNIQUE`).

---

### 2.2 Validación en C# y 5 Formularios Básicos (1.00 pt)
Todos los datos son validados en el backend en **C#** (`ValidationService.cs` y controladores ASP.NET Core) verificando longitudes, expresiones regulares, unicidad e integridad referencial 3FN antes de eliminar:

1. **Categorías** (`CategoriasController.cs` — `/api/categorias`)
2. **Ubicaciones** (`UbicacionesController.cs` — `/api/ubicaciones`)
3. **Tipos de Usuario** (`CatalogosController.cs` — `/api/catalogos/tipos-usuario`)
4. **Estados de Objeto** (`CatalogosController.cs` — `/api/catalogos/estados`)
5. **Estados de Reclamación** (`CatalogosController.cs` — `/api/catalogos/estados-reclamacion`)

Accesibles desde **Base de Datos (CRUD)** (`pages/crud/index.html`) con búsqueda interactiva en vivo y exportación CSV.

---

### 2.3 3 Formularios Intermedios — 2 a 3 Tablas Anidadas (1.00 pt)
1. **Gestión de Usuarios** (`UsuariosController.cs` — `pages/crud/index.html`): Anida `usuarios` + `tipos_usuario` con validación de correo único, formato de teléfono, rol y cifrado BCrypt.
2. **Registro y Seguimiento de Mis Reportes** (`ObjetosController.cs` — `pages/reportar/index.html` y `pages/mis-reportes/index.html`): Vincula `objetos` + `categorias` + `ubicaciones` con validación de fechas no futuras y coordenadas.
3. **Gestión de Mis Reclamaciones** (`ReclamacionesController.cs` — `pages/mis-reclamaciones/index.html`): Relaciona `reclamaciones` + `objetos` + `estados_reclamacion`, impidiendo reclamar objetos propios o duplicar solicitudes pendientes.

---

### 2.4 3 Formularios Avanzados — 4 o Más Tablas Anidadas (2.00 pts)
1. **Administración Integral de Objetos (5 tablas):** `objetos` + `usuarios` + `categorias` + `ubicaciones` + `estados` (`ObjetosController.cs` + `pages/crud/index.html` y `pages/buscar/index.html`), incluyendo búsqueda multicriterio y detección de coincidencias.
2. **Administración y Dictamen de Reclamaciones (5+ tablas):** `reclamaciones` + `objetos` + `categorias` + `ubicaciones` + `usuarios` + `estados_reclamacion` + `entregas` (`ReclamacionesController.cs` + `pages/admin/index.html` y `pages/crud/index.html`).
3. **Registro y Control de Entregas Oficiales (6 tablas):** `entregas` + `reclamaciones` + `objetos` + `usuarios` + `ubicaciones` + `estados` (`EntregasController.cs` + `pages/crud/index.html`). Al registrar la entrega, aprueba automáticamente la reclamación, cambia el estado del objeto a `recuperado`, garantiza la relación 1:1 y permite imprimir el **Acta Oficial de Entrega**.

---

### 2.5 10 Reportes — Básicos y Avanzados (1.50 pts)
Implementados en C# (`ReportesController.cs` — `/api/reportes/{1..10}`), respaldados por vistas en SQL Server (`vw_reporte_01` a `vw_reporte_10`) y visualizados en `pages/reportes/index.html` con **gráficas dinámicas Chart.js** (barras, dona, línea), filtro en vivo, descarga **PNG**, exportación **CSV** e **Imprimir / Guardar PDF con gráfica incluida**:

#### 5 Reportes Básicos
1. **Objetos por Categoría** *(perdidos, encontrados, recuperados y total por categoría)*.
2. **Objetos por Ubicación y Edificio** *(concentración de reportes en áreas del campus UGB Usulután)*.
3. **Objetos por Estado del Ciclo de Vida** *(conteo y porcentaje de perdidos, encontrados y recuperados)*.
4. **Usuarios por Rol Universitario** *(distribución de cuentas por tipo de usuario)*.
5. **Reclamaciones por Estado de Dictamen** *(pendientes, aprobadas y rechazadas)*.

#### 5 Reportes Avanzados (4 a 6+ tablas)
6. **Inventario General Detallado (5 tablas):** Objeto, categoría, ubicación, estado, usuario reportante y fecha.
7. **Trazabilidad Integral de Reclamaciones (6+ tablas):** Cruce de solicitud, objeto, categoría, ubicación, solicitante, dictamen y acta de entrega.
8. **Historial de Actas Oficiales y Tiempo de Recuperación (6 tablas):** Auditoría de devoluciones con cálculo automático de horas desde el reporte hasta la entrega.
9. **Ranking de Actividad por Usuario (4 tablas):** Comparativa de objetos reportados y reclamaciones enviadas por usuario y rol.
10. **Objetos Activos Sin Reclamación (5+ tablas):** Objetos perdidos/encontrados aún sin solicitud y días pendientes.

---

### 2.6 UI/UX, Innovación y Usabilidad MVP (3.50 pts)
* **UI/UX (1.50 pts):** Interfaz moderna con Tailwind CSS, diseño adaptable a escritorio y móvil, iconografía Lucide, tarjetas visuales, modales de detalle y mensajes de validación claros.
* **Innovación (1.00 pt):**
  * **Mapa Interactivo de UGB Usulután** (`pages/mapa/index.html` con Leaflet) con marcadores geolocalizados reales del campus y centro de Usulután.
  * **Detección automática de posibles coincidencias** entre reportes perdidos y encontrados.
  * **Gráficas interactivas Chart.js** en los 10 reportes con cambio dinámico de tipo de gráfico y exportación a PNG/PDF.
* **Usabilidad / MVP Institucional (1.00 pt):**
  * Seguridad real con **JWT Bearer** y contraseñas cifradas con **BCrypt**.
  * Control de acceso por roles (`administrador` vs. usuarios universitarios).
  * Generación de **Acta Oficial de Entrega** lista para firma y sello de Vigilancia UGB.

---

## 3. Instrucciones de Ejecución y Pruebas

### Ejecutar el sistema (C# ASP.NET Core + SQL Server)
Desde la carpeta raíz del proyecto (`d:\campus-find`):

```powershell
dotnet run --project backend-csharp\CampusFind.Api.csproj
```

* El sistema inicializa y siembra automáticamente `CampusFindDB` en Microsoft SQL Server (`(localdb)\MSSQLLocalDB`) y queda disponible en **`http://localhost:3000`**.
* Si se desea usar otra instancia de SQL Server (Express/Developer), basta con ajustar la cadena `ConnectionStrings:SqlServer` en `backend-csharp/appsettings.json`.

### Credenciales de Prueba *(contraseña para todas las cuentas: `password123`)*

| Rol | Correo | Acceso Principal |
|---|---|---|
| **Administrador** | `admin@campusfind.edu` | Panel Admin, Base de Datos (CRUD 9 tablas) y Módulo de 10 Reportes |
| **Estudiante** | `estudiante@campusfind.edu` | Reportar objetos, buscar, mapa, mis reportes y mis reclamaciones |
| **Docente** | `docente@campusfind.edu` | Reportar y consultar objetos del campus |
| **Personal / Vigilancia** | `personal@campusfind.edu` | Registro de hallazgos en campus |
