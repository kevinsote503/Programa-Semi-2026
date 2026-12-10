-- =============================================================================
-- CAMPUS FIND - UGB CENTRO REGIONAL USULUTÁN
-- Esquema de Base de Datos Relacional Normalizado a 3FN para Microsoft SQL Server
-- =============================================================================

IF DB_ID(N'CampusFindDB') IS NULL
BEGIN
    CREATE DATABASE CampusFindDB;
END
GO

USE CampusFindDB;
GO

-- =============================================================================
-- 1. TABLA: tipos_usuario (Catálogo 3FN de roles)
-- =============================================================================
IF OBJECT_ID(N'dbo.tipos_usuario', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tipos_usuario (
        id     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        nombre NVARCHAR(50)      NOT NULL UNIQUE
    );
END
GO

-- =============================================================================
-- 2. TABLA: usuarios (Miembros de la comunidad universitaria)
-- =============================================================================
IF OBJECT_ID(N'dbo.usuarios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.usuarios (
        id              INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        nombre          NVARCHAR(100)     NOT NULL,
        correo          NVARCHAR(120)     NOT NULL UNIQUE,
        [contraseña]    NVARCHAR(255)     NOT NULL,
        telefono        NVARCHAR(30)      NULL,
        tipo_usuario_id INT               NOT NULL,
        creado_en       DATETIME2         NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_usuarios_tipos_usuario FOREIGN KEY (tipo_usuario_id)
            REFERENCES dbo.tipos_usuario(id)
            ON DELETE NO ACTION
            ON UPDATE CASCADE
    );
END
GO

-- =============================================================================
-- 3. TABLA: categorias (Catálogo 3FN de categorías de objetos)
-- =============================================================================
IF OBJECT_ID(N'dbo.categorias', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.categorias (
        id     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        nombre NVARCHAR(50)      NOT NULL UNIQUE
    );
END
GO

-- =============================================================================
-- 4. TABLA: ubicaciones (Espacios geolocalizados UGB Usulután)
-- =============================================================================
IF OBJECT_ID(N'dbo.ubicaciones', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ubicaciones (
        id          INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        nombre      NVARCHAR(100)     NOT NULL,
        edificio    NVARCHAR(50)      NOT NULL,
        descripcion NVARCHAR(MAX)     NULL,
        latitud     FLOAT             NULL DEFAULT 13.34212,
        longitud    FLOAT             NULL DEFAULT -88.41797
    );
END
GO

-- =============================================================================
-- 5. TABLA: estados (Catálogo 3FN: perdido, encontrado, recuperado)
-- =============================================================================
IF OBJECT_ID(N'dbo.estados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.estados (
        id     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        nombre NVARCHAR(50)      NOT NULL UNIQUE
    );
END
GO

-- =============================================================================
-- 6. TABLA: estados_reclamacion (Catálogo 3FN: pendiente, aprobada, rechazada)
-- =============================================================================
IF OBJECT_ID(N'dbo.estados_reclamacion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.estados_reclamacion (
        id     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        nombre NVARCHAR(50)      NOT NULL UNIQUE
    );
END
GO

-- =============================================================================
-- 7. TABLA: objetos (Entidad central con 4 llaves foráneas)
-- =============================================================================
IF OBJECT_ID(N'dbo.objetos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.objetos (
        id            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        usuario_id    INT               NOT NULL,
        categoria_id  INT               NOT NULL,
        ubicacion_id  INT               NOT NULL,
        estado_id     INT               NOT NULL,
        titulo        NVARCHAR(150)     NOT NULL,
        descripcion   NVARCHAR(MAX)     NOT NULL,
        fecha_reporte DATETIME2         NOT NULL DEFAULT SYSUTCDATETIME(),
        latitud       FLOAT             NULL,
        longitud      FLOAT             NULL,
        CONSTRAINT FK_objetos_usuarios    FOREIGN KEY (usuario_id)   REFERENCES dbo.usuarios(id)    ON DELETE NO ACTION,
        CONSTRAINT FK_objetos_categorias  FOREIGN KEY (categoria_id) REFERENCES dbo.categorias(id)  ON DELETE NO ACTION,
        CONSTRAINT FK_objetos_ubicaciones FOREIGN KEY (ubicacion_id) REFERENCES dbo.ubicaciones(id) ON DELETE NO ACTION,
        CONSTRAINT FK_objetos_estados     FOREIGN KEY (estado_id)    REFERENCES dbo.estados(id)     ON DELETE NO ACTION
    );
END
GO

-- =============================================================================
-- 8. TABLA: reclamaciones (Solicitudes de propiedad sobre objetos)
-- =============================================================================
IF OBJECT_ID(N'dbo.reclamaciones', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.reclamaciones (
        id                    INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        objeto_id             INT               NOT NULL,
        usuario_id            INT               NOT NULL,
        descripcion           NVARCHAR(MAX)     NOT NULL,
        fecha                 DATETIME2         NOT NULL DEFAULT SYSUTCDATETIME(),
        estado_reclamacion_id INT               NOT NULL,
        CONSTRAINT FK_reclamaciones_objetos  FOREIGN KEY (objeto_id)             REFERENCES dbo.objetos(id)             ON DELETE CASCADE,
        CONSTRAINT FK_reclamaciones_usuarios FOREIGN KEY (usuario_id)            REFERENCES dbo.usuarios(id)            ON DELETE NO ACTION,
        CONSTRAINT FK_reclamaciones_estados  FOREIGN KEY (estado_reclamacion_id) REFERENCES dbo.estados_reclamacion(id) ON DELETE NO ACTION
    );
END
GO

-- =============================================================================
-- 9. TABLA: entregas (Acta oficial de devolución - relación 1:1)
-- =============================================================================
IF OBJECT_ID(N'dbo.entregas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.entregas (
        id             INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        reclamacion_id INT               NOT NULL UNIQUE,
        fecha          DATETIME2         NOT NULL DEFAULT SYSUTCDATETIME(),
        observaciones  NVARCHAR(500)     NULL,
        CONSTRAINT FK_entregas_reclamaciones FOREIGN KEY (reclamacion_id)
            REFERENCES dbo.reclamaciones(id)
            ON DELETE CASCADE
    );
END
GO

-- =============================================================================
-- ÍNDICES DE RENDIMIENTO PARA BÚSQUEDAS Y REPORTES
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_objetos_categoria' AND object_id = OBJECT_ID(N'dbo.objetos'))
    CREATE INDEX IX_objetos_categoria ON dbo.objetos(categoria_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_objetos_ubicacion' AND object_id = OBJECT_ID(N'dbo.objetos'))
    CREATE INDEX IX_objetos_ubicacion ON dbo.objetos(ubicacion_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_objetos_estado' AND object_id = OBJECT_ID(N'dbo.objetos'))
    CREATE INDEX IX_objetos_estado ON dbo.objetos(estado_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_objetos_fecha' AND object_id = OBJECT_ID(N'dbo.objetos'))
    CREATE INDEX IX_objetos_fecha ON dbo.objetos(fecha_reporte);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_reclamaciones_objeto' AND object_id = OBJECT_ID(N'dbo.reclamaciones'))
    CREATE INDEX IX_reclamaciones_objeto ON dbo.reclamaciones(objeto_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_reclamaciones_usuario' AND object_id = OBJECT_ID(N'dbo.reclamaciones'))
    CREATE INDEX IX_reclamaciones_usuario ON dbo.reclamaciones(usuario_id);
GO

-- =============================================================================
-- VISTAS SQL SERVER PARA LOS 10 REPORTES (5 BÁSICOS + 5 AVANZADOS)
-- =============================================================================

-- Reporte 1 (Básico): Objetos por Categoría
CREATE OR ALTER VIEW dbo.vw_reporte_01_objetos_por_categoria AS
SELECT c.id, c.nombre AS categoria, COUNT(o.id) AS total_objetos
FROM dbo.categorias c
LEFT JOIN dbo.objetos o ON o.categoria_id = c.id
GROUP BY c.id, c.nombre;
GO

-- Reporte 2 (Básico): Objetos por Ubicación y Edificio
CREATE OR ALTER VIEW dbo.vw_reporte_02_objetos_por_ubicacion AS
SELECT u.id, u.nombre AS ubicacion, u.edificio, COUNT(o.id) AS total_objetos
FROM dbo.ubicaciones u
LEFT JOIN dbo.objetos o ON o.ubicacion_id = u.id
GROUP BY u.id, u.nombre, u.edificio;
GO

-- Reporte 3 (Básico): Objetos por Estado
CREATE OR ALTER VIEW dbo.vw_reporte_03_objetos_por_estado AS
SELECT e.id, e.nombre AS estado, COUNT(o.id) AS total_objetos
FROM dbo.estados e
LEFT JOIN dbo.objetos o ON o.estado_id = e.id
GROUP BY e.id, e.nombre;
GO

-- Reporte 4 (Básico): Usuarios por Rol / Tipo de Usuario
CREATE OR ALTER VIEW dbo.vw_reporte_04_usuarios_por_rol AS
SELECT t.id, t.nombre AS rol, COUNT(u.id) AS total_usuarios
FROM dbo.tipos_usuario t
LEFT JOIN dbo.usuarios u ON u.tipo_usuario_id = t.id
GROUP BY t.id, t.nombre;
GO

-- Reporte 5 (Básico): Reclamaciones por Estado de Dictamen
CREATE OR ALTER VIEW dbo.vw_reporte_05_reclamaciones_por_estado AS
SELECT er.id, er.nombre AS estado_reclamacion, COUNT(r.id) AS total_reclamaciones
FROM dbo.estados_reclamacion er
LEFT JOIN dbo.reclamaciones r ON r.estado_reclamacion_id = er.id
GROUP BY er.id, er.nombre;
GO

-- Reporte 6 (Avanzado - 5 tablas): Inventario Completo de Objetos con Responsable
CREATE OR ALTER VIEW dbo.vw_reporte_06_inventario_detallado AS
SELECT o.id, o.titulo, c.nombre AS categoria, ub.nombre AS ubicacion, ub.edificio,
       e.nombre AS estado, u.nombre AS reportado_por, u.correo, o.fecha_reporte
FROM dbo.objetos o
INNER JOIN dbo.categorias c   ON o.categoria_id = c.id
INNER JOIN dbo.ubicaciones ub ON o.ubicacion_id = ub.id
INNER JOIN dbo.estados e      ON o.estado_id = e.id
INNER JOIN dbo.usuarios u     ON o.usuario_id = u.id;
GO

-- Reporte 7 (Avanzado - 6 tablas): Trazabilidad Completa de Reclamaciones
CREATE OR ALTER VIEW dbo.vw_reporte_07_trazabilidad_reclamaciones AS
SELECT r.id AS reclamacion_id, o.titulo AS objeto, c.nombre AS categoria,
       ub.nombre AS ubicacion, u.nombre AS reclamante, u.correo,
       er.nombre AS estado_reclamacion, r.fecha,
       CASE WHEN en.id IS NOT NULL THEN N'Entregado' ELSE N'Sin entrega' END AS estado_entrega
FROM dbo.reclamaciones r
INNER JOIN dbo.objetos o              ON r.objeto_id = o.id
INNER JOIN dbo.categorias c           ON o.categoria_id = c.id
INNER JOIN dbo.ubicaciones ub         ON o.ubicacion_id = ub.id
INNER JOIN dbo.usuarios u             ON r.usuario_id = u.id
INNER JOIN dbo.estados_reclamacion er ON r.estado_reclamacion_id = er.id
LEFT JOIN  dbo.entregas en            ON en.reclamacion_id = r.id;
GO

-- Reporte 8 (Avanzado - 6 tablas): Historial Oficial de Actas de Entrega
CREATE OR ALTER VIEW dbo.vw_reporte_08_actas_entrega AS
SELECT en.id AS acta_id, en.fecha AS fecha_entrega, o.titulo AS objeto,
       c.nombre AS categoria, ub.nombre AS ubicacion, u.nombre AS propietario,
       u.correo, en.observaciones,
       DATEDIFF(HOUR, o.fecha_reporte, en.fecha) AS horas_hasta_recuperacion
FROM dbo.entregas en
INNER JOIN dbo.reclamaciones r ON en.reclamacion_id = r.id
INNER JOIN dbo.objetos o       ON r.objeto_id = o.id
INNER JOIN dbo.categorias c    ON o.categoria_id = c.id
INNER JOIN dbo.ubicaciones ub  ON o.ubicacion_id = ub.id
INNER JOIN dbo.usuarios u      ON r.usuario_id = u.id;
GO

-- Reporte 9 (Avanzado - 4+ tablas): Ranking de Actividad por Usuario
CREATE OR ALTER VIEW dbo.vw_reporte_09_actividad_usuarios AS
SELECT u.id, u.nombre, u.correo, t.nombre AS rol,
       (SELECT COUNT(*) FROM dbo.objetos o WHERE o.usuario_id = u.id) AS objetos_reportados,
       (SELECT COUNT(*) FROM dbo.reclamaciones r WHERE r.usuario_id = u.id) AS reclamaciones_enviadas
FROM dbo.usuarios u
INNER JOIN dbo.tipos_usuario t ON u.tipo_usuario_id = t.id;
GO

-- Reporte 10 (Avanzado - 5 tablas): Objetos Perdidos o Encontrados Sin Reclamación Activa
CREATE OR ALTER VIEW dbo.vw_reporte_10_objetos_sin_reclamar AS
SELECT o.id, o.titulo, c.nombre AS categoria, ub.nombre AS ubicacion,
       e.nombre AS estado, u.nombre AS reportado_por, o.fecha_reporte,
       DATEDIFF(DAY, o.fecha_reporte, SYSUTCDATETIME()) AS dias_pendiente
FROM dbo.objetos o
INNER JOIN dbo.categorias c   ON o.categoria_id = c.id
INNER JOIN dbo.ubicaciones ub ON o.ubicacion_id = ub.id
INNER JOIN dbo.estados e      ON o.estado_id = e.id
INNER JOIN dbo.usuarios u     ON o.usuario_id = u.id
LEFT JOIN  dbo.reclamaciones r ON r.objeto_id = o.id
WHERE o.estado_id IN (1, 2) AND r.id IS NULL;
GO
