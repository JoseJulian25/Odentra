/*
    Odentra - reinicio y carga de datos ficticios para demostracion (SQL Server).

    Antes de ejecutar:
    1. Aplica todas las migraciones pendientes, deten la aplicacion y haz un respaldo.
    2. Selecciona la base correcta y reemplaza @ExpectedDatabaseName.
    3. Ajusta @AdminEmail si Authentication:AdminEmail tiene otro valor.
    4. Cambia @ApplyReset a 1 solo despues de revisar el destino y el borrado.

    Borra todos los datos de las tablas de usuario excepto __EFMigrationsHistory,
    y conserva unicamente la cuenta Administrador indicada. No contiene ni genera
    contrasenas. Al iniciar de nuevo la aplicacion, IdentitySeeder crea roles,
    permisos y vincula esa cuenta al rol Administrador.

    No se crean filas en ConsultasAdjuntos porque sus archivos fisicos no se
    generan con SQL. Los archivos ya existentes en disco no se borran.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ExpectedDatabaseName sysname = N'odentra';
DECLARE @AdminEmail nvarchar(256) = N'admin@odentra.com';
DECLARE @ApplyReset bit = 0;

DECLARE @CantidadPacientes int = 35;
DECLARE @CantidadOdontologos int = 5;
DECLARE @CantidadCitas int = 180;
DECLARE @CantidadCitasFuturas int = 18;
DECLARE @CantidadTratamientos int = 12;

IF NULLIF(LTRIM(RTRIM(@ExpectedDatabaseName)), N'') IS NULL
BEGIN
    ;THROW 51000, N'Indica el nombre exacto de la base local en @ExpectedDatabaseName.', 1;
END;

IF DB_NAME() <> @ExpectedDatabaseName
BEGIN
    ;THROW 51001, N'La base seleccionada no coincide con @ExpectedDatabaseName. No se modifico ningun dato.', 1;
END;

IF @ApplyReset <> 1
BEGIN
    ;THROW 51002, N'Revisa el script y cambia @ApplyReset a 1 para autorizar el reinicio.', 1;
END;

IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Roles', N'U') IS NULL
   OR OBJECT_ID(N'dbo.AspNetUserRoles', N'U') IS NULL
BEGIN
    ;THROW 51003, N'No se encontraron las tablas de Identity esperadas para Odentra.', 1;
END;

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
BEGIN
    ;THROW 51005, N'No se encontro el historial de migraciones de EF Core.', 1;
END;

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.__EFMigrationsHistory
    WHERE MigrationId = N'20261129060555_AllowAdministratorOdontogramChanges'
)
BEGIN
    ;THROW 51006, N'Aplica primero las migraciones pendientes de Odentra antes de cargar los datos.', 1;
END;

DECLARE @AdminId nvarchar(450);

SELECT TOP (1) @AdminId = usuario.Id
FROM dbo.Usuarios AS usuario
WHERE usuario.NormalizedEmail = UPPER(@AdminEmail)
  AND EXISTS
  (
      SELECT 1
      FROM dbo.AspNetUserRoles AS usuarioRol
      INNER JOIN dbo.Roles AS rol ON rol.Id = usuarioRol.RoleId
      WHERE usuarioRol.UserId = usuario.Id
        AND rol.Name = N'Administrador'
  );

IF @AdminId IS NULL
BEGIN
    ;THROW 51004, N'No se encontro el Administrador configurado y asignado al rol Administrador. Ajusta @AdminEmail o revisa la base.', 1;
END;

IF OBJECT_ID(N'tempdb..#Numeros') IS NOT NULL DROP TABLE #Numeros;
IF OBJECT_ID(N'tempdb..#Pacientes') IS NOT NULL DROP TABLE #Pacientes;
IF OBJECT_ID(N'tempdb..#Odontologos') IS NOT NULL DROP TABLE #Odontologos;
IF OBJECT_ID(N'tempdb..#Historias') IS NOT NULL DROP TABLE #Historias;
IF OBJECT_ID(N'tempdb..#Piezas') IS NOT NULL DROP TABLE #Piezas;
IF OBJECT_ID(N'tempdb..#Tratamientos') IS NOT NULL DROP TABLE #Tratamientos;
IF OBJECT_ID(N'tempdb..#Citas') IS NOT NULL DROP TABLE #Citas;
IF OBJECT_ID(N'tempdb..#Consultas') IS NOT NULL DROP TABLE #Consultas;
IF OBJECT_ID(N'tempdb..#Realizados') IS NOT NULL DROP TABLE #Realizados;
IF OBJECT_ID(N'tempdb..#Planes') IS NOT NULL DROP TABLE #Planes;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Sql nvarchar(max);
    DECLARE @QualifiedTable nvarchar(517);

    SET @Sql = N'';
    SELECT @Sql = @Sql
        + N'ALTER TABLE ' + QUOTENAME(esquema.name) + N'.' + QUOTENAME(tabla.name)
        + N' NOCHECK CONSTRAINT ALL;'
    FROM sys.tables AS tabla
    INNER JOIN sys.schemas AS esquema ON esquema.schema_id = tabla.schema_id
    WHERE tabla.is_ms_shipped = 0
      AND tabla.name <> N'__EFMigrationsHistory';

    IF @Sql <> N'' EXEC sys.sp_executesql @Sql;

    SET @Sql = N'';
    SELECT @Sql = @Sql
        + CASE
            WHEN esquema.name = N'dbo' AND tabla.name = N'Usuarios'
                THEN N'DELETE FROM ' + QUOTENAME(esquema.name) + N'.' + QUOTENAME(tabla.name)
                    + N' WHERE [Id] <> @AdminId;'
            ELSE N'DELETE FROM ' + QUOTENAME(esquema.name) + N'.' + QUOTENAME(tabla.name) + N';'
          END
    FROM sys.tables AS tabla
    INNER JOIN sys.schemas AS esquema ON esquema.schema_id = tabla.schema_id
    WHERE tabla.is_ms_shipped = 0
      AND tabla.name <> N'__EFMigrationsHistory';

    IF @Sql <> N''
    BEGIN
        EXEC sys.sp_executesql @Sql, N'@AdminId nvarchar(450)', @AdminId = @AdminId;
    END;

    DECLARE identity_tables CURSOR LOCAL FAST_FORWARD FOR
        SELECT QUOTENAME(esquema.name) + N'.' + QUOTENAME(tabla.name)
        FROM sys.tables AS tabla
        INNER JOIN sys.schemas AS esquema ON esquema.schema_id = tabla.schema_id
        INNER JOIN sys.identity_columns AS identidad ON identidad.object_id = tabla.object_id
        WHERE tabla.is_ms_shipped = 0
          AND tabla.name <> N'__EFMigrationsHistory';

    OPEN identity_tables;
    FETCH NEXT FROM identity_tables INTO @QualifiedTable;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @Sql = N'DBCC CHECKIDENT (''' + REPLACE(@QualifiedTable, N'''', N'''''')
            + N''', RESEED, 0) WITH NO_INFOMSGS;';
        EXEC sys.sp_executesql @Sql;
        FETCH NEXT FROM identity_tables INTO @QualifiedTable;
    END;

    CLOSE identity_tables;
    DEALLOCATE identity_tables;

    SET @Sql = N'';
    SELECT @Sql = @Sql
        + N'ALTER TABLE ' + QUOTENAME(esquema.name) + N'.' + QUOTENAME(tabla.name)
        + N' WITH CHECK CHECK CONSTRAINT ALL;'
    FROM sys.tables AS tabla
    INNER JOIN sys.schemas AS esquema ON esquema.schema_id = tabla.schema_id
    WHERE tabla.is_ms_shipped = 0
      AND tabla.name <> N'__EFMigrationsHistory';

    IF @Sql <> N'' EXEC sys.sp_executesql @Sql;

    DECLARE @FechaBase date = CONVERT(date, SYSUTCDATETIME());

    ;WITH Serie AS
    (
        SELECT TOP (@CantidadCitas)
            CONVERT(int, ROW_NUMBER() OVER (ORDER BY a.object_id, b.object_id)) AS Numero
        FROM sys.all_objects AS a
        CROSS JOIN sys.all_objects AS b
    )
    SELECT Numero
    INTO #Numeros
    FROM Serie;

    CREATE UNIQUE CLUSTERED INDEX IX_Numeros ON #Numeros (Numero);

    DECLARE @Nombres TABLE (Orden int PRIMARY KEY, Valor nvarchar(40) NOT NULL);
    INSERT INTO @Nombres (Orden, Valor)
    VALUES
        (1, N'Ana'), (2, N'Carlos'), (3, N'Maria'), (4, N'Jose'),
        (5, N'Lucia'), (6, N'Luis'), (7, N'Elena'), (8, N'Miguel'),
        (9, N'Sofia'), (10, N'Javier'), (11, N'Camila'), (12, N'Rafael'),
        (13, N'Valeria'), (14, N'Andres'), (15, N'Paula'), (16, N'Daniel'),
        (17, N'Gabriela'), (18, N'Mateo'), (19, N'Isabel'), (20, N'Diego'),
        (21, N'Natalia'), (22, N'Fernando'), (23, N'Carla'), (24, N'Samuel'),
        (25, N'Andrea'), (26, N'Tomas'), (27, N'Daniela'), (28, N'Adrian'),
        (29, N'Rosa'), (30, N'Marcos'), (31, N'Irene'), (32, N'Sergio'),
        (33, N'Laura'), (34, N'Emilio'), (35, N'Noelia'), (36, N'Felipe'),
        (37, N'Patricia'), (38, N'Julian'), (39, N'Monica'), (40, N'Victor');

    DECLARE @Apellidos TABLE (Orden int PRIMARY KEY, Valor nvarchar(40) NOT NULL);
    INSERT INTO @Apellidos (Orden, Valor)
    VALUES
        (1, N'Garcia'), (2, N'Rodriguez'), (3, N'Martinez'), (4, N'Hernandez'),
        (5, N'Lopez'), (6, N'Perez'), (7, N'Sanchez'), (8, N'Ramirez'),
        (9, N'Torres'), (10, N'Flores'), (11, N'Rivera'), (12, N'Gomez'),
        (13, N'Diaz'), (14, N'Castillo'), (15, N'Vargas'), (16, N'Morales'),
        (17, N'Reyes'), (18, N'Cruz'), (19, N'Ortiz'), (20, N'Medina'),
        (21, N'Alvarez'), (22, N'Mendez'), (23, N'Herrera'), (24, N'Jimenez'),
        (25, N'Rojas'), (26, N'Santos'), (27, N'Vega'), (28, N'Cabrera'),
        (29, N'Ruiz'), (30, N'Moreno'), (31, N'Paredes'), (32, N'Castro'),
        (33, N'Romero'), (34, N'Valdez'), (35, N'Guerrero'), (36, N'Navarro'),
        (37, N'Acosta'), (38, N'Salazar'), (39, N'Peralta'), (40, N'Campos');

    DECLARE @Sectores TABLE (Orden int PRIMARY KEY, Valor nvarchar(50) NOT NULL);
    INSERT INTO @Sectores (Orden, Valor)
    VALUES
        (1, N'Gazcue'), (2, N'Naco'), (3, N'Los Prados'), (4, N'Bella Vista'),
        (5, N'Piantini'), (6, N'Arroyo Hondo'), (7, N'Ensanche Ozama'),
        (8, N'Alma Rosa'), (9, N'Villa Mella'), (10, N'San Isidro'),
        (11, N'Los Mina'), (12, N'Mirador Sur');

    DECLARE @Calles TABLE (Orden int PRIMARY KEY, Valor nvarchar(50) NOT NULL);
    INSERT INTO @Calles (Orden, Valor)
    VALUES
        (1, N'Calle Las Palmas'), (2, N'Calle El Parque'), (3, N'Calle Duarte'),
        (4, N'Calle Central'), (5, N'Calle Los Robles'), (6, N'Calle La Arboleda'),
        (7, N'Calle Primera'), (8, N'Calle El Sol'), (9, N'Calle San Rafael'),
        (10, N'Calle Los Laureles'), (11, N'Calle Principal'), (12, N'Calle La Paz');

    INSERT INTO dbo.InformacionClinica
        (NombreComercial, Rnc, Eslogan, Telefono, Correo, Horario, Direccion, FechaActualizacion)
    VALUES
        (N'Centro Odontologico Odentra', NULL, N'Cuidamos tu salud y tu sonrisa',
         N'809-555-0197', N'contacto@odentra.example.com',
         N'Lunes a viernes, 08:00 a 18:00; sabados, 08:00 a 13:00',
         N'Av. de la Salud 120, Santo Domingo',
         SYSUTCDATETIME());

    INSERT INTO dbo.Pacientes
        (Identificacion, Nombres, Apellidos, FechaNacimiento, Sexo, TipoSangre,
         Telefono, Correo, Direccion, ContactoEmergenciaNombre,
         ContactoEmergenciaTelefono, ContactoEmergenciaRelacion, Estado, FechaRegistro)
    SELECT
        CONCAT(N'CLI-26-', RIGHT(N'0000' + CONVERT(nvarchar(10), numeros.Numero), 4)),
        nombres.Valor,
        apellidos.Valor,
        DATEADD(YEAR, -(19 + ((numeros.Numero * 7) % 54)), @FechaBase),
        CASE WHEN numeros.Numero % 2 = 0 THEN N'Femenino' ELSE N'Masculino' END,
        CASE numeros.Numero % 8
            WHEN 0 THEN N'O+'
            WHEN 1 THEN N'A+'
            WHEN 2 THEN N'B+'
            WHEN 3 THEN N'AB+'
            WHEN 4 THEN N'O-'
            WHEN 5 THEN N'A-'
            WHEN 6 THEN N'B-'
            ELSE N'AB-'
        END,
        CONCAT(N'809-555-01', RIGHT(N'00' + CONVERT(nvarchar(10), 100 + numeros.Numero), 2)),
        CONCAT(LOWER(nombres.Valor), N'.', LOWER(apellidos.Valor),
            RIGHT(N'000' + CONVERT(nvarchar(10), numeros.Numero), 3), N'@example.com'),
        CONCAT(calle.Valor, N' ', 80 + numeros.Numero * 3, N', ', sector.Valor, N', Santo Domingo'),
        CONCAT(contactoNombre.Valor, N' ', contactoApellido.Valor),
        CONCAT(N'809-555-01', RIGHT(N'00' + CONVERT(nvarchar(10), 150 + numeros.Numero), 2)),
        CASE numeros.Numero % 5
            WHEN 0 THEN N'Madre'
            WHEN 1 THEN N'Padre'
            WHEN 2 THEN N'Pareja'
            WHEN 3 THEN N'Hermano'
            ELSE N'Hija'
        END,
        CASE WHEN numeros.Numero % 19 = 0 THEN N'Inactivo' ELSE N'Activo' END,
        DATEADD(DAY, -((numeros.Numero * 13) % 540), SYSUTCDATETIME())
    FROM #Numeros AS numeros
    INNER JOIN @Nombres AS nombres ON nombres.Orden = numeros.Numero
    INNER JOIN @Apellidos AS apellidos ON apellidos.Orden = ((numeros.Numero * 13 - 1) % 40) + 1
    INNER JOIN @Nombres AS contactoNombre ON contactoNombre.Orden = ((numeros.Numero + 16) % 40) + 1
    INNER JOIN @Apellidos AS contactoApellido ON contactoApellido.Orden = ((numeros.Numero + 22) % 40) + 1
    INNER JOIN @Sectores AS sector ON sector.Orden = ((numeros.Numero - 1) % 12) + 1
    INNER JOIN @Calles AS calle ON calle.Orden = ((numeros.Numero * 5 - 1) % 12) + 1
    WHERE numeros.Numero <= @CantidadPacientes;

    SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS Orden
    INTO #Pacientes
    FROM dbo.Pacientes;

    CREATE UNIQUE CLUSTERED INDEX IX_Pacientes_Orden ON #Pacientes (Orden);

    INSERT INTO dbo.Odontologos
        (Nombres, Apellidos, NumeroLicencia, Especialidad, Telefono, Correo, Estado, FechaRegistro, UsuarioId)
    SELECT
        nombres.Valor,
        apellidos.Valor,
        CONCAT(N'OD-26-', RIGHT(N'0000' + CONVERT(nvarchar(10), 740 + numeros.Numero), 4)),
        CASE (numeros.Numero - 1) % 5
            WHEN 0 THEN N'Odontologia general'
            WHEN 1 THEN N'Endodoncia'
            WHEN 2 THEN N'Ortodoncia'
            WHEN 3 THEN N'Periodoncia'
            ELSE N'Odontopediatria'
        END,
        CONCAT(N'809-555-01', RIGHT(N'00' + CONVERT(nvarchar(10), 190 + numeros.Numero), 2)),
        CONCAT(N'consulta.', LOWER(nombres.Valor), N'.', LOWER(apellidos.Valor), N'@example.com'),
        N'Activo',
        DATEADD(DAY, -((numeros.Numero * 37) % 540), SYSUTCDATETIME()),
        NULL
    FROM #Numeros AS numeros
    INNER JOIN @Nombres AS nombres ON nombres.Orden = ((numeros.Numero + 4) % 40) + 1
    INNER JOIN @Apellidos AS apellidos ON apellidos.Orden = ((numeros.Numero + 8) % 40) + 1
    WHERE numeros.Numero <= @CantidadOdontologos;

    SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS Orden
    INTO #Odontologos
    FROM dbo.Odontologos;

    CREATE UNIQUE CLUSTERED INDEX IX_Odontologos_Orden ON #Odontologos (Orden);

    ;WITH Cuadrantes AS
    (
        SELECT valor.Numero
        FROM (VALUES (1), (2), (3), (4)) AS valor(Numero)
    ),
    Posiciones AS
    (
        SELECT valor.Numero
        FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8)) AS valor(Numero)
    )
    INSERT INTO dbo.PiezasDentales (NumeroFDI, Nombre)
    SELECT
        CONCAT(cuadrante.Numero, posicion.Numero),
        CONCAT(N'Pieza dental FDI ', cuadrante.Numero, posicion.Numero)
    FROM Cuadrantes AS cuadrante
    CROSS JOIN Posiciones AS posicion;

    SELECT Id, NumeroFDI, ROW_NUMBER() OVER (ORDER BY CONVERT(int, NumeroFDI)) AS Orden
    INTO #Piezas
    FROM dbo.PiezasDentales;

    CREATE UNIQUE CLUSTERED INDEX IX_Piezas_Orden ON #Piezas (Orden);

    INSERT INTO dbo.Tratamientos (Nombre, Descripcion, PrecioBase, Estado)
    VALUES
        (N'Consulta de evaluacion', N'Evaluacion inicial, diagnostico y propuesta de tratamiento.', 1200.00, N'Activo'),
        (N'Limpieza dental', N'Profilaxis y eliminacion de placa y calculo supragingival.', 1800.00, N'Activo'),
        (N'Restauracion con resina', N'Restauracion directa de una pieza dental con resina compuesta.', 2500.00, N'Activo'),
        (N'Extraccion simple', N'Exodoncia de pieza erupcionada sin complicaciones.', 3000.00, N'Activo'),
        (N'Endodoncia', N'Tratamiento endodontico de una pieza dental.', 8500.00, N'Activo'),
        (N'Blanqueamiento dental', N'Procedimiento cosmetico de aclaramiento dental.', 6500.00, N'Activo'),
        (N'Sellado dental', N'Sellado preventivo de fosas y fisuras.', 1500.00, N'Activo'),
        (N'Corona dental', N'Rehabilitacion de una pieza mediante corona protetica.', 12000.00, N'Activo'),
        (N'Protesis removible', N'Dispositivo removible para reposicion de piezas ausentes.', 14000.00, N'Activo'),
        (N'Fluorizacion', N'Aplicacion topica de fluor como medida preventiva.', 1000.00, N'Activo'),
        (N'Tratamiento periodontal', N'Terapia periodontal no quirurgica y control de tejidos.', 5000.00, N'Activo'),
        (N'Radiografia dental', N'Estudio radiografico intraoral.', 900.00, N'Activo');

    SELECT Id, Nombre, PrecioBase, ROW_NUMBER() OVER (ORDER BY Id) AS Orden
    INTO #Tratamientos
    FROM dbo.Tratamientos;

    CREATE UNIQUE CLUSTERED INDEX IX_Tratamientos_Orden ON #Tratamientos (Orden);

    INSERT INTO dbo.HistoriasClinicas
        (PacienteId, Alergias, Enfermedades, Medicamentos, AntecedentesMedicos,
         AntecedentesOdontologicos, Habitos, Observaciones, FechaCreacion, FechaModificacion)
    SELECT
        paciente.Id,
        CASE (paciente.Orden - 1) % 8
            WHEN 0 THEN N'No refiere alergias conocidas.'
            WHEN 1 THEN N'Penicilina; refiere erupcion cutanea.'
            WHEN 2 THEN N'Latex; refiere irritacion por contacto.'
            WHEN 3 THEN N'Ibuprofeno; refiere intolerancia gastrointestinal.'
            WHEN 4 THEN N'Polen estacional.'
            WHEN 5 THEN N'Clorhexidina; refiere irritacion local.'
            WHEN 6 THEN N'No refiere alergias conocidas.'
            ELSE N'Sin alergias registradas.'
        END,
        CASE (paciente.Orden - 1) % 8
            WHEN 0 THEN N'Sin enfermedades cronicas referidas.'
            WHEN 1 THEN N'Antecedente de hipertension arterial; seguimiento periodico.'
            WHEN 2 THEN N'Asma leve referida; sin sintomas durante la consulta.'
            WHEN 3 THEN N'Diabetes tipo 2 referida; control medico regular.'
            WHEN 4 THEN N'Antecedente de reflujo gastroesofagico.'
            WHEN 5 THEN N'Sin antecedentes medicos relevantes referidos.'
            WHEN 6 THEN N'Rinitis alergica estacional.'
            ELSE N'Antecedente de migrana; seguimiento por su medico.'
        END,
        CASE (paciente.Orden - 1) % 8
            WHEN 1 THEN N'Antihipertensivo de uso habitual, segun refiere.'
            WHEN 2 THEN N'Inhalador de rescate, segun refiere.'
            WHEN 3 THEN N'Metformina, segun refiere.'
            WHEN 4 THEN N'Antiacido de uso ocasional, segun refiere.'
            WHEN 6 THEN N'Antihistaminico estacional, segun refiere.'
            WHEN 7 THEN N'Medicacion para migrana, segun refiere.'
            ELSE NULL
        END,
        CASE paciente.Orden % 5
            WHEN 0 THEN N'Antecedente familiar de enfermedad periodontal.'
            WHEN 1 THEN N'Niega antecedentes familiares de relevancia.'
            WHEN 2 THEN N'Antecedente familiar de diabetes.'
            WHEN 3 THEN N'Antecedente familiar de enfermedad cardiovascular.'
            ELSE N'Antecedentes familiares no especificados.'
        END,
        CASE paciente.Orden % 6
            WHEN 0 THEN N'Refiere restauracion previa en molar inferior.'
            WHEN 1 THEN N'Antecedente de extraccion de tercer molar.'
            WHEN 2 THEN N'Control odontologico irregular durante los ultimos anos.'
            WHEN 3 THEN N'Ha recibido profilaxis en el ultimo ano.'
            WHEN 4 THEN N'Niega tratamientos odontologicos previos.'
            ELSE N'Refiere sensibilidad dental ocasional.'
        END,
        CASE paciente.Orden % 5
            WHEN 0 THEN N'Cepillado dos veces al dia; uso ocasional de hilo dental.'
            WHEN 1 THEN N'Cepillado despues de las comidas principales.'
            WHEN 2 THEN N'Refiere bruxismo nocturno.'
            WHEN 3 THEN N'Consume bebidas azucaradas varias veces por semana.'
            ELSE N'Usa hilo dental con regularidad.'
        END,
        CASE paciente.Orden % 4
            WHEN 0 THEN N'Prefiere citas en horario matutino.'
            WHEN 1 THEN N'Solicita aviso telefonico antes de la proxima cita.'
            WHEN 2 THEN N'Sin observaciones adicionales.'
            ELSE N'Prefiere atencion en horario de la tarde.'
        END,
        DATEADD(DAY, -((paciente.Orden * 13) % 540), SYSUTCDATETIME()),
        NULL
    FROM #Pacientes AS paciente;

    SELECT Id, PacienteId
    INTO #Historias
    FROM dbo.HistoriasClinicas;

    CREATE UNIQUE CLUSTERED INDEX IX_Historias_Paciente ON #Historias (PacienteId);

    ;WITH CitasPreparadas AS
    (
        SELECT
            numeros.Numero,
            paciente.Id AS PacienteId,
            odontologo.Id AS OdontologoId,
            CASE
                WHEN numeros.Numero > @CantidadCitas - @CantidadCitasFuturas
                    THEN DATEADD(DAY, numeros.Numero - (@CantidadCitas - @CantidadCitasFuturas), @FechaBase)
                ELSE DATEADD
                (
                    DAY,
                    -(((numeros.Numero - 1) * 540) / (@CantidadCitas - @CantidadCitasFuturas - 1)),
                    @FechaBase
                )
            END AS Fecha,
            CONVERT(time(0), DATEADD(MINUTE, ((numeros.Numero - 1) % 18) * 30, CONVERT(time(0), '08:00:00'))) AS HoraInicio,
            CASE numeros.Numero % 8
                WHEN 0 THEN N'Control preventivo y limpieza.'
                WHEN 1 THEN N'Dolor al masticar en pieza ' + pieza.NumeroFDI + N'.'
                WHEN 2 THEN N'Sensibilidad al frio en zona posterior.'
                WHEN 3 THEN N'Revision de restauracion reciente.'
                WHEN 4 THEN N'Sangrado durante el cepillado.'
                WHEN 5 THEN N'Valoracion de molestia en pieza ' + pieza.NumeroFDI + N'.'
                WHEN 6 THEN N'Seguimiento de tratamiento.'
                ELSE N'Consulta de evaluacion general.'
            END AS Motivo,
            CASE
                WHEN numeros.Numero > @CantidadCitas - @CantidadCitasFuturas
                    THEN CASE WHEN numeros.Numero % 2 = 0 THEN N'Programada' ELSE N'Confirmada' END
                WHEN numeros.Numero % 20 < 16 THEN N'Atendida'
                WHEN numeros.Numero % 20 < 18 THEN N'Cancelada'
                ELSE N'NoAsistio'
            END AS Estado
        FROM #Numeros AS numeros
        INNER JOIN #Pacientes AS paciente
            ON paciente.Orden = ((numeros.Numero - 1) % @CantidadPacientes) + 1
        INNER JOIN #Odontologos AS odontologo
            ON odontologo.Orden = ((numeros.Numero - 1) % @CantidadOdontologos) + 1
        INNER JOIN #Piezas AS pieza
            ON pieza.Orden = ((numeros.Numero - 1) % 32) + 1
        WHERE numeros.Numero <= @CantidadCitas
    )
    INSERT INTO dbo.Citas
        (PacienteId, OdontologoId, Fecha, HoraInicio, HoraFin, Motivo, Observaciones,
         Estado, FechaCreacion, FechaModificacion)
    SELECT
        cita.PacienteId,
        cita.OdontologoId,
        cita.Fecha,
        cita.HoraInicio,
        DATEADD(MINUTE, 30, cita.HoraInicio),
        cita.Motivo,
        CASE cita.Numero % 6
            WHEN 0 THEN N'Paciente solicita confirmacion por telefono.'
            WHEN 1 THEN N'Refiere molestia intermitente desde hace varios dias.'
            WHEN 2 THEN N'Acude a control segun lo indicado en la visita anterior.'
            WHEN 3 THEN N'Primera visita en la clinica.'
            WHEN 4 THEN N'Prefiere horario de la tarde.'
            ELSE N'Se confirma disponibilidad antes de la cita.'
        END,
        cita.Estado,
        DATEADD
        (
            DAY,
            CASE
                WHEN cita.Numero > @CantidadCitas - @CantidadCitasFuturas THEN -7
                ELSE -(1 + cita.Numero % 21)
            END,
            DATEADD
            (
                MINUTE,
                DATEDIFF(MINUTE, CONVERT(time(0), '00:00:00'), cita.HoraInicio),
                CONVERT(datetime2, cita.Fecha)
            )
        ),
        NULL
    FROM CitasPreparadas AS cita;

    SELECT
        Id,
        ROW_NUMBER() OVER (ORDER BY Id) AS Orden,
        PacienteId,
        OdontologoId,
        Fecha,
        HoraInicio,
        Motivo,
        Estado
    INTO #Citas
    FROM dbo.Citas;

    CREATE UNIQUE CLUSTERED INDEX IX_Citas_Orden ON #Citas (Orden);

    INSERT INTO dbo.ConsultasClinicas
        (PacienteId, OdontologoId, CitaId, HistoriaClinicaId, Fecha, Motivo,
         Observaciones, Diagnostico, PlanTratamiento, NoRequiereTratamiento, Estado)
    SELECT
        cita.PacienteId,
        cita.OdontologoId,
        cita.Id,
        historia.Id,
        DATEADD
        (
            MINUTE,
            DATEDIFF(MINUTE, CONVERT(time(0), '00:00:00'), cita.HoraInicio),
            CONVERT(datetime2, cita.Fecha)
        ),
        cita.Motivo,
        CASE cita.Orden % 6
            WHEN 0 THEN N'Niega dolor espontaneo. Se revisan tecnicas de higiene oral.'
            WHEN 1 THEN N'Refiere sensibilidad al frio; se recomienda registrar su evolucion.'
            WHEN 2 THEN N'Se observa placa en zona posterior y sangrado leve al sondaje.'
            WHEN 3 THEN N'La restauracion se encuentra estable. Sin molestias actuales.'
            WHEN 4 THEN N'Consulta por dolor localizado al masticar desde hace una semana.'
            ELSE N'Acude a control. Refiere mejoria desde la visita anterior.'
        END,
        CASE cita.Orden % 8
            WHEN 0 THEN N'Caries oclusal en pieza ' + pieza.NumeroFDI + N'.'
            WHEN 1 THEN N'Gingivitis marginal leve; mayor acumulo en sector posterior.'
            WHEN 2 THEN N'Sensibilidad dentinaria localizada en pieza ' + pieza.NumeroFDI + N'.'
            WHEN 3 THEN N'Restauracion desadaptada en pieza ' + pieza.NumeroFDI + N'.'
            WHEN 4 THEN N'Sin lesiones activas visibles en la evaluacion.'
            WHEN 5 THEN N'Fractura limitada de esmalte en pieza ' + pieza.NumeroFDI + N'.'
            WHEN 6 THEN N'Control de cicatrizacion posterior a extraccion.'
            ELSE N'Sarro supragingival y placa bacteriana generalizada.'
        END,
        CASE
            WHEN cita.Orden % 12 = 0 THEN N'Control preventivo en seis meses; mantener higiene oral.'
            WHEN cita.Orden % 4 = 0 THEN N'Realizar restauracion y revisar respuesta en el siguiente control.'
            WHEN cita.Orden % 4 = 1 THEN N'Profilaxis y reevaluacion periodontal en tres meses.'
            WHEN cita.Orden % 4 = 2 THEN N'Valorar tratamiento de la pieza afectada y programar seguimiento.'
            ELSE N'Continuar controles periodicos y reforzar higiene interdental.'
        END,
        CASE WHEN cita.Orden % 12 = 0 THEN 1 ELSE 0 END,
        N'Cerrada'
    FROM #Citas AS cita
    INNER JOIN #Historias AS historia ON historia.PacienteId = cita.PacienteId
    INNER JOIN #Piezas AS pieza ON pieza.Orden = ((cita.Orden - 1) % 32) + 1
    WHERE cita.Estado = N'Atendida';

    SELECT
        Id,
        ROW_NUMBER() OVER (ORDER BY Id) AS Orden,
        PacienteId,
        OdontologoId,
        Fecha,
        NoRequiereTratamiento
    INTO #Consultas
    FROM dbo.ConsultasClinicas;

    CREATE UNIQUE CLUSTERED INDEX IX_Consultas_Orden ON #Consultas (Orden);

    DECLARE @CantidadConsultas int;
    SELECT @CantidadConsultas = COUNT(*) FROM #Consultas;

    IF @CantidadConsultas = 0
    BEGIN
        ;THROW 51007, N'No se generaron consultas atendidas; se cancela la carga para conservar la integridad del reinicio.', 1;
    END;

    INSERT INTO dbo.RegistrosOdontograma
        (PacienteId, PiezaDentalId, Estado, Observaciones, FechaModificacion, OdontologoId)
    SELECT
        paciente.Id,
        pieza.Id,
        CASE
            WHEN (paciente.Orden + pieza.Orden) % 31 = 0 THEN N'Caries'
            WHEN (paciente.Orden + pieza.Orden) % 29 = 0 THEN N'Restauracion'
            WHEN (paciente.Orden + pieza.Orden) % 43 = 0 THEN N'Ausente'
            WHEN (paciente.Orden + pieza.Orden) % 47 = 0 THEN N'Fracturado'
            WHEN (paciente.Orden + pieza.Orden) % 37 = 0 THEN N'TratamientoRealizado'
            ELSE N'Sano'
        END,
        CASE
            WHEN (paciente.Orden + pieza.Orden) % 31 = 0 THEN N'Lesion oclusal registrada durante la evaluacion.'
            WHEN (paciente.Orden + pieza.Orden) % 29 = 0 THEN N'Restauracion presente; revisar en control.'
            WHEN (paciente.Orden + pieza.Orden) % 43 = 0 THEN N'Pieza ausente segun antecedente clinico.'
            WHEN (paciente.Orden + pieza.Orden) % 47 = 0 THEN N'Fractura observada en la superficie dental.'
            WHEN (paciente.Orden + pieza.Orden) % 37 = 0 THEN N'Tratamiento registrado en visita previa.'
            WHEN paciente.Orden % 3 = 0 THEN N'Sin hallazgos relevantes en la ultima revision.'
            ELSE N'Superficie dental sin alteraciones registradas.'
        END,
        DATEADD(DAY, -((paciente.Orden * 13 + pieza.Orden * 7) % 540), SYSUTCDATETIME()),
        odontologo.Id
    FROM #Pacientes AS paciente
    CROSS JOIN #Piezas AS pieza
    INNER JOIN #Odontologos AS odontologo
        ON odontologo.Orden = ((paciente.Orden + pieza.Orden - 2) % @CantidadOdontologos) + 1;

    INSERT INTO dbo.HistorialOdontograma
        (PacienteId, PiezaDentalId, EstadoAnterior, EstadoNuevo, Observaciones,
         OdontologoId, ConsultaId, Fecha)
    SELECT
        consulta.PacienteId,
        pieza.Id,
        CASE consulta.Orden % 5
            WHEN 0 THEN N'Sano'
            WHEN 1 THEN N'Caries'
            WHEN 2 THEN N'Fracturado'
            WHEN 3 THEN N'Sano'
            ELSE N'Restauracion'
        END,
        CASE consulta.Orden % 5
            WHEN 0 THEN N'Caries'
            WHEN 1 THEN N'Restauracion'
            WHEN 2 THEN N'TratamientoRealizado'
            WHEN 3 THEN N'Ausente'
            ELSE N'Fracturado'
        END,
        CASE consulta.Orden % 6
            WHEN 0 THEN N'Se actualiza el estado despues de la evaluacion clinica.'
            WHEN 1 THEN N'Se registra el hallazgo observado durante la consulta.'
            WHEN 2 THEN N'Cambio documentado en el control odontologico.'
            WHEN 3 THEN N'Estado actualizado tras finalizar el procedimiento.'
            WHEN 4 THEN N'Revision comparativa con la visita anterior.'
            ELSE N'Nueva observacion incorporada al odontograma.'
        END,
        consulta.OdontologoId,
        consulta.Id,
        DATEADD(MINUTE, 20, consulta.Fecha)
    FROM #Consultas AS consulta
    INNER JOIN #Piezas AS pieza ON pieza.Orden = ((consulta.Orden - 1) % 32) + 1;

    INSERT INTO dbo.TratamientosRealizados
        (PacienteId, TratamientoId, OdontologoId, PiezaDentalId, ConsultaId,
         Fecha, Precio, Estado, Observaciones)
    SELECT
        consulta.PacienteId,
        tratamiento.Id,
        consulta.OdontologoId,
        pieza.Id,
        consulta.Id,
        DATEADD(DAY, consulta.Orden % 7, consulta.Fecha),
        ROUND(tratamiento.PrecioBase * (1.0 + (consulta.Orden % 5) * 0.025), 2),
        CASE WHEN consulta.Orden % 5 = 0 THEN N'EnProceso' ELSE N'Completado' END,
        CASE consulta.Orden % 6
            WHEN 0 THEN N'Procedimiento completado sin incidencias.'
            WHEN 1 THEN N'Paciente tolera adecuadamente el procedimiento.'
            WHEN 2 THEN N'Se indican cuidados posteriores y control.'
            WHEN 3 THEN N'Se realiza procedimiento en una sesion.'
            WHEN 4 THEN N'Queda pendiente completar la siguiente etapa.'
            ELSE N'Resultado revisado y documentado en el expediente.'
        END
    FROM #Consultas AS consulta
    INNER JOIN #Tratamientos AS tratamiento
        ON tratamiento.Orden = ((consulta.Orden - 1) % @CantidadTratamientos) + 1
    INNER JOIN #Piezas AS pieza
        ON pieza.Orden = ((consulta.Orden * 3 - 1) % 32) + 1
    WHERE consulta.NoRequiereTratamiento = 0
      AND consulta.Orden % 4 <> 0;

    SELECT
        Id,
        ROW_NUMBER() OVER (ORDER BY Id) AS Orden,
        Fecha,
        Precio,
        Estado
    INTO #Realizados
    FROM dbo.TratamientosRealizados;

    CREATE UNIQUE CLUSTERED INDEX IX_Realizados_Orden ON #Realizados (Orden);

    INSERT INTO dbo.PlanesTratamiento
        (PacienteId, ConsultaId, OdontologoId, Fecha, Estado, Observaciones,
         FechaCreacion, FechaModificacion)
    SELECT
        consulta.PacienteId,
        consulta.Id,
        consulta.OdontologoId,
        consulta.Fecha,
        CASE consulta.Orden % 3
            WHEN 0 THEN N'EnEjecucion'
            WHEN 1 THEN N'Aprobado'
            ELSE N'Borrador'
        END,
        CASE consulta.Orden % 5
            WHEN 0 THEN N'Plan acordado con el paciente durante la consulta.'
            WHEN 1 THEN N'Priorizar la pieza con mayor sensibilidad.'
            WHEN 2 THEN N'Plan sujeto a confirmacion en la proxima visita.'
            WHEN 3 THEN N'Tratamiento distribuido en varias sesiones.'
            ELSE N'Iniciar con el procedimiento de mayor prioridad clinica.'
        END,
        consulta.Fecha,
        NULL
    FROM #Consultas AS consulta
    WHERE consulta.NoRequiereTratamiento = 0
      AND consulta.Orden % 2 = 0;

    SELECT
        Id,
        ROW_NUMBER() OVER (ORDER BY Id) AS Orden,
        Estado
    INTO #Planes
    FROM dbo.PlanesTratamiento;

    CREATE UNIQUE CLUSTERED INDEX IX_Planes_Orden ON #Planes (Orden);

    INSERT INTO dbo.PlanesTratamientoItems
        (PlanTratamientoId, TratamientoId, PiezaDentalId, Precio, Sesiones,
         Estado, Observaciones, TratamientoRealizadoId)
    SELECT
        planActual.Id,
        tratamiento.Id,
        pieza.Id,
        tratamiento.PrecioBase,
        1 + elemento.Orden,
        CASE
            WHEN planActual.Estado = N'EnEjecucion' AND elemento.Orden = 1 THEN N'EnProceso'
            ELSE N'Pendiente'
        END,
        CASE elemento.Orden
            WHEN 1 THEN N'Realizar primero y revisar respuesta en el control.'
            WHEN 2 THEN N'Programar en una sesion posterior.'
            ELSE N'Reevaluar necesidad al completar la etapa anterior.'
        END,
        NULL
    FROM #Planes AS planActual
    CROSS JOIN (VALUES (1), (2), (3)) AS elemento(Orden)
    INNER JOIN #Tratamientos AS tratamiento
        ON tratamiento.Orden = ((planActual.Orden + elemento.Orden - 2) % @CantidadTratamientos) + 1
    INNER JOIN #Piezas AS pieza
        ON pieza.Orden = ((planActual.Orden + elemento.Orden - 2) % 32) + 1;

    INSERT INTO dbo.Pagos
        (TratamientoRealizadoId, Fecha, Monto, MetodoPago, Observaciones, UsuarioId)
    SELECT
        realizado.Id,
        DATEADD(DAY, 1 + (realizado.Orden % 14), realizado.Fecha),
        CASE
            WHEN realizado.Estado = N'Completado' THEN realizado.Precio
            ELSE ROUND(realizado.Precio * 0.50, 2)
        END,
        CASE realizado.Orden % 3
            WHEN 0 THEN N'Efectivo'
            WHEN 1 THEN N'Tarjeta'
            ELSE N'Transferencia'
        END,
        CASE
            WHEN realizado.Estado = N'Completado' AND realizado.Orden % 4 = 0
                THEN N'Pago completo al finalizar el tratamiento.'
            WHEN realizado.Estado = N'Completado'
                THEN N'Pago recibido en recepcion.'
            ELSE N'Abono inicial; saldo pendiente para la proxima visita.'
        END,
        @AdminId
    FROM #Realizados AS realizado;

    INSERT INTO dbo.ConsultasAddendas (ConsultaClinicaId, Texto, Fecha, UsuarioId)
    SELECT
        consulta.Id,
        CASE consulta.Id % 5
            WHEN 0 THEN N'El paciente informa mejoria desde la consulta anterior.'
            WHEN 1 THEN N'Se aclara el plan de seguimiento y sus proximas etapas.'
            WHEN 2 THEN N'Se actualiza la observacion sobre sensibilidad dental.'
            WHEN 3 THEN N'El paciente solicita reprogramar el control.'
            ELSE N'Se incorpora informacion complementaria a la nota clinica.'
        END,
        DATEADD(DAY, 1, consulta.Fecha),
        @AdminId
    FROM dbo.ConsultasClinicas AS consulta
    WHERE consulta.Id % 12 = 0;

    INSERT INTO dbo.RegistrosAuditoria
        (UsuarioId, FechaHora, Accion, Modulo, Entidad, EntidadId,
         Descripcion, DireccionIp, AgenteUsuario)
    SELECT
        @AdminId,
        DATEADD(DAY, -(((numeros.Numero - 1) * 540) / (@CantidadCitas - 1)), SYSUTCDATETIME()),
        CASE numeros.Numero % 5
            WHEN 0 THEN N'Crear'
            WHEN 1 THEN N'Editar'
            WHEN 2 THEN N'Consultar'
            WHEN 3 THEN N'Atender'
            ELSE N'Cerrar'
        END,
        CASE numeros.Numero % 3
            WHEN 0 THEN N'Pacientes'
            WHEN 1 THEN N'Citas'
            ELSE N'HistoriaClinica'
        END,
        CASE numeros.Numero % 3
            WHEN 0 THEN N'Paciente'
            WHEN 1 THEN N'Cita'
            ELSE N'ConsultaClinica'
        END,
        CASE numeros.Numero % 3
            WHEN 0 THEN paciente.Id
            WHEN 1 THEN cita.Id
            ELSE consulta.Id
        END,
        CASE numeros.Numero % 3
            WHEN 0 THEN CASE numeros.Numero % 4
                WHEN 0 THEN N'Se actualizan los datos de contacto del paciente.'
                WHEN 1 THEN N'Se registra una nueva visita en el expediente.'
                WHEN 2 THEN N'Se consulta la informacion general del paciente.'
                ELSE N'Se revisan los antecedentes antes de la cita.'
            END
            WHEN 1 THEN CASE numeros.Numero % 4
                WHEN 0 THEN N'Se agenda una cita de seguimiento.'
                WHEN 1 THEN N'Se confirma el horario con el paciente.'
                WHEN 2 THEN N'Se modifica la hora de la cita.'
                ELSE N'Se registra la atencion de la cita.'
            END
            ELSE CASE numeros.Numero % 4
                WHEN 0 THEN N'Se guarda la nota de evolucion de la consulta.'
                WHEN 1 THEN N'Se actualiza el diagnostico del expediente.'
                WHEN 2 THEN N'Se revisa el plan de tratamiento.'
                ELSE N'Se cierra la consulta clinica.'
            END
        END,
        CONCAT(N'192.0.2.', 10 + (numeros.Numero % 200)),
        CASE numeros.Numero % 3
            WHEN 0 THEN N'Mozilla/5.0 (Windows NT 10.0; Win64; x64)'
            WHEN 1 THEN N'Mozilla/5.0 (Macintosh; Intel Mac OS X)'
            ELSE N'Mozilla/5.0 (X11; Linux x86_64)'
        END
    FROM #Numeros AS numeros
    INNER JOIN #Pacientes AS paciente
        ON paciente.Orden = ((numeros.Numero - 1) % @CantidadPacientes) + 1
    INNER JOIN #Citas AS cita
        ON cita.Orden = ((numeros.Numero - 1) % @CantidadCitas) + 1
    INNER JOIN #Consultas AS consulta
        ON consulta.Orden = ((numeros.Numero - 1) % @CantidadConsultas) + 1;

    DROP TABLE #Planes;
    DROP TABLE #Realizados;
    DROP TABLE #Consultas;
    DROP TABLE #Citas;
    DROP TABLE #Tratamientos;
    DROP TABLE #Piezas;
    DROP TABLE #Historias;
    DROP TABLE #Odontologos;
    DROP TABLE #Pacientes;
    DROP TABLE #Numeros;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT N'Pacientes' AS Tabla, COUNT_BIG(*) AS Registros FROM dbo.Pacientes
UNION ALL SELECT N'Odontologos', COUNT_BIG(*) FROM dbo.Odontologos
UNION ALL SELECT N'PiezasDentales', COUNT_BIG(*) FROM dbo.PiezasDentales
UNION ALL SELECT N'Tratamientos', COUNT_BIG(*) FROM dbo.Tratamientos
UNION ALL SELECT N'HistoriasClinicas', COUNT_BIG(*) FROM dbo.HistoriasClinicas
UNION ALL SELECT N'InformacionClinica', COUNT_BIG(*) FROM dbo.InformacionClinica
UNION ALL SELECT N'Citas', COUNT_BIG(*) FROM dbo.Citas
UNION ALL SELECT N'ConsultasClinicas', COUNT_BIG(*) FROM dbo.ConsultasClinicas
UNION ALL SELECT N'RegistrosOdontograma', COUNT_BIG(*) FROM dbo.RegistrosOdontograma
UNION ALL SELECT N'HistorialOdontograma', COUNT_BIG(*) FROM dbo.HistorialOdontograma
UNION ALL SELECT N'TratamientosRealizados', COUNT_BIG(*) FROM dbo.TratamientosRealizados
UNION ALL SELECT N'PlanesTratamiento', COUNT_BIG(*) FROM dbo.PlanesTratamiento
UNION ALL SELECT N'PlanesTratamientoItems', COUNT_BIG(*) FROM dbo.PlanesTratamientoItems
UNION ALL SELECT N'Pagos', COUNT_BIG(*) FROM dbo.Pagos
UNION ALL SELECT N'ConsultasAddendas', COUNT_BIG(*) FROM dbo.ConsultasAddendas
UNION ALL SELECT N'RegistrosAuditoria', COUNT_BIG(*) FROM dbo.RegistrosAuditoria;
