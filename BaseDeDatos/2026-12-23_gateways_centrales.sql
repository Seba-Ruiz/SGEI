/*
    SGEI - Gateways y centrales telefónicas.
    Se puede correr más de una vez: solo hace lo que falta.

    equipo_telefonia:        gateways (tipo 1) y centrales telefónicas (tipo 2): marca, modelo, IP y descripción.
    detalle_tel.gateway_id:  gateway al que está conectado el teléfono. Solo se carga en teléfonos de tipo ANALOGICO.
*/

IF OBJECT_ID(N'dbo.equipo_telefonia', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.equipo_telefonia (
        id_equipo_telefonia int IDENTITY(1,1) NOT NULL CONSTRAINT PK_equipo_telefonia PRIMARY KEY,
        tipo                tinyint        NOT NULL CONSTRAINT CK_equipo_telefonia_tipo CHECK (tipo IN (1, 2)),
        marca               nvarchar(50)   NOT NULL,
        modelo              nvarchar(50)   NOT NULL,
        ip                  varchar(50)    NOT NULL,
        descripcion         nvarchar(100)  NOT NULL,
        fecha_baja          date           NULL
    );
END
GO

IF COL_LENGTH(N'dbo.detalle_tel', N'gateway_id') IS NULL
    ALTER TABLE dbo.detalle_tel ADD gateway_id int NULL CONSTRAINT FK_detalle_tel_gateway REFERENCES dbo.equipo_telefonia (id_equipo_telefonia);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_detalle_tel_gateway_id' AND object_id = OBJECT_ID(N'dbo.detalle_tel'))
    CREATE INDEX IX_detalle_tel_gateway_id ON dbo.detalle_tel (gateway_id);
GO
