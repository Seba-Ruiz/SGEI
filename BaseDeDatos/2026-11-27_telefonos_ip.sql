/*
    SGEI - IP de los teléfonos digitales.
    Agrega detalle_tel.nro_ip (igual que detalle_escaner.nroip). Solo se carga en teléfonos de tipo DIGITAL.
    Se puede correr más de una vez: solo agrega la columna si falta.
*/

IF COL_LENGTH(N'dbo.detalle_tel', N'nro_ip') IS NULL
BEGIN
    ALTER TABLE dbo.detalle_tel ADD nro_ip varchar(50) NULL;
END
GO
