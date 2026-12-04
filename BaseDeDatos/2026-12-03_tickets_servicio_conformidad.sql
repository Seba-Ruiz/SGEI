/*
    SGEI - Tickets: servicio y solicitante, conformidad de servicio con firma, y fin del estado "Bloqueado".
    Se puede correr más de una vez: solo hace lo que falta.

    servicio:            servicios del hospital que piden las tareas (ABM en Gestión). Si está vacía se carga con
                         los nombres de las ubicaciones de computadoras activas.
    ticket.solicitante:  quién pide la tarea (texto libre).
    ticket.id_servicio:  servicio que pide la tarea.
    ticket.requiere_conformidad: si está en 1, el ticket solo pasa a Terminado con la conformidad firmada.
    ticket_conformidad:  firma de conformidad (imagen PNG), quién firmó, cuándo y qué técnico la tomó.
    Estado 3 (Bloqueado): deja de usarse; los tickets que estaban así pasan a En curso (2) y queda en su historial.
*/

IF OBJECT_ID(N'dbo.servicio', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.servicio (
        id_servicio     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_servicio PRIMARY KEY,
        nombre          nvarchar(100)  NOT NULL,
        fecha_baja      date           NULL
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.servicio)
BEGIN
    INSERT INTO dbo.servicio (nombre)
    SELECT DISTINCT UPPER(LTRIM(RTRIM(nombre)))
    FROM dbo.ubicacionPC
    WHERE fecha_baja IS NULL AND nombre IS NOT NULL AND LTRIM(RTRIM(nombre)) <> '';
END
GO

IF COL_LENGTH(N'dbo.ticket', N'solicitante') IS NULL
    ALTER TABLE dbo.ticket ADD solicitante nvarchar(150) NULL;
GO

IF COL_LENGTH(N'dbo.ticket', N'id_servicio') IS NULL
BEGIN
    ALTER TABLE dbo.ticket ADD id_servicio int NULL CONSTRAINT FK_ticket_servicio REFERENCES dbo.servicio (id_servicio);
    CREATE INDEX IX_ticket_id_servicio ON dbo.ticket (id_servicio);
END
GO

IF COL_LENGTH(N'dbo.ticket', N'requiere_conformidad') IS NULL
    ALTER TABLE dbo.ticket ADD requiere_conformidad bit NOT NULL CONSTRAINT DF_ticket_requiere_conformidad DEFAULT (0);
GO

IF OBJECT_ID(N'dbo.ticket_conformidad', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ticket_conformidad (
        id_ticket       int            NOT NULL CONSTRAINT PK_ticket_conformidad PRIMARY KEY
                                       CONSTRAINT FK_ticket_conformidad_ticket REFERENCES dbo.ticket (id_ticket) ON DELETE CASCADE,
        firmante        nvarchar(150)  NOT NULL,
        firma           varbinary(max) NOT NULL,
        fecha           datetime       NOT NULL,
        tecnico_id      nvarchar(128)  NOT NULL CONSTRAINT FK_ticket_conformidad_tecnico REFERENCES dbo.AspNetUsers (Id)
    );
    CREATE INDEX IX_ticket_conformidad_tecnico_id ON dbo.ticket_conformidad (tecnico_id);
END
GO

-- Bloqueado (3) -> En curso (2), con su registro en el historial.
IF EXISTS (SELECT 1 FROM dbo.ticket WHERE estado = 3)
BEGIN
    DECLARE @ahora datetime = GETDATE();
    INSERT INTO dbo.ticket_historial (id_ticket, usuario_id, fecha, campo, valor_anterior, valor_nuevo)
    SELECT id_ticket, creado_por_id, @ahora, 'ESTADO', N'Bloqueado', N'En curso' FROM dbo.ticket WHERE estado = 3;
    UPDATE dbo.ticket SET estado = 2, fecha_estado = @ahora WHERE estado = 3;
END
GO
