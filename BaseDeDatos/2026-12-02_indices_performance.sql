/*
    SGEI - Índices para las consultas de listados, tickets e incidentes.
    Crea un índice en cada columna de clave foránea que todavía no tiene uno (ubicaciones, detalles, incidentes e
    insumos de cada equipo, auditoría, usuarios...). Son las columnas por las que se unen las tablas en las grillas y
    en los detalles; sin índice, SQL Server recorre la tabla completa en cada consulta.

    No cambia datos. Se puede correr más de una vez: solo crea los que faltan (IX_<tabla>_<columna>).
    Además agrega índices de búsqueda frecuentes que no son claves foráneas (bajas lógicas y fechas de incidentes).
*/

SET NOCOUNT ON;

DECLARE @sql nvarchar(max) = N'';

SELECT @sql = @sql + N'CREATE INDEX ' + QUOTENAME(LEFT('IX_' + t.name + '_' + c.name, 128)) + N' ON '
    + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' (' + QUOTENAME(c.name) + N');' + CHAR(13) + CHAR(10)
FROM sys.foreign_key_columns fkc
JOIN sys.tables t ON t.object_id = fkc.parent_object_id
JOIN sys.schemas s ON s.schema_id = t.schema_id
JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
WHERE NOT EXISTS (
        -- Ya hay un índice que empieza por esa columna (incluida la clave primaria).
        SELECT 1 FROM sys.index_columns ic
        WHERE ic.object_id = fkc.parent_object_id AND ic.column_id = fkc.parent_column_id AND ic.key_ordinal = 1)
  AND NOT EXISTS (SELECT 1 FROM sys.indexes i WHERE i.object_id = t.object_id AND i.name = LEFT('IX_' + t.name + '_' + c.name, 128))
GROUP BY s.name, t.name, c.name;

PRINT @sql;
EXEC sp_executesql @sql;
GO

-- Bajas lógicas: las grillas listan solo los equipos activos (fecha_baja IS NULL).
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_pc_fecha_baja' AND object_id = OBJECT_ID(N'dbo.pc'))
    CREATE INDEX IX_pc_fecha_baja ON dbo.pc (fecha_baja);
GO

-- Tickets del board: los abiertos y los terminados hace poco.
IF OBJECT_ID(N'dbo.ticket', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ticket_estado' AND object_id = OBJECT_ID(N'dbo.ticket'))
    CREATE INDEX IX_ticket_estado ON dbo.ticket (estado, fecha_fin);
GO
