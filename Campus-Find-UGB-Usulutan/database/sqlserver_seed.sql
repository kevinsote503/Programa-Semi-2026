-- =============================================================================
-- CAMPUS FIND - UGB CENTRO REGIONAL USULUTÁN
-- Datos Iniciales (Seed) para Microsoft SQL Server
-- Contraseña por defecto de usuarios de prueba: password123
-- =============================================================================

USE CampusFindDB;
GO

-- 1. Tipos de Usuario
IF NOT EXISTS (SELECT 1 FROM dbo.tipos_usuario)
BEGIN
    SET IDENTITY_INSERT dbo.tipos_usuario ON;
    INSERT INTO dbo.tipos_usuario (id, nombre) VALUES
        (1, N'estudiante'),
        (2, N'docente'),
        (3, N'personal'),
        (4, N'administrador');
    SET IDENTITY_INSERT dbo.tipos_usuario OFF;
END
GO

-- 2. Categorías
IF NOT EXISTS (SELECT 1 FROM dbo.categorias)
BEGIN
    SET IDENTITY_INSERT dbo.categorias ON;
    INSERT INTO dbo.categorias (id, nombre) VALUES
        (1, N'Electrónica'),
        (2, N'Documentos e Identificaciones'),
        (3, N'Mochilas y Bolsos'),
        (4, N'Ropa y Accesorios'),
        (5, N'Libros y Cuadernos'),
        (6, N'Llaves y Llaveros'),
        (7, N'Botellas y Termos'),
        (8, N'Otros');
    SET IDENTITY_INSERT dbo.categorias OFF;
END
GO

-- 3. Ubicaciones UGB Usulután
IF NOT EXISTS (SELECT 1 FROM dbo.ubicaciones)
BEGIN
    SET IDENTITY_INSERT dbo.ubicaciones ON;
    INSERT INTO dbo.ubicaciones (id, nombre, edificio, descripcion, latitud, longitud) VALUES
        (1, N'Biblioteca UGB Usulután', N'Campus UGB Usulután', N'Sala de lectura y consulta académica, Campus Regional UGB Usulután (Km. 113 Carretera El Litoral)', 13.34218, -88.41792),
        (2, N'Cafetería Universitaria UGB', N'Campus UGB Usulután', N'Área de comedor estudiantil y mesas techadas dentro del Campus UGB Usulután', 13.34192, -88.41825),
        (3, N'Laboratorio de Cómputo UGB', N'Área de Informática UGB', N'Laboratorios de sistemas y prácticas tecnológicas del Campus Regional UGB Usulután', 13.34232, -88.41772),
        (4, N'Cancha y Zona Deportiva UGB', N'Campus UGB Usulután', N'Cancha multiusos y graderías recreativas del Campus Regional UGB Usulután', 13.34178, -88.41768),
        (5, N'Recepción y Caseta de Vigilancia UGB', N'Acceso Principal UGB', N'Entrada principal Km. 113 Carretera El Litoral, atención estudiantil y resguardo de objetos', 13.34205, -88.41845),
        (6, N'Parque Central Raúl Francisco Munguía', N'Centro de Usulután', N'Plaza principal del centro de Usulután y zona de abordaje de transporte estudiantil', 13.34382, -88.43823),
        (7, N'Edificio de Aulas UGB', N'Campus UGB Usulután', N'Módulo principal de salones de clases del Campus Regional UGB Usulután', 13.34238, -88.41812);
    SET IDENTITY_INSERT dbo.ubicaciones OFF;
END
GO

-- 4. Estados de Objetos
IF NOT EXISTS (SELECT 1 FROM dbo.estados)
BEGIN
    SET IDENTITY_INSERT dbo.estados ON;
    INSERT INTO dbo.estados (id, nombre) VALUES
        (1, N'perdido'),
        (2, N'encontrado'),
        (3, N'recuperado');
    SET IDENTITY_INSERT dbo.estados OFF;
END
GO

-- 5. Estados de Reclamación
IF NOT EXISTS (SELECT 1 FROM dbo.estados_reclamacion)
BEGIN
    SET IDENTITY_INSERT dbo.estados_reclamacion ON;
    INSERT INTO dbo.estados_reclamacion (id, nombre) VALUES
        (1, N'pendiente'),
        (2, N'aprobada'),
        (3, N'rechazada');
    SET IDENTITY_INSERT dbo.estados_reclamacion OFF;
END
GO
